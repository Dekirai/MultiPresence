namespace MultiPresence.Models.DAD
{
    internal static partial class MemoryReader
    {
        private const ulong ArrayInnerOffset = 0x78;
        private const ulong ElementSizeOffset = 0x34;

        private static GameSnapshot ReadSong(GameSnapshot snapshot, ulong instance, ulong song, float elapsed)
        {
            ulong player = SongPlayer(instance);
            if (player != 0 && ObjectProperty(player, "SilentSongAsset") == song) return snapshot;

            string title = Text(song + (ulong)Field(song, "SongName"));
            string artist = string.Join(", ", ReadTexts(song, "PerformedBy").Where(value => value.Length > 0));
            float? bpm = null;
            if (player != 0 && Hypervisor.Read<byte>(player + bpmSetOffset, true) != 0)
            {
                float value = Hypervisor.Read<float>(player + bpmValueOffset, true);
                if (!float.IsFinite(value) || value < 1 || value > 1000) throw Invalid("BPM");
                bpm = value;
            }

            float? length = SongLength(player, song);
            int? remaining = null;
            if (!float.IsFinite(elapsed) || elapsed < 0) throw Invalid("song time");
            if (length.HasValue)
            {
                elapsed = Math.Min(elapsed, length.Value);
                remaining = (int)Math.Floor(length.Value - elapsed);
            }

            return snapshot with
            {
                Title = title,
                Artist = artist,
                Bpm = bpm,
                Elapsed = (int)Math.Floor(elapsed),
                Length = length.HasValue ? (int)Math.Floor(length.Value) : null,
                Remaining = remaining
            };
        }

        private static IEnumerable<string> ReadTexts(ulong obj, string name)
        {
            int offset = Field(obj, name);
            ulong property = FindProperty(Pointer(obj + 0x10), name);
            if (offset == 0 || property == 0) yield break;
            ulong inner = Pointer(property + ArrayInnerOffset);
            int size = inner == 0 ? 0 : Hypervisor.Read<int>(inner + ElementSizeOffset, true);
            ulong data = Pointer(obj + (ulong)offset);
            int count = Hypervisor.Read<int>(obj + (ulong)offset + 8, true);
            if (size is < 8 or > 0x40 || count is < 0 or > 16 || (count > 0 && data == 0)) throw Invalid(name);
            for (int i = 0; i < count; i++) yield return Text(data + (ulong)(i * size));
        }

        private static ulong SongPlayer(ulong instance)
        {
            ulong collection = instance + subsystemsOffset;
            ulong data = Pointer(collection + 8);
            int count = Hypervisor.Read<int>(collection + 0x10, true);
            if (data == 0 || count is < 1 or > 512) throw Invalid("game instance subsystems");
            for (int i = 0; i < count; i++)
            {
                if (!Hypervisor.TryRead<ulong>(data + (ulong)(i * 0x18) + 8, out ulong subsystem, true) || subsystem < 0x10000 || subsystem > 0x7FFFFFFFFFFF) continue;
                if (!Hypervisor.TryRead<ulong>(subsystem + 0x10, out ulong type, true) || type < 0x10000 || type > 0x7FFFFFFFFFFF) continue;
                if (!Hypervisor.TryRead<ulong>(type + 0x18, out _, true) || Name(type) != "PagodaMusicSubsystem") continue;
                return ObjectProperty(subsystem, "SongPlayer");
            }
            return 0;
        }

        private static float? SongLength(ulong player, ulong song)
        {
            ulong music = player == 0 ? 0 : ObjectProperty(player, "CurrentMusicPlayer");
            long milliseconds = 0;
            if (IsA(music, "PagodaMusicFMODPlayer"))
            {
                ulong component = ObjectProperty(music, "FMODComponent");
                if (IsA(component, "FMODAudioComponent")) milliseconds = Hypervisor.Read<int>(component + componentLengthOffset, true);
            }
            else if (IsA(music, "PagodaMusicImportedPlayerBase"))
            {
                ulong sound = Pointer(music + soundOffset);
                if (sound != 0)
                {
                    uint samples = Hypervisor.Read<uint>(sound + soundSamplesOffset, true);
                    float frequency = Hypervisor.Read<float>(sound + soundFrequencyOffset, true);
                    if (samples != uint.MaxValue && float.IsFinite(frequency) && frequency >= 1) milliseconds = (long)(samples * 1000UL / (ulong)frequency);
                }
            }
            if (milliseconds is <= 0 or > 86400000) return null;

            ulong crafter = StructOf(song, "SongCrafterData");
            int crafterOffset = Field(song, "SongCrafterData");
            int startMember = Member(crafter, "StartSongOffset");
            int endMember = Member(crafter, "EndSongOffset");
            if (crafterOffset == 0 || startMember < 0 || endMember < 0) throw Invalid("song offsets");
            float start = Hypervisor.Read<float>(song + (ulong)(crafterOffset + startMember), true);
            float end = Hypervisor.Read<float>(song + (ulong)(crafterOffset + endMember), true);
            if (!float.IsFinite(start) || !float.IsFinite(end)) throw Invalid("song offsets");
            return Math.Max(0, milliseconds * 0.001f - start - end);
        }
    }
}
