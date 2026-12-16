using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using static SplashAddonPlus.StyleKit;

namespace SplashAddonPlus
{
    /// <summary>
    /// Masthead: big art in a wide rounded window and, like on a magazine cover, a huge logo right under the picture's
    /// bottom edge, on the calm field (on the sharp art it was hard to read); genre, studio and year under it, a row
    /// of facts beside it, and the cover overlapping the picture's bottom right corner.
    /// </summary>
    internal sealed class MastheadScene : FramedScene
    {
        private const double PictureBottom = 820;
        private const double LogoX = 180;
        private const double LogoY = PictureBottom + 22;
        private const double LogoWidth = 880;
        private const double LogoHeight = 168;
        private const double CardHeight = 345;

        private readonly ScaleTransform _titleScale = new ScaleTransform(0.94, 0.94);
        private readonly TranslateTransform _titleShift = new TranslateTransform(0, 30);
        private readonly Grid _title;
        private readonly TextBlock _name;
        private readonly Image _logo;
        private readonly TextBlock _meta;
        private readonly StackPanel _facts;

        public MastheadScene(SplashGameInfo info, SplashImageSources sources)
            : base(info, sources)
        {
            AddPicture(120, 40, 1680, PictureBottom - 40, 32);
            if (HasCover)
            {
                // Reaches 45 u below the picture's bottom edge.
                Card = new CoverCard(CardHeight * CoverAspect, CardHeight, 16, 30, 60, 0.45);
                Place(Card.Frame, 1820 - Card.Width, PictureBottom + 45 - CardHeight);
            }

            // The logo box starts just below the picture, so the logo never lies on the sharp art.
            var transform = new TransformGroup();
            transform.Children.Add(_titleScale);
            transform.Children.Add(_titleShift);
            _title = new Grid { Width = LogoWidth, Height = LogoHeight, Opacity = 0, RenderTransformOrigin = new Point(0, 0.5), RenderTransform = transform };
            _name = Text(Info.Name, 92, 700, Brushes.White, 1.02, 1);
            _name.VerticalAlignment = VerticalAlignment.Center;
            _name.Effect = Shadow(6, 30, 0.50);
            if (WidthOf(_name) > LogoWidth)
            {
                _name.FontSize = 52;
                _name.LineHeight = 52 * 1.02;
                _name.TextWrapping = TextWrapping.Wrap;
                _name.MaxHeight = 52 * 1.02 * 2;
            }

            _name.MaxWidth = LogoWidth;
            _title.Children.Add(_name);
            if (UseLogo)
            {
                _logo = LogoImage(HorizontalAlignment.Left, Shadow(6, 24, 0.55));
                _title.Children.Add(_logo);
            }

            Place(_title, LogoX, LogoY);

            string meta = SplashText.Join(Separator, Info.Genre, Info.Developer, Info.ReleaseYear?.ToString());
            if (meta != null)
            {
                _meta = Text(meta.ToUpper(System.Globalization.CultureInfo.CurrentCulture), 15, 600, White(0.85), 1.2, 1, Bahnschrift);
                _meta.MaxWidth = LogoWidth + 300;
                _meta.Effect = TextShadow();
                Rising(_meta, 12);
                Place(_meta, 186, LogoY + LogoHeight + 14);
            }

            // Facts beside the logo, right-aligned to the card (or the picture's edge); only as many as leave the
            // logo's box free.
            double right = Card != null ? 1820 - Card.Width - 30 : 1800;
            double room = right - (LogoX + LogoWidth + 40);
            List<Fact> facts = Facts(4, withGenre: false);
            while (facts.Count > 0)
            {
                StackPanel row = FactsRow(facts);
                row.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                if (row.DesiredSize.Width <= room)
                {
                    _facts = row;
                    break;
                }

                facts.RemoveAt(facts.Count - 1);
            }

            if (_facts != null)
            {
                Rising(_facts, 12);
                // Level with the middle of the logo box.
                Place(_facts, right - _facts.DesiredSize.Width, LogoY + (LogoHeight - _facts.DesiredSize.Height) / 2);
            }
        }

        private static StackPanel FactsRow(List<Fact> facts)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Effect = TextShadow() };
            for (int i = 0; i < facts.Count; i++)
            {
                StackPanel fact = FactColumn(facts[i], 15, 24, 8, shadow: false);
                fact.Margin = new Thickness(i == 0 ? 0 : 44, 0, 0, 0);
                row.Children.Add(fact);
            }

            return row;
        }

        private static double WidthOf(TextBlock block)
        {
            block.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            return block.DesiredSize.Width;
        }

        protected override Size LogoBox => new Size(LogoWidth, LogoHeight);

        protected override void Start()
        {
            StartFrame();
            if (Card != null)
            {
                Card.Enter(110, 0, 1.4, 0.8);
                Card.StartGloss(1.0);
            }

            Rise(_meta, 12, 1.0, 1.1);
            Rise(_facts, 12, 1.0, 1.2);
        }

        protected override void ShowLogo(BitmapSource logo)
        {
            _name.Visibility = Visibility.Collapsed;
            _logo.Source = logo;
            FitLogo(_logo, logo, LogoWidth, LogoHeight);
            ShowTitle();
        }

        protected override void ShowName()
        {
            if (_logo != null)
            {
                _logo.Visibility = Visibility.Collapsed;
            }

            ShowTitle();
        }

        /// <summary>The logo (or name) settles: up 30 u and from 94 % size, 1.5 s from 0.8 s.</summary>
        private void ShowTitle()
        {
            double delay = FromShow(0.8);
            Animate(_title, UIElement.OpacityProperty, 0, 1, 1.5, delay, ExpoOutBy(7));
            Animate(_titleShift, TranslateTransform.YProperty, 30, 0, 1.5, delay, ExpoOutBy(7));
            Animate(_titleScale, ScaleTransform.ScaleXProperty, 0.94, 1, 1.5, delay, ExpoOutBy(7));
            Animate(_titleScale, ScaleTransform.ScaleYProperty, 0.94, 1, 1.5, delay, ExpoOutBy(7));
        }

        protected override void Close()
        {
            FadeOut(_meta, 0.3);
            FadeOut(_facts, 0.3);
            Animate(_title, UIElement.OpacityProperty, null, 0, 0.5, 0, CubicIn);
            Animate(_titleShift, TranslateTransform.YProperty, null, 20, 0.5, 0, CubicIn);
            Animate(_titleScale, ScaleTransform.ScaleXProperty, null, 0.96, 0.5, 0, CubicIn);
            Animate(_titleScale, ScaleTransform.ScaleYProperty, null, 0.96, 0.5, 0, CubicIn);
            Card?.Leave(110, 0, 0.55);
            CloseFrame();
        }
    }
}
