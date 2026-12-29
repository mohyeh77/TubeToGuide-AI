using YouTubeStudyGuide.Models;

namespace YouTubeStudyGuide.Services.AI;

public sealed class AiStudyGuideGeneratorFactory
{
    private readonly GeminiStudyGuideService _gemini;

    private readonly OpenAiStudyGuideService _openAi;

    public AiStudyGuideGeneratorFactory(
        GeminiStudyGuideService gemini,
        OpenAiStudyGuideService openAi)
    {
        _gemini = gemini;
        _openAi = openAi;
    }

    public IAiStudyGuideGenerator Create(AiProvider provider)
    {
        return provider switch
        {
            AiProvider.Gemini => _gemini,

            AiProvider.OpenAI => _openAi,

            AiProvider.CustomOpenAICompatible => _openAi,

            AiProvider.OpenRouter => _openAi,

            _ => throw new NotSupportedException(
                $"Provider '{provider}' is not supported.")
        };
    }
}