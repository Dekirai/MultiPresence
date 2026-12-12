using DiscordRPC;
using MultiPresence.Infrastructure;
using MultiPresence.Models.PRAG;
using MultiPresence.Runtime;
using System.Globalization;

namespace MultiPresence.Presence
{
    public class PRAG
    {
        private const string ProcessName = "PRAGMATA";
        private const string GameName = "PRAGMATA";
        private static PresenceClient? discord;
        private static DiscordStatusUpdater? updater;
        private static DateTime nextWarning;

        public static Task DoAction()
        {
            MemoryReader.Reset();
            nextWarning = DateTime.MinValue;
            GetPID();
            discord = new PresenceClient("pragmata");
            InitializeDiscord();
            updater = new DiscordStatusUpdater("Assets/Config/PRAGMATA.json");
            PresenceRuntime.Start(nameof(PRAG), ProcessName, RPC);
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
                throw new InvalidOperationException("PRAG: presence is not initialized.");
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
                        AppLog.Warning("PRAGMATA memory is not ready.", exception);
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
                { "sector", snapshot.Sector },
                { "area", snapshot.Area },
                { "areadisplay", snapshot.Area.Length > 0 ? $" | {snapshot.Area}" : "" },
                { "objective", snapshot.Objective },
                { "subobjective", snapshot.SubObjective },
                { "subobjectivedisplay", snapshot.SubObjective.Length > 0 ? $" | {snapshot.SubObjective}" : "" },
                { "difficulty", snapshot.Difficulty },
                { "health", Number(snapshot.Health) },
                { "maxhealth", Number(snapshot.MaxHealth) },
                { "healthdisplay", snapshot.Health.HasValue && snapshot.MaxHealth.HasValue ? $" | HP {Number(snapshot.Health)}/{Number(snapshot.MaxHealth)}" : "" }
            };
            return Task.FromResult(placeholders);
        }

        private static string Number(int? value) => value?.ToString(CultureInfo.InvariantCulture) ?? "";

        private static void ShowStatus(string text)
        {
            if (discord == null)
            {
                throw new InvalidOperationException("PRAG: presence is not initialized.");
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
                throw new InvalidOperationException("PRAG: presence is not initialized.");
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
                throw new InvalidOperationException("PRAG: presence is not initialized.");
            }

            discord.Initialize();
        }
    }
}
