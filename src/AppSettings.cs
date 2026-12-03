using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace TinyClicker
{
    /// <summary>
    /// A tiny INI-style settings file. It is stored in %APPDATA%\TinyClicker
    /// so the executable stays portable and the repository stays clean.
    /// </summary>
    internal sealed class AppSettings
    {
        private const string FolderName = "TinyClicker";
        private const string FileName = "settings.ini";

        public int IntervalMs = 100;
        public ClickButton Button = ClickButton.Left;
        public int MaxClicks;
        public int DelaySeconds = 2;
        public bool TopMost;
        public bool RandomizeInterval;
        public HotkeyGesture ToggleHotkey = HotkeyGesture.DefaultToggle;
        public HotkeyGesture StopHotkey = HotkeyGesture.DefaultStop;

        internal static string SettingsPath
        {
            get
            {
                string customPath = Environment.GetEnvironmentVariable(
                    "TINYCLICKER_SETTINGS");
                if (!string.IsNullOrWhiteSpace(customPath))
                {
                    try
                    {
                        return Path.GetFullPath(customPath.Trim());
                    }
                    catch (Exception)
                    {
                        // Fall back to the normal AppData location.
                    }
                }

                string appData = Environment.GetFolderPath(
                    Environment.SpecialFolder.ApplicationData);
                return Path.Combine(Path.Combine(appData, FolderName), FileName);
            }
        }

        internal static AppSettings Load()
        {
            return LoadFrom(SettingsPath);
        }

        internal static AppSettings LoadFrom(string path)
        {
            AppSettings settings = new AppSettings();
            try
            {
                if (!File.Exists(path))
                {
                    return settings;
                }

                Dictionary<string, string> values =
                    new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

                foreach (string rawLine in File.ReadAllLines(path, Encoding.UTF8))
                {
                    string line = rawLine.Trim();
                    if (line.Length == 0 || line.StartsWith(";", StringComparison.Ordinal) ||
                        line.StartsWith("#", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    int equals = line.IndexOf('=');
                    if (equals <= 0)
                    {
                        continue;
                    }

                    string key = line.Substring(0, equals).Trim();
                    string value = line.Substring(equals + 1).Trim();
                    values[key] = value;
                }

                settings.IntervalMs = ReadInt(values, "interval_ms", 100);
                settings.MaxClicks = ReadInt(values, "max_clicks", 0);
                settings.DelaySeconds = ReadInt(values, "delay_seconds", 2);
                settings.TopMost = ReadBool(values, "topmost", false);
                settings.RandomizeInterval = ReadBool(values, "random_interval", false);

                HotkeyGesture defaultToggle = HotkeyGesture.DefaultToggle;
                HotkeyGesture defaultStop = HotkeyGesture.DefaultStop;
                settings.ToggleHotkey = new HotkeyGesture(
                    ReadInt(values, "toggle_key", defaultToggle.VirtualKey),
                    (HotkeyModifiers)ReadInt(
                        values,
                        "toggle_modifiers",
                        (int)defaultToggle.Modifiers));
                settings.StopHotkey = new HotkeyGesture(
                    ReadInt(values, "stop_key", defaultStop.VirtualKey),
                    (HotkeyModifiers)ReadInt(
                        values,
                        "stop_modifiers",
                        (int)defaultStop.Modifiers));

                string buttonValue;
                if (values.TryGetValue("button", out buttonValue))
                {
                    switch (buttonValue.Trim().ToLowerInvariant())
                    {
                        case "right":
                            settings.Button = ClickButton.Right;
                            break;
                        case "middle":
                            settings.Button = ClickButton.Middle;
                            break;
                        case "left":
                            settings.Button = ClickButton.Left;
                            break;
                    }
                }
            }
            catch (IOException)
            {
                // A damaged or locked settings file must never stop the app.
            }
            catch (UnauthorizedAccessException)
            {
            }

            settings.Normalize();
            return settings;
        }

        internal void Save()
        {
            SaveTo(SettingsPath);
        }

        internal void SaveTo(string path)
        {
            Normalize();
            try
            {
                string directory = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                string[] lines = new string[]
                {
                    "; TinyClicker settings. Delete this file to restore defaults.",
                    "interval_ms=" + IntervalMs.ToString(CultureInfo.InvariantCulture),
                    "button=" + Button.ToString().ToLowerInvariant(),
                    "max_clicks=" + MaxClicks.ToString(CultureInfo.InvariantCulture),
                    "delay_seconds=" + DelaySeconds.ToString(CultureInfo.InvariantCulture),
                    "topmost=" + (TopMost ? "1" : "0"),
                    "random_interval=" + (RandomizeInterval ? "1" : "0"),
                    "toggle_key=" + ToggleHotkey.VirtualKey.ToString(CultureInfo.InvariantCulture),
                    "toggle_modifiers=" + ((int)ToggleHotkey.Modifiers).ToString(CultureInfo.InvariantCulture),
                    "stop_key=" + StopHotkey.VirtualKey.ToString(CultureInfo.InvariantCulture),
                    "stop_modifiers=" + ((int)StopHotkey.Modifiers).ToString(CultureInfo.InvariantCulture)
                };

                File.WriteAllLines(path, lines, new UTF8Encoding(false));
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        internal void Normalize()
        {
            if (IntervalMs < 1 || IntervalMs > 600000)
            {
                IntervalMs = 100;
            }

            if (MaxClicks < 0 || MaxClicks > 1000000000)
            {
                MaxClicks = 0;
            }

            if (DelaySeconds < 0 || DelaySeconds > 10)
            {
                DelaySeconds = 2;
            }

            if (!Enum.IsDefined(typeof(ClickButton), Button))
            {
                Button = ClickButton.Left;
            }

            if (!IsAllowedHotkey(ToggleHotkey))
            {
                ToggleHotkey = HotkeyGesture.DefaultToggle;
            }

            if (!IsAllowedHotkey(StopHotkey))
            {
                StopHotkey = HotkeyGesture.DefaultStop;
            }

            if (ToggleHotkey == StopHotkey)
            {
                ToggleHotkey = HotkeyGesture.DefaultToggle;
                StopHotkey = HotkeyGesture.DefaultStop;
            }
        }

        private static bool IsAllowedHotkey(HotkeyGesture gesture)
        {
            return gesture.IsUsable &&
                   HotkeyGesture.IsAllowedForGlobalUse(
                       gesture.Key,
                       gesture.Modifiers);
        }

        private static int ReadInt(
            Dictionary<string, string> values,
            string key,
            int fallback)
        {
            string raw;
            int parsed;
            if (values.TryGetValue(key, out raw) &&
                int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
            {
                return parsed;
            }

            return fallback;
        }

        private static bool ReadBool(
            Dictionary<string, string> values,
            string key,
            bool fallback)
        {
            string raw;
            if (!values.TryGetValue(key, out raw))
            {
                return fallback;
            }

            raw = raw.Trim();
            return raw == "1" ||
                   string.Equals(raw, "true", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(raw, "yes", StringComparison.OrdinalIgnoreCase);
        }
    }
}
