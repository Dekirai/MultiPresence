namespace MultiPresence.Models.NA
{
    internal static partial class MemoryReader
    {
        private sealed record LocationState(string Region, string SubArea, int Area);

        private static LocationState ReadLocation(int phase, HashSet<string> scenes)
        {
            var area = ReadInt(addresses["Area"]);
            if (area != ReadInt(addresses["SavedArea"]))
            {
                return new LocationState("", "", area);
            }

            if ((ReadUInt(addresses["Flags"]) & fields["FlightMask"]) != 0)
            {
                return new LocationState(FlightText, "", area);
            }

            if ((ulong)phase == fields["BasementPhase"])
            {
                return new LocationState(BasementText, "", area);
            }

            if (area == AlienShipArea)
            {
                return new LocationState(scenes.Contains(AlienShipFlag) ? AlienShipText : "", "", area);
            }

            if (area == PascalVillageArea)
            {
                return new LocationState(scenes.Contains(PascalVillageFlag) ? PascalVillageText : "", "", area);
            }

            var text = GameText.Area(area);
            return new LocationState(text.Region, text.SubArea, area);
        }

        private static HashSet<string> ReadSceneStates()
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            var data = Pointer(addresses["SceneData"]);
            var count = Hypervisor.Read<long>(addresses["SceneCount"], true);
            if (data == 0 || count <= 0)
            {
                return names;
            }

            if (count > 4096)
            {
                throw Invalid("invalid scene state count");
            }

            var stride = 1 << (int)fields["SceneShift"];
            var entries = Hypervisor.ReadArray(data, (int)count * stride, true);
            for (var index = 0; index < count; index++)
            {
                var node = BitConverter.ToUInt64(entries, index * stride + (int)fields["SceneNode"]);
                if (node == 0)
                {
                    continue;
                }

                if (!UserAddress(node))
                {
                    throw Invalid("invalid scene state");
                }

                var name = Hypervisor.Read<ulong>(node + fields["SceneName"], true);
                if (name == 0)
                {
                    continue;
                }

                if (!UserAddress(name))
                {
                    throw Invalid("invalid scene state name");
                }

                names.Add(Hypervisor.ReadString(name, 64, true));
            }

            return names;
        }

        private static bool UserAddress(ulong value)
        {
            return value >= 0x10000 && value <= 0x7FFFFFFFFFFF;
        }

        private static string ReadRoute(HashSet<string> scenes)
        {
            var routes = Routes.Where(scenes.Contains).ToArray();
            return routes.Length == 1 ? routes[0][^1..] : "";
        }
    }
}
