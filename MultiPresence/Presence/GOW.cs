using DiscordRPC;
using MultiPresence.Infrastructure;
using MultiPresence.Models.GOW;
using MultiPresence.Runtime;
using System.Globalization;

namespace MultiPresence.Presence
{
    public class GOW
    {
        private const string ProcessName = "GoW";
        private const string GameName = "God of War";
        private static PresenceClient? discord;
        private static DiscordStatusUpdater? updater;
        private static DateTime nextWarning;

        public static Task DoAction()
        {
            MemoryReader.Reset();
            nextWarning = DateTime.MinValue;
            GetPID();
            discord = new PresenceClient("god-of-war");
            InitializeDiscord();
            updater = new DiscordStatusUpdater("Assets/Config/God of War.json");
            PresenceRuntime.Start(nameof(GOW), ProcessName, RPC);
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
                throw new InvalidOperationException("GOW: presence is not initialized.");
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
                        AppLog.Warning("God of War memory is not ready.", exception);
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
                { "realm", snapshot.Realm },
                { "region", snapshot.Region },
                { "location", string.Join(" - ", new[] { snapshot.Realm, snapshot.Region }.Where(value => value.Length > 0)) },
                { "quest", snapshot.Quest },
                { "objective", snapshot.Objective },
                { "objectivedisplay", snapshot.Objective.Length == 0 ? "" : snapshot.Quest.Length > 0 ? $" | {snapshot.Objective}" : snapshot.Objective },
                { "difficulty", snapshot.Difficulty },
                { "newgameplus", snapshot.NewGamePlus ? "New Game Plus" : "New Game" },
                { "level", Number(snapshot.Level) },
                { "health", Number(snapshot.Health) },
                { "maxhealth", Number(snapshot.MaxHealth) },
                { "healthdisplay", snapshot.Health.HasValue && snapshot.MaxHealth.HasValue ? $" | HP {Number(snapshot.Health)}/{Number(snapshot.MaxHealth)}" : "" },
                { "hacksilver", Number(snapshot.Hacksilver) },
                { "experience", Number(snapshot.Experience) },
                { "playtime", PlayTime(snapshot.PlayTime) }
            };
            return Task.FromResult(placeholders);
        }

        private static string Number(int? value) => value?.ToString(CultureInfo.InvariantCulture) ?? "";

        private static string PlayTime(int? seconds)
        {
            if (!seconds.HasValue)
            {
                return "";
            }

            return $"{seconds.Value / 3600}:{seconds.Value / 60 % 60:D2}";
        }

        private static void ShowStatus(string text)
        {
            if (discord == null)
            {
                throw new InvalidOperationException("GOW: presence is not initialized.");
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
                throw new InvalidOperationException("GOW: presence is not initialized.");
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
                throw new InvalidOperationException("GOW: presence is not initialized.");
            }

            discord.Initialize();
        }
    }
}
