namespace TechZone.Options.TechZoneMagic;

public sealed class TechZoneMagicOptions
{
    public const string SectionName = "TechZoneMagic";

    public int MaxCandidates { get; set; } = 30;

    public int MaxRecommendations { get; set; } = 3;

    public decimal MaxBudgetOverrunPercent { get; set; } = 15m;

    public int MaxNeedLength { get; set; } = 500;

    public int MaxDescriptionLength { get; set; } = 300;

    public int MaxJustificationLength { get; set; } = 400;

    public double Temperature { get; set; } = 0.2;

    public int MaxTokens { get; set; } = 700;
}
