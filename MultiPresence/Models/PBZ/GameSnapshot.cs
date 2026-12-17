namespace MultiPresence.Models.PBZ
{
    internal sealed record GameSnapshot
    {
        public string State { get; init; } = "Default";
        public string Difficulty { get; init; } = "";
        public int? Health { get; init; }
        public int? MaxHealth { get; init; }
        public int? Days { get; init; }
        public int? Dust { get; init; }
    }
}
