namespace MultiPresence.Models.PRAG
{
    internal static partial class MemoryReader
    {
        private sealed record ObjectiveState(string Objective, string SubObjective);

        private sealed record ObjectiveNode(ulong Address, int Group, string Text);

        private static ObjectiveState ReadObjectives()
        {
            var manager = Pointer(addresses["Objective"]);
            if (manager == 0)
            {
                return new ObjectiveState("", "");
            }

            Require(manager, ObjectiveManagerType, "objective manager");
            var root = Pointer(manager + 0x28);
            if (root == 0)
            {
                return new ObjectiveState("", "");
            }

            Require(root, ObjectiveNodeType, "objective root");
            var group = ReadInt(manager + 0x68);
            var nodes = ReadActiveChildren(root);
            var main = nodes.FirstOrDefault(node => node.Group == group) ?? nodes.FirstOrDefault();
            if (main == null)
            {
                return new ObjectiveState("", "");
            }

            var sub = ReadActiveChildren(main.Address).FirstOrDefault();
            return new ObjectiveState(main.Text, sub?.Text ?? "");
        }

        private static List<ObjectiveNode> ReadActiveChildren(ulong node)
        {
            var result = new List<ObjectiveNode>();
            foreach (var child in ReadList(Pointer(node + 0x10), 256))
            {
                if (child == 0)
                {
                    continue;
                }

                Require(child, ObjectiveNodeType, "objective node");
                var info = Pointer(child + 0x18);
                var status = Pointer(child + 0x20);
                if (info == 0 || status == 0)
                {
                    continue;
                }

                Require(info, ObjectiveInfoType, "objective info");
                Require(status, ObjectiveStatusType, "objective status");
                if (ReadInt(status + 0x24) != ProcessState)
                {
                    continue;
                }

                var label = Pointer(info + 0x10);
                if (label == 0)
                {
                    continue;
                }

                Require(label, TextMessageDataType, "objective label");
                var text = GameText.Objective(ReadGuid(label + 0x18));
                if (text.Length != 0)
                {
                    result.Add(new ObjectiveNode(child, ReadInt(status + 0x20), text));
                }
            }

            return result;
        }
    }
}
