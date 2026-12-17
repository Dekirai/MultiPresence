namespace MultiPresence.Models.GOW
{
    internal sealed record GameSnapshot
    {
        public string State { get; init; } = "Default";
        public string Realm { get; init; } = "";
        public string Region { get; init; } = "";
        public string Quest { get; init; } = "";
        public string Objective { get; init; } = "";
        public string Difficulty { get; init; } = "";
        public bool NewGamePlus { get; init; }
        public int? Level { get; init; }
        public int? Health { get; init; }
        public int? MaxHealth { get; init; }
        public int? Hacksilver { get; init; }
        public int? Experience { get; init; }
        public int? PlayTime { get; init; }
    }
}
