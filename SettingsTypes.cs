using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace SplashAddonPlus
{
    /// <summary>Where the game logo sits on the splash screen.</summary>
    public enum LogoPlacement
    {
        BottomLeft,
        BottomCenter,
        BottomRight,
        Center,
        TopLeft,
        TopRight
    }

    /// <summary>Look of the splash screen.</summary>
    public enum SplashStyle
    {
        /// <summary>Shown as "Custom"; the saved name stays "Classic".</summary>
        Classic,
        Cinema,
        Showcase,
        Gallery,
        Plinth,
        Drawer,
        Band,
        TextMode,
        TextModeDark,
        PopFrost,
        SwingFrost,
        MeetFrost,
        RiseFrost,
        LootDrop,
        LockOn,
        Showdown,
        Focus,
        Slant,
        IrisGloss,
        SlateGloss,
        Inset,
        Wing,
        Masthead,
        Haze,
        Diptych,

        /// <summary>Pick a look for each splash screen, using the user’s favorites when available.</summary>
        Random
    }

    /// <summary>When the splash screen closes (shown as one choice; stored in AutoDetectFullscreen).</summary>
    public enum CloseMode
    {
        /// <summary>As soon as the game's window is on screen.</summary>
        WhenGameAppears,

        /// <summary>After a fixed time from showing the splash.</summary>
        FixedTime
    }

    /// <summary>Size of the splash screen in Playnite's Desktop mode (Fullscreen mode always uses the whole screen).</summary>
    public enum DesktopSplashSize
    {
        FullScreen,

        /// <summary>A window 75% of the screen's width and height, centered.</summary>
        Large,

        /// <summary>A window 50% of the screen's width and height, centered.</summary>
        Small,

        /// <summary>Exactly where the Playnite window is and as large as it, whatever its proportions.</summary>
        PlayniteWindow
    }

    /// <summary>Where a splash window that does not fill the screen goes, in screen pixels.</summary>
    internal static class SplashWindowPlacement
    {
        /// <summary>Share of the screen's width and height (1 = the whole screen).</summary>
        public static double Fraction(DesktopSplashSize size)
        {
            switch (size)
            {
                case DesktopSplashSize.Large: return 0.75;
                case DesktopSplashSize.Small: return 0.5;
                default: return 1.0;
            }
        }

        /// <summary>
        /// A window with the monitor's proportions at <paramref name="fraction"/> of its size, centered in the work area
        /// (the screen without the taskbar) and never larger than it. Returns x, y, width, height.
        /// </summary>
        public static int[] Compute(int monitorWidth, int monitorHeight, int workLeft, int workTop, int workWidth, int workHeight, double fraction)
        {
            double scale = Math.Min(fraction, Math.Min(workWidth / (double)monitorWidth, workHeight / (double)monitorHeight));
            int width = (int)Math.Round(monitorWidth * scale);
            int height = (int)Math.Round(monitorHeight * scale);
            return new[] { workLeft + (workWidth - width) / 2, workTop + (workHeight - height) / 2, width, height };
        }
    }

    /// <summary>Saves an enum by name; a name it does not know reads as the enum's first value.</summary>
    internal sealed class SafeEnumConverter<T> : StringEnumConverter where T : struct
    {
        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            return reader.TokenType == JsonToken.String && Enum.TryParse((string)reader.Value, true, out T value)
                && Enum.IsDefined(typeof(T), value)
                ? value
                : default(T);
        }
    }

    /// <summary>One game's splash screen in the per-game table.</summary>
    internal enum GameSplashMode
    {
        /// <summary>As set for all games.</summary>
        Default,

        /// <summary>Closes after the game's own fixed time.</summary>
        FixedTime,

        /// <summary>No splash screen for the game.</summary>
        Off
    }

    /// <summary>The appearance options (logo position and size, dimming, vignette, zoom) are used only by Custom.</summary>
    internal static class StyleOptions
    {
        public static bool Customizable(SplashStyle style) => style == SplashStyle.Classic;
    }

    /// <summary>Style names, gallery order, menu choices and random selection.</summary>
    internal static class StyleList
    {
        /// <summary>The ready-made styles in alphabetical order of their names.</summary>
        public static readonly SplashStyle[] Designed = ((SplashStyle[])Enum.GetValues(typeof(SplashStyle)))
            .Where(style => style != SplashStyle.Classic && style != SplashStyle.Random)
            .OrderBy(Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        // Only concrete styles can have a gallery tile or a heart. Random is a menu mode.
        public static readonly SplashStyle[] Gallery = new[] { SplashStyle.Classic }.Concat(Designed).ToArray();

        /// <summary>The default pool. Custom and Retro are eligible only when explicitly favorited.</summary>
        public static readonly SplashStyle[] RandomPool = Designed
            .Where(style => style != SplashStyle.TextMode && style != SplashStyle.TextModeDark)
            .ToArray();

        public static string Name(SplashStyle style)
        {
            switch (style)
            {
                case SplashStyle.Classic: return Loc.StyleClassic;
                case SplashStyle.Random: return Loc.StyleRandom;
                case SplashStyle.Cinema: return Loc.StyleCinema;
                case SplashStyle.Showcase: return Loc.StyleShowcase;
                case SplashStyle.Gallery: return Loc.StyleGallery;
                case SplashStyle.Plinth: return Loc.StylePlinth;
                case SplashStyle.Drawer: return Loc.StyleDrawer;
                case SplashStyle.Band: return Loc.StyleBand;
                case SplashStyle.TextMode: return Loc.StyleTextMode;
                case SplashStyle.TextModeDark: return Loc.StyleTextModeDark;
                case SplashStyle.PopFrost: return Loc.StylePopFrost;
                case SplashStyle.SwingFrost: return Loc.StyleSwingFrost;
                case SplashStyle.MeetFrost: return Loc.StyleMeetFrost;
                case SplashStyle.RiseFrost: return Loc.StyleRiseFrost;
                case SplashStyle.LootDrop: return Loc.StyleLootDrop;
                case SplashStyle.LockOn: return Loc.StyleLockOn;
                case SplashStyle.Showdown: return Loc.StyleShowdown;
                case SplashStyle.Focus: return Loc.StyleFocus;
                case SplashStyle.Slant: return Loc.StyleSlant;
                case SplashStyle.IrisGloss: return Loc.StyleIrisGloss;
                case SplashStyle.SlateGloss: return Loc.StyleSlateGloss;
                case SplashStyle.Inset: return Loc.StyleInset;
                case SplashStyle.Wing: return Loc.StyleWing;
                case SplashStyle.Masthead: return Loc.StyleMasthead;
                case SplashStyle.Haze: return Loc.StyleHaze;
                case SplashStyle.Diptych: return Loc.StyleDiptych;
                default: return style.ToString();
            }
        }

        // Menus and pickers always start with Random. The game override reset follows it.
        // Favorites filter only the actual styles in Playnite menus, never the settings pickers.
        public static IEnumerable<SplashStyle?> Choices(bool withDefault, ISet<SplashStyle> favorites = null)
        {
            yield return SplashStyle.Random;
            if (withDefault) yield return null;
            bool filtered = favorites != null && favorites.Any(s => s != SplashStyle.Random);
            foreach (var style in Gallery)
            {
                if (!filtered || favorites.Contains(style))
                    yield return style;
            }
        }

        // Ignore legacy hearts on the Random mode itself.
        public static SplashStyle[] RandomChoices(ISet<SplashStyle> favorites)
        {
            if (favorites == null || favorites.Count == 0) return RandomPool;
            var choices = favorites.Where(s => s != SplashStyle.Random).ToArray();
            return choices.Length > 0 ? choices : RandomPool;
        }

        public static SplashStyle Resolve(SplashStyle style, System.Random random, SplashStyle? last,
            ISet<SplashStyle> favorites)
        {
            if (style != SplashStyle.Random)
            {
                return style;
            }

            var pool = RandomChoices(favorites);
            if (pool.Length == 1) return pool[0];

            // Skip the previous pick without changing the pool or retrying random draws.
            int skip = last.HasValue ? Array.IndexOf(pool, last.Value) : -1;
            int index = random.Next(skip < 0 ? pool.Length : pool.Length - 1);
            return pool[skip >= 0 && index >= skip ? index + 1 : index];
        }
    }

    /// <summary>Saves the style by name; a name it does not know (a style that was removed) reads as Classic.</summary>
    internal sealed class SplashStyleConverter : StringEnumConverter
    {
        public override object ReadJson(JsonReader reader, Type objectType, object existingValue, JsonSerializer serializer)
        {
            return reader.TokenType == JsonToken.String && Enum.TryParse((string)reader.Value, true, out SplashStyle style)
                && Enum.IsDefined(typeof(SplashStyle), style)
                ? style
                : SplashStyle.Classic;
        }
    }

    /// <summary>One row of the per-platform display times.</summary>
    public class PlatformDuration : ObservableObject
    {
        private string _platform = string.Empty;
        private int _seconds = 10;

        [JsonProperty("Platform")]
        public string Platform { get => _platform; set => SetValue(ref _platform, value, "Platform"); }

        [JsonProperty("Seconds")]
        public int Seconds { get => _seconds; set => SetValue(ref _seconds, value, "Seconds"); }
    }

    /// <summary>One game in the per-game lists of the settings page.</summary>
    internal sealed class GameEntry
    {
        public string Id { get; set; }

        /// <summary>Name from the library, or null when the game is no longer there.</summary>
        public string Name { get; set; }
    }

    internal static class GameEntries
    {
        /// <summary>Games sorted by name; IDs no longer in the library come last.</summary>
        public static List<GameEntry> Sort(IEnumerable<string> ids, Func<string, string> resolveName)
        {
            return (ids ?? Enumerable.Empty<string>())
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select(id => new GameEntry { Id = id, Name = SafeName(id, resolveName) })
                .OrderBy(entry => entry.Name == null)
                .ThenBy(entry => entry.Name ?? entry.Id, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        private static string SafeName(string id, Func<string, string> resolveName)
        {
            try
            {
                string name = resolveName?.Invoke(id);
                return string.IsNullOrWhiteSpace(name) ? null : name;
            }
            catch
            {
                return null;
            }
        }
    }
}
