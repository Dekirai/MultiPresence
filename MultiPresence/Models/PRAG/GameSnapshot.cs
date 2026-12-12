namespace MultiPresence.Models.PRAG
{
    internal sealed record GameSnapshot
    {
        public string State { get; init; } = "Default";
        public string Sector { get; init; } = "";
        public string Area { get; init; } = "";
        public string Objective { get; init; } = "";
        public string SubObjective { get; init; } = "";
        public string Difficulty { get; init; } = "";
        public int? Health { get; init; }
        public int? MaxHealth { get; init; }
    }
}
