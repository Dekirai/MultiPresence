namespace MultiPresence.Models.DAD
{
    internal sealed record GameSnapshot
    {
        public string State { get; init; } = "Default";
        public string Title { get; init; } = "";
        public string Artist { get; init; } = "";
        public float? Bpm { get; init; }
        public int? Score { get; init; }
        public int? Combo { get; init; }
        public int? MaxCombo { get; init; }
        public int? Elapsed { get; init; }
        public int? Length { get; init; }
        public int? Remaining { get; init; }
    }
}
