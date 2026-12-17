using System.Globalization;
using System.Text;

namespace MultiPresence.Models.GOW
{
    internal static partial class MemoryReader
    {
        private static readonly Dictionary<string, ulong> addresses = new Dictionary<string, ulong>();
        private static readonly Dictionary<string, ulong> fields = new Dictionary<string, ulong>();
        private static int processId, moduleSize;
        private static ulong moduleBase;
        private static DateTime nextScan;

        public static void Reset()
        {
            addresses.Clear();
            fields.Clear();
            processId = moduleSize = 0;
            moduleBase = 0;
            nextScan = DateTime.MinValue;
            ForgetRegion();
        }

        public static GameSnapshot ReadSnapshot()
        {
            ResolveAddresses();
            if (ReadByte(addresses["InShell"]) != 0)
            {
                ForgetRegion();
                return new GameSnapshot();
            }

            var player = Pointer(addresses["Player"]);
            if (player == 0)
            {
                ForgetRegion();
                return new GameSnapshot() { State = Fading() ? "Loading" : "Default" };
            }

            var soldier = ReadSoldier(player);
            if (soldier == 0)
            {
                return new GameSnapshot() { State = "Loading" };
            }

            var location = ReadLocation(player, soldier);
            var progress = ReadProgress();
            var stats = ReadStats(soldier);
            if (location == null || progress == null || stats == null)
            {
                return new GameSnapshot() { State = "Loading" };
            }

            var newGamePlus = ReadByte(addresses["NewGamePlus"]) != 0;
            var difficulty = Hypervisor.Read<short>(addresses["Difficulty"], true);
            var playTime = ReadUInt(addresses["PlayTime"]);
            if (Pointer(addresses["Player"]) != player || ReadSoldier(player) != soldier || ReadByte(addresses["InShell"]) != 0)
            {
                return new GameSnapshot() { State = "Loading" };
            }

            return new GameSnapshot()
            {
                State = "Ingame",
                Realm = location.Realm,
                Region = location.Region,
                Quest = progress.Quest,
                Objective = progress.Objective,
                Difficulty = difficulty is >= 0 and <= 3 ? GameText.Difficulty(difficulty + (newGamePlus ? 4 : 0)) : "",
                NewGamePlus = newGamePlus,
                Level = stats.Level,
                Health = stats.Health,
                MaxHealth = stats.MaxHealth,
                Hacksilver = stats.Hacksilver,
                Experience = stats.Experience,
                PlayTime = playTime <= int.MaxValue ? (int)playTime : null
            };
        }

        private static bool Fading()
        {
            for (var index = 0; index < FadeOperands.Length; index++)
            {
                if (Hypervisor.Read<float>(addresses["Fade" + index.ToString(CultureInfo.InvariantCulture)], true) > 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static ulong ReadSoldier(ulong player)
        {
            if (TypeName(player) != PlayerType)
            {
                return 0;
            }

            var soldier = Pointer(player + fields["Soldier"]);
            if (soldier == 0 || (ReadUInt(soldier + fields["SoldierFlags"]) & fields["SoldierFlagMask"]) == 0 || TypeName(soldier) != SoldierType)
            {
                return 0;
            }

            return soldier;
        }

        private static ulong Lookup(ulong map, ulong key, ulong stride, ulong value)
        {
            if (map == 0 || key == 0)
            {
                return 0;
            }

            var last = Hypervisor.Read<ulong>(map + fields["MapLast"], true);
            var buckets = Pointer(map + fields["MapBuckets"]);
            if (last > 0x100000)
            {
                throw Invalid("hash map layout changed");
            }

            if (buckets == 0)
            {
                return 0;
            }

            var index = key % (last + 1);
            var start = index;
            while (true)
            {
                var entry = buckets + stride * index;
                var stored = Hypervisor.Read<ulong>(entry, true);
                if (stored == key)
                {
                    return entry + value;
                }

                if (stored == 0)
                {
                    return 0;
                }

                index = index == last ? 0 : index + 1;
                if (index == start)
                {
                    return 0;
                }
            }
        }

        private static ulong Hash(string text)
        {
            ulong value = 0;
            foreach (var character in Encoding.UTF8.GetBytes(text))
            {
                var current = character is >= 0x61 and <= 0x7A ? character - 0x20 : character;
                value = unchecked(1025 * (value + (ulong)current));
                value ^= value >> 6;
            }

            return value;
        }

        private static InvalidDataException Invalid(string value)
        {
            return new InvalidDataException("God of War: " + value + ".");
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

        private static float ReadFloat(ulong address)
        {
            return Hypervisor.Read<float>(address, true);
        }

        private static bool InModule(ulong address, ulong size)
        {
            return address >= moduleBase && address + size <= moduleBase + (ulong)moduleSize;
        }

        private static string TypeName(ulong instance)
        {
            var table = Pointer(instance);
            if (!InModule(table, 8))
            {
                return "";
            }

            var locator = Pointer(table - 8);
            if (!InModule(locator, 24) || ReadUInt(locator) != 1)
            {
                return "";
            }

            var descriptor = moduleBase + ReadUInt(locator + 12);
            if (!InModule(descriptor, 0x90))
            {
                return "";
            }

            var name = Hypervisor.ReadString(descriptor + 0x10, 128, true);
            return name.StartsWith(".?AV", StringComparison.Ordinal) && name.EndsWith("@@", StringComparison.Ordinal) ? name[4..^2] : "";
        }

        private static ulong Target(ulong match, int operand, int end)
        {
            var target = checked((ulong)((long)match + end + ReadInt(match + (ulong)operand)));
            if (!InModule(target, 8))
            {
                throw Invalid("pattern target outside module");
            }

            return target;
        }

        private static bool Contains(ulong address, int length, params byte[] value)
        {
            return Hypervisor.ReadArray(address, length, true).AsSpan().IndexOf(value) >= 0;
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
            var match = new Dictionary<string, ulong>();
            foreach (var entry in Patterns)
            {
                match.Add(entry.Name, FindUniquePattern(sections, entry.Pattern));
            }

            var resolved = new Dictionary<string, ulong>
            {
                ["PostGameKey"] = Target(match["Objective"], 3, 7),
                ["ObjectiveMap"] = Target(match["Objective"], 92, 96),
                ["CurrentObjective"] = Target(match["Objective"], 143, 147),
                ["QuestRoot"] = Target(match["QuestRoot"], 27, 31),
                ["Player"] = Target(match["Player"], 3, 7),
                ["ObjectServer"] = Target(match["ZoneGetter"], 177, 181),
                ["ZoneMap"] = Target(match["Region"], 3, 7),
                ["LocationTables"] = Target(match["Region"], 60, 64),
                ["InShell"] = Target(match["Shell"], 51, 56),
                ["Difficulty"] = Target(match["DifficultyUI"], 12, 16),
                ["PlayTime"] = Target(match["SaveSlotHeader"], 16, 20),
                ["NewGamePlus"] = Target(match["NewGamePlusSave"], 3, 7),
                ["AttributeManager"] = Target(match["FormulaSum"], 47, 51),
                ["One"] = Target(match["MeterMaxEval"], 25, 29),
                ["ClampLow"] = Target(match["FormulaPost"], 57, 61),
                ["ClampHigh"] = Target(match["FormulaPost"], 65, 69),
                ["ResourceCount"] = Target(match["ResourceContainers"], 3, 7),
                ["ResourceKeys"] = Target(match["ResourceContainers"], 18, 22),
                ["ResourceContainers"] = Target(match["ResourceContainers"], 57, 61)
            };

            for (var index = 0; index < FadeOperands.Length; index++)
            {
                resolved.Add("Fade" + index.ToString(CultureInfo.InvariantCulture), Target(match["Fade"], FadeOperands[index], FadeOperands[index] + 4));
            }

            var offsets = new Dictionary<string, ulong>
            {
                ["QuestState"] = ReadByte(match["Objective"] + 128),
                ["QuestComplete"] = ReadByte(match["Objective"] + 129),
                ["PostGameText"] = ReadUInt(match["Objective"] + 134),
                ["QuestDescriptor"] = ReadByte(match["Objective"] + 187),
                ["DescriptorTitle"] = ReadByte(match["Objective"] + 191),
                ["MapLast"] = ReadByte(match["QuestRoot"] + 79),
                ["MapBuckets"] = ReadByte(match["QuestRoot"] + 85),
                ["QuestStride"] = ReadByte(match["QuestRoot"] + 99),
                ["QuestValue"] = ReadByte(match["QuestRoot"] + 180),
                ["QuestParent"] = ReadByte(match["QuestRoot"] + 192),
                ["Soldier"] = ReadByte(match["Player"] + 19),
                ["SoldierFlags"] = ReadByte(match["Player"] + 25),
                ["SoldierFlagMask"] = ReadUInt(match["Player"] + 26),
                ["ZoneFallback"] = ReadUInt(match["Player"] + 50),
                ["ZoneName"] = ReadUInt(match["Player"] + 66),
                ["ZoneForce"] = ReadUInt(match["ZoneGetter"] + 19),
                ["ZoneForceBit"] = ReadByte(match["ZoneGetter"] + 23),
                ["Zone"] = ReadUInt(match["ZoneGetter"] + 29),
                ["Controller"] = ReadByte(match["ZoneGetter"] + 37),
                ["ControllerMode"] = ReadUInt(match["ZoneGetter"] + 40),
                ["Mount"] = ReadUInt(match["ZoneGetter"] + 76),
                ["MountFlag"] = ReadUInt(match["ZoneGetter"] + 88),
                ["Vehicle"] = ReadUInt(match["ZoneGetter"] + 98),
                ["VehicleIndex"] = ReadByte(match["ZoneGetter"] + 173),
                ["ServerTable"] = ReadUInt(match["ZoneGetter"] + 185),
                ["ObjectZone"] = ReadByte(match["ZoneGetter"] + 192),
                ["SoldierState"] = ReadUInt(match["ZoneGetter"] + 199),
                ["EntryDescriptor"] = ReadByte(match["Region"] + 77),
                ["DescriptorText"] = ReadByte(match["Region"] + 80),
                ["ListCount"] = ReadByte(match["RegionLookup"] + 38),
                ["ListEntries"] = ReadByte(match["RegionLookup"] + 47),
                ["RealmStride"] = (ulong)(-(sbyte)ReadByte(match["RegionLookup"] + 85) & 0xFF),
                ["RealmFirst"] = ReadByte(match["RegionLookup"] + 124),
                ["RealmCount"] = ReadByte(match["RegionLookup"] + 128),
                ["RegionStride"] = 9UL << ReadByte(match["RegionLookup"] + 162),
                ["Health"] = ReadUInt(match["PlayerHealth"] + 33),
                ["HealthDefinition"] = ReadUInt(match["PlayerMaxHealth"] + 32),
                ["HealthCreature"] = ReadUInt(match["PlayerMaxHealth"] + 70),
                ["Formula"] = ReadByte(match["PlayerMaxHealth"] + 77),
                ["FormulaNoPlusOne"] = ReadByte(match["MeterMaxEval"] + 16),
                ["FormulaMode"] = ReadByte(match["MeterMaxEval"] + 40),
                ["FormulaBase"] = ReadByte(match["MeterMaxEval"] + 45),
                ["FormulaMin"] = ReadByte(match["MeterMaxEval"] + 63),
                ["FormulaMax"] = ReadByte(match["MeterMaxEval"] + 68),
                ["FormulaCount"] = ReadByte(match["FormulaSum"] + 24),
                ["TermSource"] = ReadByte(match["FormulaSum"] + 79),
                ["AttributeTable"] = ReadUInt(match["FormulaSum"] + 181),
                ["AttributeTableSize"] = ReadUInt(match["FormulaSum"] + 191),
                ["AttributeFlags"] = ReadByte(match["FormulaSum"] + 228),
                ["AttributeFlagMask"] = ReadUInt(match["FormulaSum"] + 229),
                ["TermWeight"] = ReadByte(match["FormulaSum"] + 240),
                ["AttributeA"] = ReadUInt(match["FormulaSum"] + 250),
                ["AttributeB"] = ReadUInt(match["FormulaSum"] + 259),
                ["FormulaNegate"] = ReadByte(match["FormulaPost"] + 4),
                ["FormulaNorm"] = ReadByte(match["FormulaPost"] + 20),
                ["FormulaScale"] = ReadByte(match["FormulaPost"] + 31),
                ["FormulaCurve"] = ReadByte(match["FormulaPost"] + 47),
                ["ResourceStride"] = 5UL << ReadByte(match["ResourceContainers"] + 53),
                ["ResourceBits"] = ReadByte(match["ResourceValue"] + 8),
                ["ResourceEntries"] = ReadByte(match["ResourceValue"] + 36),
                ["ResourceShift"] = ReadByte(match["ResourceValue"] + 43),
                ["ResourceValue"] = ReadByte(match["ResourceValue"] + 47),
                ["DatabaseTree"] = ReadByte(match["ResourceIndex"] + 35),
                ["DatabaseCount"] = ReadByte(match["ResourceIndex"] + 42)
            };

            var objectiveLookup = Target(match["Objective"], 113, 117);
            if (Target(match["Objective"], 171, 175) != objectiveLookup ||
                !Contains(objectiveLookup, 0x60, 0x48, 0x6B, 0xC2, (byte)offsets["QuestStride"]) ||
                offsets["QuestValue"] != 8 || offsets["QuestStride"] < 0x40)
            {
                throw Invalid("quest patterns disagree");
            }

            var zoneLookup = Target(match["Region"], 21, 25);
            if (Target(match["Player"], 38, 42) != match["ZoneGetter"] ||
                Target(match["Region"], 65, 69) != match["RegionLookup"] ||
                resolved["ZoneMap"] != resolved["LocationTables"] + 0x18 ||
                !Contains(zoneLookup, 0x50, 0x4C, 0x8B, 0x59, (byte)offsets["MapLast"]) ||
                !Contains(zoneLookup, 0x50, 0x4D, 0x8B, 0x42, (byte)offsets["MapBuckets"]) ||
                !Contains(zoneLookup, 0x50, 0x48, 0x03, 0xC0, 0x49, 0x8B, 0x04, 0xC0) ||
                ReadByte(match["RegionLookup"] + 160) != 0xC1 ||
                offsets["RealmStride"] != 0x80)
            {
                throw Invalid("location patterns disagree");
            }

            if (Target(match["ShellLua"], 51, 56) != resolved["InShell"] ||
                Target(match["Shell"], 34, 42) != Target(match["ShellLua"], 34, 42) ||
                Target(match["Shell"], 44, 49) != Target(match["ShellLua"], 44, 49))
            {
                throw Invalid("shell patterns disagree");
            }

            var formula = Target(match["MeterMaxEval"], 10, 14);
            if (Target(match["PlayerHealth"], 7, 11) != resolved["Player"] ||
                Target(match["PlayerMaxHealth"], 9, 13) != resolved["Player"] ||
                Target(match["FormulaSum"], 3, 7) != resolved["Player"] ||
                ReadByte(match["PlayerHealth"] + 19) != offsets["Soldier"] ||
                ReadByte(match["PlayerMaxHealth"] + 28) != offsets["Soldier"] ||
                ReadByte(match["FormulaSum"] + 15) != offsets["Soldier"] ||
                offsets["AttributeFlags"] != offsets["SoldierFlags"] ||
                offsets["AttributeFlagMask"] != offsets["SoldierFlagMask"] ||
                Target(match["PlayerMaxHealth"], 82, 86) != match["MeterMaxEval"] ||
                match["FormulaSum"] <= formula || match["FormulaSum"] >= formula + 0x100 ||
                match["FormulaPost"] <= formula || match["FormulaPost"] >= formula + 0x300)
            {
                throw Invalid("player patterns disagree");
            }

            if (Target(match["AttributeGet"], 3, 7) != resolved["AttributeManager"] ||
                ReadUInt(match["AttributeGet"] + 12) != offsets["AttributeTable"] ||
                ReadUInt(match["AttributeGet"] + 19) != offsets["AttributeTableSize"] ||
                ReadUInt(match["AttributeGet"] + 79) != offsets["AttributeA"] ||
                ReadUInt(match["AttributeGet"] + 89) != offsets["AttributeB"] ||
                offsets["AttributeTableSize"] is 0 or > 0x1000 || offsets["AttributeTableSize"] % 16 != 0)
            {
                throw Invalid("attribute patterns disagree");
            }

            if (Target(match["SaveSlotHeader"], 3, 7) != resolved["Difficulty"] ||
                Target(match["NewGamePlusLoad"], 32, 36) != resolved["NewGamePlus"])
            {
                throw Invalid("progress patterns disagree");
            }

            var database = Target(match["ResourceValue"], 1, 5);
            var search = Target(match["ResourceIndex"], 47, 51);
            if (Target(match["ResourceIndex"], 7, 11) != database || ReadByte(match["ResourceContainers"] + 49) != 0x80)
            {
                throw Invalid("resource patterns disagree");
            }

            var getter = FindUniquePattern([(database, Hypervisor.ReadArray(database, ResourceDatabasePattern.Split(' ').Length, true))], ResourceDatabasePattern);
            if (Hypervisor.ReadString(Target(getter, 22, 26) - 1, 32, true) != ResourceDatabaseName)
            {
                throw Invalid("resource database pattern disagrees");
            }

            var searchMatch = FindUniquePattern([(search, Hypervisor.ReadArray(search, 0x40 + ResourceSearchPattern.Split(' ').Length, true))], ResourceSearchPattern);
            resolved["ResourceDatabase"] = Target(getter, 7, 11);
            offsets["NodeHash"] = ReadByte(searchMatch + 10);
            offsets["PostGameHash"] = Hash((char)ReadByte(match["Objective"] + 18) + Hypervisor.ReadString(resolved["PostGameKey"], 64, true));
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
