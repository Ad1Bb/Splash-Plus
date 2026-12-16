using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace SplashAddonPlus
{
    // Frozen vector gradients need no game files, bitmap cache or live blur effects.
    internal static class GalleryArtwork
    {
        private static readonly int[][] Palettes =
        {
            new[] { 0x5137DC, 0xEE447C, 0xFFAB67, 0x32DEDC },
            new[] { 0x183AAA, 0x079EAF, 0x77FCD8, 0xB55BFF },
            new[] { 0x572BBC, 0xAB44D8, 0xFF9BC2, 0x3288FF },
            new[] { 0xAA2655, 0xFF5F49, 0xFFCA72, 0x8048ED },
            new[] { 0x17599D, 0x5854F2, 0x85DDFF, 0xFB6597 },
            new[] { 0x11615E, 0x3BB998, 0xDFE988, 0x2975E6 }
        };

        private static readonly ImageSource PortalOverlay = BuildPortalOverlay();

        private static ImageSource BuildPortalOverlay()
        {
            var bounds = new Rect(0, 0, 352, 198);
            var drawing = new DrawingGroup();
            using (var dc = drawing.Open())
            {
                dc.PushClip(new RectangleGeometry(bounds));

                // Subtle vertical readability scrim over the unified aurora.
                var scrim = new LinearGradientBrush(
                    Color.FromArgb(20, 10, 10, 20),
                    Color.FromArgb(82, 10, 10, 20),
                    new Point(0.5, 0),
                    new Point(0.5, 1));
                scrim.Freeze();
                dc.DrawRectangle(scrim, null, bounds);

                // Top mini-header: 2x2 gallery grid icon + title pill on the left; picker + shuffle dot on the right.
                var iconInk = AlphaWhite(0xE8);
                dc.DrawRoundedRectangle(iconInk, null, new Rect(18, 15, 4.2, 4.2), 1, 1);
                dc.DrawRoundedRectangle(iconInk, null, new Rect(23.8, 15, 4.2, 4.2), 1, 1);
                dc.DrawRoundedRectangle(iconInk, null, new Rect(18, 20.8, 4.2, 4.2), 1, 1);
                dc.DrawRoundedRectangle(iconInk, null, new Rect(23.8, 20.8, 4.2, 4.2), 1, 1);
                dc.DrawRoundedRectangle(AlphaWhite(0xCC), null, new Rect(34, 17, 58, 6), 3, 3);

                var pillFill = AlphaWhite(0x26);
                var pillPen = Stroke(AlphaWhite(0x44), 1);
                dc.DrawRoundedRectangle(pillFill, pillPen, new Rect(266, 15, 54, 10), 5, 5);
                dc.DrawEllipse(pillFill, pillPen, new Point(329, 20), 5, 5);

                // Middle hero card.
                dc.DrawRoundedRectangle(Paint(0x0A0B14, 0x34), Stroke(AlphaWhite(0x48), 1), new Rect(18, 34, 316, 68), 7, 7);
                // Clear glass preview window letting the aurora shine through + minimal splash wireframe.
                dc.DrawRoundedRectangle(AlphaWhite(0x10), Stroke(AlphaWhite(0x66), 1), new Rect(25, 41, 118, 54), 5, 5);
                dc.DrawRoundedRectangle(AlphaWhite(0x40), Stroke(AlphaWhite(0x68), 0.8), new Rect(33, 68, 14, 20), 2, 2);
                dc.DrawRoundedRectangle(AlphaWhite(0x90), null, new Rect(53, 81, 38, 5), 2.5, 2.5);

                // Hero right details + 2 button pills.
                dc.DrawRoundedRectangle(AlphaWhite(0x80), null, new Rect(155, 44, 42, 4), 2, 2);
                dc.DrawRoundedRectangle(AlphaWhite(0xEB), null, new Rect(155, 52, 86, 8), 4, 4);
                dc.DrawRoundedRectangle(AlphaWhite(0x66), null, new Rect(155, 64, 114, 4), 2, 2);
                dc.DrawRoundedRectangle(AlphaWhite(0xEB), null, new Rect(155, 76, 52, 13), 6.5, 6.5);
                dc.DrawRoundedRectangle(AlphaWhite(0x2E), Stroke(AlphaWhite(0x58), 1), new Rect(213, 76, 42, 13), 6.5, 6.5);

                // Bottom row of 4 clean glass tiles sharing the unified aurora underneath.
                var tileFill = Paint(0x0A0B14, 0x30);
                var tilePen = Stroke(AlphaWhite(0x40), 1);
                var windowFill = AlphaWhite(0x10);
                var captionFill = AlphaWhite(0xB8);
                double[] captionWidths = { 42, 46, 36, 40 };
                for (int i = 0; i < 4; i++)
                {
                    double x = 18 + i * 81;
                    dc.DrawRoundedRectangle(tileFill, tilePen, new Rect(x, 110, 73, 72), 6, 6);
                    dc.DrawRoundedRectangle(windowFill, null, new Rect(x + 4, 114, 65, 46), 4, 4);
                    dc.DrawRoundedRectangle(captionFill, null, new Rect(x + 5, 167, captionWidths[i], 4.5), 2.25, 2.25);

                    if (i == 0)
                    {
                        dc.DrawRoundedRectangle(Paint(0x80F0C4), null, new Rect(x + 8, 118, 16, 6), 2.5, 2.5);
                    }
                    else if (i == 2)
                    {
                        dc.DrawEllipse(Paint(0xFF6986), null, new Point(x + 62, 121), 3, 3);
                    }
                }

                dc.Pop();
            }
            var image = new DrawingImage(drawing);
            image.Freeze();
            return image;
        }

        internal static Border CreatePortal(SettingsTheme theme, ComboBox picker)
        {
            var palette = theme ?? SettingsTheme.Default;
            var hoverScale = new ScaleTransform(1, 1);
            var portal = new Border
            {
                Width = 352,
                Height = 198,
                CornerRadius = new CornerRadius(10),
                BorderBrush = palette.Line,
                BorderThickness = new Thickness(1),
                Background = Paint(0x0E0E19),
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = hoverScale
            };

            var clip = new RectangleGeometry(new Rect(0, 0, 352, 198), 9, 9);
            clip.Freeze();
            var scene = new Canvas
            {
                Width = 352,
                Height = 198,
                IsHitTestVisible = false,
                Clip = clip
            };

            // 1) One unified breathing aurora behind the entire gallery frame.
            var blob0Move = new TranslateTransform();
            var blob0 = new Ellipse { Width = 340, Height = 250, RenderTransform = blob0Move };
            Canvas.SetLeft(blob0, -80);
            Canvas.SetTop(blob0, -30);

            var blob1Move = new TranslateTransform();
            var blob1 = new Ellipse { Width = 280, Height = 220, RenderTransform = blob1Move };
            Canvas.SetLeft(blob1, 120);
            Canvas.SetTop(blob1, 15);

            var blob2 = new Ellipse { Width = 220, Height = 160 };
            Canvas.SetLeft(blob2, 80);
            Canvas.SetTop(blob2, -30);

            scene.Children.Add(blob0);
            scene.Children.Add(blob1);
            scene.Children.Add(blob2);

            void ApplyPalette()
            {
                int index = picker != null && picker.SelectedValue is SplashStyle style ? (int)style : 0;
                var colors = Palettes[Math.Abs(index) % Palettes.Length];
                blob0.Fill = GlowBrush(colors[0], 235);
                blob1.Fill = GlowBrush(colors[1], 235);
                blob2.Fill = GlowBrush(colors[3], 235);
            }
            ApplyPalette();
            if (picker != null)
            {
                picker.SelectionChanged += (s, e) => ApplyPalette();
            }

            // 2) Static frozen frosted gallery UI overlay ON TOP of the aurora (zero layout cost).
            scene.Children.Add(new Image
            {
                Width = 352,
                Height = 198,
                Source = PortalOverlay
            });

            // 3) Animated selection frame stepping gently across the 4 tiles.
            var selectorMove = new TranslateTransform();
            var selector = new Border
            {
                Width = 73,
                Height = 72,
                CornerRadius = new CornerRadius(6),
                BorderBrush = AlphaWhite(0xF2),
                BorderThickness = new Thickness(1.8),
                Background = AlphaWhite(0x16),
                RenderTransform = selectorMove,
                Child = new TextBlock
                {
                    Text = "\uE73E",
                    FontFamily = new FontFamily("Segoe MDL2 Assets"),
                    FontSize = 8.5,
                    Foreground = AlphaWhite(0xF2),
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Margin = new Thickness(0, 0, 5, 4)
                }
            };
            Canvas.SetLeft(selector, 18);
            Canvas.SetTop(selector, 110);
            scene.Children.Add(selector);

            portal.Child = scene;

            // Hover feedback & single lightweight DispatcherTimer (stops cleanly when hidden, zero Storyboard/milcore overhead).
            var hoverEase = new CubicEase { EasingMode = EasingMode.EaseOut };
            hoverEase.Freeze();
            portal.MouseEnter += (s, e) =>
            {
                portal.BorderBrush = palette.Accent;
                if (SystemParameters.ClientAreaAnimation)
                {
                    var grow = new DoubleAnimation(1.028, TimeSpan.FromMilliseconds(160)) { EasingFunction = hoverEase };
                    hoverScale.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
                    hoverScale.BeginAnimation(ScaleTransform.ScaleYProperty, grow);
                }
            };
            portal.MouseLeave += (s, e) =>
            {
                portal.BorderBrush = palette.Line;
                if (SystemParameters.ClientAreaAnimation)
                {
                    var restore = new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(160)) { EasingFunction = hoverEase };
                    hoverScale.BeginAnimation(ScaleTransform.ScaleXProperty, restore);
                    hoverScale.BeginAnimation(ScaleTransform.ScaleYProperty, restore);
                }
                else
                {
                    hoverScale.ScaleX = hoverScale.ScaleY = 1.0;
                }
            };

            var clock = new Stopwatch();
            var timer = new DispatcherTimer(DispatcherPriority.Background)
            {
                Interval = TimeSpan.FromMilliseconds(33)
            };
            timer.Tick += (s, e) =>
            {
                double t = clock.Elapsed.TotalSeconds;
                blob0Move.X = 2.0 + 34.0 * Math.Sin(t * 1.15);
                blob1Move.Y = 24.0 * Math.Cos(t * 1.02);
                blob2.Opacity = 0.675 + 0.325 * Math.Sin(t * 1.5);

                double cycle = t % 8.8;
                int slot = (int)(cycle / 2.2);
                if (slot > 3) slot = 3;
                double local = cycle - slot * 2.2;
                double fromX = slot * 81.0;
                if (local <= 1.8)
                {
                    selectorMove.X = fromX;
                }
                else
                {
                    double u = Math.Min(1.0, (local - 1.8) / 0.4);
                    double ease = u * u * (3.0 - 2.0 * u);
                    double toX = ((slot + 1) % 4) * 81.0;
                    selectorMove.X = fromX + (toX - fromX) * ease;
                }
            };

            void StartAnimations()
            {
                if (timer.IsEnabled || !portal.IsLoaded || !portal.IsVisible || !SystemParameters.ClientAreaAnimation)
                {
                    return;
                }
                clock.Start();
                timer.Start();
            }

            void StopAnimations()
            {
                if (!timer.IsEnabled)
                {
                    return;
                }
                timer.Stop();
                clock.Stop();
            }

            portal.Loaded += (s, e) => StartAnimations();
            portal.Unloaded += (s, e) => StopAnimations();
            portal.IsVisibleChanged += (s, e) =>
            {
                if (portal.IsVisible) StartAnimations();
                else StopAnimations();
            };

            return portal;
        }

        private static Pen Stroke(Brush brush, double thickness)
        {
            var pen = new Pen(brush, thickness);
            pen.Freeze();
            return pen;
        }

        private static RadialGradientBrush GlowBrush(int rgb, byte alpha)
        {
            Color Tint(byte a) => Color.FromArgb(a, (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
            var brush = new RadialGradientBrush
            {
                GradientStops =
                {
                    new GradientStop(Tint(alpha), 0),
                    new GradientStop(Tint((byte)(alpha * 0.70)), 0.38),
                    new GradientStop(Tint((byte)(alpha * 0.16)), 0.76),
                    new GradientStop(Tint(0), 1)
                }
            };
            brush.Freeze();
            return brush;
        }

        private static SolidColorBrush AlphaWhite(byte alpha)
        {
            var brush = new SolidColorBrush(Color.FromArgb(alpha, 255, 255, 255));
            brush.Freeze();
            return brush;
        }

        private static SolidColorBrush Paint(int rgb, byte alpha = 255)
        {
            var brush = new SolidColorBrush(Color.FromArgb(alpha, (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
            brush.Freeze();
            return brush;
        }

        internal static ImageSource Create(SplashStyle style)
        {
            int index = (int)style;
            var colors = Palettes[index % Palettes.Length];
            double shift = (index % 5 - 2) * 13;
            double tilt = (index % 3 - 1) * 12;
            var bounds = new Rect(0, 0, 352, 198);
            var drawing = new DrawingGroup();
            using (var dc = drawing.Open())
            {
                dc.PushClip(new RectangleGeometry(bounds));
                dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(14, 14, 25)), null, bounds);
                Glow(160, 115, 245, 180, 0, colors[0]);
                switch ((index / Palettes.Length) % 4)
                {
                    case 1:
                        Glow(62, 49, 162, 124, 14, colors[3]);
                        Glow(275, 136 + shift, 150, 100, -15, colors[1]);
                        Glow(240, 104 + shift, 70, 67, 0, colors[2]);
                        Glow(166, 164, 154, 30, 8 + tilt, colors[0]);
                        break;
                    case 2:
                        Glow(265, 50, 165, 90, 45, colors[1]);
                        Glow(164, 97, 204, 37, 28 + tilt, colors[2]);
                        Glow(94, 144, 130, 73, 32, colors[3]);
                        Glow(224 + shift, 88, 140, 35, 38 + tilt, colors[1]);
                        break;
                    case 3:
                        Glow(180, 168, 186, 168, 0, colors[1]);
                        Glow(169, 170, 144, 136, 0, colors[2]);
                        Glow(154, 194, 146, 136, 0, colors[0]);
                        Glow(64, 164 + shift, 87, 124, 24, colors[3]);
                        break;
                    default:
                        Glow(319, 160 + shift, 143, 162, 0, colors[3]);
                        Glow(86, 85 + shift, 157, 90, -28 + tilt, colors[1]);
                        Glow(133, 63 + shift, 115, 38, -27 + tilt, colors[2]);
                        Glow(185, 162, 139, 65, -38 - tilt, colors[0]);
                        Glow(252, 92 - shift, 89, 20, -48 - tilt, colors[3], 180);
                        break;
                }
                dc.Pop();

                void Glow(double x, double y, double rx, double ry, double angle, int rgb, byte alpha = 255)
                {
                    Color Tint(byte a) => Color.FromArgb(a, (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
                    var brush = new RadialGradientBrush
                    {
                        GradientStops =
                        {
                            new GradientStop(Tint(alpha), 0),
                            new GradientStop(Tint((byte)(alpha * 0.72)), 0.38),
                            new GradientStop(Tint((byte)(alpha * 0.16)), 0.76),
                            new GradientStop(Tint(0), 1)
                        }
                    };
                    dc.PushTransform(new RotateTransform(angle, x, y));
                    dc.DrawEllipse(brush, null, new Point(x, y), rx, ry);
                    dc.Pop();
                }
            }
            var image = new DrawingImage(drawing);
            image.Freeze();
            return image;
        }
    }
}
