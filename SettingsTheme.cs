using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using F = System.Windows.FrameworkElementFactory;

namespace SplashAddonPlus
{
    // Pure RGB palette math (no WPF types), so unit tests can verify dark, light and broken themes on any OS.
    internal sealed class SettingsColors
    {
        internal static readonly SettingsColors Fallback = new SettingsColors(
            canvas: 0x191919, surface: 0x222222, line: 0x353535, edge: 0x454545,
            hover: 0x353535, selected: 0x383838, input: 0x191919,
            ink: 0xFAFAFA, soft: 0xBDBDBD, accent: 0xEEEEEE, accentHover: 0xFAFAFA,
            onAccent: 0x191919, focus: 0xFFFFFF,
            heart: 0xFF6986, newStyle: 0x80F0C4, onNewStyle: 0x191919, isLight: false);

        internal readonly int Canvas;
        internal readonly int Surface;
        internal readonly int Line;
        internal readonly int Edge;
        internal readonly int Hover;
        internal readonly int Selected;
        internal readonly int Input;
        internal readonly int Ink;
        internal readonly int Soft;
        internal readonly int Accent;
        internal readonly int AccentHover;
        internal readonly int OnAccent;
        internal readonly int Focus;
        internal readonly int Heart;
        internal readonly int NewStyle;
        internal readonly int OnNewStyle;
        internal readonly bool IsLight;

        private SettingsColors(
            int canvas, int surface, int line, int edge,
            int hover, int selected, int input,
            int ink, int soft, int accent, int accentHover,
            int onAccent, int focus,
            int heart, int newStyle, int onNewStyle, bool isLight)
        {
            Canvas = canvas;
            Surface = surface;
            Line = line;
            Edge = edge;
            Hover = hover;
            Selected = selected;
            Input = input;
            Ink = ink;
            Soft = soft;
            Accent = accent;
            AccentHover = accentHover;
            OnAccent = onAccent;
            Focus = focus;
            Heart = heart;
            NewStyle = newStyle;
            OnNewStyle = onNewStyle;
            IsLight = isLight;
        }

        internal static SettingsColors FromTheme(int? canvas, int? ink, int? soft, int? accent)
        {
            if (!canvas.HasValue)
            {
                return Fallback;
            }

            int bg = canvas.Value & 0xFFFFFF;
            double bgLum = Luminance(bg);
            bool light = bgLum > 0.35;

            int surface = light
                ? (bgLum >= 0.94 ? Mix(bg, 0x000000, 0.045) : Mix(bg, 0xFFFFFF, 0.72))
                : Mix(bg, 0xFFFFFF, 0.045);
            int input = light ? 0xFFFFFF : bg;
            int line = light ? Mix(bg, 0x000000, 0.11) : Mix(bg, 0xFFFFFF, 0.12);
            int edge = light ? Mix(bg, 0x000000, 0.24) : Mix(bg, 0xFFFFFF, 0.19);
            int hover = light ? Mix(bg, 0x000000, 0.08) : Mix(bg, 0xFFFFFF, 0.12);

            int resolvedInk = light ? 0x1B1B1B : 0xFAFAFA;
            if (ink.HasValue)
            {
                int candidate = ink.Value & 0xFFFFFF;
                if (Contrast(candidate, bg) >= 4.5 && Contrast(candidate, surface) >= 4.5)
                {
                    resolvedInk = candidate;
                }
            }

            int resolvedSoft = Mix(resolvedInk, bg, 0.30);
            if (soft.HasValue)
            {
                int candidate = soft.Value & 0xFFFFFF;
                if (Contrast(candidate, bg) >= 3.5 && Contrast(candidate, surface) >= 3.5)
                {
                    resolvedSoft = candidate;
                }
            }

            int resolvedAccent = light ? 0x2B2B2B : 0xEEEEEE;
            if (accent.HasValue)
            {
                int candidate = accent.Value & 0xFFFFFF;
                if (Contrast(candidate, surface) >= 3.0 && Contrast(candidate, bg) >= 3.0)
                {
                    resolvedAccent = candidate;
                }
            }

            int selected = light ? Mix(surface, resolvedAccent, 0.14) : Mix(bg, resolvedAccent, 0.14);
            if (Contrast(resolvedAccent, selected) < 2.6 || Contrast(resolvedInk, selected) < 4.5)
            {
                selected = light ? Mix(surface, 0x000000, 0.09) : Mix(bg, 0xFFFFFF, 0.14);
            }

            int darkInk = bgLum < 0.04 ? bg : 0x111111;
            int onAccent = Contrast(0xFFFFFF, resolvedAccent) >= Contrast(darkInk, resolvedAccent) ? 0xFFFFFF : darkInk;

            double accentLum = Luminance(resolvedAccent);
            int accentHover = accentLum > 0.85
                ? Mix(resolvedAccent, 0x000000, 0.12)
                : accentLum > 0.45
                    ? Mix(resolvedAccent, 0xFFFFFF, 0.22)
                    : Mix(resolvedAccent, 0xFFFFFF, 0.14);

            int focus = light ? resolvedInk : 0xFFFFFF;
            int heart = light ? 0xDC3858 : 0xFF6986;
            int newStyle = light ? 0x0F8A64 : 0x80F0C4;
            int onNewStyle = light ? 0xFFFFFF : (bgLum < 0.04 ? bg : 0x191919);

            return new SettingsColors(
                bg, surface, line, edge, hover, selected, input,
                resolvedInk, resolvedSoft, resolvedAccent, accentHover, onAccent, focus,
                heart, newStyle, onNewStyle, light);
        }

        internal bool SameAs(SettingsColors other)
        {
            if (other == null) return false;
            return Canvas == other.Canvas && Surface == other.Surface && Line == other.Line
                && Edge == other.Edge && Hover == other.Hover && Selected == other.Selected
                && Input == other.Input && Ink == other.Ink && Soft == other.Soft
                && Accent == other.Accent && AccentHover == other.AccentHover
                && OnAccent == other.OnAccent && Focus == other.Focus
                && Heart == other.Heart && NewStyle == other.NewStyle && OnNewStyle == other.OnNewStyle;
        }

        internal static int BlendOver(int backgroundRgb, byte alpha, int foregroundRgb)
        {
            return Mix(backgroundRgb, foregroundRgb, alpha / 255.0);
        }

        internal static int Mix(int fromRgb, int toRgb, double amount)
        {
            if (amount <= 0) return fromRgb & 0xFFFFFF;
            if (amount >= 1) return toRgb & 0xFFFFFF;
            int r = BlendChannel((fromRgb >> 16) & 0xFF, (toRgb >> 16) & 0xFF, amount);
            int g = BlendChannel((fromRgb >> 8) & 0xFF, (toRgb >> 8) & 0xFF, amount);
            int b = BlendChannel(fromRgb & 0xFF, toRgb & 0xFF, amount);
            return (r << 16) | (g << 8) | b;
        }

        private static int BlendChannel(int from, int to, double amount)
        {
            int value = (int)Math.Round(from + (to - from) * amount);
            return value < 0 ? 0 : value > 255 ? 255 : value;
        }

        internal static double Luminance(int rgb)
        {
            double r = Linearize((rgb >> 16) & 0xFF);
            double g = Linearize((rgb >> 8) & 0xFF);
            double b = Linearize(rgb & 0xFF);
            return 0.2126 * r + 0.7152 * g + 0.0722 * b;
        }

        private static double Linearize(int channel)
        {
            double s = channel / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }

        internal static double Contrast(int a, int b)
        {
            double la = Luminance(a);
            double lb = Luminance(b);
            return la >= lb ? (la + 0.05) / (lb + 0.05) : (lb + 0.05) / (la + 0.05);
        }
    }

    // Scoped to the settings page. Never replace application resources or style a live splash.
    internal sealed class SettingsTheme
    {
        internal static readonly SettingsTheme Default = new SettingsTheme(SettingsColors.Fallback);
        private static SettingsTheme _cached = Default;

        internal readonly SettingsColors Colors;
        internal readonly SolidColorBrush Canvas;
        internal readonly SolidColorBrush Surface;
        internal readonly SolidColorBrush Line;
        internal readonly SolidColorBrush Ink;
        internal readonly SolidColorBrush Soft;
        internal readonly SolidColorBrush Accent;
        internal readonly SolidColorBrush AccentHover;
        internal readonly SolidColorBrush OnAccent;
        internal readonly SolidColorBrush Heart;
        internal readonly SolidColorBrush NewStyle;
        internal readonly SolidColorBrush OnNewStyle;
        private readonly SolidColorBrush Input;
        internal readonly SolidColorBrush Edge;
        internal readonly SolidColorBrush Hover;
        internal readonly SolidColorBrush Selected;
        internal readonly SolidColorBrush Focus;

        internal SettingsTheme(SettingsColors colors)
        {
            Colors = colors ?? SettingsColors.Fallback;
            Canvas = Paint(Colors.Canvas);
            Surface = Paint(Colors.Surface);
            Line = Paint(Colors.Line);
            Ink = Paint(Colors.Ink);
            Soft = Paint(Colors.Soft);
            Accent = Paint(Colors.Accent);
            AccentHover = Paint(Colors.AccentHover);
            OnAccent = Paint(Colors.OnAccent);
            Heart = Paint(Colors.Heart);
            NewStyle = Paint(Colors.NewStyle);
            OnNewStyle = Paint(Colors.OnNewStyle);
            Input = Paint(Colors.Input);
            Edge = Paint(Colors.Edge);
            Hover = Paint(Colors.Hover);
            Selected = Paint(Colors.Selected);
            Focus = Paint(Colors.Focus);
        }

        /// <summary>
        /// Reads standard Playnite Desktop theme resources (background, text, accent) and derives a matching
        /// palette, falling back to the built-in dark theme when resources are missing or unusable.
        /// </summary>
        internal static SettingsTheme Resolve(Func<string, object> findResource = null)
        {
            bool useApp = findResource == null;
            if (useApp)
            {
                var app = Application.Current;
                if (app == null) return Default;
                findResource = app.TryFindResource;
            }

            try
            {
                int? canvas = useApp ? FindHostWindowBackground(Application.Current) : null;
                if (!canvas.HasValue)
                {
                    canvas = FindBackground(findResource,
                        "WindowBackground", "WindowBackgourndBrush", "WindowBackgroundBrush",
                        "MainColorDark", "NormalBrushDark",
                        "PopupBackgroundBrush", "PopupBackgroundColor");
                }
                if (!canvas.HasValue)
                {
                    return Default;
                }

                int? ink = FindForeground(findResource, canvas.Value, 120, "TextBrush", "TextColor");
                int? soft = FindForeground(findResource, canvas.Value, 80, "TextBrushDarker", "TextColorDarker");
                int? accent = FindForeground(findResource, canvas.Value, 160, "GlyphBrush", "GlyphColor");

                var colors = SettingsColors.FromTheme(canvas, ink, soft, accent);
                if (colors.SameAs(SettingsColors.Fallback)) return Default;
                if (_cached.Colors.SameAs(colors)) return _cached;

                var theme = new SettingsTheme(colors);
                if (useApp) _cached = theme;
                return theme;
            }
            catch
            {
                return Default;
            }
        }

        private static int? FindHostWindowBackground(Application app)
        {
            if (app?.Windows == null) return null;
            Window fallbackWindow = null;
            for (int i = app.Windows.Count - 1; i >= 0; i--)
            {
                var window = app.Windows[i];
                if (window == null || !window.IsVisible) continue;
                if (window.IsActive)
                {
                    int? active = ExtractBackground(window.Background);
                    if (active.HasValue) return active;
                }
                if (fallbackWindow == null) fallbackWindow = window;
            }
            return fallbackWindow != null ? ExtractBackground(fallbackWindow.Background) : null;
        }

        private static int? ExtractBackground(object value)
        {
            if (value == null || ReferenceEquals(value, SystemColors.WindowBrush)) return null;
            if (value is Color color && color.A >= 200)
            {
                return Rgb(color);
            }
            if (value is SolidColorBrush solid && EffectiveAlpha(solid.Color.A, solid.Opacity) >= 200)
            {
                return Rgb(solid.Color);
            }
            if (value is GradientBrush gradient)
            {
                return SampleGradient(gradient, 0.65, 200);
            }
            return null;
        }

        private static int? FindBackground(Func<string, object> find, params string[] keys)
        {
            foreach (string key in keys)
            {
                int? found = ExtractBackground(find(key));
                if (found.HasValue) return found;
            }
            return null;
        }

        private static int? FindForeground(Func<string, object> find, int canvasRgb, byte minAlpha, params string[] keys)
        {
            foreach (string key in keys)
            {
                object value = find(key);
                if (value is Color color && color.A >= minAlpha)
                {
                    return color.A == 255 ? Rgb(color) : SettingsColors.BlendOver(canvasRgb, color.A, Rgb(color));
                }
                if (value is SolidColorBrush solid)
                {
                    byte alpha = EffectiveAlpha(solid.Color.A, solid.Opacity);
                    if (alpha >= minAlpha)
                    {
                        return alpha == 255 ? Rgb(solid.Color) : SettingsColors.BlendOver(canvasRgb, alpha, Rgb(solid.Color));
                    }
                }
                if (value is GradientBrush gradient)
                {
                    int? sampled = SampleGradient(gradient, 0.5, minAlpha, canvasRgb);
                    if (sampled.HasValue) return sampled;
                }
            }
            return null;
        }

        private static int? SampleGradient(GradientBrush gradient, double position, byte minAlpha, int? blendBase = null)
        {
            if (gradient.GradientStops == null || gradient.GradientStops.Count == 0)
            {
                return null;
            }

            var stops = new List<GradientStop>(gradient.GradientStops.Count);
            foreach (var stop in gradient.GradientStops)
            {
                if (EffectiveAlpha(stop.Color.A, gradient.Opacity) >= minAlpha)
                {
                    stops.Add(stop);
                }
            }
            if (stops.Count == 0) return null;

            stops.Sort((a, b) => a.Offset.CompareTo(b.Offset));
            int ColorAt(GradientStop stop)
            {
                int rgb = Rgb(stop.Color);
                byte alpha = EffectiveAlpha(stop.Color.A, gradient.Opacity);
                return blendBase.HasValue && alpha < 255 ? SettingsColors.BlendOver(blendBase.Value, alpha, rgb) : rgb;
            }

            if (position <= stops[0].Offset) return ColorAt(stops[0]);
            var last = stops[stops.Count - 1];
            if (position >= last.Offset) return ColorAt(last);

            for (int i = 1; i < stops.Count; i++)
            {
                if (position <= stops[i].Offset)
                {
                    var prev = stops[i - 1];
                    var next = stops[i];
                    double span = next.Offset - prev.Offset;
                    double t = span > 0 ? (position - prev.Offset) / span : 0;
                    return SettingsColors.Mix(ColorAt(prev), ColorAt(next), t);
                }
            }
            return ColorAt(last);
        }

        private static byte EffectiveAlpha(byte colorAlpha, double brushOpacity)
        {
            double clamped = brushOpacity < 0 ? 0 : brushOpacity > 1 ? 1 : brushOpacity;
            int value = (int)Math.Round(colorAlpha * clamped);
            return (byte)(value < 0 ? 0 : value > 255 ? 255 : value);
        }

        private static int Rgb(Color c) => (c.R << 16) | (c.G << 8) | c.B;

        internal static SolidColorBrush Paint(int rgb)
        {
            var brush = new SolidColorBrush(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
            brush.Freeze();
            return brush;
        }

        // Tiny helpers for the code-only WPF templates, all created on the settings UI thread.
        private static F Part<T>(string name, params (DependencyProperty property, object value)[] values)
        {
            var part = new F(typeof(T));
            if (typeof(T) == typeof(ToggleButton) || typeof(T) == typeof(ScrollViewer))
                part.SetValue(FrameworkElement.StyleProperty, null);
            if (name != null) part.Name = name;
            foreach (var (property, value) in values)
            {
                if (value is Binding binding) part.SetBinding(property, binding);
                else part.SetValue(property, value);
            }
            return part;
        }

        private static Binding Parent(string path, BindingMode mode = BindingMode.OneWay) =>
            new Binding(path) { RelativeSource = RelativeSource.TemplatedParent, Mode = mode };

        private static F Box(string name, Brush fill, Brush line = null, double radius = 7) =>
            Part<Border>(name, (Border.BackgroundProperty, fill), (Border.CornerRadiusProperty, new CornerRadius(radius)),
                (Border.BorderBrushProperty, line ?? Brushes.Transparent),
                (Border.BorderThicknessProperty, new Thickness(line == null ? 0 : 1)));

        private static F Glyph(string name, string symbol, Brush ink, double size) =>
            Part<TextBlock>(name, (TextBlock.TextProperty, symbol), (TextBlock.ForegroundProperty, ink),
                (TextBlock.FontFamilyProperty, new FontFamily("Segoe MDL2 Assets")), (TextBlock.FontSizeProperty, size),
                (FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));

        private static F Content() => Part<ContentPresenter>(null,
            (FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center));

        private static void When(ControlTemplate template, DependencyProperty condition, object value,
            params (string element, DependencyProperty property, object to)[] changes)
        {
            var trigger = new Trigger { Property = condition, Value = value };
            foreach (var (element, property, to) in changes)
                trigger.Setters.Add(new Setter(property, to, element));
            template.Triggers.Add(trigger);
        }

        private Style Skin<T>(ControlTemplate template, double height = 0)
        {
            var style = new Style(typeof(T));
            style.Setters.Add(new Setter(Control.TemplateProperty, template));
            style.Setters.Add(new Setter(Control.ForegroundProperty, Ink));
            style.Setters.Add(new Setter(FrameworkElement.MinHeightProperty, height));
            if (typeof(T) != typeof(TextBox) && typeof(T) != typeof(Expander))
                style.Setters.Add(new Setter(FrameworkElement.CursorProperty, Cursors.Hand));
            return style;
        }

        private void Highlight(ControlTemplate template)
        {
            When(template, UIElement.IsMouseOverProperty, true, ("Frame", Border.BorderBrushProperty, Accent));
            When(template, UIElement.IsKeyboardFocusWithinProperty, true, ("Frame", Border.BorderBrushProperty, Focus));
        }

        internal void Apply(ScrollViewer page)
        {
            var r = page.Resources;
            r[typeof(TextBlock)] = new Style(typeof(TextBlock));
            r[typeof(Button)] = ActionButton(false);
            r[typeof(ComboBox)] = Picker();
            r[typeof(ComboBoxItem)] = ListItem();
            r[typeof(TextBox)] = TextField();
            r[typeof(RadioButton)] = Option(true);
            r[typeof(CheckBox)] = Option(false);
            r[typeof(Expander)] = Disclosure();
            r[typeof(ScrollBar)] = Scroller();
            r[typeof(Slider)] = SliderStyle();
        }

        internal Style ActionButton(bool primary)
        {
            var box = Box("Frame", primary ? Accent : Hover, primary ? Brushes.Transparent : Edge, 22);
            box.SetBinding(Border.PaddingProperty, Parent("Padding"));
            var text = Content();
            text.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            box.AppendChild(text);
            var template = new ControlTemplate(typeof(Button)) { VisualTree = box };
            When(template, UIElement.IsMouseOverProperty, true,
                ("Frame", Border.BackgroundProperty, primary ? AccentHover : Edge));
            When(template, UIElement.IsKeyboardFocusedProperty, true, ("Frame", Border.BorderBrushProperty, Focus));
            When(template, ButtonBase.IsPressedProperty, true, ("Frame", UIElement.OpacityProperty, 0.75));
            When(template, UIElement.IsEnabledProperty, false, ("Frame", UIElement.OpacityProperty, 0.48));
            return Skin<Button>(template, 32);
        }

        private Style TextField()
        {
            var box = Box("Frame", Input, Edge);
            box.AppendChild(Part<ScrollViewer>("PART_ContentHost", (UIElement.FocusableProperty, false)));
            var template = new ControlTemplate(typeof(TextBox)) { VisualTree = box };
            Highlight(template);
            var style = Skin<TextBox>(template, 32);
            style.Setters.Add(new Setter(Control.PaddingProperty, new Thickness(9, 5, 9, 5)));
            style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty, VerticalAlignment.Center));
            style.Setters.Add(new Setter(TextBoxBase.CaretBrushProperty, Accent));
            style.Setters.Add(new Setter(TextBoxBase.SelectionBrushProperty, Accent));
            return style;
        }

        private Style ListItem()
        {
            var box = Box("Item", Brushes.Transparent, radius: 5);
            box.SetValue(Border.PaddingProperty, new Thickness(10, 5, 10, 5));
            box.AppendChild(Content());
            var template = new ControlTemplate(typeof(ComboBoxItem)) { VisualTree = box };
            When(template, ComboBoxItem.IsSelectedProperty, true,
                ("Item", Border.BackgroundProperty, Selected), ("Item", TextBlock.ForegroundProperty, Accent));
            When(template, ComboBoxItem.IsHighlightedProperty, true, ("Item", Border.BackgroundProperty, Hover));
            var style = Skin<ComboBoxItem>(template);
            style.Setters.Add(new Setter(Control.FontSizeProperty, 13.0));
            style.Setters.Add(new Setter(Control.FontWeightProperty, FontWeights.Normal));
            return style;
        }

        internal void ApplyGamePicker(ComboBox combo)
        {
            combo.Style = Picker();
            combo.ItemContainerStyle = ListItem();
            combo.Resources[typeof(TextBlock)] = new Style(typeof(TextBlock));
            combo.Resources[typeof(ScrollBar)] = Scroller();
            combo.FontFamily = new FontFamily("Segoe UI");
            combo.FontSize = 13;
        }

        internal Style Picker(bool heading = false)
        {
            var grid = Part<Grid>(null);
            var box = Box("Frame", heading ? Brushes.Transparent : Input, heading ? Brushes.Transparent : Edge);
            var row = Part<DockPanel>(null);
            var chevron = Glyph("Arrow", "\uE70D", heading ? Accent : Soft, heading ? 15 : 10);
            chevron.SetValue(DockPanel.DockProperty, Dock.Right);
            chevron.SetValue(FrameworkElement.MarginProperty, new Thickness(8, 0, 10, 0));
            row.AppendChild(chevron);
            row.AppendChild(Part<ContentPresenter>(null,
                (ContentPresenter.ContentProperty, Parent("SelectionBoxItem")),
                (ContentPresenter.ContentTemplateProperty, Parent("SelectionBoxItemTemplate")),
                (ContentPresenter.ContentTemplateSelectorProperty, Parent("ItemTemplateSelector")),
                (FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center),
                (FrameworkElement.MarginProperty, new Thickness(heading ? 1 : 10, 0, 0, 0)),
                (UIElement.ClipToBoundsProperty, true)));
            box.AppendChild(row);
            grid.AppendChild(box);
            grid.AppendChild(Part<ToggleButton>(null, (UIElement.FocusableProperty, false),
                (Control.TemplateProperty, new ControlTemplate(typeof(ToggleButton)) { VisualTree = Box(null, Brushes.Transparent) }),
                (ToggleButton.IsCheckedProperty, Parent("IsDropDownOpen", BindingMode.TwoWay)),
                (ButtonBase.ClickModeProperty, ClickMode.Press)));

            var popup = Part<Popup>("PART_Popup", (Popup.PlacementProperty, PlacementMode.Bottom),
                (Popup.AllowsTransparencyProperty, true), (Popup.IsOpenProperty, Parent("IsDropDownOpen", BindingMode.TwoWay)),
                (UIElement.FocusableProperty, false));
            var menu = Box(null, Surface, Edge, 9);
            menu.SetBinding(FrameworkElement.MinWidthProperty, Parent("ActualWidth"));
            menu.SetBinding(FrameworkElement.MaxHeightProperty, Parent("MaxDropDownHeight"));
            menu.SetValue(Border.PaddingProperty, new Thickness(4));
            menu.SetValue(TextBlock.FontSizeProperty, 13.0);
            menu.SetValue(TextBlock.FontWeightProperty, FontWeights.Normal);
            var scroll = Part<ScrollViewer>(null, (ScrollViewer.CanContentScrollProperty, true),
                (ScrollViewer.VerticalScrollBarVisibilityProperty, ScrollBarVisibility.Auto),
                (ScrollViewer.HorizontalScrollBarVisibilityProperty, ScrollBarVisibility.Disabled));
            scroll.AppendChild(Part<ItemsPresenter>("ItemsPresenter"));
            menu.AppendChild(scroll);
            popup.AppendChild(menu);
            grid.AppendChild(popup);
            var template = new ControlTemplate(typeof(ComboBox)) { VisualTree = grid };
            Highlight(template);
            When(template, ComboBox.IsDropDownOpenProperty, true, ("Frame", Border.BorderBrushProperty, Accent));
            var style = Skin<ComboBox>(template, heading ? 42 : 33);
            style.Setters.Add(new Setter(ComboBox.MaxDropDownHeightProperty, 310.0));
            return style;
        }

        private Style Disclosure()
        {
            var stack = Part<StackPanel>(null);
            var head = Box("Frame", Brushes.Transparent, Brushes.Transparent, 6);
            head.SetValue(Border.PaddingProperty, new Thickness(0, 3, 5, 3));
            var row = Part<DockPanel>(null);
            var arrow = Glyph("Arrow", "\uE70D", Soft, 13);
            arrow.SetValue(DockPanel.DockProperty, Dock.Right);
            row.AppendChild(arrow);
            row.AppendChild(Content());
            head.AppendChild(row);
            var toggle = new ControlTemplate(typeof(ToggleButton)) { VisualTree = head };
            When(toggle, ToggleButton.IsCheckedProperty, true, ("Arrow", TextBlock.TextProperty, "\uE70E"));
            When(toggle, UIElement.IsMouseOverProperty, true, ("Arrow", TextBlock.ForegroundProperty, Accent));
            When(toggle, UIElement.IsKeyboardFocusedProperty, true, ("Frame", Border.BorderBrushProperty, Accent));
            stack.AppendChild(Part<ToggleButton>("HeaderSite", (Control.TemplateProperty, toggle),
                (ContentControl.ContentProperty, Parent("Header")), (Control.ForegroundProperty, Ink),
                (FrameworkElement.CursorProperty, Cursors.Hand),
                (ToggleButton.IsCheckedProperty, Parent("IsExpanded", BindingMode.TwoWay))));
            stack.AppendChild(Part<ContentPresenter>("Body", (UIElement.VisibilityProperty, Visibility.Collapsed)));
            var template = new ControlTemplate(typeof(Expander)) { VisualTree = stack };
            When(template, Expander.IsExpandedProperty, true, ("Body", UIElement.VisibilityProperty, Visibility.Visible));
            return Skin<Expander>(template);
        }

        private Style Option(bool radio)
        {
            var box = Box("Frame", radio ? Input : Brushes.Transparent, radio ? Edge : Brushes.Transparent, 8);
            box.SetValue(Border.PaddingProperty, radio ? new Thickness(12, 9, 10, 9) : new Thickness(0, 3, 0, 3));
            var row = Part<DockPanel>(null);
            var shell = Box("Switch", radio ? Brushes.Transparent : Edge, Soft, 11);
            shell.SetValue(FrameworkElement.WidthProperty, radio ? 16.0 : 35.0);
            shell.SetValue(FrameworkElement.HeightProperty, radio ? 16.0 : 20.0);
            shell.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            shell.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 10, 0));
            var dot = Box("Dot", radio ? Brushes.Transparent : Ink, radius: 8);
            dot.SetValue(FrameworkElement.WidthProperty, radio ? 8.0 : 14.0);
            dot.SetValue(FrameworkElement.HeightProperty, radio ? 8.0 : 14.0);
            dot.SetValue(FrameworkElement.MarginProperty, new Thickness(2, 0, 2, 0));
            dot.SetValue(FrameworkElement.HorizontalAlignmentProperty, radio ? HorizontalAlignment.Center : HorizontalAlignment.Left);
            shell.AppendChild(dot);
            row.AppendChild(shell);
            row.AppendChild(Content());
            box.AppendChild(row);
            var template = new ControlTemplate(radio ? typeof(RadioButton) : typeof(CheckBox)) { VisualTree = box };
            if (radio)
                When(template, ToggleButton.IsCheckedProperty, true, ("Frame", Border.BackgroundProperty, Selected),
                    ("Frame", Border.BorderBrushProperty, Accent), ("Switch", Border.BorderBrushProperty, Accent),
                    ("Dot", Border.BackgroundProperty, Accent));
            else
                When(template, ToggleButton.IsCheckedProperty, true, ("Switch", Border.BackgroundProperty, Accent),
                    ("Switch", Border.BorderBrushProperty, Accent), ("Dot", Border.BackgroundProperty, OnAccent),
                    ("Dot", FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Right));
            When(template, UIElement.IsMouseOverProperty, true, ("Switch", Border.BorderBrushProperty, Focus));
            When(template, UIElement.IsKeyboardFocusedProperty, true, ("Frame", Border.BorderBrushProperty, Focus));
            return radio ? Skin<RadioButton>(template) : Skin<CheckBox>(template);
        }

        private static RepeatButton Segment(Brush fill, ICommand command, bool slider = false)
        {
            var face = Box(null, fill, radius: 2);
            if (slider)
            {
                face.SetValue(FrameworkElement.HeightProperty, 4.0);
                face.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            }
            var area = Box(null, Brushes.Transparent);
            area.AppendChild(face);
            return new RepeatButton
            {
                Style = null, Focusable = false, Command = command,
                Template = new ControlTemplate(typeof(RepeatButton)) { VisualTree = area }
            };
        }

        private Thumb Handle(bool slider)
        {
            var face = Box("Face", slider ? Accent : Edge, radius: 9);
            if (slider)
            {
                face.SetValue(FrameworkElement.WidthProperty, 15.0);
                face.SetValue(FrameworkElement.HeightProperty, 15.0);
            }
            else
            {
                face.SetValue(FrameworkElement.WidthProperty, 6.0);
                face.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
                face.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 2, 0, 2));
            }
            var t = new ControlTemplate(typeof(Thumb)) { VisualTree = face };
            When(t, UIElement.IsMouseOverProperty, true, ("Face", Border.BackgroundProperty, slider ? AccentHover : Soft));
            return new Thumb { Style = null, Template = t, MinHeight = 16, MinWidth = 8 };
        }

        // Track automatically binds range and position to its templated parent.
        public sealed class VerticalTrack : Track
        {
            internal static readonly DependencyProperty ThemeProperty = DependencyProperty.Register(
                "Theme", typeof(SettingsTheme), typeof(VerticalTrack),
                new PropertyMetadata(null, (d, e) => ((VerticalTrack)d).ApplyTheme(e.NewValue as SettingsTheme)));

            public VerticalTrack()
            {
                Orientation = Orientation.Vertical;
                IsDirectionReversed = true;
            }

            protected override void OnInitialized(EventArgs e)
            {
                base.OnInitialized(e);
                if (Thumb == null) ApplyTheme(Default);
            }

            private void ApplyTheme(SettingsTheme theme)
            {
                if (Thumb != null) return;
                var t = theme ?? Default;
                Thumb = t.Handle(false);
                DecreaseRepeatButton = Segment(Brushes.Transparent, ScrollBar.PageUpCommand);
                IncreaseRepeatButton = Segment(Brushes.Transparent, ScrollBar.PageDownCommand);
            }
        }

        public sealed class PercentTrack : Track
        {
            internal static readonly DependencyProperty ThemeProperty = DependencyProperty.Register(
                "Theme", typeof(SettingsTheme), typeof(PercentTrack),
                new PropertyMetadata(null, (d, e) => ((PercentTrack)d).ApplyTheme(e.NewValue as SettingsTheme)));

            protected override void OnInitialized(EventArgs e)
            {
                base.OnInitialized(e);
                if (Thumb == null) ApplyTheme(Default);
            }

            private void ApplyTheme(SettingsTheme theme)
            {
                if (Thumb != null) return;
                var t = theme ?? Default;
                Thumb = t.Handle(true);
                DecreaseRepeatButton = Segment(t.Accent, Slider.DecreaseLarge, slider: true);
                IncreaseRepeatButton = Segment(t.Edge, Slider.IncreaseLarge, slider: true);
            }
        }

        internal Style Scroller()
        {
            var vertical = new ControlTemplate(typeof(ScrollBar))
            {
                VisualTree = Part<VerticalTrack>("PART_Track", (VerticalTrack.ThemeProperty, this))
            };
            var style = new Style(typeof(ScrollBar));
            var trigger = new Trigger { Property = ScrollBar.OrientationProperty, Value = Orientation.Vertical };
            trigger.Setters.Add(new Setter(Control.TemplateProperty, vertical));
            trigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, 11.0));
            style.Triggers.Add(trigger);
            return style;
        }

        private Style SliderStyle()
        {
            var frame = Box("Frame", Brushes.Transparent, Brushes.Transparent);
            frame.AppendChild(Part<PercentTrack>("PART_Track", (PercentTrack.ThemeProperty, this)));
            var template = new ControlTemplate(typeof(Slider)) { VisualTree = frame };
            When(template, UIElement.IsKeyboardFocusedProperty, true, ("Frame", Border.BorderBrushProperty, Accent));
            return Skin<Slider>(template, 22);
        }
    }
}
