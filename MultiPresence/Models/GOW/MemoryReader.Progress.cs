namespace MultiPresence.Models.GOW
{
    internal static partial class MemoryReader
    {
        private sealed record ProgressState(string Quest, string Objective);

        private static ProgressState? ReadProgress()
        {
            var map = Pointer(addresses["ObjectiveMap"]);
            var root = Hypervisor.Read<ulong>(addresses["QuestRoot"], true);
            var current = Hypervisor.Read<ulong>(addresses["CurrentObjective"], true);
            if (map == 0)
            {
                return null;
            }

            var finished = QuestNode(map, fields["PostGameHash"]);
            if (finished == ulong.MaxValue)
            {
                return null;
            }

            if (finished != 0 && ReadByte(finished + fields["QuestState"]) == fields["QuestComplete"])
            {
                return new ProgressState("", GameText.Objective((int)fields["PostGameText"]));
            }

            if (current == 0 || current == root)
            {
                return new ProgressState("", "");
            }

            var node = QuestNode(map, current);
            if (node == ulong.MaxValue)
            {
                return null;
            }

            var objective = 0;
            for (var step = 0; node != 0 && step < 64; step++)
            {
                var descriptor = Pointer(node + fields["QuestDescriptor"]);
                var title = descriptor == 0 ? 0 : ReadInt(descriptor + fields["DescriptorTitle"]);
                var parent = Hypervisor.Read<ulong>(node + fields["QuestParent"], true);
                if (parent == root)
                {
                    return new ProgressState(GameText.Quest(title), GameText.Objective(objective));
                }

                if (objective == 0)
                {
                    objective = title;
                }

                node = QuestNode(map, parent);
                if (node == ulong.MaxValue)
                {
                    return null;
                }
            }

            return new ProgressState("", GameText.Objective(objective));
        }

        private static ulong QuestNode(ulong map, ulong key)
        {
            var node = Lookup(map, key, fields["QuestStride"], fields["QuestValue"]);
            return node == 0 || TypeName(node) == QuestType ? node : ulong.MaxValue;
        }
    }
}
