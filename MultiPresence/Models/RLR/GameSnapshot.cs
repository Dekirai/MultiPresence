namespace MultiPresence.Models.RLR
{
    internal sealed record GameSnapshot
    {
        public string State { get; init; } = "Default";
        public string World { get; init; } = "";
        public string Level { get; init; } = "";
        public int? Lums { get; init; }
        public int? Teensies { get; init; }
        public int? MaxTeensies { get; init; }
    }
}
