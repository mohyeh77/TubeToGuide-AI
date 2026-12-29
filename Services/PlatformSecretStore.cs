using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace YouTubeStudyGuide.Services;

public sealed class PlatformSecretStore : ISecretStore
{
    private const string ServiceName = "YouTubeStudyGuide";

    private const int CredTypeGeneric = 1;

    private const int CredPersistLocalMachine = 2;

    public async Task SaveAsync(
        string name,
        string secret,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(secret);

        if (OperatingSystem.IsWindows())
        {
            SaveWindows(name, secret);
            return;
        }

        if (OperatingSystem.IsLinux())
        {
            await RunSecretToolAsync(
                new[]
                {
                    "store",
                    "--label=YouTube Study Guide API Key",
                    "service",
                    ServiceName,
                    "account",
                    name
                },
                secret,
                cancellationToken
            );

            return;
        }

        throw new PlatformNotSupportedException(
            "Secure credential storage is supported on Windows and Linux."
        );
    }

    public async Task<string?> GetAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (OperatingSystem.IsWindows())
            return ReadWindows(name);

        if (OperatingSystem.IsLinux())
        {
            var result = await RunSecretToolAsync(
                new[]
                {
                    "lookup",
                    "service",
                    ServiceName,
                    "account",
                    name
                },
                null,
                cancellationToken,
                allowMissing: true
            );

            return result;
        }

        throw new PlatformNotSupportedException();
    }

    public async Task DeleteAsync(
        string name,
        CancellationToken cancellationToken = default)
    {
        if (OperatingSystem.IsWindows())
        {
            var target = $"{ServiceName}:{name}";

            if (!CredDelete(target, CredTypeGeneric, 0))
            {
                var error = Marshal.GetLastWin32Error();

                // ERROR_NOT_FOUND
                if (error != 1168)
                    throw new Win32Exception(error);
            }

            return;
        }

        if (OperatingSystem.IsLinux())
        {
            await RunSecretToolAsync(
                new[]
                {
                    "clear",
                    "service",
                    ServiceName,
                    "account",
                    name
                },
                null,
                cancellationToken,
                allowMissing: true
            );

            return;
        }

        throw new PlatformNotSupportedException();
    }

    // ---------------------------------------------------------
    // WINDOWS CREDENTIAL MANAGER
    // ---------------------------------------------------------

    private static void SaveWindows(
        string name,
        string secret)
    {
        var target = $"{ServiceName}:{name}";

        var bytes = Encoding.UTF8.GetBytes(secret);

        var pointer = Marshal.AllocHGlobal(bytes.Length);

        try
        {
            Marshal.Copy(
                bytes,
                0,
                pointer,
                bytes.Length
            );

            var credential = new NativeCredential
            {
                Type = CredTypeGeneric,

                TargetName = target,

                CredentialBlobSize = (uint)bytes.Length,

                CredentialBlob = pointer,

                Persist = CredPersistLocalMachine,

                UserName = Environment.UserName
            };

            if (!CredWrite(ref credential, 0))
            {
                throw new Win32Exception(
                    Marshal.GetLastWin32Error()
                );
            }
        }
        finally
        {
            Marshal.Copy(
                new byte[bytes.Length],
                0,
                pointer,
                bytes.Length
            );

            Marshal.FreeHGlobal(pointer);
        }
    }

    private static string? ReadWindows(string name)
    {
        var target = $"{ServiceName}:{name}";

        if (!CredRead(
                target,
                CredTypeGeneric,
                0,
                out var credentialPointer))
        {
            var error = Marshal.GetLastWin32Error();

            // ERROR_NOT_FOUND
            if (error == 1168)
                return null;

            throw new Win32Exception(error);
        }

        try
        {
            var credential =
                Marshal.PtrToStructure<NativeCredential>(
                    credentialPointer
                );

            if (credential.CredentialBlob == IntPtr.Zero ||
                credential.CredentialBlobSize == 0)
            {
                return null;
            }

            var bytes = new byte[
                credential.CredentialBlobSize
            ];

            Marshal.Copy(
                credential.CredentialBlob,
                bytes,
                0,
                bytes.Length
            );

            return Encoding.UTF8.GetString(bytes);
        }
        finally
        {
            CredFree(credentialPointer);
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NativeCredential
    {
        public uint Flags;

        public uint Type;

        [MarshalAs(UnmanagedType.LPWStr)]
        public string TargetName;

        [MarshalAs(UnmanagedType.LPWStr)]
        public string? Comment;

        public long LastWritten;

        public uint CredentialBlobSize;

        public IntPtr CredentialBlob;

        public uint Persist;

        public uint AttributeCount;

        public IntPtr Attributes;

        [MarshalAs(UnmanagedType.LPWStr)]
        public string? TargetAlias;

        [MarshalAs(UnmanagedType.LPWStr)]
        public string? UserName;
    }

    [DllImport(
        "Advapi32.dll",
        EntryPoint = "CredWriteW",
        CharSet = CharSet.Unicode,
        SetLastError = true)]
    private static extern bool CredWrite(
        ref NativeCredential credential,
        uint flags);

    [DllImport(
        "Advapi32.dll",
        EntryPoint = "CredReadW",
        CharSet = CharSet.Unicode,
        SetLastError = true)]
    private static extern bool CredRead(
        string target,
        int type,
        int flags,
        out IntPtr credential);

    [DllImport(
        "Advapi32.dll",
        EntryPoint = "CredDeleteW",
        CharSet = CharSet.Unicode,
        SetLastError = true)]
    private static extern bool CredDelete(
        string target,
        int type,
        int flags);

    [DllImport("Advapi32.dll")]
    private static extern void CredFree(IntPtr buffer);

    // ---------------------------------------------------------
    // LINUX SECRET SERVICE
    // ---------------------------------------------------------

    private static async Task<string?> RunSecretToolAsync(
        IReadOnlyList<string> arguments,
        string? standardInput,
        CancellationToken cancellationToken,
        bool allowMissing = false)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "secret-tool",

            RedirectStandardInput = true,

            RedirectStandardOutput = true,

            RedirectStandardError = true,

            UseShellExecute = false,

            CreateNoWindow = true
        };

        foreach (var argument in arguments)
            startInfo.ArgumentList.Add(argument);

        using var process = new Process
        {
            StartInfo = startInfo
        };

        try
        {
            if (!process.Start())
                throw new InvalidOperationException(
                    "Unable to start secret-tool."
                );
        }
        catch (Win32Exception exception)
        {
            throw new InvalidOperationException(
                "secret-tool is missing. Install libsecret-tools "
                + "and configure a Linux Secret Service keyring.",
                exception
            );
        }

        try
        {
            if (standardInput is not null)
            {
                await process.StandardInput.WriteAsync(
                    standardInput.AsMemory(),
                    cancellationToken
                );
            }

            await process.StandardInput.FlushAsync(
                cancellationToken
            );

            process.StandardInput.Close();

            var outputTask =
                process.StandardOutput.ReadToEndAsync(
                    cancellationToken
                );

            var errorTask =
                process.StandardError.ReadToEndAsync(
                    cancellationToken
                );

            await process.WaitForExitAsync(
                cancellationToken
            );

            var output = await outputTask;

            var error = await errorTask;

            if (process.ExitCode != 0)
            {
                if (allowMissing)
                    return null;

                throw new InvalidOperationException(
                    $"Linux credential operation failed: {error}"
                );
            }

            return output.TrimEnd('\r', '\n');
        }
        catch
        {
            if (!process.HasExited)
            {
                try
                {
                    process.Kill(entireProcessTree: true);
                }
                catch
                {
                }
            }

            throw;
        }
    }
}