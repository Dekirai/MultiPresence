using DiscordRPC;
using MultiPresence.Infrastructure;
using MultiPresence.Models.SPEX;
using MultiPresence.Runtime;
using System.Globalization;

namespace MultiPresence.Presence
{
    public class SPEX
    {
        private const string ProcessName = "game";
        private const string GameName = "Scott Pilgrim EX";
        private static PresenceClient? discord;
        private static DiscordStatusUpdater? updater;
        private static DateTime nextWarning;

        public static Task DoAction()
        {
            MemoryReader.Reset();
            nextWarning = DateTime.MinValue;
            GetPID();
            discord = new PresenceClient("scott-pilgrim-ex");
            InitializeDiscord();
            updater = new DiscordStatusUpdater("Assets/Config/Scott Pilgrim EX.json");
            PresenceRuntime.Start(nameof(SPEX), ProcessName, RPC);
            return Task.CompletedTask;
        }

        private static void GetPID()
        {
            ProcessMonitor.TryAttach(ProcessName);
        }

        private static async Task RPC()
        {
            if (discord == null || updater == null)
            {
                throw new InvalidOperationException("SPEX: presence is not initialized.");
            }

            if (ProcessMonitor.IsRunning(ProcessName))
            {
                try
                {
                    if (!Hypervisor.IsAttached && !ProcessMonitor.TryAttach(ProcessName))
                    {
                        discord.ClearPresence();
                        return;
                    }

                    var snapshot = ReadSnapshot();
                    if (snapshot.State == "Loading")
                    {
                        ShowStatus("Loading");
                        return;
                    }

                    var placeholders = await PlaceholderHelper.GetPlaceholders(() => GeneratePlaceholders(snapshot));
                    PlaceholderHelper.UpdateDiscordStatus(discord, updater, GameName, placeholders, snapshot.State);
                }
                catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
                {
                    if (DateTime.UtcNow >= nextWarning)
                    {
                        AppLog.Warning("Scott Pilgrim EX memory is not ready.", exception);
                        nextWarning = DateTime.UtcNow.AddSeconds(30);
                    }

                    discord.ClearPresence();
                }
            }
            else
            {
                StopPresence();
            }
        }

        private static GameSnapshot ReadSnapshot()
        {
            return MemoryReader.ReadSnapshot();
        }

        private static Task<Dictionary<string, object>> GeneratePlaceholders(GameSnapshot snapshot)
        {
            string stage = snapshot.Stage.Length > 0 && snapshot.StageName.Length > 0 ? $"{snapshot.Stage}: {snapshot.StageName}" : snapshot.Stage;
            string quest = snapshot.Quest.Length > 0 && snapshot.QuestName.Length > 0 ? $"{snapshot.Quest}: {snapshot.QuestName}" : snapshot.Quest;
            var placeholders = new Dictionary<string, object>
            {
                { "mode", snapshot.Mode },
                { "difficulty", snapshot.Difficulty },
                { "character", snapshot.Character },
                { "charactershort", snapshot.CharacterShort },
                { "location", snapshot.Location },
                { "locationdisplay", snapshot.Location.Length > 0 ? $" | {snapshot.Location}" : "" },
                { "quest", snapshot.Quest },
                { "questname", snapshot.QuestName },
                { "questdisplay", quest.Length > 0 ? $" | {quest}" : "" },
                { "stage", snapshot.Stage },
                { "stagename", snapshot.StageName },
                { "stagedisplay", stage.Length > 0 ? $" | {stage}" : "" },
                { "money", snapshot.Money },
                { "moneydisplay", snapshot.Money.Length > 0 ? $" | {snapshot.Money}" : "" },
                { "level", Number(snapshot.Level) },
                { "leveldisplay", snapshot.Level.HasValue ? $" | Lvl {Number(snapshot.Level)}" : "" },
                { "vitality", Number(snapshot.Vitality) },
                { "willpower", Number(snapshot.Willpower) },
                { "strength", Number(snapshot.Strength) },
                { "agility", Number(snapshot.Agility) },
                { "players", Number(snapshot.Players) },
                { "maxplayers", Number(snapshot.MaxPlayers) },
                { "playersdisplay", snapshot.Players > 1 ? $" | {Number(snapshot.Players)}/{Number(snapshot.MaxPlayers)} Players" : "" },
                { "score", Number(snapshot.Score) },
                { "lives", Number(snapshot.Lives) }
            };
            return Task.FromResult(placeholders);
        }

        private static string Number(int? value) => value?.ToString(CultureInfo.InvariantCulture) ?? "";

        private static void ShowStatus(string text)
        {
            if (discord == null)
            {
                throw new InvalidOperationException("SPEX: presence is not initialized.");
            }

            discord.SetPresence(new RichPresence()
            {
                Details = text,
                State = "",
                Assets = new Assets()
                {
                    LargeImageKey = "logo",
                    LargeImageText = GameName
                },
                Timestamps = PlaceholderHelper._startTimestamp
            });
        }

        private static void StopPresence()
        {
            if (discord == null || updater == null)
            {
                throw new InvalidOperationException("SPEX: presence is not initialized.");
            }

            MemoryReader.Reset();
            discord.ClearPresence();
            discord.Deinitialize();
            updater.Dispose();
            PresenceRuntime.RequestDetection();
        }

        private static void InitializeDiscord()
        {
            if (discord == null)
            {
                throw new InvalidOperationException("SPEX: presence is not initialized.");
            }

            discord.Initialize();
        }
    }
}
