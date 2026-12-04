using System.Globalization;
using Microsoft.Diagnostics.Runtime;

namespace MultiPresence.Models.SPEX
{
    internal static partial class MemoryReader
    {
        private const byte NoCharacter = 255;

        private static GameSnapshot ReadPlayers(GameSnapshot snapshot)
        {
            var manager = Static("ParisEngine.dll", "Paris.Engine.Player.PlayerManager", "_singleton");
            var players = List(Field(manager, "_playerInfo"));
            var settings = Static("ParisEngine.dll", "Paris.Engine.Data.EngineSettings", "_singleton");
            int maxPlayers = Value<int>(settings, "<MaxPlayers>k__BackingField");
            if (players.Count > 16 || maxPlayers is < 1 or > 16) throw Invalid("player count");
            snapshot = snapshot with { Players = players.Count, MaxPlayers = maxPlayers };

            var host = players.FirstOrDefault(player => Value<bool>(player, "_local"));
            if (host.IsNull) return snapshot;

            byte selected = Value<byte>(host, "<SelectedCharacter>k__BackingField");
            if (selected == NoCharacter) return snapshot;

            var characters = List(Field(Static("Game.exe", "Paris.Game.System.CharacterManager", "_instance"), "_characterInfos"));
            if (selected >= characters.Count) throw Invalid("selected character");
            var character = characters[selected];
            snapshot = snapshot with
            {
                Character = Localised(Field(character, "<FullName>k__BackingField")),
                CharacterShort = Localised(Field(character, "<ShortName>k__BackingField"))
            };

            if (snapshot.State == "Arcade")
            {
                int score = Value<int>(host, "_arcadeScore");
                int lives = Value<int>(host, "_arcadeLife");
                if (score < 0 || lives is < 0 or > 99) throw Invalid("arcade values");
                snapshot = snapshot with { Score = score, Lives = lives };
            }

            snapshot = ReadStats(snapshot, host);
            return ReadMoney(snapshot, host);
        }

        private static GameSnapshot ReadStats(GameSnapshot snapshot, ClrObject host)
        {
            var sets = Field(host, "_attributes");
            if (sets.IsNull) return snapshot;
            var outer = sets.AsArray();
            if (outer.Length < 1) return snapshot;
            var attributes = outer.GetObjectValue(0);
            if (attributes.IsNull) return snapshot;
            var array = attributes.AsArray();
            if (array.Length < 4) throw Invalid("attributes");

            var values = new int[4];
            for (int i = 0; i < 4; i++)
            {
                values[i] = Attribute(array.GetObjectValue(i));
                if (values[i] is < 0 or > 1000) throw Invalid("attribute value");
            }

            return snapshot with
            {
                Vitality = values[0],
                Willpower = values[1],
                Strength = values[2],
                Agility = values[3],
                Level = values.Sum()
            };
        }

        private static int Attribute(ClrObject attribute)
        {
            if (attribute.IsNull) throw Invalid("attribute");
            int value = Bonus(Value<int>(attribute, "_base"), Field(attribute, "_bonus"));
            if (Value<bool>(attribute, "_applyMax")) value = Math.Min(value, Math.Max(Value<int>(attribute, "_maximum"), Value<int>(attribute, "_base")));
            value = Bonus(value, Field(attribute, "_bonusOverMax"));
            return Math.Max(value, Value<int>(attribute, "_minimum"));
        }

        private static int Bonus(int value, ClrObject bonus)
        {
            if (bonus.IsNull) return value;
            float multiplier = Value<float>(bonus, "_bonusMultiplier");
            double result = (value + Value<int>(bonus, "_bonusAdd")) * (multiplier > 0 ? multiplier : 1);
            return (int)Math.Round(result);
        }

        private static GameSnapshot ReadMoney(GameSnapshot snapshot, ClrObject host)
        {
            if (snapshot.State == "Arcade") return snapshot;
            var info = Static("ParisEngine.dll", "Paris.Engine.Data.GameInfoBase", "_singleton");
            if (Value<int>(info, "<GameMode>k__BackingField") != 0) return snapshot;

            var save = Field(host, "<Save>k__BackingField");
            if (save.IsNull) return snapshot;
            int cents = Value<int>(save, "<Money>k__BackingField");
            if (cents is < 0 or > 1000000000) throw Invalid("money");
            string format = English("mnuMoneyFormat");
            string amount = (cents / 100m).ToString("0.00", CultureInfo.InvariantCulture);
            return snapshot with { Money = format.Contains("{0}", StringComparison.Ordinal) ? format.Replace("{0}", amount, StringComparison.Ordinal) : amount };
        }
    }
}
