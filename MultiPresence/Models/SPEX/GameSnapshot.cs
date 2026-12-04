namespace MultiPresence.Models.SPEX
{
    internal sealed record GameSnapshot
    {
        public string State { get; init; } = "Default";
        public string Mode { get; init; } = "";
        public string Difficulty { get; init; } = "";
        public string Character { get; init; } = "";
        public string CharacterShort { get; init; } = "";
        public string Location { get; init; } = "";
        public string Quest { get; init; } = "";
        public string QuestName { get; init; } = "";
        public string Stage { get; init; } = "";
        public string StageName { get; init; } = "";
        public string Money { get; init; } = "";
        public int? Level { get; init; }
        public int? Vitality { get; init; }
        public int? Willpower { get; init; }
        public int? Strength { get; init; }
        public int? Agility { get; init; }
        public int? Players { get; init; }
        public int? MaxPlayers { get; init; }
        public int? Score { get; init; }
        public int? Lives { get; init; }
    }
}
