namespace MultiPresence.Models.PRAG
{
    internal static partial class MemoryReader
    {
        private sealed record LocationState(uint Scene, string Sector, string Area);

        private static LocationState ReadLocation()
        {
            var gui = Pointer(addresses["Gui"]);
            if (gui == 0)
            {
                return new LocationState(0, "", "");
            }

            Require(gui, GuiManagerType, "gui manager");
            var map = Pointer(gui + fields["Gui"]);
            if (map == 0)
            {
                return new LocationState(0, "", "");
            }

            Require(map, MapDataManagerType, "map data manager");
            var scene = ReadUInt(map + 0x78);
            foreach (var entry in ReadList(Pointer(map + 0x10), 4096))
            {
                if (entry == 0 || ReadUInt(entry + 0x10) != scene)
                {
                    continue;
                }

                Require(entry, StageAreaParamType, "stage area");
                var area = GameText.Area(ReadUInt(entry + 0x14));
                return new LocationState(scene, area.Sector, area.Area);
            }

            return new LocationState(scene, "", "");
        }
    }
}
