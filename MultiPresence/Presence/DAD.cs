using DiscordRPC;
using MultiPresence.Infrastructure;
using MultiPresence.Models.DAD;
using MultiPresence.Runtime;
using System.Globalization;

namespace MultiPresence.Presence
{
    public class DAD
    {
        private const string ProcessName = "PagodaSteam-Win64-Shipping";
        private const string GameName = "Dead as Disco";
        private static PresenceClient? discord;
        private static DiscordStatusUpdater? updater;
        private static DateTime nextWarning;

        public static Task DoAction()
        {
            MemoryReader.Reset();
            nextWarning = DateTime.MinValue;
            GetPID();
            discord = new PresenceClient("dead-as-disco");
            InitializeDiscord();
            updater = new DiscordStatusUpdater("Assets/Config/Dead as Disco.json", GameName, "Hub");
            PresenceRuntime.Start(nameof(DAD), ProcessName, RPC);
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
                throw new InvalidOperationException("DAD: presence is not initialized.");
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
                        AppLog.Warning("Dead as Disco memory is not ready.", exception);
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
            string song = snapshot.Artist.Length > 0 && snapshot.Title.Length > 0 ? $"{snapshot.Artist} - {snapshot.Title}" : snapshot.Title;
            string bpm = snapshot.Bpm?.ToString("0.##", CultureInfo.InvariantCulture) ?? "";
            string timeLeft = Time(snapshot.Remaining);
            var placeholders = new Dictionary<string, object>
            {
                { "song", song },
                { "title", snapshot.Title },
                { "artist", snapshot.Artist },
                { "bpm", bpm },
                { "bpmdisplay", bpm.Length > 0 ? $" | {bpm} BPM" : "" },
                { "score", Number(snapshot.Score) },
                { "combo", Number(snapshot.Combo) },
                { "maxcombo", Number(snapshot.MaxCombo) },
                { "elapsed", Time(snapshot.Elapsed) },
                { "length", Time(snapshot.Length) },
                { "timeleft", timeLeft },
                { "timeleftdisplay", timeLeft.Length > 0 ? $" | {timeLeft} left" : "" }
            };
            return Task.FromResult(placeholders);
        }

        private static string Number(int? value) => value?.ToString(CultureInfo.InvariantCulture) ?? "";

        private static string Time(int? seconds) => seconds.HasValue ? $"{seconds.Value / 60:D2}:{seconds.Value % 60:D2}" : "";

        private static void ShowStatus(string text)
        {
            if (discord == null)
            {
                throw new InvalidOperationException("DAD: presence is not initialized.");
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
                throw new InvalidOperationException("DAD: presence is not initialized.");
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
                throw new InvalidOperationException("DAD: presence is not initialized.");
            }

            discord.Initialize();
        }
    }
}
