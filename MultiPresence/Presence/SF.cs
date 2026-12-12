using DiscordRPC;
using MultiPresence.Infrastructure;
using MultiPresence.Models.SF;
using MultiPresence.Runtime;
using System.Globalization;

namespace MultiPresence.Presence
{
    public class SF
    {
        private const string ProcessName = "SonicFrontiers";
        private const string GameName = "Sonic Frontiers";
        private static PresenceClient? discord;
        private static DiscordStatusUpdater? updater;
        private static DateTime nextWarning;

        public static Task DoAction()
        {
            MemoryReader.Reset();
            nextWarning = DateTime.MinValue;
            GetPID();
            discord = new PresenceClient("sonic-frontiers");
            InitializeDiscord();
            updater = new DiscordStatusUpdater("Assets/Config/Sonic Frontiers.json");
            PresenceRuntime.Start(nameof(SF), ProcessName, RPC);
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
                throw new InvalidOperationException("SF: presence is not initialized.");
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
                        AppLog.Warning("Sonic Frontiers memory is not ready.", exception);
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
            string Number(int? value) => value?.ToString(CultureInfo.InvariantCulture) ?? "";
            var stats = new List<string>();
            if (snapshot.Difficulty.Length > 0) stats.Add(snapshot.Difficulty);
            if (snapshot.Rings.HasValue && snapshot.MaxRings.HasValue)
                stats.Add($"Rings: {Number(snapshot.Rings)}/{Number(snapshot.MaxRings)}");
            if (snapshot.RedRings.HasValue && snapshot.MaxRedRings.HasValue)
                stats.Add($"Red Star Rings: {Number(snapshot.RedRings)}/{Number(snapshot.MaxRedRings)}");
            var placeholders = new Dictionary<string, object>
            {
                { "stage", snapshot.Stage },
                { "location", snapshot.Location },
                { "difficulty", snapshot.Difficulty },
                { "rings", Number(snapshot.Rings) },
                { "maxrings", Number(snapshot.MaxRings) },
                { "redrings", Number(snapshot.RedRings) },
                { "maxredrings", Number(snapshot.MaxRedRings) },
                { "pauseddisplay", snapshot.IsPaused ? "Paused | " : "" },
                { "locationdisplay", snapshot.Location.Length == 0 ? "" : $" | {snapshot.Location}" },
                { "statsdisplay", string.Join(" | ", stats) }
            };
            return Task.FromResult(placeholders);
        }

        private static void ShowStatus(string text)
        {
            if (discord == null)
            {
                throw new InvalidOperationException("SF: presence is not initialized.");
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
                throw new InvalidOperationException("SF: presence is not initialized.");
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
                throw new InvalidOperationException("SF: presence is not initialized.");
            }

            discord.Initialize();
        }
    }
}
