namespace MultiPresence.Models.TDPR
{
    internal static partial class MemoryReader
    {
        private static readonly string[] Patterns =
        [
            "8B 15 ?? ?? ?? ?? 89 15 ?? ?? ?? ?? 8D 42 FF 83 F8 14 0F 87 ?? ?? ?? ??",
            "49 8B 45 00 48 8D 15 ?? ?? ?? ?? 49 8B CD FF 50 28 8B 0D ?? ?? ?? ?? 89 8B A8 00 00 00",
            "48 8B 0D ?? ?? ?? ?? 48 85 C9 74 ?? 48 8B 01 4C 8D 44 24 30 48 8D 15 ?? ?? ?? ?? FF 10 85 C0 75 ?? 48 8B 7C 24 30 EB ?? 33 FF 48 89 7C 24 30 48 8B 07 48 8D 15 ?? ?? ?? ?? 48 8B CF FF 50 30 4C 8B 07 85 C0 74 ?? 48 8D 15 ?? ?? ?? ?? 48 8B CF 41 FF 50 28",
            "4C 8B C2 48 83 C1 20 48 8D 54 24 20 E8 ?? ?? ?? ?? 48 8B 44 24 28 48 85 C0 74 ?? 48 8B 00 48 85 C0 74 ?? 48 8B 40 18 48 89 03",
            "48 83 EC 48 4C 8B C2 48 83 C1 28 48 8D 54 24 20 E8 ?? ?? ?? ?? 48 8B 44 24 28 48 85 C0 74 ?? 48 8B 00 48 85 C0 74 ?? 8B 40 20 48 83 C4 48 C3",
            "48 8B 01 48 8B DA 8B 79 10 49 8B D0 49 8B E8 48 8B F1 FF 50 20 33 D2 48 C7 43 10 00 00 00 00 F7 F7 48 8B 46 08 44 8B CA 44 89 0B 48 8B 0C D0 48 89 4B 08 48 85 C9 74 ?? 0F 1F 40 00 48 8B 11 48 8B CE 48 8B 3E FF 57 18 4C 8B C5 48 8B CE 48 8B D0 FF 57 10 85 C0 75 ?? 48 8B 43 08 48 89 43 10 48 8B 48 08 48 89 4B 08 48 85 C9 75"
        ];

        private sealed record Addresses(
            ulong Current, ulong Next, int StateCount, ulong Mission,
            ulong App, ulong AggregateOffset, ulong MemberOffset, ulong Name, ulong GetSlot, ulong QuestGet, ulong QuestOffset, ulong ValueOffset,
            ulong BucketsOffset, ulong SizeOffset, ulong NextOffset);

        private static Addresses? addresses;
        private static int processId;
        private static DateTime nextScan;

        private static Addresses ResolveAddresses()
        {
            var process = Hypervisor.Process ?? throw new InvalidOperationException("Thief: The Dark Project Remastered is not attached.");
            if (process.Id != processId)
            {
                Reset();
                processId = process.Id;
            }
            if (addresses != null) return addresses;
            if (DateTime.UtcNow < nextScan) throw new InvalidDataException("Waiting to retry Thief: The Dark Project Remastered patterns.");
            nextScan = DateTime.UtcNow.AddSeconds(30);

            var module = process.MainModule ?? throw Invalid("main module");
            ulong start = (ulong)module.BaseAddress.ToInt64();
            uint size = checked((uint)module.ModuleMemorySize);
            var h = Scan(start, size);
            ulong Rel(int pattern, int operand, int end) => Target(h[pattern] + (ulong)end + (ulong)(long)Hypervisor.Read<int>(h[pattern] + (ulong)operand, true), start, size);
            byte Byte(int pattern, int offset) => Hypervisor.Read<byte>(h[pattern] + (ulong)offset, true);

            ulong next = Rel(0, 2, 6), current = Rel(0, 8, 12), mission = Rel(1, 19, 23);
            if (next != current + 4 || mission != current - 8) throw Invalid("state operands");
            ulong name = Rel(1, 7, 11);
            if (Rel(2, 53, 57) != name || Rel(2, 73, 77) != name || Byte(1, 16) != Byte(2, 83)) throw Invalid("difficulty operands");
            ulong lookup = h[5] - 0x14;
            if (Rel(3, 13, 17) != lookup || Rel(4, 17, 21) != lookup) throw Invalid("lookup cross-check");

            return addresses = new Addresses(
                current, next, Byte(0, 17) + 1, mission,
                Rel(2, 3, 7), Byte(3, 6), Byte(3, 38), name, Byte(2, 83), h[4], Byte(4, 10), Byte(4, 41),
                Byte(5, 36), Byte(5, 8), Byte(5, 99));
        }

        private static ulong Target(ulong target, ulong start, uint size)
        {
            if (target < start || target > start + size - 8) throw Invalid("pattern target");
            return target;
        }

        private static ulong[] Scan(ulong start, uint size)
        {
            var header = Hypervisor.ReadArray(start, 4096, true);
            int pe = BitConverter.ToInt32(header, 0x3C);
            if (BitConverter.ToUInt16(header) != 0x5A4D || pe < 64 || pe > header.Length - 24 ||
                BitConverter.ToUInt32(header, pe) != 0x4550 || BitConverter.ToUInt16(header, pe + 4) != 0x8664) throw Invalid("PE header");
            int count = BitConverter.ToUInt16(header, pe + 6);
            int table = pe + 24 + BitConverter.ToUInt16(header, pe + 20);
            if (count is < 1 or > 96 || table + count * 40 > header.Length) throw Invalid("PE section table");

            var patterns = Patterns.Select(SignaturePattern.Parse).ToArray();
            var anchors = patterns.Select(Anchor).ToArray();
            var hits = new ulong[patterns.Length];
            int overlap = patterns.Max(p => p.Length) - 1;
            const int chunk = 16 * 1024 * 1024;
            for (int i = 0; i < count; i++)
            {
                int section = table + i * 40;
                if ((BitConverter.ToUInt32(header, section + 36) & 0x20000000) == 0) continue;
                uint length = BitConverter.ToUInt32(header, section + 8);
                uint rva = BitConverter.ToUInt32(header, section + 12);
                if ((ulong)rva + length > size) throw Invalid("executable section");
                for (long offset = 0; offset < length; offset += chunk)
                {
                    ulong address = start + rva + (ulong)offset;
                    byte[] bytes = Hypervisor.ReadArray(address, (int)Math.Min(length - offset, chunk + overlap), true);
                    for (int j = 0; j < patterns.Length; j++)
                    {
                        var (anchor, at) = anchors[j];
                        var pattern = patterns[j];
                        for (int pos = at; pos <= bytes.Length - anchor.Length; pos++)
                        {
                            int found = bytes.AsSpan(pos).IndexOf(anchor);
                            if (found < 0) break;
                            pos += found;
                            int begin = pos - at;
                            if (begin + pattern.Length > bytes.Length) break;
                            if (begin >= chunk || pattern.IndexOf(bytes.AsSpan(begin, pattern.Length)) != 0) continue;
                            ulong match = address + (ulong)begin;
                            if (hits[j] != 0 && hits[j] != match) throw Invalid("ambiguous pattern");
                            hits[j] = match;
                        }
                    }
                }
            }

            if (hits.Any(hit => hit == 0)) throw Invalid("missing pattern");
            return hits;
        }

        private static (byte[] Bytes, int Offset) Anchor(SignaturePattern pattern)
        {
            int best = 0, bestLength = 0;
            for (int i = 0; i < pattern.Length;)
            {
                if (!pattern.Bytes[i].HasValue) { i++; continue; }
                int j = i;
                while (j < pattern.Length && pattern.Bytes[j].HasValue) j++;
                if (j - i > bestLength) { best = i; bestLength = j - i; }
                i = j;
            }
            return (pattern.Bytes.Skip(best).Take(bestLength).Select(b => b.GetValueOrDefault()).ToArray(), best);
        }
    }
}
