using System.Numerics;

namespace MultiPresence.Models.SF;

internal static partial class MemoryReader
{
    private const string RedRingResultPattern = "BA D3 01 94 48 48 8B CE E8 ?? ?? ?? ?? 48 85 C0 74 ?? 0F B6 58 1A 33 FF 66 0F 1F 84 00 00 00 00 00 8B CF B8 01 00 00 00 D2 E0 84 C3 74 ?? 8B D7 48 8D 4D ?? E8 ?? ?? ?? ?? FF C7 83 FF 05 7C ??";
    private const string RedRingPickupPattern = "0F B6 51 1A B8 01 00 00 00 8B CB D2 E0 84 C2 75 ?? 0F B6 C2 48 8D 4C 24 ?? 0F AB D8 BA 1A 24 00 00 88 47 1A E8 ?? ?? ?? ??";

    private sealed record RedRingLayout(byte MaskOffset, int Maximum);

    private static RedRingLayout ResolveRedRings(ulong result, ulong pickup)
    {
        byte offset = Hypervisor.Read<byte>(result + 21, true);
        byte maximum = Hypervisor.Read<byte>(result + 61, true);
        if (offset != Hypervisor.Read<byte>(pickup + 3, true) ||
            offset != Hypervisor.Read<byte>(pickup + 35, true) || maximum != 5)
            throw new InvalidDataException("Sonic Frontiers Red Star Ring operands disagree.");
        return new RedRingLayout(offset, maximum);
    }

    private static int? ReadRedRings(RedRingLayout layout, ulong mode, ulong moduleBase, ulong moduleEnd)
    {
        ulong extension = StageFind(mode + 0xB0, 128, ".?AVGameModeRedRingExtension@game@app@@", moduleBase, moduleEnd);
        if (extension == 0 || !Hypervisor.TryRead(extension + 0x10, out ulong owner, true) || owner != mode ||
            !Hypervisor.TryRead(extension + layout.MaskOffset, out byte mask, true) || mask >= (1 << layout.Maximum))
            return null;
        return BitOperations.PopCount((uint)mask);
    }
}
