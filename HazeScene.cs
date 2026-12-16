using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using static SplashAddonPlus.StyleKit;

namespace SplashAddonPlus
{
    /// <summary>
    /// Haze: the art nearly fills the screen in a rounded window and its right part melts into a frosted mist, with no
    /// panel edge: the blur builds up gradually while the left two thirds stay sharp. The cover, the name and the facts
    /// stand in the mist.
    /// </summary>
    internal sealed class HazeScene : FramedScene
    {
        private const double ColumnX = 1380;
        private const double ColumnY = 148;
        private const double ColumnWidth = 360;
        private const double LogoHeight = 110;

        private readonly Grid _haze;
        private readonly TranslateTransform _hazeShift = new TranslateTransform(260, 0);
        private readonly TranslateTransform _hazeCounter = new TranslateTransform(-260, 0);
        private readonly Image _mist = CoverImage(1.08);
        private readonly StackPanel _column;
        private readonly TranslateTransform _columnShift = new TranslateTransform();
        private readonly List<FrameworkElement> _items = new List<FrameworkElement>();
        private readonly TextBlock _name;
        private readonly Image _logo;

        public HazeScene(SplashGameInfo info, SplashImageSources sources)
            : base(info, sources)
        {
            AddPicture(140, 78, 1640, 923, 34);

            // The mist: the picture blurred again, a light veil and a little smoke (for white text on bright art), all
            // faded in by a mask from 64 % to 84 % of the picture's width. The mask moves with the layer; its contents
            // move the other way, so only the mist's edge flows in from the right.
            _mist.Opacity = 0;
            RenderOptions.SetBitmapScalingMode(_mist, BitmapScalingMode.HighQuality);
            var veil = new LinearGradientBrush { StartPoint = new Point(0, 0.5), EndPoint = new Point(1, 0.5) };
            veil.GradientStops.Add(Gloss.White(0.06, 0));
            veil.GradientStops.Add(Gloss.White(0.14, 1));
            var mask = new LinearGradientBrush { StartPoint = new Point(0, 0.5), EndPoint = new Point(1, 0.5) };
            mask.GradientStops.Add(new GradientStop(Color.FromArgb(0, 0, 0, 0), 0.64));
            mask.GradientStops.Add(new GradientStop(Color.FromArgb(255, 0, 0, 0), 0.84));
            _haze = new Grid
            {
                Opacity = 0,
                OpacityMask = mask,
                RenderTransform = _hazeShift,
                Children =
                {
                    new Grid
                    {
                        RenderTransform = _hazeCounter,
                        Children =
                        {
                            NoImages ? (UIElement)new Rectangle() : _mist,
                            new Rectangle { Fill = veil },
                            new Rectangle { Fill = new SolidColorBrush(Color.FromArgb(61, 0, 0, 0)) }
                        }
                    }
                }
            };
            PictureInside.Children.Add(_haze);

            _column = new StackPanel { Width = ColumnWidth };
            if (HasCover)
            {
                double height = Math.Min(330, 220 / CoverAspect);
                Card = new CoverCard(height * CoverAspect, height, 14, 20, 40, 0.40);
                Card.Frame.HorizontalAlignment = HorizontalAlignment.Left;
                Card.Frame.Margin = new Thickness(0, 0, 0, 36);
                _column.Children.Add(Card.Frame);
                _items.Add(Card.Frame);
            }

            TextBlock label = Label(SplashText.Join(Separator, Info.Genre, Info.ReleaseYear?.ToString()), 14);
            if (label != null)
            {
                label.Margin = new Thickness(0, 0, 0, 16);
                _column.Children.Add(label);
                _items.Add(label);
            }

            var title = new Grid();
            _name = Name(ColumnWidth, 36, 3, 28);
            title.Children.Add(_name);
            if (UseLogo)
            {
                _logo = LogoImage(HorizontalAlignment.Left);
                title.Children.Add(_logo);
            }

            _column.Children.Add(title);
            _items.Add(_name);
            TextBlock meta = Meta(Info.Developer, 19);
            if (meta != null)
            {
                meta.Margin = new Thickness(0, 12, 0, 0);
                _column.Children.Add(meta);
                _items.Add(meta);
            }

            List<Fact> facts = Facts(4, withGenre: false);
            if (facts.Count > 0)
            {
                var list = new StackPanel { Margin = new Thickness(0, 34, 0, 0) };
                foreach (Fact fact in facts)
                {
                    list.Children.Add(FactRow(fact, ColumnWidth, 15, 20, 0.32, shadow: true));
                }

                _column.Children.Add(list);
                _items.Add(list);
            }

            // The column's own shift (closing) wraps the items' rise.
            Place(new Grid { RenderTransform = _columnShift, Children = { _column } }, ColumnX, ColumnY);
            foreach (FrameworkElement element in _items)
            {
                Rising(element, 12);
            }

            Rising(_logo, 14);
        }

        protected override Size LogoBox => new Size(ColumnWidth, LogoHeight);

        protected override double PictureCopySigma => 34;

        protected override void PictureCopyArrived(BitmapSource blurred)
        {
            if (blurred != null)
            {
                _mist.Source = blurred;
                FadeIn(_mist, 0.7, 0, SineOut);
            }
        }

        protected override void Start()
        {
            StartFrame();
            Animate(_haze, UIElement.OpacityProperty, 0, 1, 1.6, 0.65, ExpoOutBy(7));
            Animate(_hazeShift, TranslateTransform.XProperty, 260, 0, 1.6, 0.65, ExpoOutBy(7));
            Animate(_hazeCounter, TranslateTransform.XProperty, -260, 0, 1.6, 0.65, ExpoOutBy(7));
            Card?.StartGloss(1.1);
        }

        protected override void ShowLogo(BitmapSource logo)
        {
            _name.Visibility = Visibility.Collapsed;
            _items.Remove(_name);
            _logo.Source = logo;
            FitLogo(_logo, logo, ColumnWidth, LogoHeight);
            Rise(_logo, 14, 1.1, FromShow(1.05));
            RevealContent();
        }

        protected override void ShowName()
        {
            if (_logo != null)
            {
                _logo.Visibility = Visibility.Collapsed;
            }

            RevealContent();
        }

        /// <summary>Card, label, name, meta and the list rise in turn, 0.09 s apart from 1.05 s.</summary>
        private void RevealContent()
        {
            for (int i = 0; i < _items.Count; i++)
            {
                Rise(_items[i], 12, 1.0, FromShow(1.05 + 0.09 * i));
            }
        }

        protected override void Close()
        {
            Animate(_columnShift, TranslateTransform.XProperty, null, 60, 0.65, 0, CubicIn);
            foreach (FrameworkElement element in _items)
            {
                FadeOut(element, 0.65);
            }

            FadeOut(_logo, 0.65);
            Animate(_haze, UIElement.OpacityProperty, null, 0, 0.65, 0, CubicIn);
            Animate(_hazeShift, TranslateTransform.XProperty, null, 260, 0.65, 0, CubicIn);
            Animate(_hazeCounter, TranslateTransform.XProperty, null, -260, 0.65, 0, CubicIn);
            CloseFrame();
        }
    }
}
