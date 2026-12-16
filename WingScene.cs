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
    /// Wing: the art nearly fills the screen in a rounded window; a wing of frosted, lightly smoked glass (a fifth of
    /// the picture's width) slides over its left edge like a glass shutter, holding the cover, the name and a list of
    /// facts pinned to its bottom.
    /// </summary>
    internal sealed class WingScene : FramedScene
    {
        private const double WingWidth = 330;
        private const double Margin = 40;
        private const double ColumnWidth = WingWidth - 2 * Margin;
        private const double LogoHeight = 100;

        private readonly FramedGlass _wing;
        private readonly List<FrameworkElement> _items = new List<FrameworkElement>();
        private readonly TextBlock _name;
        private readonly Image _logo;

        public WingScene(SplashGameInfo info, SplashImageSources sources)
            : base(info, sources)
        {
            AddPicture(140, 78, 1640, 923, 34);
            _wing = AddGlass(140, 78, WingWidth, 923, 0.28, 34, 0, 0, 34);

            // The bright right edge of the wing: a 1.5 u line, faint at both ends.
            var edge = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
            edge.GradientStops.Add(Gloss.White(0.10, 0));
            edge.GradientStops.Add(Gloss.White(0.50, 0.30));
            edge.GradientStops.Add(Gloss.White(0.50, 0.70));
            edge.GradientStops.Add(Gloss.White(0.10, 1));
            _wing.Content.Children.Add(new Rectangle { Width = 1.5, HorizontalAlignment = HorizontalAlignment.Right, Fill = edge });

            var column = new DockPanel { Margin = new Thickness(Margin), LastChildFill = false };
            List<Fact> facts = Facts(4, withGenre: false);
            StackPanel list = null;
            if (facts.Count > 0)
            {
                list = new StackPanel { Width = ColumnWidth };
                foreach (Fact fact in facts)
                {
                    list.Children.Add(FactRow(fact, ColumnWidth, 14, 19, 0.30, shadow: false));
                }

                DockPanel.SetDock(list, Dock.Bottom);
                column.Children.Add(list);
            }

            var top = new StackPanel { Width = ColumnWidth };
            DockPanel.SetDock(top, Dock.Top);
            column.Children.Add(top);
            if (HasCover)
            {
                double height = Math.Min(375, ColumnWidth / CoverAspect);
                Card = new CoverCard(height * CoverAspect, height, 14, 20, 40, 0.40);
                Card.Frame.HorizontalAlignment = HorizontalAlignment.Left;
                Card.Frame.Margin = new Thickness(0, 0, 0, 34);
                top.Children.Add(Card.Frame);
                _items.Add(Card.Frame);
            }

            TextBlock label = Label(SplashText.Join(Separator, Info.Genre, Info.ReleaseYear?.ToString()), 14);
            if (label != null)
            {
                label.Margin = new Thickness(0, 0, 0, 16);
                top.Children.Add(label);
                _items.Add(label);
            }

            var title = new Grid();
            _name = Name(ColumnWidth, 30, 3, 24);
            title.Children.Add(_name);
            if (UseLogo)
            {
                _logo = LogoImage(HorizontalAlignment.Left);
                title.Children.Add(_logo);
            }

            top.Children.Add(title);
            _items.Add(_name);
            TextBlock meta = Meta(Info.Developer, 19);
            if (meta != null)
            {
                meta.Margin = new Thickness(0, 12, 0, 0);
                top.Children.Add(meta);
                _items.Add(meta);
            }

            if (list != null)
            {
                _items.Add(list);
            }

            _wing.Content.Children.Add(column);
            foreach (FrameworkElement element in _items)
            {
                Rising(element, 12);
            }

            Rising(_logo, 14);
        }

        protected override Size LogoBox => new Size(ColumnWidth, LogoHeight);

        protected override void Start()
        {
            StartFrame();
            _wing.Enter(-200, 0, 1.4, 0.6);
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

        /// <summary>Card, label, name, meta and the list rise in turn, 0.09 s apart from 1.0 s.</summary>
        private void RevealContent()
        {
            for (int i = 0; i < _items.Count; i++)
            {
                Rise(_items[i], 12, 1.0, FromShow(1.0 + 0.09 * i));
            }
        }

        protected override void Close()
        {
            foreach (FrameworkElement element in _items)
            {
                FadeOut(element, 0.3);
            }

            FadeOut(_logo, 0.3);
            _wing.Leave(-200, 0, 0.65);
            CloseFrame();
        }
    }
}
