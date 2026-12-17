using DiscordRPC;
using MultiPresence.Infrastructure;
using MultiPresence.Models.DGR;
using MultiPresence.Runtime;
using System.Globalization;

namespace MultiPresence.Presence
{
    public class DGR
    {
        private const string ProcessName = "PUKEY_GODDESS_SHOT_TRICK-Win64-Shipping";
        private const string GameName = "Drunken Goddess Reflux";
        private static PresenceClient? discord;
        private static DiscordStatusUpdater? updater;
        private static DateTime nextWarning;

        public static Task DoAction()
        {
            MemoryReader.Reset();
            nextWarning = DateTime.MinValue;
            GetPID();
            discord = new PresenceClient("drunken-goddess-reflux");
            InitializeDiscord();
            updater = new DiscordStatusUpdater("Assets/Config/Drunken Goddess Reflux.json");
            PresenceRuntime.Start(nameof(DGR), ProcessName, RPC);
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
                throw new InvalidOperationException("DGR: presence is not initialized.");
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
                        AppLog.Warning("Drunken Goddess Reflux memory is not ready.", exception);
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
            var placeholders = new Dictionary<string, object>
            {
                { "levelname", snapshot.LevelName },
                { "level", Number(snapshot.Level) },
                { "round", Number(snapshot.Round) },
                { "phase", snapshot.Phase },
                { "alcohol", Number(snapshot.Alcohol) },
                { "maxalcohol", Number(snapshot.MaxAlcohol) },
                { "femmealcohol", Number(snapshot.FemmeAlcohol) },
                { "femmemaxalcohol", Number(snapshot.FemmeMaxAlcohol) },
                { "alcoholdisplay", snapshot.Alcohol.HasValue && snapshot.FemmeAlcohol.HasValue ? $" | You {Number(snapshot.Alcohol)}/{Number(snapshot.MaxAlcohol)} | Femme {Number(snapshot.FemmeAlcohol)}/{Number(snapshot.FemmeMaxAlcohol)}" : "" },
                { "difficulty", snapshot.Difficulty },
                { "playerlevel", Number(snapshot.PlayerLevel) },
                { "experience", Number(snapshot.Experience) },
                { "coins", Number(snapshot.Coins) },
                { "life", Number(snapshot.Life) },
                { "maxlife", Number(snapshot.MaxLife) }
            };
            return Task.FromResult(placeholders);
        }

        private static string Number(int? value) => value?.ToString(CultureInfo.InvariantCulture) ?? "";

        private static void ShowStatus(string text)
        {
            if (discord == null)
            {
                throw new InvalidOperationException("DGR: presence is not initialized.");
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
                throw new InvalidOperationException("DGR: presence is not initialized.");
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
                throw new InvalidOperationException("DGR: presence is not initialized.");
            }

            discord.Initialize();
        }
    }
}
