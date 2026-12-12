using DiscordRPC;
using MultiPresence.Infrastructure;
using MultiPresence.Models.NA;
using MultiPresence.Runtime;
using System.Globalization;

namespace MultiPresence.Presence
{
    public class NA
    {
        private const string ProcessName = "NieRAutomata";
        private const string GameName = "NieR:Automata";
        private static PresenceClient? discord;
        private static DiscordStatusUpdater? updater;
        private static DateTime nextWarning;

        public static Task DoAction()
        {
            MemoryReader.Reset();
            nextWarning = DateTime.MinValue;
            GetPID();
            discord = new PresenceClient("nier-automata");
            InitializeDiscord();
            updater = new DiscordStatusUpdater("Assets/Config/NieRAutomata.json");
            PresenceRuntime.Start(nameof(NA), ProcessName, RPC);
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
                throw new InvalidOperationException("NA: presence is not initialized.");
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
                        AppLog.Warning("NieR:Automata memory is not ready.", exception);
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
                { "location", snapshot.Location },
                { "sublocation", snapshot.SubLocation },
                { "sublocationdisplay", snapshot.SubLocation.Length > 0 ? $" | {snapshot.SubLocation}" : "" },
                { "quest", snapshot.Quest },
                { "objective", snapshot.Objective },
                { "objectivedisplay", snapshot.Objective.Length > 0 ? $" | {snapshot.Objective}" : "" },
                { "character", snapshot.Character },
                { "level", Number(snapshot.Level) },
                { "health", Number(snapshot.Health) },
                { "maxhealth", Number(snapshot.MaxHealth) },
                { "healthdisplay", snapshot.Health.HasValue && snapshot.MaxHealth.HasValue ? $" | HP {Number(snapshot.Health)}/{Number(snapshot.MaxHealth)}" : "" },
                { "difficulty", snapshot.Difficulty },
                { "route", snapshot.Route },
                { "routedisplay", snapshot.Route.Length > 0 ? $" | Route {snapshot.Route}" : "" },
                { "money", Number(snapshot.Money) },
                { "experience", Number(snapshot.Experience) }
            };
            return Task.FromResult(placeholders);
        }

        private static string Number(int? value) => value?.ToString(CultureInfo.InvariantCulture) ?? "";

        private static void ShowStatus(string text)
        {
            if (discord == null)
            {
                throw new InvalidOperationException("NA: presence is not initialized.");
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
                throw new InvalidOperationException("NA: presence is not initialized.");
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
                throw new InvalidOperationException("NA: presence is not initialized.");
            }

            discord.Initialize();
        }
    }
}
