using DiscordRPC;
using MultiPresence.Infrastructure;
using MultiPresence.Models.PBZ;
using MultiPresence.Runtime;
using System.Diagnostics;
using System.Globalization;

namespace MultiPresence.Presence
{
    public class PBZ
    {
        private const string ProcessName = "PBZ";
        private const string GameName = "Phantom Blade Zero";
        private static PresenceClient? discord;
        private static DiscordStatusUpdater? updater;
        private static DateTime nextWarning;

        public static Task DoAction()
        {
            MemoryReader.Reset();
            nextWarning = DateTime.MinValue;
            GetPID();
            discord = new PresenceClient("phantom-blade-zero");
            InitializeDiscord();
            updater = new DiscordStatusUpdater("Assets/Config/Phantom Blade Zero.json");
            PresenceRuntime.Start(nameof(PBZ), ProcessName, RPC);
            return Task.CompletedTask;
        }

        private static bool GetPID()
        {
            if (Hypervisor.IsAttached && IsGameProcess(Hypervisor.Process))
            {
                return true;
            }

            var processes = Process.GetProcessesByName(ProcessName);
            try
            {
                foreach (var process in processes)
                {
                    if (IsGameProcess(process))
                    {
                        Hypervisor.AttachProcess(process);
                        return true;
                    }
                }

                return false;
            }
            finally
            {
                foreach (var process in processes)
                {
                    process.Dispose();
                }
            }
        }

        private static bool IsGameProcess(Process? process)
        {
            try
            {
                return process != null && !process.HasExited &&
                    process.ProcessName.Equals(ProcessName, StringComparison.OrdinalIgnoreCase) &&
                    process.MainModule?.FileName.EndsWith(@"\platform\steam\PBZ.exe", StringComparison.OrdinalIgnoreCase) == true;
            }
            catch (Exception exception) when (exception is not OutOfMemoryException and not StackOverflowException)
            {
                return false;
            }
        }

        private static async Task RPC()
        {
            if (discord == null || updater == null)
            {
                throw new InvalidOperationException("PBZ: presence is not initialized.");
            }

            if (ProcessMonitor.IsRunning(ProcessName))
            {
                try
                {
                    if (!GetPID())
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
                        AppLog.Warning("Phantom Blade Zero memory is not ready.", exception);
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
                { "difficulty", snapshot.Difficulty },
                { "health", Number(snapshot.Health) },
                { "maxhealth", Number(snapshot.MaxHealth) },
                { "days", Number(snapshot.Days) },
                { "dust", Number(snapshot.Dust) }
            };
            return Task.FromResult(placeholders);
        }

        private static string Number(int? value) => value?.ToString(CultureInfo.InvariantCulture) ?? "";

        private static void ShowStatus(string text)
        {
            if (discord == null)
            {
                throw new InvalidOperationException("PBZ: presence is not initialized.");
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
                throw new InvalidOperationException("PBZ: presence is not initialized.");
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
                throw new InvalidOperationException("PBZ: presence is not initialized.");
            }

            discord.Initialize();
        }
    }
}
