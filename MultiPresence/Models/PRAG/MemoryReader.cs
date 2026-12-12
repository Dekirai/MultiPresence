using System.Globalization;

namespace MultiPresence.Models.PRAG
{
    internal static partial class MemoryReader
    {
        private static readonly Dictionary<string, ulong> addresses = new Dictionary<string, ulong>();
        private static readonly Dictionary<string, ulong> fields = new Dictionary<string, ulong>();
        private static int processId, moduleSize;
        private static ulong moduleBase;
        private static DateTime nextScan;

        private sealed record ModeState(string State, ulong Manager, int Mode);

        public static void Reset()
        {
            addresses.Clear();
            fields.Clear();
            processId = moduleSize = 0;
            moduleBase = 0;
            nextScan = DateTime.MinValue;
        }

        public static GameSnapshot ReadSnapshot()
        {
            ResolveAddresses();
            var mode = ReadMode();
            if (mode.State != "Ingame")
            {
                return new GameSnapshot() { State = mode.State };
            }

            var location = ReadLocation();
            var objectives = ReadObjectives();
            var player = ReadPlayer();
            var difficulty = ReadDifficulty();
            if (ReadMode() != mode || ReadLocation() != location)
            {
                return new GameSnapshot() { State = "Loading" };
            }

            return new GameSnapshot()
            {
                State = mode.State,
                Sector = location.Sector,
                Area = location.Area,
                Objective = objectives.Objective,
                SubObjective = objectives.SubObjective,
                Difficulty = difficulty,
                Health = player.Health,
                MaxHealth = player.MaxHealth
            };
        }

        private static ModeState ReadMode()
        {
            var manager = Pointer(addresses["MainMode"]);
            if (manager == 0)
            {
                return new ModeState("Loading", 0, -1);
            }

            Require(manager, MainModeManagerType, "main mode manager");
            var mode = ReadInt(manager + fields["MainMode"]);
            if (mode == TitleMode)
            {
                return new ModeState("Default", manager, mode);
            }

            if (mode != InGameMode || ReadByte(manager + fields["MainModePlay"]) == 0)
            {
                return new ModeState("Loading", manager, mode);
            }

            return new ModeState("Ingame", manager, mode);
        }

        private static InvalidDataException Invalid(string value)
        {
            return new InvalidDataException("PRAGMATA: " + value + ".");
        }

        private static ulong Pointer(ulong address)
        {
            var value = Hypervisor.Read<ulong>(address, true);
            if (value != 0 && (value < 0x10000 || value > 0x7FFFFFFFFFFF || (value & 7) != 0))
            {
                throw Invalid("invalid pointer");
            }

            return value;
        }

        private static int ReadInt(ulong address)
        {
            return Hypervisor.Read<int>(address, true);
        }

        private static uint ReadUInt(ulong address)
        {
            return Hypervisor.Read<uint>(address, true);
        }

        private static byte ReadByte(ulong address)
        {
            return Hypervisor.Read<byte>(address, true);
        }

        private static Guid ReadGuid(ulong address)
        {
            return new Guid(Hypervisor.ReadArray(address, 16, true));
        }

        private static ulong[] ReadList(ulong list, int maximum)
        {
            if (list == 0)
            {
                return [];
            }

            var items = Pointer(list + 0x10);
            var count = ReadInt(list + 0x18);
            var capacity = items == 0 ? 0 : ReadInt(items + 0x1C);
            if (count < 0 || count > maximum || capacity < count || capacity > 65536)
            {
                throw Invalid("invalid list length");
            }

            var data = count == 0 ? [] : Hypervisor.ReadArray(items + 0x20, count * 8, true);
            var result = new ulong[count];
            for (var index = 0; index < count; index++)
            {
                var value = BitConverter.ToUInt64(data, index * 8);
                if (value != 0 && (value < 0x10000 || value > 0x7FFFFFFFFFFF || (value & 7) != 0))
                {
                    throw Invalid("invalid list item");
                }

                result[index] = value;
            }

            if (items != Pointer(list + 0x10) || count != ReadInt(list + 0x18))
            {
                throw Invalid("list changed during read");
            }

            return result;
        }

        private static void Require(ulong instance, uint expectedHash, string name)
        {
            if (!ManagedTypeIs(instance, expectedHash))
            {
                throw Invalid("unexpected " + name);
            }
        }

        private static bool ManagedTypeIs(ulong instance, uint expectedHash)
        {
            if (instance == 0)
            {
                return false;
            }

            var info = Pointer(instance);
            var type = info == 0 ? 0 : Pointer(info);
            if (type == 0)
            {
                return false;
            }

            var index = Hypervisor.Read<ulong>(type, true) & 0x7FFFF;
            if (index == 0 || type < index * 0x50)
            {
                return false;
            }

            var table = type - index * 0x50;
            for (var depth = 0; depth < 16 && index != 0; depth++)
            {
                type = table + index * 0x50;
                if (ReadUInt(type + 0x18) == expectedHash)
                {
                    return true;
                }

                index = (Hypervisor.Read<ulong>(type, true) >> 19) & 0x7FFFF;
            }

            return false;
        }

        private static void ResolveAddresses()
        {
            var process = Hypervisor.Process ?? throw Invalid("process not attached");
            var module = process.MainModule ?? throw Invalid("module not loaded");
            var currentBase = (ulong)module.BaseAddress.ToInt64();
            if (processId != process.Id || moduleBase != currentBase || moduleSize != module.ModuleMemorySize)
            {
                Reset();
                processId = process.Id;
                moduleBase = currentBase;
                moduleSize = module.ModuleMemorySize;
            }

            if (addresses.Count != 0)
            {
                return;
            }

            if (DateTime.UtcNow < nextScan)
            {
                throw Invalid("waiting to retry patterns");
            }

            nextScan = DateTime.UtcNow.AddSeconds(30);
            var sections = ReadExecutableSections();
            var resolved = new Dictionary<string, ulong>();
            var offsets = new Dictionary<string, ulong>();
            foreach (var entry in Patterns)
            {
                var match = FindUniquePattern(sections, entry.Pattern);
                var target = checked((ulong)((long)match + entry.Operand + 4 + ReadInt(match + (ulong)entry.Operand)));
                if (target < moduleBase || target + 8 > moduleBase + (ulong)moduleSize)
                {
                    throw Invalid("pattern target outside module");
                }

                resolved.Add(entry.Name, target);
                if (entry.FieldSize != 0)
                {
                    offsets.Add(entry.Name, entry.FieldSize == 1 ? ReadByte(match + (ulong)entry.Field) : ReadUInt(match + (ulong)entry.Field));
                }
            }

            if (resolved["MainMode"] != resolved["MainModePlay"])
            {
                throw Invalid("main mode patterns disagree");
            }

            foreach (var entry in resolved)
            {
                addresses.Add(entry.Key, entry.Value);
            }

            foreach (var entry in offsets)
            {
                fields.Add(entry.Key, entry.Value);
            }
        }

        private static List<(ulong Address, byte[] Data)> ReadExecutableSections()
        {
            if (moduleSize < 64)
            {
                throw Invalid("invalid module size");
            }

            var offset = ReadUInt(moduleBase + 0x3C);
            if (offset > (uint)moduleSize - 24 || ReadUInt(moduleBase + offset) != 0x4550 || Hypervisor.Read<ushort>(moduleBase + offset + 4, true) != 0x8664)
            {
                throw Invalid("invalid PE header");
            }

            var count = Hypervisor.Read<ushort>(moduleBase + offset + 6, true);
            var optionalSize = Hypervisor.Read<ushort>(moduleBase + offset + 20, true);
            var table = moduleBase + offset + 24 + optionalSize;
            if (count is < 1 or > 96 || table + (ulong)count * 40 > moduleBase + (ulong)moduleSize)
            {
                throw Invalid("invalid section table");
            }

            var result = new List<(ulong, byte[])>();
            for (var index = 0; index < count; index++)
            {
                var header = table + (ulong)index * 40;
                var size = ReadUInt(header + 8);
                var rva = ReadUInt(header + 12);
                if ((ReadUInt(header + 36) & 0x20000000) == 0 || size == 0)
                {
                    continue;
                }

                if ((ulong)rva + size > (ulong)moduleSize || size > int.MaxValue)
                {
                    throw Invalid("invalid executable section");
                }

                result.Add((moduleBase + rva, Hypervisor.ReadArray(moduleBase + rva, (int)size, true)));
            }

            return result;
        }

        private static ulong FindUniquePattern(List<(ulong Address, byte[] Data)> sections, string signature)
        {
            var pattern = signature.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(value => value == "??" ? (byte?)null : byte.Parse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture)).ToArray();
            var prefix = pattern.TakeWhile(value => value.HasValue).Select(value => value!.Value).ToArray();
            if (prefix.Length == 0)
            {
                throw Invalid("empty pattern prefix");
            }

            ulong match = 0;
            foreach (var section in sections)
            {
                var offset = 0;
                while (offset <= section.Data.Length - pattern.Length)
                {
                    var found = section.Data.AsSpan(offset).IndexOf(prefix);
                    if (found < 0)
                    {
                        break;
                    }

                    var candidate = offset + found;
                    offset = candidate + 1;
                    if (candidate + pattern.Length > section.Data.Length)
                    {
                        break;
                    }

                    var matches = true;
                    for (var index = prefix.Length; index < pattern.Length; index++)
                    {
                        if (pattern[index].HasValue && section.Data[candidate + index] != pattern[index])
                        {
                            matches = false;
                            break;
                        }
                    }

                    if (!matches)
                    {
                        continue;
                    }

                    if (match != 0)
                    {
                        throw Invalid("ambiguous pattern");
                    }

                    match = section.Address + (ulong)candidate;
                }
            }

            return match == 0 ? throw Invalid("pattern not found") : match;
        }
    }
}
