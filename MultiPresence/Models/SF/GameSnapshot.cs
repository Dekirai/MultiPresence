namespace MultiPresence.Models.SF;

internal sealed record GameSnapshot
{
    public string State { get; init; } = "Default";
    public string Stage { get; init; } = "";
    public string Location { get; init; } = "";
    public bool IsPaused { get; init; }
    public string Difficulty { get; init; } = "";
    public int? Rings { get; init; }
    public int? MaxRings { get; init; }
    public int? RedRings { get; init; }
    public int? MaxRedRings { get; init; }
}
