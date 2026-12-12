namespace MultiPresence.Models.SF;

internal static partial class MemoryReader
{
    private const string PlayerHandlePattern = "48 8B 41 20 48 63 D2 48 8D 0C 90 48 8B 15 ?? ?? ?? ?? 48 85 D2 0F 85 ?? ?? ?? ?? 33 C0 C3";
    private static readonly SignaturePattern HandleDispatch =
        SignaturePattern.Parse("48 8B C2 8B 11 48 8B C8 E9 ?? ?? ?? ??");
    private static readonly SignaturePattern HandleLookup =
        SignaturePattern.Parse("F7 C2 00 00 FF FF 74 ?? 48 8B 41 18 44 0F B7 C2 4D 03 C0 4A 8B 44 C0 08 48 85 C0 74 ?? 39 50 18 74 ?? 33 C0 C3");

    private static ulong ResolvePlayerHandles(ulong hit)
    {
        ulong dispatch = CodePatterns.Relative(hit, 23, 27);
        if (HandleDispatch.IndexOf(Hypervisor.ReadArray(dispatch, HandleDispatch.Length, true)) != 0)
            throw new InvalidDataException("Invalid Sonic Frontiers player handle dispatch.");
        ulong lookup = CodePatterns.Relative(dispatch, 9, 13);
        if (HandleLookup.IndexOf(Hypervisor.ReadArray(lookup, HandleLookup.Length, true)) != 0)
            throw new InvalidDataException("Invalid Sonic Frontiers player handle lookup.");
        return CodePatterns.Relative(hit, 14, 18);
    }

    private static (ulong Item, ulong Status) ReadBlackboards(ulong levelInfo, ulong handleGlobal, ulong moduleBase, ulong moduleEnd)
    {
        if (levelInfo == 0) return default;
        ulong info = Hypervisor.Read<ulong>(levelInfo + 0xC8, true);
        if (StageType(info, moduleBase, moduleEnd) != ".?AVPlayerInformation@level@app@@" ||
            Hypervisor.Read<byte>(info + 0x14, true) == 0) return default;
        uint handle = Hypervisor.Read<uint>(info + 0x10, true);
        ulong handles = Hypervisor.Read<ulong>(handleGlobal, true);
        if (handles == 0 || (handle >> 16) == 0) return default;
        ulong slots = Hypervisor.Read<ulong>(handles + 0x18, true);
        if (slots == 0) return default;
        ulong slot = slots + (handle & 0xFFFF) * 16UL + 8;
        ulong player = Hypervisor.Read<ulong>(slot, true);
        if (player == 0 || Hypervisor.Read<uint>(player + 0x18, true) != handle) return default;

        foreach (ulong component in StageObjects(player + 0x58, 128))
        {
            if (StageType(component, moduleBase, moduleEnd) != ".?AVGOCPlayerBlackboard@player@app@@") continue;
            ulong board = Hypervisor.Read<ulong>(component + 0x80, true);
            if (StageType(board, moduleBase, moduleEnd) != ".?AVBlackboard@player@app@@") return default;
            ulong item = 0, status = 0;
            foreach (ulong content in StageObjects(board + 0x18, 64))
            {
                switch (StageType(content, moduleBase, moduleEnd))
                {
                    case ".?AVBlackboardItem@player@app@@": item = content; break;
                    case ".?AVBlackboardStatus@player@app@@": status = content; break;
                }
            }
            if (Hypervisor.Read<ulong>(levelInfo + 0xC8, true) != info || Hypervisor.Read<uint>(info + 0x10, true) != handle ||
                Hypervisor.Read<ulong>(slot, true) != player || Hypervisor.Read<ulong>(component + 0x80, true) != board)
                return default;
            return (item, status);
        }
        return default;
    }

    private static (int Current, int Maximum)? ReadRings(ulong item)
    {
        if (item == 0 || !Hypervisor.TryRead(item + 0x24, out ulong pair, true)) return null;
        int maximum = unchecked((int)pair);
        int current = (int)(pair >> 32);
        if (maximum <= 0 || current < 0 || current > maximum) return null;
        return (current, maximum);
    }
}
