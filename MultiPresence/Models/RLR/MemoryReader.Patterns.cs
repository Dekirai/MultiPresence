using System.Diagnostics;

namespace MultiPresence.Models.RLR
{
    internal static partial class MemoryReader
    {
        private static readonly string[] Patterns =
        [
            "48 89 CE 48 89 0D ?? ?? ?? ?? 48 8D 05 ?? ?? ?? ?? 48 89 01 48 8D 05 ?? ?? ?? ?? 48 89 41 08 48 8D 05 ?? ?? ?? ?? 48 89 41 10 48 8D 05 ?? ?? ?? ?? 48 89 41 18 66 C7 41 20 00 00 48 C7 41 28 00 00 00 00 C7 41 30 00 00 00 00 48 8D 79 ?? C5 C8 57 F6 C5 F8 11 71 ?? 48 81 C1 ?? ?? ?? ??",
            "80 7E ?? 01 75 ?? 48 8D 4E ?? BA 03 00 00 00 E8 ?? ?? ?? ??",
            "48 8B 05 ?? ?? ?? ?? 8B 50 10 3B 15 ?? ?? ?? ?? 74 ?? 8B 81 74 01 00 00",
            "8B 51 38 48 85 D2 74 ?? 48 8B 49 40 83 FA 1F 77 ?? 45 31 C0 31 C0 E9 ?? ?? ?? ?? 31 C0 C3",
            "39 51 38 76 ?? 89 F8 48 8B 49 40 01 34 81",
            "48 8D 05 ?? ?? ?? ?? 48 89 06 8B 3D ?? ?? ?? ?? 89 7E 18 48 8D 4E 30",
            "48 8B 3D ?? ?? ?? ?? 48 85 FF 74 ?? 48 89 CB 48 8B 4F 30 48 85 C9 74 ?? 83 79 0C 04",
            "48 8B 49 30 48 8D 41 E8 48 85 C9 48 0F 44 C1 C3",
            "39 56 10 7F ?? 83 FA 07 0F 8C ?? ?? ?? ?? 83 C2 F9 48 8B 46 08 89 D1 4C 8D 34 49 42 0F B6 4C B0 0A 80 F1 01 42 88 4C B0 08",
            "C7 40 24 01 00 00 00 66 C7 40 29 00 00 48 8D 0D ?? ?? ?? ?? 48 89 08 48 8D 0D ?? ?? ?? ?? 48 89 48 18",
            "48 8D 05 ?? ?? ?? ?? 48 89 01 48 8D B9 ?? 07 00 00 C7 81 ?? 07 00 00 00 00 00 00",
            "48 8B 05 ?? ?? ?? ?? 48 8B 80 A8 00 00 00 C3",
            "E8 ?? ?? ?? ?? 48 89 C1 44 8B 05 ?? ?? ?? ?? 48 BA 19 7C 4A 7F B9 79 37 9E 49 0F AF D0 48 89 D0 48 C1 E8 20 31 D0 44 8B 49 0C 46 8D 14 4D FF FF FF FF 31 D2 41 F7 F2 48 8B 01 4B 8D 0C 49 48 8D 0C C8 4E 8D 0C 89 41 8B 14 91 4C 8D 0C 52 46 3B 04 C8 74 ?? ?? ?? ?? ?? ?? ?? ?? ?? 8B 14 91 4C 8D 0C 52 46 3B 04 C8 75 ?? 48 63 CA 48 8D 0C 49 48 8B 4C C8 08 8B 41 18 48 85 C0 74 ?? 48 8B 49 10 8B 54 24 ?? 48 C1 E0 04 45 31 C0 42 39 54 01 08",
            "48 89 D6 8B 41 28 3B 42 08 75 ?? 31 FF 48 8B 0E 48 89 F2 E8 ?? ?? ?? ?? 89 F8 48 83 C4 70 5B 5F 5E 41 5C 41 5D 41 5E 41 5F C3 48 89 CF 48 8D 59 20 8B 05 ?? ?? ?? ?? 8B 0D ?? ?? ?? ?? 65 48 8B 14 25 58 00 00 00 48 8B 0C CA 3B 81 ?? ?? ?? ?? 0F 8F ?? ?? ?? ?? 49 BD 19 7C 4A 7F B9 79 37 9E 48 8D 15 ?? ?? ?? ??"
        ];

        private sealed record Addresses(
            ulong Session, ulong SessionVtable, ulong ActiveOffset, ulong UidOffset, ulong NameOffset,
            ulong Score, ulong ScoreVtable, ulong LumsCountOffset, ulong LumsArrayOffset,
            ulong GameMode, ulong GameModeVtable, ulong PrisonerOffset, ulong PrisonerModeOffset, uint PrisonerMaxMode, ulong PrisonerVtable,
            ulong PrisonerListAdjust, ulong PrisonerListVtable, ulong TeensyCountOffset, ulong TeensyEntriesOffset, int TeensyFreedOffset, int TeensyFlagOffset,
            ulong Registry, ulong RegistryOffset, ulong StateTypeId, ulong EntryValueOffset, ulong StackCountOffset, ulong StackArrayOffset,
            ulong CurrentOffset, ulong CurrentPairOffset, ulong StateEnum);

        private static Addresses? addresses;
        private static int processId;
        private static DateTime nextScan;

        private static Addresses ResolveAddresses()
        {
            var process = Hypervisor.Process ?? throw new InvalidOperationException("Rayman Legends Retold is not attached.");
            if (process.Id != processId)
            {
                Reset();
                processId = process.Id;
            }
            if (addresses != null) return addresses;
            if (DateTime.UtcNow < nextScan) throw new InvalidDataException("Waiting to retry Rayman Legends Retold patterns.");
            nextScan = DateTime.UtcNow.AddSeconds(30);

            var module = process.MainModule ?? throw Invalid("main module");
            ulong start = (ulong)module.BaseAddress.ToInt64();
            uint size = checked((uint)module.ModuleMemorySize);
            var h = Scan(start, size);
            ulong Rel(int pattern, int operand, int end) => Target(h[pattern] + (ulong)end + (ulong)(long)Hypervisor.Read<int>(h[pattern] + (ulong)operand, true), start, size);
            byte Byte(int pattern, int offset) => Hypervisor.Read<byte>(h[pattern] + (ulong)offset, true);

            ulong active = Byte(1, 2), uid = Byte(0, 0x4D), name = (ulong)Hypervisor.Read<int>(h[0] + 0x5A, true);
            if (Byte(1, 9) != active || Byte(0, 0x56) != uid || uid != active + 8 || name != active + 0x18) throw Invalid("session operands");
            if (Byte(3, 2) != Byte(4, 2) || Byte(3, 11) != Byte(4, 10)) throw Invalid("Lums operands");
            ulong prisoner = Byte(6, 18), adjust = (ulong)-(sbyte)Byte(7, 7);
            if (Byte(7, 3) != prisoner || Byte(9, 33) != adjust) throw Invalid("Teensies operands");
            uint modeArray = Hypervisor.Read<uint>(h[10] + 13, true);
            if (Hypervisor.Read<uint>(h[10] + 19, true) != modeArray + sizeof(ulong)) throw Invalid("game mode array operands");
            if (Rel(12, 1, 5) != h[11]) throw Invalid("gameplay state cross-check");
            ulong current = Byte(13, 5), pair = Byte(13, 0x30);
            if (current != pair + 8) throw Invalid("gameplay state operands");

            return addresses = new Addresses(
                Rel(0, 6, 0x0A), Rel(0, 0x0D, 0x11), active, uid, name,
                Rel(2, 3, 7), Rel(5, 3, 7), Byte(3, 2), Byte(3, 11),
                Rel(6, 3, 7), Rel(10, 3, 7), prisoner, Byte(6, 26), Byte(6, 27), Rel(9, 26, 30),
                adjust, Rel(9, 16, 20), Byte(8, 2), Byte(8, 20), Byte(8, 40), Byte(8, 32),
                Rel(11, 3, 7), Hypervisor.Read<uint>(h[11] + 10, true), Rel(12, 0x0B, 0x0F), Byte(12, 0x74), Byte(12, 0x77), Byte(12, 0x80),
                current, pair, Rel(13, 0x63, 0x67));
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
