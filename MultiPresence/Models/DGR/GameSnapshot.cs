namespace MultiPresence.Models.DGR
{
    internal sealed record GameSnapshot
    {
        public string State { get; init; } = "Default";
        public string LevelName { get; init; } = "";
        public string Phase { get; init; } = "";
        public string Difficulty { get; init; } = "";
        public int? Level { get; init; }
        public int? Round { get; init; }
        public int? Alcohol { get; init; }
        public int? MaxAlcohol { get; init; }
        public int? FemmeAlcohol { get; init; }
        public int? FemmeMaxAlcohol { get; init; }
        public int? PlayerLevel { get; init; }
        public int? Experience { get; init; }
        public int? Coins { get; init; }
        public int? Life { get; init; }
        public int? MaxLife { get; init; }
    }
}
