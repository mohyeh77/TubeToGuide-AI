using Avalonia.Controls;

using YouTubeStudyGuide.ViewModels;

namespace YouTubeStudyGuide.Views;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;

    public MainWindow(MainWindowViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;

        DataContext = _viewModel;

        Opened += async (_, _) =>
        {
            await _viewModel.InitializeAsync();
        };
    }
}