namespace MultiPresence.Models.ROEE
{
    internal static partial class MemoryReader
    {
        private const string FlowPattern = "48 8B 05 ?? ?? ?? ?? 8B 58 48 48 8D 15 ?? ?? ?? ?? 48 8D 4D ?? E8 ?? ?? ?? ?? 3B 5D ?? BB 01 00 00 00 74 ??";
        private const string FlowSlotsPattern = "44 8B 05 ?? ?? ?? ?? 48 8D 47 64 33 D2 33 C9 44 39 00 75 ?? FF C2 48 FF C1 48 83 C0 04 48 83 F9 09 7C ?? 8B 05 ?? ?? ?? ?? 45 33 FF 89 47 48";
        private const uint MenuPageOffset = 0x48;
        private const uint MenuSlotsOffset = 0x64;
        private const int MenuSlotCount = 9;
        private const uint PausePage = 0xE58A9C0D;

        private readonly record struct FlowPage(uint Page, bool IsPaused);

        private static ulong ResolveFlow(ulong hit, ulong slotsHit)
        {
            ulong menuName = CodePatterns.Relative(hit, 13, 17);
            if (Hypervisor.ReadString(menuName, 12, true) != "menuStartPC" ||
                Hypervisor.Read<byte>(hit + 9, true) != MenuPageOffset ||
                Hypervisor.Read<byte>(slotsHit + 46, true) != MenuPageOffset ||
                Hypervisor.Read<byte>(slotsHit + 10, true) != MenuSlotsOffset ||
                Hypervisor.Read<byte>(slotsHit + 32, true) != MenuSlotCount ||
                Hypervisor.Read<uint>(CodePatterns.Relative(slotsHit, 3, 7), true) != uint.MaxValue ||
                Hypervisor.Read<uint>(CodePatterns.Relative(slotsHit, 37, 41), true) != uint.MaxValue)
                throw new InvalidDataException("Invalid Rayman Origins Enhanced Edition menu pattern.");

            return CodePatterns.Relative(hit, 3, 7);
        }

        private static FlowPage? ReadMenu(ulong global)
        {
            ulong manager = Hypervisor.Read<ulong>(global, true);
            if (manager == 0) return null;
            const int firstSlot = (int)(MenuSlotsOffset - MenuPageOffset) / sizeof(uint);
            var data = Hypervisor.Read<uint>(manager + MenuPageOffset, firstSlot + MenuSlotCount, true);
            var slots = data.AsSpan(firstSlot);
            int visible = slots.IndexOfAnyExcept(uint.MaxValue);
            uint page = visible < 0 ? uint.MaxValue : slots[visible];
            if (page != data[0] || Hypervisor.Read<ulong>(global, true) != manager) return null;
            return new FlowPage(page, slots.Contains(PausePage));
        }
    }
}
