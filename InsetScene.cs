using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using static SplashAddonPlus.StyleKit;

namespace SplashAddonPlus
{
    /// <summary>
    /// Inset: the art nearly fills the screen in a rounded window; a plate of frosted, lightly smoked glass slides
    /// into its bottom left corner with the name and details, and the cover stands on the plate, rising over the art.
    /// </summary>
    internal sealed class InsetScene : FramedScene
    {
        private const double PlateX = 90;
        private const double PlateY = 700;
        private const double PlateWidth = 840;
        private const double PlateHeight = 320;
        private const double CardHeight = 345;
        private const double LogoWidth = 480;
        private const double LogoHeight = 110;

        private readonly FramedGlass _plate;
        private readonly TextBlock _label;
        private readonly TextBlock _name;
        private readonly Image _logo;
        private readonly TextBlock _meta;
        private readonly StackPanel _facts;

        public InsetScene(SplashGameInfo info, SplashImageSources sources)
            : base(info, sources)
        {
            AddPicture(140, 46, 1640, 923, 34);
            _plate = AddGlass(PlateX, PlateY, PlateWidth, PlateHeight, 0.26, 30, 30, 30, 30);

            double cardWidth = 0;
            if (HasCover)
            {
                cardWidth = CardHeight * CoverAspect;
                Card = new CoverCard(cardWidth, CardHeight, 16, 30, 60, 0.45);
            }

            // The text block starts 50 u right of the card (46 u from the plate's edge without one), 40 u before its end.
            double left = HasCover ? PlateX + 40 + cardWidth + 50 - PlateX : 46;
            double width = PlateWidth - left - 40;
            var block = new StackPanel { Width = width, Margin = new Thickness(left, 0, 0, 0), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };

            _label = Label(SplashText.Join(Separator, Info.Genre, Info.ReleaseYear?.ToString()), 14);
            if (_label != null)
            {
                _label.Margin = new Thickness(0, 0, 0, 16);
                block.Children.Add(_label);
            }

            var title = new Grid { MinHeight = UseLogo ? LogoHeight : 0 };
            _name = Name(width, 38, 2, 28);
            title.Children.Add(_name);
            if (UseLogo)
            {
                _logo = LogoImage(HorizontalAlignment.Left);
                title.Children.Add(_logo);
            }

            block.Children.Add(title);
            _meta = Meta(Info.Developer, 19);
            if (_meta != null)
            {
                _meta.Margin = new Thickness(0, 12, 0, 0);
                block.Children.Add(_meta);
            }

            List<Fact> facts = Facts(3, withGenre: false);
            if (facts.Count > 0)
            {
                var row = new StackPanel { Orientation = Orientation.Horizontal };
                for (int i = 0; i < facts.Count; i++)
                {
                    StackPanel fact = FactColumn(facts[i], 14, 22, 7, shadow: false);
                    fact.Margin = new Thickness(i == 0 ? 0 : 36, 0, 0, 0);
                    row.Children.Add(fact);
                }

                _facts = new StackPanel
                {
                    Margin = new Thickness(0, 20, 0, 0),
                    Children = { new Rectangle { Height = 1, Fill = White(0.35), Margin = new Thickness(0, 0, 0, 14) }, row }
                };
                block.Children.Add(_facts);
            }

            _plate.Content.Children.Add(block);
            foreach (FrameworkElement element in new FrameworkElement[] { _label, _name, _meta, _facts })
            {
                Rising(element, 12);
            }

            Rising(_logo, 14);
            if (Card != null)
            {
                // Stands on the plate (bottom at 935 u) and rises 110 u over it, onto the art.
                Place(Card.Frame, 130, 935 - CardHeight);
            }
        }

        protected override Size LogoBox => new Size(LogoWidth, LogoHeight);

        protected override void Start()
        {
            StartFrame();
            _plate.Enter(-160, 0, 1.4, 0.6);
            if (Card != null)
            {
                Card.Enter(0, 110, 1.4, 0.8);
                Card.StartGloss(1.0);
            }
        }

        protected override void ShowLogo(BitmapSource logo)
        {
            _name.Visibility = Visibility.Collapsed;
            _logo.Source = logo;
            FitLogo(_logo, logo, LogoWidth, LogoHeight);
            Rise(_logo, 14, 1.1, FromShow(1.0));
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

        /// <summary>Label, name, meta and the facts rise in turn, 0.1 s apart from 1.0 s.</summary>
        private void RevealText(bool withName)
        {
            int index = 0;
            foreach (FrameworkElement element in new FrameworkElement[] { _label, withName ? _name : null, _meta, _facts })
            {
                if (element != null)
                {
                    Rise(element, 12, 1.0, FromShow(1.0 + 0.1 * index++));
                }
            }
        }

        protected override void Close()
        {
            foreach (FrameworkElement element in new FrameworkElement[] { _label, _name, _logo, _meta, _facts })
            {
                FadeOut(element, 0.3);
            }

            _plate.Leave(-160, 0, 0.65);
            Card?.Leave(0, 110, 0.65);
            CloseFrame();
        }
    }
}
