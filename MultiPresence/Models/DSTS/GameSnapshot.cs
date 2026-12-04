namespace MultiPresence.Models.DSTS
{
    internal sealed record GameSnapshot
    {
        public string State { get; init; } = "Default";
        public string Nickname { get; init; } = "";
        public string Location { get; init; } = "";
        public string Difficulty { get; init; } = "";
        public string BodyType { get; init; } = "";
        public int? Yen { get; init; }
        public int? Level { get; init; }
        public int? PlayTime { get; init; }
    }
}
