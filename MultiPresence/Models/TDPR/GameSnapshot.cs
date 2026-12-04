namespace MultiPresence.Models.TDPR
{
    internal sealed record GameSnapshot
    {
        public string State { get; init; } = "Default";
        public string Campaign { get; init; } = "";
        public string Mission { get; init; } = "";
        public string Difficulty { get; init; } = "";
    }
}
