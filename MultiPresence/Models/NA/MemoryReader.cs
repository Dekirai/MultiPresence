using System.Globalization;

namespace MultiPresence.Models.NA
{
    internal static partial class MemoryReader
    {
        private static readonly Dictionary<string, ulong> addresses = new Dictionary<string, ulong>();
        private static readonly Dictionary<string, ulong> fields = new Dictionary<string, ulong>();
        private static int processId, moduleSize;
        private static ulong moduleBase;
        private static DateTime nextScan;

        private sealed record PhaseState(string State, int Step, int Current, int Request, ulong Instance);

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
            var phase = ReadPhase();
            if (phase.State != "Ingame")
            {
                return new GameSnapshot() { State = phase.State };
            }

            var player = ReadPlayer();
            if (player == null)
            {
                return new GameSnapshot() { State = "Loading" };
            }

            var scenes = ReadSceneStates();
            var location = ReadLocation(phase.Current, scenes);
            var scenario = ReadMainScenario();
            var difficulty = GameText.Difficulty(ReadInt(addresses["Difficulty"]));
            var route = ReadRoute(scenes);
            var check = ReadPlayer();
            if (ReadPhase() != phase || check == null || check.Handle != player.Handle || check.Instance != player.Instance || ReadInt(addresses["Area"]) != location.Area)
            {
                return new GameSnapshot() { State = "Loading" };
            }

            return new GameSnapshot()
            {
                State = phase.State,
                Location = location.Region,
                SubLocation = location.SubArea,
                Quest = scenario.Title,
                Objective = scenario.Objective,
                Character = player.Character,
                Difficulty = difficulty,
                Route = route,
                Level = player.Level,
                Health = player.Health,
                MaxHealth = player.MaxHealth,
                Money = player.Funds,
                Experience = player.Experience
            };
        }

        private static PhaseState ReadPhase()
        {
            var step = ReadInt(addresses["PhaseState"]);
            var current = ReadInt(addresses["Phase"]);
            var request = ReadInt(addresses["PhaseRequest"]);
            var instance = Pointer(addresses["PhaseObject"]);
            if (current == -1 || request == TitlePhase)
            {
                return new PhaseState("Default", step, current, request, instance);
            }

            if (current == TitlePhase || request != current || step is not (2 or 5 or 6) || instance == 0 || ReadInt(addresses["PhaseLoad"]) != 0 || !GamePhases.Contains(current))
            {
                return new PhaseState("Loading", step, current, request, instance);
            }

            if (ReadInt(instance + fields["PhaseId"]) != current || TypeName(instance) != "cP" + current.ToString("x3", CultureInfo.InvariantCulture))
            {
                return new PhaseState("Loading", step, current, request, instance);
            }

            return new PhaseState("Ingame", step, current, request, instance);
        }

        private static InvalidDataException Invalid(string value)
        {
            return new InvalidDataException("NieR:Automata: " + value + ".");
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
                ["PhaseState"] = Target(match["PhaseState"], 15, 19),
                ["PhaseRequest"] = Target(match["PhaseCompare"], 2, 6),
                ["Phase"] = Target(match["PhaseCompare"], 8, 12),
                ["PhaseObject"] = Target(match["PhaseObject"], 3, 7),
                ["PhaseLoad"] = Target(match["PhaseLoad"], 2, 6),
                ["Difficulty"] = Target(match["Difficulty"], 3, 7),
                ["SceneSystem"] = Target(match["SceneSystem"], 3, 7),
                ["SceneData"] = Target(match["SceneList"], 22, 26),
                ["SceneCount"] = Target(match["SceneList"], 32, 36),
                ["PlayerHandle"] = Target(match["AreaSetter"], 5, 9),
                ["SavedArea"] = Target(match["AreaSetter"], 55, 59),
                ["Area"] = Target(match["AreaSetter"], 61, 65),
                ["HandleCount"] = Target(match["HandleResolve"], 16, 20),
                ["HandleTable"] = Target(match["HandleResolve"], 29, 33),
                ["Experience"] = Target(match["LevelRefresh"], 31, 35),
                ["Funds"] = Target(match["ExperienceFunds"], 14, 18),
                ["Flags"] = Target(match["FlightCheck"], 2, 10),
                ["MainScenario"] = Target(match["MainScenario"], 2, 6)
            };

            var offsets = new Dictionary<string, ulong>
            {
                ["PhaseId"] = ReadByte(match["PhaseObject"] + 20),
                ["SceneArray"] = ReadUInt(match["SceneLookup"] + 3),
                ["SceneCount"] = ReadUInt(match["SceneLookup"] + 20),
                ["SceneData"] = ReadUInt(match["SceneLookup"] + 31),
                ["SceneShift"] = ReadByte(match["SceneLookup"] + 27),
                ["SceneNode"] = ReadByte(match["SceneList"] + 69),
                ["SceneName"] = ReadByte(match["SceneName"] + 6),
                ["HandleShift"] = ReadByte(match["HandleResolve"] + 10),
                ["HandleStride"] = ReadByte(match["HandleResolve"] + 25),
                ["EntityInfo"] = ReadByte(match["HandleResolve"] + 47),
                ["EntityFlags"] = ReadByte(match["HandleResolve"] + 55),
                ["EntityFlagMask"] = ReadByte(match["HandleResolve"] + 56),
                ["EntityObject"] = ReadByte(match["EntityObject"] + 3),
                ["EntityBackPointer"] = ReadUInt(match["EntityBackPointer"] + 3),
                ["PlayerId"] = ReadUInt(match["LevelRefresh"] + 2),
                ["Level"] = ReadUInt(match["LevelRefresh"] + 55),
                ["MaxHealthBase"] = ReadUInt(match["LevelRefresh"] + 74),
                ["Health"] = ReadUInt(match["LevelRefresh"] + 80),
                ["MaxHealthBonus"] = ReadUInt(match["MaxHealth"] + 2),
                ["FlightMask"] = ReadUInt(match["FlightCheck"] + 6),
                ["BasementPhase"] = ReadUInt(match["BasementCheck"] + 13)
            };

            var playerData = Target(match["PlayerChange"], 6, 10);
            if (resolved["PhaseState"] + 4 != resolved["Phase"] ||
                Target(match["PhaseObject"], 14, 18) != resolved["Phase"] ||
                Target(match["PhaseLoad"], 10, 14) != resolved["Phase"] ||
                Target(match["PhaseLoad"], 19, 23) != resolved["PhaseObject"] ||
                Target(match["PhaseLoad"], 25, 29) != resolved["PhaseLoad"] ||
                Target(match["BasementCheck"], 3, 7) != resolved["Phase"])
            {
                throw Invalid("phase patterns disagree");
            }

            if (Hypervisor.ReadString(Target(match["Difficulty"], 13, 17), 16, true) != DifficultyFormat)
            {
                throw Invalid("difficulty pattern disagrees");
            }

            if (Target(match["SceneSystem"], 8, 12) + 28 != match["SceneLookup"] ||
                resolved["SceneData"] != resolved["SceneSystem"] + offsets["SceneData"] ||
                resolved["SceneCount"] != resolved["SceneSystem"] + offsets["SceneCount"] ||
                ReadByte(match["SceneList"] + 42) != offsets["SceneShift"] ||
                ReadByte(match["SceneName"] + 2) != ReadByte(match["SceneList"] + 13) ||
                offsets["SceneShift"] is < 3 or > 8)
            {
                throw Invalid("scene state patterns disagree");
            }

            if (TypeName(resolved["SceneSystem"]) != SceneSystemType || TypeName(resolved["SceneSystem"] + offsets["SceneArray"]) != SceneArrayType)
            {
                throw Invalid("unexpected scene state system");
            }

            if (Target(match["PlayerChange"], 39, 43) != resolved["PlayerHandle"] ||
                Target(match["PlayerChange"], 51, 55) != resolved["PlayerHandle"] ||
                Target(match["EntityBackPointer"], 10, 14) != playerData ||
                Target(match["AreaSetter"], 36, 40) != match["HandleResolve"] ||
                ReadByte(match["EntityObject"] + 19) != offsets["EntityObject"] ||
                ReadUInt(match["MaxHealth"] + 8) != offsets["MaxHealthBase"] ||
                Target(match["ExperienceFunds"], 2, 6) != resolved["Experience"])
            {
                throw Invalid("player patterns disagree");
            }

            if (Target(match["AreaCopy"], 2, 6) != resolved["Area"] ||
                Target(match["AreaCopy"], 8, 12) != resolved["SavedArea"] ||
                Target(match["MainScenarioStore"], 8, 12) != resolved["MainScenario"])
            {
                throw Invalid("progress patterns disagree");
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
