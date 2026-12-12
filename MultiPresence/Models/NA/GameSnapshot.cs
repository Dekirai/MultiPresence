namespace MultiPresence.Models.NA
{
    internal sealed record GameSnapshot
    {
        public string State { get; init; } = "Default";
        public string Location { get; init; } = "";
        public string SubLocation { get; init; } = "";
        public string Quest { get; init; } = "";
        public string Objective { get; init; } = "";
        public string Character { get; init; } = "";
        public string Difficulty { get; init; } = "";
        public string Route { get; init; } = "";
        public int? Level { get; init; }
        public int? Health { get; init; }
        public int? MaxHealth { get; init; }
        public int? Money { get; init; }
        public int? Experience { get; init; }
    }
}
