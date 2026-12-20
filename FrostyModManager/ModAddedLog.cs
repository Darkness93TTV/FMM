using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Frosty.Core.Mod;
using System.Windows.Data;

namespace FrostyModManager
{
    /// <summary>
    /// Remembers when each mod was last added to a mod list, so the left hand panel can show recently applied mods.
    /// Stored next to the manager in ModAddedDates.json (UTC ticks by mod file name).
    /// </summary>
    public static class ModAddedLog
    {
        private static readonly object sync = new object();
        private static Dictionary<string, long> dates;
        private static readonly string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ModAddedDates.json");

        public static bool FileExisted { get; private set; }

        private static void EnsureLoaded()
        {
            if (dates != null)
                return;

            try
            {
                FileExisted = File.Exists(path);
                dates = FileExisted ? JsonConvert.DeserializeObject<Dictionary<string, long>>(File.ReadAllText(path)) : null;
            }
            catch
            {
                dates = null;
            }

            if (dates == null)
                dates = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            else
                dates = new Dictionary<string, long>(dates, StringComparer.OrdinalIgnoreCase);
        }

        private static void Save()
        {
            try
            {
                File.WriteAllText(path, JsonConvert.SerializeObject(dates, Formatting.Indented));
            }
            catch
            {
                // not being able to save the history is not an error worth interrupting for
            }
        }

        public static void Record(string filename, DateTime? when = null, bool onlyIfMissing = false)
        {
            if (string.IsNullOrEmpty(filename))
                return;

            lock (sync)
            {
                EnsureLoaded();
                if (onlyIfMissing && dates.ContainsKey(filename))
                    return;
                dates[filename] = (when ?? DateTime.UtcNow).Ticks;
                Save();
            }
        }

        public static DateTime? Get(string filename)
        {
            lock (sync)
            {
                EnsureLoaded();
                return dates.TryGetValue(filename ?? "", out long ticks) ? new DateTime(ticks, DateTimeKind.Utc) : (DateTime?)null;
            }
        }

        /// <summary>Latest add date of a mod, or of any mod inside a collection.</summary>
        public static DateTime? Get(IFrostyMod mod)
        {
            if (mod == null)
                return null;

            DateTime? best = Get(mod.Filename);
            if (mod is FrostyModCollection collection)
            {
                foreach (FrostyMod child in collection.Mods)
                {
                    DateTime? d = Get(child.Filename);
                    if (d.HasValue && (!best.HasValue || d.Value > best.Value))
                        best = d;
                }
            }
            return best;
        }
    }

    public class ModAddedDateConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            DateTime? d = ModAddedLog.Get(value as IFrostyMod);
            return d.HasValue ? d.Value.ToLocalTime().ToString("dd MMM yyyy HH:mm", CultureInfo.CurrentCulture) : "";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
