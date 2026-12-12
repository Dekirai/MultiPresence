namespace MultiPresence.Models.SF;

internal static partial class MemoryReader
{
    private sealed record Addresses(ulong Manager, ulong Handles, uint DifficultyOffset, RedRingLayout? RedRings,
        ulong ModuleBase, ulong ModuleEnd);

    private static Addresses? addresses;
    private static int processId;
    private static DateTime nextScan;

    public static void Reset()
    {
        addresses = null;
        processId = 0;
        nextScan = DateTime.MinValue;
    }

    private static Addresses ResolveAddresses()
    {
        var process = Hypervisor.Process ?? throw new InvalidOperationException("Sonic Frontiers is not attached.");
        if (process.Id != processId)
        {
            Reset();
            processId = process.Id;
        }
        if (addresses != null) return addresses;
        if (DateTime.UtcNow < nextScan) throw new InvalidDataException("Waiting to retry Sonic Frontiers patterns.");
        nextScan = DateTime.UtcNow.AddSeconds(15);
        var module = process.MainModule ?? throw new InvalidDataException("Sonic Frontiers main module is unavailable.");
        ulong start = (ulong)module.BaseAddress.ToInt64();
        var hits = CodePatterns.Resolve([ManagerPattern, PlayerHandlePattern, DifficultyPattern, DifficultyCheckPattern,
            RedRingResultPattern, RedRingPickupPattern], requiredCount: 1);
        return addresses = new(ResolveManager(hits[0]), hits[1] == 0 ? 0 : ResolvePlayerHandles(hits[1]),
            hits[2] == 0 || hits[3] == 0 ? 0 : ResolveDifficulty(hits[2], hits[3]),
            hits[4] == 0 || hits[5] == 0 ? null : ResolveRedRings(hits[4], hits[5]),
            start, start + (uint)module.ModuleMemorySize);
    }

    public static GameSnapshot ReadSnapshot()
    {
        var a = ResolveAddresses();
        var frame = ReadStage(a.Manager);
        var loading = new GameSnapshot { State = "Loading" };
        if (frame == null) return loading;
        if (frame.State == "Default") return new GameSnapshot();
        var player = a.Handles == 0 ? default : ReadBlackboards(frame.LevelInfo, a.Handles, a.ModuleBase, a.ModuleEnd);
        var rings = ReadRings(player.Item);
        string difficulty = a.DifficultyOffset == 0 ? "" : ReadDifficulty(player.Status, a.DifficultyOffset);
        int? red = frame.HasRedRingMission && a.RedRings != null
            ? ReadRedRings(a.RedRings, frame.ModeObject, a.ModuleBase, a.ModuleEnd) : null;
        if (ReadStage(a.Manager) != frame) return loading;
        return new GameSnapshot
        {
            State = "Ingame",
            Stage = frame.Stage,
            Location = frame.Location,
            IsPaused = frame.IsPaused,
            Difficulty = difficulty,
            Rings = rings?.Current,
            MaxRings = rings?.Maximum,
            RedRings = red,
            MaxRedRings = red.HasValue ? a.RedRings!.Maximum : null
        };
    }
}
