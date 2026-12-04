namespace MultiPresence.Models.HKIA
{
    internal sealed record GameSnapshot
    {
        public string State { get; init; } = "Default";
        public string Region { get; init; } = "";
        public string Location { get; init; } = "";
        public int? Players { get; init; }
        public int? MaxPlayers { get; init; }
    }
}
