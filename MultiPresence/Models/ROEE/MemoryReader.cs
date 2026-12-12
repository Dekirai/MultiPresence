namespace MultiPresence.Models.ROEE;

internal static partial class MemoryReader
{
    // Two independent comparisons against the map ID of The Snoring Tree.
    private const string MapPattern = "48 8B 0D ?? ?? ?? ?? 81 79 2C 78 84 8E D4 74 ?? 81 B9 A8 02 00 00 77 F1 1F 60 0F 85 ?? ?? ?? ?? F3 0F 10 9D";
    private const string MapCheckPattern = "48 8B 15 ?? ?? ?? ?? 81 BA A8 02 00 00 77 F1 1F 60 0F 85 ?? ?? ?? ?? 48 83 3D ?? ?? ?? ?? 00 0F 85 ?? ?? ?? ??";
    private sealed record Addresses(ulong Game, uint MapOffset, ulong Menu, LumsLayout? Lums);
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
        var process = Hypervisor.Process ?? throw new InvalidOperationException("Rayman Origins Enhanced Edition is not attached.");
        if (process.Id != processId)
        {
            Reset();
            processId = process.Id;
        }
        if (addresses != null) return addresses;
        if (DateTime.UtcNow < nextScan) throw new InvalidDataException("Waiting to retry Rayman Origins Enhanced Edition patterns.");
        nextScan = DateTime.UtcNow.AddSeconds(15);
        var hits = CodePatterns.Resolve([MapPattern, MapCheckPattern, FlowPattern, FlowSlotsPattern, LumsPattern], optionalIndex: 4);
        ulong game = CodePatterns.Relative(hits[0], 3, 7);
        uint mapOffset = Hypervisor.Read<uint>(hits[0] + 18, true);
        if (game != CodePatterns.Relative(hits[1], 3, 7) || mapOffset != Hypervisor.Read<uint>(hits[1] + 9, true))
            throw new InvalidDataException("Rayman Origins Enhanced Edition map references disagree.");
        LumsLayout? lums = null;
        if (hits[4] != 0)
        {
            try { lums = ResolveLums(hits[4]); }
            catch (InvalidDataException) { /* Map and menu data remain independently usable. */ }
        }
        return addresses = new(game, mapOffset, ResolveFlow(hits[2], hits[3]), lums);
    }

    public static GameSnapshot ReadSnapshot()
    {
        var a = ResolveAddresses();
        var loading = new GameSnapshot { State = "Loading" };
        ulong game = Hypervisor.Read<ulong>(a.Game, true);
        var page = ReadMenu(a.Menu);
        if (game == 0 || page == null) return loading;
        uint id = Hypervisor.Read<uint>(game + a.MapOffset, true);
        GameSnapshot snapshot;
        if (page.Value.Page is 0x123BAAD8 or 0x6B184553 or 0xEE4A1E30) snapshot = new();
        else if (Levels.TryGetByMapId(id, out var level))
        {
            bool paused = level.State == "Ingame" && page.Value.IsPaused;
            snapshot = new GameSnapshot
            {
                State = paused ? "Paused" : level.State,
                World = level.World,
                Level = level.Name,
                Lums = level.State == "Ingame" && a.Lums != null ? ReadLums(a.Lums) : null
            };
        }
        else return loading;
        if (Hypervisor.Read<ulong>(a.Game, true) != game || Hypervisor.Read<uint>(game + a.MapOffset, true) != id ||
            ReadMenu(a.Menu) != page) return loading;
        return snapshot;
    }
}
