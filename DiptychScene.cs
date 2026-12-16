using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using static SplashAddonPlus.StyleKit;

namespace SplashAddonPlus
{
    /// <summary>
    /// Diptych: three rounded windows onto one still background, like a triptych: the left panel shows its left part,
    /// the right panel its right part, and the column between them the middle, blurred, with the cover, the logo or
    /// name and facts about the game. The side panels start together in the middle and slide out to their places.
    /// Under everything lies the field of the blurred cover. The column always stands in the middle of the screen and
    /// the halves take the rest of the width; on windows narrower than 4:3 the whole layout shrinks to the width and
    /// the field fills what is left.
    /// </summary>
    internal sealed class DiptychScene : StyledScene
    {
        /// <summary>Width of the gap between the halves.</summary>
        private const double Gap = 640;

        /// <summary>Margin to the screen's edges.</summary>
        private const double Margin = 40;

        /// <summary>Space between a half and the column.</summary>
        private const double ColumnGap = 24;

        private const double Radius = 32;
        private const double PanelHeight = StageHeight - 2 * Margin;
        private const double ColumnWidth = Gap - 2 * ColumnGap;
        private const double ContentWidth = 500;

        /// <summary>Narrowest layout (4:3); narrower windows show it scaled down.</summary>
        private const double MinLayoutWidth = 1440;

        private const double FieldScale = 1.30;
        private const double FieldSigma = 60;
        private const double FieldDim = 0.35;

        /// <summary>A little smoke in the column, so white text stays readable on bright art.</summary>
        private const double ColumnSmoke = 0.20;

        private const double LogoWidth = 500;
        private const double LogoHeight = 120;
        private const double CardHeight = 440;
        private const double FactsWidth = 420;
        private const double FactsColumnGap = 30;

        private static readonly FontFamily Icons = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");

        private readonly bool _noImages;
        private readonly ScaleTransform _breath = new ScaleTransform(1, 1);
        private readonly Image _field = CoverImage();
        private readonly Canvas _layout;
        private readonly ScaleTransform _layoutScale = new ScaleTransform(1, 1);
        private readonly TranslateTransform _layoutShift = new TranslateTransform();
        private readonly Half _left;
        private readonly Half _right;
        private readonly Grid _column;
        private readonly ScaleTransform _columnScale = new ScaleTransform(0.92, 0.92);
        private readonly Image _columnImage = CoverImage();
        private readonly ScaleTransform _columnImageScale = new ScaleTransform(1, 1);
        private readonly Grid _cardHolder;
        private readonly CoverCard _card;
        private readonly TextBlock _name;
        private readonly Image _logo;
        private readonly TextBlock _meta;
        private readonly StackPanel _facts;
        private double _layoutWidth = 1920;

        public DiptychScene(SplashGameInfo info, SplashImageSources sources)
            : base(info, sources)
        {
            _noImages = !HasCover && string.IsNullOrEmpty(Sources.Background);

            // F1 base, F2 field (the cover blurred and enlarged; a hue gradient without images), 35 % darker like the
            // other framed styles so the frame around the art stays calm. No light haze: it washed the field out.
            Stage.Children.Add(new Rectangle { Fill = AngledGradient(160, Stop(255, 0x1E, 0), Stop(255, 0x0B, 1)) });
            _field.Opacity = 0;
            _field.RenderTransform = new ScaleTransform(FieldScale, FieldScale);
            RenderOptions.SetBitmapScalingMode(_field, BitmapScalingMode.HighQuality);
            var field = new Grid { RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = _breath };
            if (_noImages)
            {
                field.Children.Add(new Rectangle { Fill = FramedScene.HueGradient() });
            }

            field.Children.Add(new Grid { CacheMode = new BitmapCache(), Children = { _field } });
            Stage.Children.Add(field);
            Stage.Children.Add(Dim(FieldDim));

            var transform = new TransformGroup();
            transform.Children.Add(_layoutScale);
            transform.Children.Add(_layoutShift);
            _layout = new Canvas
            {
                Width = _layoutWidth,
                Height = StageHeight,
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Top,
                RenderTransform = transform
            };
            Stage.Children.Add(_layout);

            // The halves start joined in the middle (one picture) and slide apart.
            _left = new Half(_noImages, Gap / 2);
            _right = new Half(_noImages, -Gap / 2);
            _layout.Children.Add(_left.Root);
            _layout.Children.Add(_right.Root);

            // The column: the same art blurred, a little smoke, the inner edge, and the details.
            _columnImage.Opacity = 0;
            _columnImage.RenderTransform = _columnImageScale;
            RenderOptions.SetBitmapScalingMode(_columnImage, BitmapScalingMode.HighQuality);
            var columnShape = new RectangleGeometry(new Rect(0, 0, ColumnWidth, PanelHeight), Radius, Radius);
            columnShape.Freeze();
            var content = new StackPanel
            {
                Width = ContentWidth,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 60, 0, 60)
            };
            _column = new Grid
            {
                Width = ColumnWidth,
                Height = PanelHeight,
                Opacity = 0,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = _columnScale,
                Children =
                {
                    SoftShadow(ColumnWidth, PanelHeight, Radius, 24, 80, 0.45),
                    SoftShadow(ColumnWidth, PanelHeight, Radius, 0, 16, 0.75),
                    new Grid
                    {
                        Clip = columnShape,
                        Children =
                        {
                            new Rectangle { Fill = White(0.08) },
                            new Canvas { Children = { _columnImage } },
                            new Rectangle { Fill = Brushes.Black, Opacity = ColumnSmoke }
                        }
                    },
                    new Border { CornerRadius = new CornerRadius(Radius), BorderThickness = new Thickness(1.5), BorderBrush = White(0.30) },
                    content
                }
            };
            Canvas.SetTop(_column, Margin);
            _layout.Children.Add(_column);

            if (HasCover)
            {
                double cardWidth = CardHeight * CoverAspect;
                _card = new CoverCard(cardWidth, CardHeight, 16, 24, 50, 0.40);
                _cardHolder = new Grid { Width = cardWidth, Height = CardHeight, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 40), Children = { _card.Frame } };
                content.Children.Add(_cardHolder);
            }

            var title = new Grid { MinHeight = UseLogo ? LogoHeight : 0 };
            _name = Text(Info.Name, 42, 600, Brushes.White, 1.1, 3);
            FitText(_name, ContentWidth, 42, 3, 32, 3, 1.1);
            _name.TextAlignment = TextAlignment.Center;
            _name.HorizontalAlignment = HorizontalAlignment.Center;
            _name.Effect = TextShadow();
            title.Children.Add(_name);
            if (UseLogo)
            {
                _logo = new Image { Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Effect = Shadow(3, 14, 0.45) };
                RenderOptions.SetBitmapScalingMode(_logo, BitmapScalingMode.HighQuality);
                title.Children.Add(_logo);
            }

            content.Children.Add(title);

            // Developer · genre: the release date is already among the facts, so the year is not repeated here.
            string meta = SplashText.Join(Separator, Info.Developer, Info.Genre);
            if (meta != null)
            {
                _meta = Text(meta, 19, 350, White(0.88));
                _meta.HorizontalAlignment = HorizontalAlignment.Center;
                _meta.MaxWidth = ContentWidth;
                _meta.Margin = new Thickness(0, 14, 0, 0);
                _meta.Effect = TextShadow();
                content.Children.Add(_meta);
            }

            _facts = FactGrid();
            if (_facts != null)
            {
                content.Children.Add(_facts);
            }

            foreach (FrameworkElement element in new FrameworkElement[] { _cardHolder, _name, _meta, _facts, _logo })
            {
                if (element != null)
                {
                    element.Opacity = 0;
                    element.RenderTransform = new TranslateTransform(0, 14);
                }
            }

            Layout(_layoutWidth);
        }

        private static System.Windows.Media.Effects.Effect TextShadow() => Shadow(2, 16, 0.45);

        /// <summary>
        /// Up to four facts about the game itself (never about the player), filled row by row: release date, platform,
        /// library, critics' score, then the publisher (when it differs from the developer) in place of a missing one.
        /// An icon over each value, no words.
        /// </summary>
        private StackPanel FactGrid()
        {
            var facts = new[]
            {
                ("", SplashText.Date(Info.ReleaseYear, Info.ReleaseMonth, Info.ReleaseDay, Loc.Language)),
                ("", Info.Platform),
                ("", Info.Library),
                ("", Info.CriticScore?.ToString(CultureInfo.InvariantCulture)),
                // The publisher only when it is not the developer already shown above.
                ("", string.Equals(Info.Publisher, Info.Developer, StringComparison.OrdinalIgnoreCase) ? null : Info.Publisher)
            }.Where(f => !string.IsNullOrWhiteSpace(f.Item2)).Take(4).ToList();
            if (facts.Count == 0)
            {
                return null;
            }

            double cellWidth = (FactsWidth - FactsColumnGap) / 2;
            var grid = new Grid { Width = FactsWidth, HorizontalAlignment = HorizontalAlignment.Center };
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(cellWidth) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(FactsColumnGap) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(cellWidth) });
            for (int i = 0; i < facts.Count; i++)
            {
                if (i % 2 == 0)
                {
                    grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                }

                var icon = new TextBlock { Text = facts[i].Item1, FontFamily = Icons, FontSize = 15, Foreground = White(0.72), HorizontalAlignment = HorizontalAlignment.Center };
                TextBlock value = Text(facts[i].Item2, 26, 300, Brushes.White);
                value.HorizontalAlignment = HorizontalAlignment.Center;
                value.MaxWidth = cellWidth;
                value.Margin = new Thickness(0, 8, 0, 0);
                value.Effect = TextShadow();

                // A single last fact sits in the middle rather than alone on the left.
                bool alone = i == facts.Count - 1 && i % 2 == 0;
                var cell = new StackPanel { Margin = new Thickness(0, i >= 2 ? 22 : 0, 0, 0), Children = { icon, value } };
                if (alone)
                {
                    value.MaxWidth = FactsWidth;
                    Grid.SetColumnSpan(cell, 3);
                }

                Grid.SetRow(cell, i / 2);
                Grid.SetColumn(cell, alone ? 0 : (i % 2) * 2);
                grid.Children.Add(cell);
            }

            return new StackPanel
            {
                Margin = new Thickness(0, 34, 0, 0),
                Children = { new Rectangle { Width = FactsWidth, Height = 1, Fill = White(0.30), Margin = new Thickness(0, 0, 0, 24) }, grid }
            };
        }

        protected override void OnStageWidth(double width)
        {
            double layoutWidth = Math.Max(width, MinLayoutWidth);
            double scale = width / layoutWidth;
            _layoutScale.ScaleX = scale;
            _layoutScale.ScaleY = scale;
            _layoutShift.Y = (StageHeight - StageHeight * scale) / 2;
            Layout(layoutWidth);
        }

        /// <summary>Places the halves and the column for a layout this wide: the column in the middle, the halves around it.</summary>
        private void Layout(double width)
        {
            _layoutWidth = width;
            _layout.Width = width;
            double halfWidth = width / 2 - Gap / 2 - Margin;

            // The art lies over the whole layout and the panels are windows onto it: the left one shows its left part,
            // the column the middle (blurred), the right one the right part.
            _left.Place(Margin, halfWidth, width);
            _right.Place(width / 2 + Gap / 2, halfWidth, width);

            double columnLeft = width / 2 - Gap / 2 + ColumnGap;
            Canvas.SetLeft(_column, columnLeft);
            _columnImage.Width = width;
            _columnImage.Height = StageHeight;
            Canvas.SetLeft(_columnImage, -columnLeft);
            Canvas.SetTop(_columnImage, -Margin);
        }

        protected override void Start()
        {
            foreach (Half half in new[] { _left, _right })
            {
                half.Enter();
            }

            Animate(_column, UIElement.OpacityProperty, 0, 1, 1.3, 0.6, ExpoOutBy(7));
            Animate(_columnScale, ScaleTransform.ScaleXProperty, 0.92, 1, 1.3, 0.6, ExpoOutBy(7));
            Animate(_columnScale, ScaleTransform.ScaleYProperty, 0.92, 1, 1.3, 0.6, ExpoOutBy(7));
            Animate(_breath, ScaleTransform.ScaleXProperty, 1, 1.06, 24, 0, SineInOut);
            Animate(_breath, ScaleTransform.ScaleYProperty, 1, 1.06, 24, 0, SineInOut);
            if (_card != null)
            {
                Rise(_cardHolder, 0.85);
                _card.StartGloss(0.9);
            }

            WaitForLogo();
        }

        protected override void ShowLogo(BitmapSource logo)
        {
            _name.Visibility = Visibility.Collapsed;
            _logo.Source = logo;
            FitLogo(_logo, logo, LogoWidth, LogoHeight);
            Rise(_logo, FromShow(1.0));
            RevealText(withName: false);
        }

        protected override void ShowName()
        {
            if (_logo != null)
            {
                _logo.Visibility = Visibility.Collapsed;
            }

            RevealText(withName: true);
        }

        /// <summary>The name, meta and facts rise in turn after the card, 0.11 s apart from 0.85 s.</summary>
        private void RevealText(bool withName)
        {
            int index = _card != null ? 1 : 0;
            foreach (FrameworkElement element in new FrameworkElement[] { withName ? _name : null, _meta, _facts })
            {
                if (element != null)
                {
                    Rise(element, FromShow(0.85 + 0.11 * index++));
                }
            }
        }

        /// <summary>Opacity 0 → 1 and up 14 u, 1.1 s, CubicEase Out.</summary>
        private static void Rise(FrameworkElement element, double delay)
        {
            Animate(element, UIElement.OpacityProperty, 0, 1, 1.1, delay, CubicOut);
            Animate(element.RenderTransform, TranslateTransform.YProperty, 14, 0, 1.1, delay, CubicOut);
        }

        protected override void Close()
        {
            Animate(_column, UIElement.OpacityProperty, null, 0, 0.45, 0, CubicIn);
            Animate(_columnScale, ScaleTransform.ScaleXProperty, null, 0.94, 0.45, 0, CubicIn);
            Animate(_columnScale, ScaleTransform.ScaleYProperty, null, 0.94, 0.45, 0, CubicIn);
            foreach (Half half in new[] { _left, _right })
            {
                half.Leave();
            }
        }

        public override void LoadImagesAsync(SplashImageSources sources, MonitorArea screen)
        {
            ScreenPixels(screen, out int width, out int height);
            Size card = _card == null ? Size.Empty : new Size(_card.Width, _card.Height);
            bool useLogo = UseLogo;

            LoadInBackground(() =>
            {
                var loaded = new Images
                {
                    BackgroundSmall = ImageLoader.Load(Sources.Background, 480, 0, cover: false),
                    CoverSmall = ImageLoader.Load(Sources.Cover, 480, 0, cover: false)
                };
                if (loaded.BackgroundSmall != null)
                {
                    loaded.Background = ImageLoader.Load(Sources.Background, width, height, cover: true);
                }

                if (!card.IsEmpty)
                {
                    loaded.Card = ImageLoader.Load(Sources.Cover, UnitsToPixels(card.Width, height), UnitsToPixels(card.Height, height), cover: true);
                }

                if (useLogo)
                {
                    loaded.Logo = ImageLoader.Load(Sources.Logo, UnitsToPixels(LogoWidth, height), UnitsToPixels(LogoHeight, height), cover: false);
                }

                return loaded;
            }, loaded => Arrived(loaded ?? new Images(), useLogo));
        }

        private void Arrived(Images loaded, bool useLogo)
        {
            BitmapSource fieldSource = loaded.CoverSmall ?? loaded.BackgroundSmall;
            if (fieldSource != null)
            {
                _field.Source = BlurCovering(fieldSource, FieldSigma);
                FadeIn(_field, 0.9);
            }

            // The halves: the background as it is; without one the cover, enlarged and lightly blurred.
            BitmapSource halves = loaded.Background ?? loaded.BackgroundSmall;
            double halvesScale = 1;
            if (halves == null && loaded.CoverSmall != null)
            {
                halves = BlurOverLayout(loaded.CoverSmall, 14);
                halvesScale = 1.15;
            }

            if (halves != null)
            {
                _left.SetImage(halves, halvesScale);
                _right.SetImage(halves, halvesScale);
            }

            // The column: the middle of the same art, blurred 30 u (the cover 42 u when it stands in), laid exactly like
            // in the halves so the three parts line up.
            bool fromCover = loaded.BackgroundSmall == null;
            BitmapSource columnSource = fromCover ? loaded.CoverSmall : loaded.BackgroundSmall;
            if (columnSource != null)
            {
                double scale = fromCover ? 1.15 : 1;
                _columnImageScale.ScaleX = scale;
                _columnImageScale.ScaleY = scale;
                _columnImage.Source = BlurOverLayout(columnSource, fromCover ? 42 : 30);
                FadeIn(_columnImage, 0.9, 0, SineOut);
            }

            if (_card != null && loaded.Card != null)
            {
                _card.SetImage(loaded.Card);
            }

            if (useLogo)
            {
                LogoLoaded(loaded.Logo);
            }
        }

        /// <summary>A blur of σ units as seen when the image fills the whole layout.</summary>
        private BitmapSource BlurOverLayout(BitmapSource image, double sigma)
        {
            double shownHeight = Math.Max(StageHeight, _layoutWidth * image.PixelHeight / Math.Max(1, image.PixelWidth));
            return Blur(image, SigmaToRadius(sigma) / shownHeight);
        }

        /// <summary>
        /// One half: a rounded window onto the art, which lies over the whole layout and stays put while the window moves
        /// (its contents move the opposite way), so the halves open like shutters over one still picture.
        /// </summary>
        private sealed class Half
        {
            private readonly double _joined;
            private readonly TranslateTransform _move;
            private readonly TranslateTransform _counter;
            private readonly Grid _shadows = new Grid();
            private readonly Grid _clipped;
            private readonly Image _image = new Image { Stretch = Stretch.UniformToFill, Opacity = 0, RenderTransformOrigin = new Point(0.5, 0.5) };
            private readonly ScaleTransform _base = new ScaleTransform(1, 1);
            private readonly ScaleTransform _zoom = new ScaleTransform(1.10, 1.10);
            private readonly Rectangle _gradient;

            /// <param name="joined">Shift that brings this half to the middle, where the two make one picture.</param>
            public Half(bool noImages, double joined)
            {
                _joined = joined;
                _move = new TranslateTransform(joined, 0);
                _counter = new TranslateTransform(-joined, 0);
                var transform = new TransformGroup();
                transform.Children.Add(_base);
                transform.Children.Add(_zoom);
                _image.RenderTransform = transform;
                RenderOptions.SetBitmapScalingMode(_image, BitmapScalingMode.HighQuality);
                var art = new Canvas { RenderTransform = _counter };
                if (noImages)
                {
                    _gradient = new Rectangle { Fill = FramedScene.HueGradient() };
                    art.Children.Add(_gradient);
                }

                art.Children.Add(_image);
                _clipped = new Grid { Children = { new Rectangle { Fill = White(0.08) }, art } };
                Root = new Grid
                {
                    Height = PanelHeight,
                    Opacity = 0,
                    RenderTransform = _move,
                    Children =
                    {
                        _shadows,
                        _clipped,
                        new Border { CornerRadius = new CornerRadius(Radius), BorderThickness = new Thickness(1.5), BorderBrush = White(0.30) }
                    }
                };
                Canvas.SetTop(Root, Margin);
            }

            public Grid Root { get; }

            /// <summary>
            /// Puts the half at <paramref name="x"/>, <paramref name="width"/> wide, with the art (as large as the layout)
            /// where it lies on the layout, so the half shows its own part of it.
            /// </summary>
            public void Place(double x, double width, double layoutWidth)
            {
                double artX = -x;
                width = Math.Max(1, width);
                Canvas.SetLeft(Root, x);
                Root.Width = width;
                _clipped.Clip = new RectangleGeometry(new Rect(0, 0, width, PanelHeight), Radius, Radius);

                // A tight, almost black shadow right around the panel and a wider soft one under it, as in the framed styles.
                _shadows.Children.Clear();
                _shadows.Children.Add(SoftShadow(width, PanelHeight, Radius, 24, 80, 0.55));
                _shadows.Children.Add(SoftShadow(width, PanelHeight, Radius, 0, 16, 0.90));
                foreach (FrameworkElement art in new FrameworkElement[] { _image, _gradient })
                {
                    if (art != null)
                    {
                        art.Width = layoutWidth;
                        art.Height = StageHeight;
                        Canvas.SetLeft(art, artX);
                        Canvas.SetTop(art, -Margin);
                    }
                }
            }

            public void SetImage(BitmapSource image, double scale)
            {
                _base.ScaleX = scale;
                _base.ScaleY = scale;
                _image.Source = image;
                FadeIn(_image, 0.7, 0, SineOut);
            }

            /// <summary>
            /// One smooth slide apart from the middle while the picture stays still (it settles from 1.10 to 1 around the
            /// layout's center, the same in both halves).
            /// </summary>
            public void Enter()
            {
                Animate(_move, TranslateTransform.XProperty, _joined, 0, 1.8, 0.25, ExpoOutBy(7));
                Animate(_counter, TranslateTransform.XProperty, -_joined, 0, 1.8, 0.25, ExpoOutBy(7));
                Animate(Root, UIElement.OpacityProperty, 0, 1, 0.5, 0.25, SineOut);
                Animate(_zoom, ScaleTransform.ScaleXProperty, 1.10, 1, 2.4, 0.25, QuintOut);
                Animate(_zoom, ScaleTransform.ScaleYProperty, 1.10, 1, 2.4, 0.25, QuintOut);
            }

            /// <summary>Slides back together (0.85 s) and fades from 0.45 s.</summary>
            public void Leave()
            {
                Animate(_move, TranslateTransform.XProperty, null, _joined, 0.85, 0, CubicInOut);
                Animate(_counter, TranslateTransform.XProperty, null, -_joined, 0.85, 0, CubicInOut);
                Animate(Root, UIElement.OpacityProperty, null, 0, 0.45, 0.45, CubicIn);
            }
        }

        private sealed class Images
        {
            public BitmapSource BackgroundSmall { get; set; }
            public BitmapSource CoverSmall { get; set; }
            public BitmapSource Background { get; set; }
            public BitmapSource Card { get; set; }
            public BitmapSource Logo { get; set; }
        }
    }
}
