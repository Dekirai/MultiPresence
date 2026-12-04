using System.Globalization;
using Microsoft.Diagnostics.Runtime;

namespace MultiPresence.Models.SPEX
{
    internal static partial class MemoryReader
    {
        private const int LastStoryQuest = 12;

        private static GameSnapshot ReadContext(ClrObject context)
        {
            var info = Static("ParisEngine.dll", "Paris.Engine.Data.GameInfoBase", "_singleton");
            var common = new GameSnapshot { Mode = Mode(info), Difficulty = Difficulty(info) };
            switch (context.Type?.Name)
            {
                case "Paris.Game.Menu.MainMenu":
                    return new GameSnapshot();
                case "Paris.Game.Menu.CharacterSelect":
                    return common with { State = "CharacterSelect" };
                case "Paris.Game.System.WorldContext":
                    return ReadWorld(common, context);
                case "Paris.Engine.Scene.Scene2d":
                    return common with { State = "Adventure", Mode = English("mnuAdventure") };
                case "Paris.Game.Menu.ArcadeMap":
                    return ReadStage(common, Field(context, "_nextStageData"));
                case "Paris.Game.System.GameStage":
                    return ReadStage(common, Field(context, "_stageData"));
                case "Paris.Game.Menu.ArcadeRankings":
                    return common with { State = "Arcade", Mode = English("mnuArcade") };
                case "Paris.Engine.Cutscenes.CutsceneContext":
                    return common with { State = Value<int>(info, "<GameMode>k__BackingField") == 0 ? "Adventure" : "Arcade" };
                case "Paris.Game.Menu.EndgameMenu":
                case "Paris.Game.Menu.CreditsMenu":
                case "Paris.Game.Menu.ThanksForPlaying":
                    return common with { State = "Credits" };
                default:
                    return new GameSnapshot { State = "Loading" };
            }
        }

        private static GameSnapshot ReadWorld(GameSnapshot snapshot, ClrObject context)
        {
            var training = Static("Game.exe", "Paris.Game.System.TrainingManager", "_instance");
            if (!training.IsNull && Value<bool>(training, "<Enabled>k__BackingField"))
                return snapshot with { State = "Training", Mode = English("mnuTraining") };

            var scene = Field(context, "_worldSceneInfo");
            if (scene.IsNull) return new GameSnapshot { State = "Loading" };

            string path = Text(Field(scene, "_scenePath"));
            string id = "scn" + path.Replace('\\', '.');
            if (id.EndsWith("Art", StringComparison.Ordinal)) id = id[..^3];

            int quest = Value<int>(context, "_prevRichPresenceLastQuestActive");
            string questLabel = quest <= 0 ? "" : quest > LastStoryQuest ? English("mnuEndgame") : English("mnuQuestNumber").Replace("{0}", quest.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal);
            return snapshot with
            {
                State = "Adventure",
                Mode = English("mnuAdventure"),
                Location = English(id),
                Quest = questLabel,
                QuestName = quest is > 0 and <= LastStoryQuest ? QuestName(quest) : ""
            };
        }

        private static GameSnapshot ReadStage(GameSnapshot snapshot, ClrObject stage)
        {
            if (stage.IsNull) return new GameSnapshot { State = "Loading" };
            if (Value<bool>(stage, "<IsLastLevel>k__BackingField")) return snapshot with { State = "Credits" };

            int index = Value<int>(stage, "<Index>k__BackingField");
            if (index is < 0 or > 99) throw Invalid("stage index");
            return snapshot with
            {
                State = "Arcade",
                Mode = English("mnuArcade"),
                Stage = English("mnuStage").Replace("{0}", (index + 1).ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal),
                StageName = Localised(Field(stage, "<LocationName>k__BackingField"))
            };
        }

        private static string QuestName(int number)
        {
            var manager = Static("Game.exe", "Paris.Game.System.QuestManager", "_instance");
            foreach (var quest in List(Field(manager, "_quests")))
            {
                if (Value<int>(quest, "<Number>k__BackingField") == number && !Value<bool>(quest, "<IsEvent>k__BackingField")) return Localised(Field(quest, "<Name>k__BackingField"));
            }
            return "";
        }

        private static string Mode(ClrObject info)
        {
            return Value<int>(info, "<GameMode>k__BackingField") switch
            {
                0 => English("mnuAdventure"),
                1 => English("mnuArcade"),
                _ => ""
            };
        }

        private static string Difficulty(ClrObject info)
        {
            int value = Value<int>(info, "<DifficultySetting>k__BackingField");
            var type = Type("ParisEngine.dll", "Paris.Engine.Data.Difficulty");
            foreach (var (name, constant) in type.AsEnum().EnumerateValues())
            {
                if (Convert.ToInt32(constant, CultureInfo.InvariantCulture) == value) return English("mnu" + name);
            }
            return "";
        }
    }
}
