namespace MultiPresence.Models.SF;

internal static partial class MemoryReader
{
    private const string ManagerPattern = "48 89 41 18 48 89 2D ?? ?? ?? ?? 8D 75 20 48 8B 0F E8 ?? ?? ?? ?? 48 89 2F 48 8D 7F 08 48 83 EE 01 75 ?? 48 39 AB 38 01 00 00";

    private sealed record StageFrame(string State, string StageId, string Stage, string Location, bool IsPaused, bool HasRedRingMission,
        ulong Manager, ulong LevelInfo, ulong StageData, ulong ModeObject);

    private static ulong ResolveManager(ulong hit) => CodePatterns.Relative(hit, 7, 11);

    private static ulong[] StageObjects(ulong arrayMember, int limit)
    {
        ulong start = Hypervisor.Read<ulong>(arrayMember, true);
        ulong count = Hypervisor.Read<ulong>(arrayMember + 8, true);
        if (count > (ulong)limit) throw new InvalidDataException("Invalid Sonic Frontiers object array length.");
        if (count == 0 || start == 0) return [];
        return Hypervisor.Read<ulong>(start, (int)count, true);
    }

    private static string StageType(ulong instance, ulong moduleBase, ulong moduleEnd)
    {
        if (instance == 0) return "";
        ulong vtable = Hypervisor.Read<ulong>(instance, true);
        if (vtable < moduleBase + 8 || vtable >= moduleEnd) return "";
        ulong locator = Hypervisor.Read<ulong>(vtable - 8, true);
        if (locator < moduleBase || locator > moduleEnd - 24) return "";
        uint[] rtti = Hypervisor.Read<uint>(locator, 6, true);
        if (rtti[0] != 1 || rtti[5] != locator - moduleBase || rtti[3] == 0) return "";
        ulong name = moduleBase + rtti[3] + 16;
        if (name > moduleEnd - 112) return "";
        return Hypervisor.ReadString(name, 112, true);
    }

    private static ulong StageFind(ulong arrayMember, int limit, string fullName, ulong moduleBase, ulong moduleEnd)
    {
        foreach (ulong entry in StageObjects(arrayMember, limit))
            if (StageType(entry, moduleBase, moduleEnd) == fullName) return entry;
        return 0;
    }

    private static StageFrame? ReadStage(ulong global)
    {
        var module = Hypervisor.Process?.MainModule ?? throw new InvalidOperationException("Sonic Frontiers is not attached.");
        ulong moduleBase = (ulong)module.BaseAddress.ToInt64(), moduleEnd = moduleBase + (uint)module.ModuleMemorySize;
        ulong manager = Hypervisor.Read<ulong>(global, true);
        if (manager == 0) return null;
        ulong app = Hypervisor.Read<ulong>(manager + 0x350, true);
        if (StageType(app, moduleBase, moduleEnd) != ".?AVMyApplication@app@@") return null;
        ulong sequence = StageFind(app + 0x80, 64, ".?AVApplicationSequenceExtension@game@app@@", moduleBase, moduleEnd);
        if (sequence == 0) return null;
        ulong mode = Hypervisor.Read<ulong>(sequence + 0x78, true);
        string modeType = StageType(mode, moduleBase, moduleEnd);
        if (modeType == ".?AVGameModeTitle@game@app@@")
            return Hypervisor.Read<ulong>(sequence + 0x78, true) == mode && Hypervisor.Read<ulong>(global, true) == manager
                ? new StageFrame("Default", "", "", "", false, false, manager, 0, 0, mode) : null;
        if (!modeType.StartsWith(".?AVGameMode", StringComparison.Ordinal) || modeType == ".?AVGameModeLoad@game@app@@")
            return null;

        ulong hsm = StageFind(mode + 0xB0, 128, ".?AVGameModeHsmExtension@game@app@@", moduleBase, moduleEnd);
        if (hsm == 0) return null;
        ulong[] states = StageObjects(hsm + 0x38, 64);
        if (states.Length == 0) return null;
        bool paused = false;
        foreach (ulong state in states)
        {
            string type = StageType(state, moduleBase, moduleEnd);
            if (type.StartsWith(".?AVBuildLevel@State@", StringComparison.Ordinal) ||
                type.StartsWith(".?AVDestroyLevel@State@", StringComparison.Ordinal) ||
                type.StartsWith(".?AVRebuildLevel@State@", StringComparison.Ordinal)) return null;
            paused |= type.StartsWith(".?AVPause@State@", StringComparison.Ordinal);
        }

        ulong level = StageFind(manager + 0x150, 2048, ".?AVLevelInfo@level@app@@", moduleBase, moduleEnd);
        if (level == 0) return null;
        ulong stage = Hypervisor.Read<ulong>(level + 0x78, true);
        if (StageType(stage, moduleBase, moduleEnd) != ".?AVStageData@level@app@@") return null;
        ulong name = Hypervisor.Read<ulong>(stage + 0x18, true);
        if (name == 0) return null;
        string id = Hypervisor.ReadString(name, 6, true);
        var location = DescribeStage(stage, id);
        bool redRingMission = id.Length == 5 && id[2] == 'd' && (Hypervisor.Read<ulong>(stage + 0xC0, true) & (1UL << 5)) != 0;
        if (location == null || Hypervisor.Read<ulong>(level + 0x78, true) != stage ||
            Hypervisor.Read<ulong>(sequence + 0x78, true) != mode || Hypervisor.Read<ulong>(global, true) != manager) return null;
        return new StageFrame("Ingame", id, location.Value.Stage, location.Value.Location, paused, redRingMission, manager, level, stage, mode);
    }

    private static (string Stage, string Location)? DescribeStage(ulong stage, string id)
    {
        if (id.Length != 5 || id[0] != 'w') return null;
        if (id[2] == 'd')
        {
            string theme = id[1] switch { '6' => "Green Hill", '7' => "Chemical Plant", '8' => "Sky Sanctuary", '9' => "Highway", _ => "" };
            ulong cyberName = Hypervisor.Read<ulong>(stage + 0x90, true);
            if (theme.Length == 0 || cyberName == 0) return null;
            string number = Hypervisor.ReadString(cyberName, 5, true);
            if (number.Length != 3 || number[0] is < '1' or > '4' || number[1] != '-' ||
                !(number[2] is >= '1' and <= '9' or >= 'A' and <= 'I')) return null;
            return ("Cyber Space " + number, theme);
        }
        return id switch
        {
            "w1r03" => ("Kronos Island", ""),
            "w2r01" => ("Ares Island", ""),
            "w3r01" => ("Chaos Island", ""),
            "w1r05" => ("Rhea Island", ""),
            "w1r04" => ("Ouranos Island", ""),
            "w1r06" => ("Ouranos Island", "Another Story"),
            "w1f01" => ("Fishing", ""),
            "w1h01" or "w1h02" or "w1h03" => ("Hacking", ""),
            "w5r01" => ("The End", ""),
            "w5t01" => ("Training Simulator", ""),
            "w1b01" => ("Battle Rush", "Kronos Island"),
            "w2b01" => ("Battle Rush", "Ares Island"),
            "w3b01" => ("Battle Rush", "Chaos Island"),
            "w1b02" => ("Battle Rush", "Ouranos Island"),
            "w5t02" => ("Dragon's Trial", ""),
            "w5t03" => ("Snake's Trial", ""),
            "w5t04" => ("Tiger's Trial", ""),
            "w5t05" => ("Crane's Trial", ""),
            "w1t01" or "w2t01" or "w3t01" => ("Master King Koco's Trial", ""),
            _ => null
        };
    }
}
