using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using static SplashAddonPlus.StyleKit;

namespace SplashAddonPlus
{
    /// <summary>
    /// Base of the framed styles (Inset, Wing, Masthead, Haze): the background nearly fills the screen in a
    /// rounded window, on a field made of the blurred cover. The composition is laid out on a 1920 × 1080 unit
    /// canvas: centered on wider screens; on narrower windows (a squarish Playnite window in Desktop mode) the canvas
    /// shrinks to the window's width and sits in the middle, while the field still fills everything.
    /// </summary>
    internal abstract class FramedScene : StyledScene
    {
        protected const double CompWidth = 1920;

        /// <summary>Bahnschrift (Windows 10/11), with Segoe UI where it is missing.</summary>
        protected static readonly FontFamily Bahnschrift = new FontFamily("Bahnschrift, Segoe UI");

        /// <summary>The icon font of Windows 11, with the Windows 10 one where it is missing.</summary>
        protected static readonly FontFamily Icons = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");

        private const double FieldScale = 1.30;
        private const double FieldSigma = 60;
        private const double FieldDim = 0.35;

        private readonly ScaleTransform _breath = new ScaleTransform(1, 1);
        private readonly Image _field = CoverImage();
        private readonly ScaleTransform _compScale = new ScaleTransform(1, 1);
        private readonly TranslateTransform _compShift = new TranslateTransform();
        private readonly List<FramedGlass> _glasses = new List<FramedGlass>();
        private readonly Image _picture = CoverImage();
        private readonly ScaleTransform _pictureZoom = new ScaleTransform(1.10, 1.10);
        private readonly ScaleTransform _pictureScale = new ScaleTransform(0.97, 0.97);
        private Grid _pictureWindow;
        private double _pictureRadius;

        protected FramedScene(SplashGameInfo info, SplashImageSources sources)
            : base(info, sources)
        {
            NoImages = !HasCover && string.IsNullOrEmpty(Sources.Background);

            // F1 base, F2 field (the cover blurred and enlarged; a hue gradient without images), F3 light haze.
            Stage.Children.Add(new Rectangle { Fill = AngledGradient(160, Stop(255, 0x1E, 0), Stop(255, 0x0B, 1)) });
            _field.Opacity = 0;
            _field.RenderTransform = new ScaleTransform(FieldScale, FieldScale);
            RenderOptions.SetBitmapScalingMode(_field, BitmapScalingMode.HighQuality);
            var field = new Grid { RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = _breath };
            if (NoImages)
            {
                field.Children.Add(new Rectangle { Fill = HueGradient() });
            }

            field.Children.Add(new Grid { CacheMode = new BitmapCache(), Children = { _field } });
            Stage.Children.Add(field);

            // The field 35 % darker than the cover, so the frame around the art stays calm.
            Stage.Children.Add(Dim(FieldDim));

            var transform = new TransformGroup();
            transform.Children.Add(_compScale);
            transform.Children.Add(_compShift);
            Comp = new Canvas
            {
                Width = CompWidth,
                Height = StageHeight,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                RenderTransform = transform
            };
            Stage.Children.Add(Comp);
        }

        /// <summary>The 1920 × 1080 unit canvas everything but the field is placed on.</summary>
        protected Canvas Comp { get; }

        /// <summary>Neither a background nor a cover: the field is a hue gradient and the window stays pale.</summary>
        internal bool NoImages { get; }

        /// <summary>The picture window on the canvas.</summary>
        protected Rect PictureRect { get; private set; }

        /// <summary>Inside the picture window, clipped to it, above the picture (for Haze's mist).</summary>
        protected Grid PictureInside { get; private set; }

        /// <summary>Blur of the picture seen through glass, in units (Haze uses its own).</summary>
        protected virtual double PictureCopySigma => 26;

        /// <summary>The cover card, when the style has one and the game a cover.</summary>
        protected CoverCard Card { get; set; }

        /// <summary>Size the logo is decoded at (its box).</summary>
        protected abstract Size LogoBox { get; }

        /// <summary>The background (or the cover when it is missing) in a rounded window: placeholder, shadow, inner edge.</summary>
        protected void AddPicture(double x, double y, double width, double height, double radius)
        {
            PictureRect = new Rect(x, y, width, height);
            _pictureRadius = radius;
            _picture.Opacity = 0;
            _picture.RenderTransform = _pictureZoom;
            RenderOptions.SetBitmapScalingMode(_picture, BitmapScalingMode.HighQuality);
            PictureInside = new Grid();
            var shape = new RectangleGeometry(new Rect(0, 0, width, height), radius, radius);
            shape.Freeze();
            _pictureWindow = new Grid
            {
                Width = width,
                Height = height,
                Opacity = 0,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = _pictureScale,
                Children =
                {
                    // A tight, almost black shadow right around the window, and a wider soft one under it.
                    SoftShadow(width, height, radius, 24, 80, 0.55),
                    SoftShadow(width, height, radius, 0, 16, 0.90),
                    new Grid { Clip = shape, Children = { new Rectangle { Fill = White(0.12) }, _picture, PictureInside } },
                    new Border { CornerRadius = new CornerRadius(radius), BorderThickness = new Thickness(1.5), BorderBrush = White(0.32) }
                }
            };
            Place(_pictureWindow, x, y);
        }

        /// <summary>A pane of frosted glass at (x, y) on the canvas; per-corner radii (top left, top right, bottom right, bottom left).</summary>
        protected FramedGlass AddGlass(double x, double y, double width, double height, double smoke, double tl, double tr, double br, double bl)
        {
            var glass = new FramedGlass(this, x, y, width, height, smoke, RoundedRect(width, height, tl, tr, br, bl), Math.Max(tl, bl));
            _glasses.Add(glass);
            Place(glass.Root, x, y);
            return glass;
        }

        protected void Place(UIElement element, double x, double y)
        {
            Canvas.SetLeft(element, x);
            Canvas.SetTop(element, y);
            Comp.Children.Add(element);
        }

        protected override void OnStageWidth(double width)
        {
            double scale = width >= CompWidth ? 1 : width / CompWidth;
            _compScale.ScaleX = scale;
            _compScale.ScaleY = scale;
            _compShift.X = width >= CompWidth ? (width - CompWidth) / 2 : 0;
            _compShift.Y = (StageHeight - StageHeight * scale) / 2;

            // Where the field lies in canvas units, for the copies in the glass.
            FieldInComp = new Rect(-_compShift.X / scale, -_compShift.Y / scale, width / scale, StageHeight / scale);

        }

        /// <summary>The whole stage (where the field lies) in canvas units.</summary>
        internal Rect FieldInComp { get; private set; } = new Rect(0, 0, CompWidth, StageHeight);

        internal ScaleTransform Breath => _breath;

        internal Rect Picture => PictureRect;

        internal double PictureRadius => _pictureRadius;

        /// <summary>The window and its picture come in, the field starts to breathe.</summary>
        protected void StartFrame()
        {
            Animate(_pictureWindow, UIElement.OpacityProperty, 0, 1, 1.5, 0.25, ExpoOutBy(7));
            Animate(_pictureScale, ScaleTransform.ScaleXProperty, 0.97, 1, 1.5, 0.25, ExpoOutBy(7));
            Animate(_pictureScale, ScaleTransform.ScaleYProperty, 0.97, 1, 1.5, 0.25, ExpoOutBy(7));
            Animate(_pictureZoom, ScaleTransform.ScaleXProperty, 1.10, 1, 2.4, 0.25, QuintOut);
            Animate(_pictureZoom, ScaleTransform.ScaleYProperty, 1.10, 1, 2.4, 0.25, QuintOut);
            Animate(_breath, ScaleTransform.ScaleXProperty, 1, 1.06, 24, 0, SineInOut);
            Animate(_breath, ScaleTransform.ScaleYProperty, 1, 1.06, 24, 0, SineInOut);
            WaitForLogo();
        }

        /// <summary>Closing: the window shrinks a little and fades (0.75 s from 0.2 s).</summary>
        protected void CloseFrame()
        {
            Animate(_pictureWindow, UIElement.OpacityProperty, null, 0, 0.75, 0.2, CubicInOut);
            Animate(_pictureScale, ScaleTransform.ScaleXProperty, null, 0.97, 0.75, 0.2, CubicInOut);
            Animate(_pictureScale, ScaleTransform.ScaleYProperty, null, 0.97, 0.75, 0.2, CubicInOut);
        }

        /// <summary>Called on the UI thread with the picture's blurred copy (for Haze's mist), or null.</summary>
        protected virtual void PictureCopyArrived(BitmapSource blurred)
        {
        }

        public sealed override void LoadImagesAsync(SplashImageSources sources, MonitorArea screen)
        {
            ScreenPixels(screen, out int width, out int height);
            Rect picture = PictureRect;
            Size logoBox = LogoBox;
            Size card = Card == null ? Size.Empty : new Size(Card.Width, Card.Height);
            bool useLogo = UseLogo;

            LoadInBackground(() =>
            {
                var loaded = new FramedImages
                {
                    BackgroundSmall = ImageLoader.Load(Sources.Background, 480, 0, cover: false),
                    CoverSmall = ImageLoader.Load(Sources.Cover, 480, 0, cover: false)
                };
                loaded.Picture = loaded.BackgroundSmall != null
                    ? ImageLoader.Load(Sources.Background, UnitsToPixels(picture.Width, height), UnitsToPixels(picture.Height, height), cover: true)
                    : ImageLoader.Load(Sources.Cover, UnitsToPixels(picture.Width, height), UnitsToPixels(picture.Height, height), cover: true);
                if (!card.IsEmpty)
                {
                    loaded.Card = ImageLoader.Load(Sources.Cover, UnitsToPixels(card.Width, height), UnitsToPixels(card.Height, height), cover: true);
                }

                if (useLogo)
                {
                    loaded.Logo = ImageLoader.Load(Sources.Logo, UnitsToPixels(logoBox.Width, height), UnitsToPixels(logoBox.Height, height), cover: false);
                }

                return loaded;
            }, loaded => Arrived(loaded ?? new FramedImages(), useLogo));
        }

        private void Arrived(FramedImages loaded, bool useLogo)
        {
            BitmapSource fieldSource = loaded.CoverSmall ?? loaded.BackgroundSmall;
            if (fieldSource != null)
            {
                _field.Source = BlurCovering(fieldSource, FieldSigma);
                FadeIn(_field, 0.9);
            }

            if (loaded.Picture != null)
            {
                _picture.Source = loaded.Picture;
                FadeIn(_picture, 0.7, 0, SineOut);
            }

            BitmapSource small = loaded.BackgroundSmall ?? loaded.CoverSmall;
            BitmapSource pictureCopy = small == null ? null : BlurIn(small, PictureRect.Width, PictureRect.Height, PictureCopySigma);
            if (_glasses.Count > 0 && (_field.Source != null || loaded.Picture != null))
            {
                BitmapSource scene = SceneCopy(_field.Source as BitmapSource, loaded.Picture);
                foreach (FramedGlass glass in _glasses)
                {
                    glass.SetCopy(scene);
                }
            }

            PictureCopyArrived(pictureCopy);
            if (Card != null && loaded.Card != null)
            {
                Card.SetImage(loaded.Card);
            }

            if (useLogo)
            {
                LogoLoaded(loaded.Logo);
            }
        }

        /// <summary>Margin around the canvas in the scene copy, so its blur never fades at the canvas's edges.</summary>
        internal const double CopyMargin = 120;

        internal const double CompWidthUnits = CompWidth;

        internal const double CompHeightUnits = StageHeight;

        /// <summary>
        /// What the glass sees, rendered once: the field and the art window as they lie on the canvas (plus a margin),
        /// blurred together by 26 u at half resolution. Blurring them as one picture blurs the window's edge too.
        /// </summary>
        private BitmapSource SceneCopy(BitmapSource field, BitmapSource picture)
        {
            double pixelsPerUnit = GalleryRenderer.Current == null ? 0.5 : 0.2;
            double width = CompWidth + 2 * CopyMargin;
            double height = StageHeight + 2 * CopyMargin;
            var scene = new Grid { Width = width, Height = height, ClipToBounds = true, Background = AngledGradient(160, Stop(255, 0x1E, 0), Stop(255, 0x0B, 1)) };
            if (field != null)
            {
                Rect at = FieldInComp;
                scene.Children.Add(new Image
                {
                    Source = field,
                    Stretch = Stretch.UniformToFill,
                    Width = at.Width,
                    Height = at.Height,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top,
                    Margin = new Thickness(CopyMargin + at.X, CopyMargin + at.Y, 0, 0),
                    RenderTransformOrigin = new Point(0.5, 0.5),
                    RenderTransform = new ScaleTransform(FieldScale * 1.03, FieldScale * 1.03)
                });
            }

            scene.Children.Add(Dim(FieldDim));
            var window = new Grid
            {
                Width = PictureRect.Width,
                Height = PictureRect.Height,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(CopyMargin + PictureRect.X, CopyMargin + PictureRect.Y, 0, 0),
                Clip = new RectangleGeometry(new Rect(0, 0, PictureRect.Width, PictureRect.Height), _pictureRadius, _pictureRadius),
                Children = { new Rectangle { Fill = White(0.12) } }
            };
            if (picture != null)
            {
                window.Children.Add(new Image { Source = picture, Stretch = Stretch.UniformToFill });
            }

            scene.Children.Add(window);
            var blurred = new Grid
            {
                Width = width,
                Height = height,
                Effect = new BlurEffect { Radius = SigmaToRadius(26), KernelType = KernelType.Gaussian },
                Children = { scene }
            };
            blurred.Measure(new Size(width, height));
            blurred.Arrange(new Rect(0, 0, width, height));
            blurred.UpdateLayout();
            var bitmap = new RenderTargetBitmap((int)Math.Ceiling(width * pixelsPerUnit), (int)Math.Ceiling(height * pixelsPerUnit),
                96 * pixelsPerUnit, 96 * pixelsPerUnit, PixelFormats.Pbgra32);
            bitmap.Render(blurred);
            bitmap.Freeze();
            return bitmap;
        }

        /// <summary>A blur of σ units as seen when the image fills a box of the given size (cropping allowed).</summary>
        private static BitmapSource BlurIn(BitmapSource image, double boxWidth, double boxHeight, double sigma)
        {
            double shownHeight = Math.Max(boxHeight, boxWidth * image.PixelHeight / Math.Max(1, image.PixelWidth));
            return Blur(image, SigmaToRadius(sigma) / shownHeight);
        }

        /// <summary>No images at all: 135° from hsl(190°, 55 %, 42 %) at 85 % to hsl(240°, 60 %, 30 %) at 65 %.</summary>
        internal static Brush HueGradient()
        {
            return AngledGradient(135,
                new GradientStop(Color.FromArgb(217, 0x30, 0x9B, 0xA6), 0),
                new GradientStop(Color.FromArgb(166, 0x1F, 0x1F, 0x7A), 1));
        }

        /// <summary>A rectangle with its own radius on each corner.</summary>
        internal static Geometry RoundedRect(double w, double h, double tl, double tr, double br, double bl)
        {
            var geometry = new StreamGeometry();
            using (StreamGeometryContext g = geometry.Open())
            {
                g.BeginFigure(new Point(tl, 0), true, true);
                g.LineTo(new Point(w - tr, 0), true, false);
                if (tr > 0) g.ArcTo(new Point(w, tr), new Size(tr, tr), 0, false, SweepDirection.Clockwise, true, false);
                g.LineTo(new Point(w, h - br), true, false);
                if (br > 0) g.ArcTo(new Point(w - br, h), new Size(br, br), 0, false, SweepDirection.Clockwise, true, false);
                g.LineTo(new Point(bl, h), true, false);
                if (bl > 0) g.ArcTo(new Point(0, h - bl), new Size(bl, bl), 0, false, SweepDirection.Clockwise, true, false);
                g.LineTo(new Point(0, tl), true, false);
                if (tl > 0) g.ArcTo(new Point(tl, 0), new Size(tl, tl), 0, false, SweepDirection.Clockwise, true, false);
            }

            geometry.Freeze();
            return geometry;
        }

        // ----- Text and facts -----

        /// <summary>Text shadow: 2 u down, 16 u blur, 45 %.</summary>
        protected static Effect TextShadow() => Shadow(2, 16, 0.45);

        /// <summary>Genre · Year and the like: Bahnschrift SemiBold capitals, 82 % white, with shadow; null when empty.</summary>
        protected static TextBlock Label(string text, double size)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            TextBlock block = Text(text.ToUpper(System.Globalization.CultureInfo.CurrentCulture), size, 600, White(0.82), 1.2, 1, Bahnschrift);
            block.Effect = TextShadow();
            return block;
        }

        /// <summary>The name: Segoe UI Semibold, line height 1.08, large size or the small one when it does not fit.</summary>
        protected TextBlock Name(double width, double size, int lines, double smallSize)
        {
            TextBlock block = Text(Info.Name, size, 600, Brushes.White, 1.08, lines);
            FitText(block, width, size, lines, smallSize, lines, 1.08);
            block.Effect = TextShadow();
            return block;
        }

        /// <summary>Segoe UI Semilight, 90 % white, with shadow; null when empty.</summary>
        protected static TextBlock Meta(string text, double size)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            TextBlock block = Text(text, size, 350, White(0.90));
            block.Effect = TextShadow();
            return block;
        }

        /// <summary>A logo image (sized when it arrives) with the logo shadow.</summary>
        protected static Image LogoImage(HorizontalAlignment alignment, Effect shadow = null)
        {
            var image = new Image { Stretch = Stretch.Uniform, HorizontalAlignment = alignment, VerticalAlignment = VerticalAlignment.Center, Effect = shadow ?? Shadow(3, 14, 0.45) };
            RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
            return image;
        }

        /// <summary>
        /// Facts about the game itself (not about the player: no play time, last played or completion), as values with
        /// an icon each (no words: the add-on writes no text of its own on a splash), in this order, empty ones left
        /// out: release date, platform, library, critics' score, publisher, and the genre where asked.
        /// </summary>
        protected List<Fact> Facts(int max, bool withGenre)
        {
            var all = new List<Fact>
            {
                new Fact("", SplashText.Date(Info.ReleaseYear, Info.ReleaseMonth, Info.ReleaseDay, Loc.Language)),
                new Fact("", Info.Platform),
                new Fact("", Info.Library),
                new Fact("", Info.CriticScore?.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                new Fact("", Info.Publisher)
            };
            if (withGenre)
            {
                all.Insert(4, new Fact("", Info.Genre));
            }

            return all.Where(f => !string.IsNullOrWhiteSpace(f.Value)).Take(max).ToList();
        }

        /// <summary>An icon (Fluent icon font) for a fact, in place of a written label.</summary>
        protected static TextBlock FactIcon(Fact fact, double size, double alpha)
        {
            return new TextBlock { Text = fact.Glyph, FontFamily = Icons, FontSize = size, Foreground = White(alpha), VerticalAlignment = VerticalAlignment.Center };
        }

        /// <summary>A fact as a small column: the icon over the value.</summary>
        protected static StackPanel FactColumn(Fact fact, double iconSize, double valueSize, double gap, bool shadow)
        {
            TextBlock value = Text(fact.Value, valueSize, 400, Brushes.White);
            var column = new StackPanel { Children = { FactIcon(fact, iconSize, 0.78), value } };
            column.Children[0].SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Left);
            value.Margin = new Thickness(0, gap, 0, 0);
            if (shadow)
            {
                column.Effect = TextShadow();
            }

            return column;
        }

        /// <summary>A fact as a list row: a 1 u line above, the icon on the left and the value on the right.</summary>
        protected static StackPanel FactRow(Fact fact, double width, double iconSize, double valueSize, double lineAlpha, bool shadow)
        {
            TextBlock value = Text(fact.Value, valueSize, 400, Brushes.White);
            value.HorizontalAlignment = HorizontalAlignment.Right;
            value.MaxWidth = width - iconSize - 16;
            var line = new Grid { Margin = new Thickness(0, 11, 0, 11) };
            line.Children.Add(FactIcon(fact, iconSize, 0.80));
            line.Children.Add(value);
            if (shadow)
            {
                line.Effect = TextShadow();
            }

            return new StackPanel { Width = width, Children = { new Rectangle { Height = 1, Fill = White(lineAlpha) }, line } };
        }

        // ----- Small animation helpers -----

        /// <summary>Hidden, ready to rise <paramref name="distance"/> units into place.</summary>
        protected static void Rising(FrameworkElement element, double distance)
        {
            if (element == null)
            {
                return;
            }

            element.Opacity = 0;
            element.RenderTransform = new TranslateTransform(0, distance);
        }

        /// <summary>"Rise": opacity 0 → 1 and up into place, CubicEase Out.</summary>
        protected static void Rise(FrameworkElement element, double distance, double seconds, double delay)
        {
            if (element == null)
            {
                return;
            }

            Animate(element, UIElement.OpacityProperty, 0, 1, seconds, delay, CubicOut);
            Animate(element.RenderTransform, TranslateTransform.YProperty, distance, 0, seconds, delay, CubicOut);
        }

        protected static void FadeOut(UIElement element, double seconds, double delay = 0)
        {
            if (element != null)
            {
                Animate(element, UIElement.OpacityProperty, null, 0, seconds, delay, CubicIn);
            }
        }

        /// <summary>A fact: an icon glyph and its value.</summary>
        protected sealed class Fact
        {
            public Fact(string glyph, string value)
            {
                Glyph = glyph;
                Value = value;
            }

            public string Glyph { get; }

            public string Value { get; }
        }

        private sealed class FramedImages
        {
            public BitmapSource BackgroundSmall { get; set; }
            public BitmapSource CoverSmall { get; set; }
            public BitmapSource Picture { get; set; }
            public BitmapSource Card { get; set; }
            public BitmapSource Logo { get; set; }
        }
    }

    /// <summary>
    /// Frosted glass of the framed styles: a copy of the field and of the picture, blurred again, lying exactly where
    /// they are on screen; smoke, a milky layer, a sheen and lit edges over it; a shadow below. <see cref="Shift"/>
    /// moves the pane while its copies move the opposite way, so the blurred picture stays put and only the glass slides.
    /// </summary>
    internal sealed class FramedGlass
    {
        private readonly TranslateTransform _counter = new TranslateTransform();
        private readonly Image _copy = new Image { Stretch = Stretch.Fill, Opacity = 0 };

        public FramedGlass(FramedScene scene, double x, double y, double width, double height, double smoke, Geometry shape, double shadowRadius)
        {
            Width = width;
            Height = height;

            // The frosted copy: one blurred picture of the whole scene (field and art window together, see
            // FramedScene.SceneCopy), laid exactly over the canvas, so even the window's edge is blurred under glass.
            RenderOptions.SetBitmapScalingMode(_copy, BitmapScalingMode.HighQuality);
            double margin = FramedScene.CopyMargin;
            _copy.Width = FramedScene.CompWidthUnits + 2 * margin;
            _copy.Height = FramedScene.CompHeightUnits + 2 * margin;
            Canvas.SetLeft(_copy, -margin - x);
            Canvas.SetTop(_copy, -margin - y);
            var copies = new Canvas { RenderTransform = _counter };
            if (scene.NoImages)
            {
                copies.Children.Add(new Rectangle { Fill = FramedScene.HueGradient(), Width = _copy.Width, Height = _copy.Height, Margin = new Thickness(-margin - x, -margin - y, 0, 0) });
            }

            copies.Children.Add(_copy);

            var sheen = AngledGradient(135, Gloss.White(0.12, 0), Gloss.White(0.03, 0.35), Gloss.White(0, 0.55));
            Content = new Grid { Width = width, Height = height, Clip = shape };
            Root = new Grid
            {
                Width = width,
                Height = height,
                RenderTransform = Shift,
                Children =
                {
                    SoftShadow(width, height, shadowRadius, 20, 50, 0.28),
                    new Grid
                    {
                        Clip = shape,
                        Children =
                        {
                            copies,
                            new Rectangle { Fill = new SolidColorBrush(Color.FromArgb((byte)Math.Round(smoke * 255), 0, 0, 0)) },
                            new Rectangle { Fill = White(0.05) },
                            new Rectangle { Fill = sheen },
                            new Path { Data = shape, Stroke = White(0.36), StrokeThickness = 2 },
                            new Rectangle { Height = 1.5, VerticalAlignment = VerticalAlignment.Top, Fill = White(0.48) }
                        }
                    },
                    Content
                }
            };
        }

        public Grid Root { get; }

        /// <summary>Text and cards on the glass (clipped to it).</summary>
        public Grid Content { get; }

        public double Width { get; }

        public double Height { get; }

        /// <summary>Moves the pane (its copies stay where they are on screen).</summary>
        public TranslateTransform Shift { get; } = new TranslateTransform();

        /// <summary>The blurred copy of the scene arrives.</summary>
        public void SetCopy(BitmapSource copy)
        {
            if (copy != null)
            {
                _copy.Source = copy;
                FadeIn(_copy, 0.8, 0, SineOut);
            }
        }

        /// <summary>Slides in from (dx, dy) with a fade; the copies slide the opposite way.</summary>
        public void Enter(double dx, double dy, double seconds, double delay)
        {
            Root.Opacity = 0;
            Animate(Root, UIElement.OpacityProperty, 0, 1, seconds, delay, ExpoOutBy(7));
            foreach ((DependencyProperty property, double offset) in new[] { (TranslateTransform.XProperty, dx), (TranslateTransform.YProperty, dy) })
            {
                if (offset == 0)
                {
                    continue;
                }

                Animate(Shift, property, offset, 0, seconds, delay, ExpoOutBy(7));
                Animate(_counter, property, -offset, 0, seconds, delay, ExpoOutBy(7));
            }
        }

        /// <summary>Slides out to (dx, dy) and fades, CubicEase In.</summary>
        public void Leave(double dx, double dy, double seconds, double delay = 0)
        {
            Animate(Root, UIElement.OpacityProperty, null, 0, seconds, delay, CubicIn);
            foreach ((DependencyProperty property, double offset) in new[] { (TranslateTransform.XProperty, dx), (TranslateTransform.YProperty, dy) })
            {
                if (offset == 0)
                {
                    continue;
                }

                Animate(Shift, property, null, offset, seconds, delay, CubicIn);
                Animate(_counter, property, null, -offset, seconds, delay, CubicIn);
            }
        }
    }

    /// <summary>
    /// A cover card: rounded, a pale placeholder until the image arrives, a soft shadow, and the gloss of the glossy
    /// styles (a reflection cap, a streak that drifts, lit edges).
    /// </summary>
    internal sealed class CoverCard
    {
        private readonly Image _image = CoverImage();
        private readonly Reflection _cap;
        private readonly Reflection _streak;

        public CoverCard(double width, double height, double radius, double shadowOffset, double shadowBlur, double shadowOpacity)
        {
            Width = width;
            Height = height;
            _image.Opacity = 0;
            RenderOptions.SetBitmapScalingMode(_image, BitmapScalingMode.HighQuality);
            var shape = new RectangleGeometry(new Rect(0, 0, width, height), radius, radius);
            shape.Freeze();
            _cap = Gloss.Cap(width, height, -0.20, -0.45, 1.40, 0.80, Gloss.White(0.14, 0), Gloss.White(0, 1));
            _streak = Gloss.Streaks(width, height, Gloss.White(0, 0.36), Gloss.White(0.16, 0.39), Gloss.White(0, 0.42));
            Frame = new Grid
            {
                Width = width,
                Height = height,
                RenderTransform = Move,
                Children =
                {
                    SoftShadow(width, height, radius, shadowOffset, shadowBlur, shadowOpacity),
                    new Grid
                    {
                        Clip = shape,
                        Children =
                        {
                            new Rectangle { Fill = White(0.10) },
                            _image,
                            new Canvas { Children = { _cap.Element, _streak.Element } },
                            Gloss.LitEdges(shape, 0.35, 0.10, 0)
                        }
                    }
                }
            };
        }

        public Grid Frame { get; }

        public double Width { get; }

        public double Height { get; }

        /// <summary>Moves the card (entries and exits).</summary>
        public TranslateTransform Move { get; } = new TranslateTransform();

        public void SetImage(BitmapSource image)
        {
            _image.Source = image;
            FadeIn(_image, 0.6, 0, SineOut);
        }

        /// <summary>The gloss settles from <paramref name="start"/> seconds, then the streak drifts back and forth.</summary>
        public void StartGloss(double start)
        {
            _cap.EnterFrom(-0.15, -0.10, 1.5, start);
            _streak.EnterFrom(0.30, 0, 1.8, start);
            _streak.Drift(-0.05, 0, 7, start + 1.8);
        }

        /// <summary>Comes in from (dx, dy) with a fade, ExponentialEase Out (exponent 7).</summary>
        public void Enter(double dx, double dy, double seconds, double delay)
        {
            Frame.Opacity = 0;
            Animate(Frame, UIElement.OpacityProperty, 0, 1, seconds, delay, ExpoOutBy(7));
            Animate(Move, TranslateTransform.XProperty, dx, 0, seconds, delay, ExpoOutBy(7));
            Animate(Move, TranslateTransform.YProperty, dy, 0, seconds, delay, ExpoOutBy(7));
        }

        /// <summary>Leaves to (dx, dy) with a fade, CubicEase In.</summary>
        public void Leave(double dx, double dy, double seconds)
        {
            Animate(Frame, UIElement.OpacityProperty, null, 0, seconds, 0, CubicIn);
            Animate(Move, TranslateTransform.XProperty, null, dx, seconds, 0, CubicIn);
            Animate(Move, TranslateTransform.YProperty, null, dy, seconds, 0, CubicIn);
        }
    }
}
