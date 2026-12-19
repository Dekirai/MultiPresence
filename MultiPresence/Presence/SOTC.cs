using MultiPresence.Infrastructure;
using MultiPresence.Models.SOTC;
using MultiPresence.Runtime;
using System.Globalization;

namespace MultiPresence.Presence
{
    public class SOTC
    {
        private const string ProcessName = "bb-probe";
        private const string GameName = "Shadow of the Colossus";
        private static PresenceClient? discord;
        private static DiscordStatusUpdater? updater;
        private static DateTime nextWarning;

        public static Task DoAction()
        {
            SaveReader.Reset();
            nextWarning = DateTime.MinValue;
            discord = new PresenceClient("shadow-of-the-colossus");
            InitializeDiscord();
            updater = new DiscordStatusUpdater("Assets/Config/Shadow of the Colossus.json");
            PresenceRuntime.Start(nameof(SOTC), ProcessName, RPC);
            return Task.CompletedTask;
        }

        private static async Task RPC()
        {
            if (discord == null || updater == null)
            {
                throw new InvalidOperationException("SOTC: presence is not initialized.");
            }

            if (ProcessMonitor.IsRunning(ProcessName))
            {
                try
                {
                    var snapshot = SaveReader.ReadSnapshot();
                    var placeholders = await PlaceholderHelper.GetPlaceholders(() => GeneratePlaceholders(snapshot));
                    PlaceholderHelper.UpdateDiscordStatus(discord, updater, GameName, placeholders, snapshot.State);
                }
                catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
                {
                    if (DateTime.UtcNow >= nextWarning)
                    {
                        AppLog.Warning("Shadow of the Colossus save data could not be read.", exception);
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

        private static Task<Dictionary<string, object>> GeneratePlaceholders(GameSnapshot snapshot)
        {
            var colossiDisplay = snapshot.Colossi.HasValue
                ? $"{snapshot.Colossi.Value}/16 Colossi"
                : snapshot.Progress;

            var placeholders = new Dictionary<string, object>
            {
                { "location", snapshot.Location },
                { "colossi", snapshot.Colossi?.ToString(CultureInfo.InvariantCulture) ?? "" },
                { "colossidisplay", colossiDisplay },
                { "progress", snapshot.Progress },
                { "difficulty", snapshot.Difficulty },
                { "difficultydisplay", snapshot.Difficulty.Length > 0 ? $" | {snapshot.Difficulty}" : "" },
                { "playtime", snapshot.PlayTime },
                { "playtimedisplay", snapshot.PlayTime.Length > 0 ? $" | {snapshot.PlayTime}" : "" },
                { "subtitle", snapshot.SubTitle },
                { "detail", snapshot.Detail },
                { "titleid", snapshot.TitleId }
            };
            return Task.FromResult(placeholders);
        }

        private static void StopPresence()
        {
            if (discord == null || updater == null)
            {
                throw new InvalidOperationException("SOTC: presence is not initialized.");
            }

            SaveReader.Reset();
            discord.ClearPresence();
            discord.Deinitialize();
            updater.Dispose();
            PresenceRuntime.RequestDetection();
        }

        private static void InitializeDiscord()
        {
            if (discord == null)
            {
                throw new InvalidOperationException("SOTC: presence is not initialized.");
            }

            discord.Initialize();
        }
    }
}
