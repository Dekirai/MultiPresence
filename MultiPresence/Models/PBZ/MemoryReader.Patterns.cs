namespace MultiPresence.Models.PBZ
{
    internal static partial class MemoryReader
    {
        private const string WorldPattern = "48 8B 05 ?? ?? ?? ?? 4C 8B C3 66 66 0F 1F 84 00 00 00 00 00 49 8B 08 48 39 81 C0 02 00 00 74 ?? FF C2 49 83 C0 08";
        private const string NamesPattern = "40 53 48 83 EC 20 80 3D ?? ?? ?? ?? 00 48 8B D9 74 ?? 48 8D 05 ?? ?? ?? ?? 48 8B D1 48 8B C8 48 83 C4 20 5B E9 ?? ?? ?? ?? 48 8D 0D ?? ?? ?? ?? E8 ?? ?? ?? ?? 48 8B D3 C6 05 ?? ?? ?? ?? 01";

        private static void ResolveAddresses()
        {
            var process = Hypervisor.Process ?? throw Invalid("process");
            if (process.Id != processId)
            {
                Reset();
                processId = process.Id;
            }
            if (worldSlot != 0) return;
            if (DateTime.UtcNow < nextScan) throw new InvalidDataException("Waiting to retry Phantom Blade Zero patterns.");
            nextScan = DateTime.UtcNow.AddSeconds(30);

            var module = process.MainModule ?? throw Invalid("module");
            moduleStart = (ulong)module.BaseAddress.ToInt64();
            moduleSize = checked((uint)module.ModuleMemorySize);
            var header = Hypervisor.ReadArray(moduleStart, 4096, true);
            int pe = BitConverter.ToInt32(header, 0x3C);
            if (BitConverter.ToUInt16(header) != 0x5A4D || pe < 64 || pe > header.Length - 24 ||
                BitConverter.ToUInt32(header, pe) != 0x4550 || BitConverter.ToUInt16(header, pe + 4) != 0x8664) throw Invalid("PE header");
            int count = BitConverter.ToUInt16(header, pe + 6);
            int table = pe + 24 + BitConverter.ToUInt16(header, pe + 20);
            if (count is < 1 or > 96 || table + count * 40 > header.Length) throw Invalid("PE section table");

            var patterns = new[] { WorldPattern, NamesPattern }.Select(SignaturePattern.Parse).ToArray();
            var prefixes = patterns.Select(p => p.Bytes.TakeWhile(b => b.HasValue).Select(b => b.GetValueOrDefault()).ToArray()).ToArray();
            var hits = new ulong[patterns.Length];
            int overlap = patterns.Max(p => p.Length) - 1;
            const int chunk = 1024 * 1024;
            for (int i = 0; i < count; i++)
            {
                int section = table + i * 40;
                if ((BitConverter.ToUInt32(header, section + 36) & 0x20000000) == 0) continue;
                uint length = BitConverter.ToUInt32(header, section + 8);
                uint rva = BitConverter.ToUInt32(header, section + 12);
                if ((ulong)rva + length > moduleSize) throw Invalid("executable section");
                for (long offset = 0; offset < length; offset += chunk)
                {
                    ulong address = moduleStart + rva + (ulong)offset;
                    byte[] bytes = Hypervisor.ReadArray(address, (int)Math.Min(length - offset, chunk + overlap), true);
                    for (int j = 0; j < patterns.Length; j++)
                    {
                        var pattern = patterns[j];
                        for (int pos = 0; pos <= bytes.Length - pattern.Length; pos++)
                        {
                            int found = bytes.AsSpan(pos).IndexOf(prefixes[j]);
                            if (found < 0) break;
                            pos += found;
                            if (pos > bytes.Length - pattern.Length) break;
                            if (pattern.IndexOf(bytes.AsSpan(pos, pattern.Length)) < 0) continue;
                            ulong match = address + (ulong)pos;
                            if (hits[j] != 0 && hits[j] != match) throw Invalid("ambiguous pattern");
                            hits[j] = match;
                        }
                    }
                }
            }
            if (hits.Any(hit => hit == 0)) throw Invalid("missing pattern");

            ulong world = hits[0], names = hits[1];
            ulong pool = Target(names, 21, 25);
            if (Target(names, 44, 48) != pool || Target(names, 8, 13) != Target(names, 58, 63)) throw Invalid("name patterns disagree");

            namesPool = pool;
            worldSlot = Target(world, 3, 7);
        }

        private static ulong Target(ulong match, int operand, int end)
        {
            long target = (long)match + end + Hypervisor.Read<int>(match + (ulong)operand, true);
            if (target < (long)moduleStart || target > (long)(moduleStart + moduleSize) - 8) throw Invalid("pattern target");
            return (ulong)target;
        }
    }
}
