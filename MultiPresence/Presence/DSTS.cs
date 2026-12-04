using DiscordRPC;
using MultiPresence.Infrastructure;
using MultiPresence.Models.DSTS;
using MultiPresence.Runtime;
using System.Globalization;

namespace MultiPresence.Presence
{
    public class DSTS
    {
        private const string ProcessName = "Digimon Story Time Stranger";
        private const string GameName = "Digimon Story Time Stranger";
        private const int MaxPlayTime = 3599940;
        private static PresenceClient? discord;
        private static DiscordStatusUpdater? updater;
        private static DateTime nextWarning;

        public static Task DoAction()
        {
            MemoryReader.Reset();
            nextWarning = DateTime.MinValue;
            GetPID();
            discord = new PresenceClient("digimon-story-time-stranger");
            InitializeDiscord();
            updater = new DiscordStatusUpdater("Assets/Config/Digimon Story Time Stranger.json");
            PresenceRuntime.Start(nameof(DSTS), ProcessName, RPC);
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
                throw new InvalidOperationException("DSTS: presence is not initialized.");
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
                        AppLog.Warning("Digimon Story Time Stranger memory is not ready.", exception);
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
                { "nickname", snapshot.Nickname },
                { "nicknamedisplay", snapshot.Nickname.Length > 0 ? $"{snapshot.Nickname} - " : "" },
                { "yen", Number(snapshot.Yen) },
                { "level", Number(snapshot.Level) },
                { "location", snapshot.Location },
                { "difficulty", snapshot.Difficulty },
                { "bodytype", snapshot.BodyType },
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

            int value = Math.Min(seconds.Value, MaxPlayTime);
            return $"{value / 3600}:{value / 60 % 60:D2}";
        }

        private static void ShowStatus(string text)
        {
            if (discord == null)
            {
                throw new InvalidOperationException("DSTS: presence is not initialized.");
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
                throw new InvalidOperationException("DSTS: presence is not initialized.");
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
                throw new InvalidOperationException("DSTS: presence is not initialized.");
            }

            discord.Initialize();
        }
    }
}
