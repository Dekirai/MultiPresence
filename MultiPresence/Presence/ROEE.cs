using DiscordRPC;
using MultiPresence.Infrastructure;
using MultiPresence.Models.ROEE;
using MultiPresence.Runtime;
using System.Globalization;

namespace MultiPresence.Presence
{
    public class ROEE
    {
        private const string ProcessName = "Rayman_Origins_Enhanced_Edition";
        private const string GameName = "Rayman Origins Enhanced Edition";
        private static PresenceClient? discord;
        private static DiscordStatusUpdater? updater;
        private static DateTime nextWarning;

        public static Task DoAction()
        {
            MemoryReader.Reset();
            nextWarning = DateTime.MinValue;
            GetPID();
            discord = new PresenceClient("rayman-origins-enhanced-edition");
            InitializeDiscord();
            updater = new DiscordStatusUpdater("Assets/Config/Rayman Origins Enhanced Edition.json");
            PresenceRuntime.Start(nameof(ROEE), ProcessName, RPC);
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
                throw new InvalidOperationException("ROEE: presence is not initialized.");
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
                    string templateState = snapshot.State is "Default" or "WorldMap" ? snapshot.State : "Ingame";
                    PlaceholderHelper.UpdateDiscordStatus(discord, updater, GameName, placeholders, templateState);
                }
                catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
                {
                    if (DateTime.UtcNow >= nextWarning)
                    {
                        AppLog.Warning("Rayman Origins Enhanced Edition memory is not ready.", exception);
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
            string lums = snapshot.Lums?.ToString(CultureInfo.InvariantCulture) ?? "";
            string separator = snapshot.World.Length == 0 ? "" : " | ";
            var placeholders = new Dictionary<string, object>
            {
                { "world", snapshot.World },
                { "level", snapshot.Level },
                { "pauseddisplay", snapshot.State == "Paused" ? "Paused | " : "" },
                { "lums", lums },
                { "lumsdisplay", lums.Length == 0 ? "" : $"{separator}Lums: {lums}" }
            };
            return Task.FromResult(placeholders);
        }

        private static void ShowStatus(string text)
        {
            if (discord == null)
            {
                throw new InvalidOperationException("ROEE: presence is not initialized.");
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
                throw new InvalidOperationException("ROEE: presence is not initialized.");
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
                throw new InvalidOperationException("ROEE: presence is not initialized.");
            }

            discord.Initialize();
        }
    }
}
