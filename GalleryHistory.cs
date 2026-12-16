using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace SplashAddonPlus
{
    // Viewing a style is independent of saving or cancelling a settings edit.
    internal sealed class GalleryHistory
    {
        // Append new batches here. Version 2.3 is the baseline.
        private static readonly Dictionary<SplashStyle, string> AddedIn = new Dictionary<SplashStyle, string>
        {
            [SplashStyle.Inset] = "2.4",
            [SplashStyle.Wing] = "2.4",
            [SplashStyle.Masthead] = "2.4",
            [SplashStyle.Haze] = "2.4",
            [SplashStyle.Diptych] = "2.4"
        };

        // Every key was available at the last launch. A null value means its badge is pending.
        private readonly Dictionary<string, string> _seen = new Dictionary<string, string>();
        private readonly string _file;
        private readonly Action<string> _warn;

        public GalleryHistory(string directory, bool hadSettings, Action<string> warn)
        {
            _warn = warn;
            bool firstInstall = false;
            try
            {
                _file = Path.Combine(directory, "gallery-seen.json");
                if (File.Exists(_file))
                {
                    _seen = JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(_file)) ?? _seen;
                }
                // A user who never opened settings may still have the previous version's update timestamp.
                else
                {
                    firstInstall = !hadSettings && !File.Exists(Path.Combine(directory, "update-check.txt"));
                }
            }
            catch (Exception ex)
            {
                _warn?.Invoke("Could not read gallery history: " + ex.Message);
            }

            // Only a release with additional styles starts a new batch. A restart or a
            // bugfix keeps pending badges, even if the user has not opened the gallery yet.
            if (AddedIn.Keys.Any(style => !_seen.ContainsKey(style.ToString())))
            {
                foreach (var style in AddedIn)
                {
                    string key = style.Key.ToString();
                    _seen[key] = firstInstall || _seen.ContainsKey(key) ? style.Value : null;
                }
                Save();
            }
        }

        public bool IsNew(SplashStyle style) => AddedIn.ContainsKey(style)
            && _seen.TryGetValue(style.ToString(), out var version) && version == null;

        public int Count => StyleList.Gallery.Count(IsNew);

        public event Action<SplashStyle> Viewed;

        public void MarkViewed(SplashStyle style)
        {
            if (!IsNew(style)) return;
            _seen[style.ToString()] = AddedIn[style];
            Save();
            Viewed?.Invoke(style);
        }

        private void Save()
        {
            if (_file == null) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_file));
                string pending = _file + ".tmp";
                File.WriteAllText(pending, JsonConvert.SerializeObject(_seen));
                if (File.Exists(_file)) File.Replace(pending, _file, null);
                else File.Move(pending, _file);
            }
            catch (Exception ex)
            {
                _warn?.Invoke("Could not save gallery history: " + ex.Message);
            }
        }
    }
}
