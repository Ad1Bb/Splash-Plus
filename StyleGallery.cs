using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Playnite.SDK;
using Playnite.SDK.Models;
using Path = System.Windows.Shapes.Path;

namespace SplashAddonPlus
{
    /// <summary>
    /// A page inside the settings dialog. A tile edits the same Style property as the combo box.
    /// Playnite still owns Save and Cancel. The preview game is local to this page.
    /// </summary>
    internal sealed class StyleGallery : Grid
    {
        private static readonly ILogger Logger = LogManager.GetLogger();
        private static readonly FontFamily Symbols = new FontFamily("Segoe MDL2 Assets");

        private readonly SettingsTheme _theme;
        private readonly SplashAddonSettings _settings;
        private readonly Action<Game, SplashStyle> _preview;
        private readonly Action _back;
        private readonly ComboBox _games = new ComboBox();
        private readonly TextBlock _label;
        private readonly TextBlock _title;
        private readonly TextBlock _hint;
        private readonly Border _stage = new Border { Width = 640, Height = 360, Background = Brushes.Black, ClipToBounds = true };
        private readonly Brush _placeholder;
        private readonly List<Grid> _artwork = new List<Grid>();
        private readonly TranslateTransform _shimmer = new TranslateTransform();
        private GradientStopCollection _shimmerStops;
        // Keep short favorite lists at the same row height as the full gallery.
        private readonly UniformGrid _tiles = new UniformGrid { Columns = 4, VerticalAlignment = VerticalAlignment.Top };
        private readonly List<Action> _refresh = new List<Action>();
        private readonly ScrollViewer _scroll = new ScrollViewer();
        private readonly Dictionary<SplashStyle, ImageSource> _images = new Dictionary<SplashStyle, ImageSource>();
        private readonly Dictionary<SplashStyle, Image> _pictures = new Dictionary<SplashStyle, Image>();
        private readonly Dictionary<SplashStyle, ImageSource> _pending = new Dictionary<SplashStyle, ImageSource>();
        private readonly ScaleTransform _revealZoom = new ScaleTransform();
        private readonly DockPanel _status = new DockPanel { Visibility = Visibility.Hidden, Margin = new Thickness(22, 0, 22, 5) };
        private readonly TextBlock _count;
        private readonly ProgressBar _progress;
        private readonly DispatcherTimer _gameDelay = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(250)
        };
        private CancellationTokenSource _generation;
        private Game ChosenGame => (_games.SelectedItem as GameChoice)?.Game;
        private sealed class GameChoice
        {
            public Game Game { get; set; }
            public string Name => Game?.Name ?? Loc.GallerySample;
        }
        private readonly SplashStyle[] _styles = StyleList.Gallery;
        private readonly List<Button> _tileButtons = new List<Button>();
        private int[] _visible = Array.Empty<int>();
        private enum Filter { All, Favorites, New }
        private Filter _filter;
        private readonly GalleryHistory _history;
        private readonly Dictionary<SplashStyle, Border> _badges = new Dictionary<SplashStyle, Border>();
        private readonly DispatcherTimer _viewDelay = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(5)
        };
        private SplashStyle? _watching;
        private Window _host;
        private Action _refreshFilters;
        private readonly Random _random = new Random();
        private static Guid? _lastPick;
        private GameChoice[] _pool = Array.Empty<GameChoice>();
        private readonly DispatcherTimer _delay = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(150)
        };
        private readonly Button _play;
        private readonly Button _replay;
        private readonly TextBlock _sample;
        private SplashStyle _example;
        private int _index = -1;

        public StyleGallery(SplashAddonSettings settings, GalleryHistory history, Func<IEnumerable<Game>> games,
            Action<Game, SplashStyle> preview, SettingsTheme theme, Action back)
        {
            _theme = theme ?? SettingsTheme.Resolve();
            _settings = settings;
            _history = history;
            _preview = preview;
            _back = back;
            _label = Text(Loc.MenuDefaultStyle, 13, _theme.Soft, FontWeights.SemiBold);
            _title = Text("", 23, _theme.Ink, FontWeights.SemiBold);
            _hint = Text("", 13, _theme.Soft);
            _placeholder = new LinearGradientBrush(_theme.Hover.Color, _theme.Canvas.Color, 35);
            _count = Text("", 11, _theme.Soft);
            _progress = new ProgressBar
            {
                Style = null, Height = 4, Background = _theme.Surface, Foreground = _theme.Accent, BorderThickness = new Thickness(0),
                VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 10, 0)
            };
            Background = _theme.Canvas;
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            RowDefinitions.Add(new RowDefinition());

            MaxWidth = 1340;
            var header = new DockPanel { Margin = new Thickness(22, 16, 22, 4) };
            var heading = Text(Loc.StyleGalleryTitle, 21, _theme.Ink, FontWeights.SemiBold);
            var gameLabel = Text(Loc.GalleryGame, 13, _theme.Soft);
            gameLabel.Margin = new Thickness(0, 0, 12, 0);
            var picker = new DockPanel { HorizontalAlignment = HorizontalAlignment.Right };
            _theme.ApplyGamePicker(_games);
            ConfigureGames(games);
            var shuffle = IconButton(Loc.GalleryShuffle, "\uE8B1", ChooseRandomGame, 36);
            shuffle.Name = "ShuffleGame";
            shuffle.Margin = new Thickness(10, 0, 0, 0);
            shuffle.Visibility = _pool.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            DockPanel.SetDock(shuffle, Dock.Right);
            picker.Children.Add(shuffle);
            picker.Children.Add(gameLabel);
            picker.Children.Add(_games);
            DockPanel.SetDock(picker, Dock.Right);
            header.Children.Add(picker);
            header.Children.Add(heading);
            _status.Children.Add(Text(Loc.GalleryGenerating, 11, _theme.Soft));
            DockPanel.SetDock(_count, Dock.Right);
            _status.Children.Add(_count);
            AutomationProperties.SetName(_progress, Loc.GalleryGenerating);
            _status.Children.Add(_progress);
            Children.Add(new StackPanel { Children = { header, _status } });

            var hero = new Grid();
            hero.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.12, GridUnitType.Star), MaxWidth = 440 });
            hero.ColumnDefinitions.Add(new ColumnDefinition());
            var picture = new Grid { VerticalAlignment = VerticalAlignment.Center };
            picture.Children.Add(new Viewbox { Child = _stage, Stretch = Stretch.Uniform });
            picture.SizeChanged += (s, e) => picture.Clip = new RectangleGeometry(new Rect(e.NewSize), 8, 8);
            _sample = Text(Loc.GallerySample, 12, Brushes.White);
            _sample.Visibility = Visibility.Collapsed;
            _sample.Background = new SolidColorBrush(Color.FromArgb(190, 25, 25, 25));
            _sample.Padding = new Thickness(8, 3, 8, 3);
            _sample.VerticalAlignment = VerticalAlignment.Bottom;
            _sample.HorizontalAlignment = HorizontalAlignment.Left;
            picture.Children.Add(_sample);
            hero.Children.Add(picture);

            var details = new StackPanel { Margin = new Thickness(22, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            details.Children.Add(_label);
            details.Children.Add(_title);
            _hint.TextWrapping = TextWrapping.Wrap;
            _hint.Margin = new Thickness(0, 6, 0, 14);
            details.Children.Add(_hint);
            var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Left };
            var done = SplashAddonSettingsView.ActionButton(Loc.GalleryDone, "\uE73E", true, _theme, out var doneLabel);
            var donePadding = done.Padding;
            done.ToolTip = Loc.GalleryDone;
            done.Click += (s, e) => back();
            actions.Children.Add(done);
            _play = SplashAddonSettingsView.ActionButton(Loc.Preview, "\uE768", false, _theme, out var playLabel);
            _play.ToolTip = Loc.Preview;
            done.Margin = _play.Margin = new Thickness(0, 0, 8, 0);
            _play.Click += (s, e) =>
            {
                if (ChosenGame is Game game)
                {
                    _preview?.Invoke(game, _example);
                }
            };
            actions.Children.Add(_play);
            _replay = IconButton(Loc.GalleryReplay, "\uE72C", QueueSample, done.MinHeight);
            _replay.Visibility = Visibility.Hidden;
            actions.Children.Add(_replay);
            details.Children.Add(actions);
            SetColumn(details, 1);
            hero.Children.Add(details);
            var card = new Border
            {
                Background = _theme.Surface, BorderBrush = _theme.Line, BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9), Padding = new Thickness(16),
                Margin = new Thickness(22, 0, 22, 9), Child = hero
            };
            SetRow(card, 1);
            Children.Add(card);

            _scroll.Style = null;
            _scroll.Resources[typeof(ScrollBar)] = _theme.Scroller();
            _scroll.Margin = new Thickness(15, 0, 8, 12);
            _scroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
            _scroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            _scroll.Content = _tiles;
            SetRow(_scroll, 3);
            Children.Add(_scroll);
            var filters = FilterBar();
            SetRow(filters, 2);
            Children.Add(filters);
            _scroll.ScrollChanged += (s, e) =>
            {
                if (e.ViewportWidthChange != 0)
                {
                    _tiles.Columns = Math.Max(1, (int)(e.ViewportWidth / 178));
                    if (_shimmerStops != null)
                    {
                        LayoutShimmer(e.ViewportWidth);
                    }
                }
            };

            foreach (SplashStyle style in _styles)
            {
                _images[style] = GalleryArtwork.Create(style);
            }
            for (int i = 0; i < _styles.Length; i++)
            {
                _tiles.Children.Add(Tile(i));
            }
            FilterTiles(Filter.All);

            // Use the arranged button row so changes to translated or collapsed labels are included.
            void FitPreview()
            {
                double available = hero.ActualWidth - details.Margin.Left - Math.Ceiling(actions.ActualWidth);
                hero.ColumnDefinitions[0].MaxWidth = Math.Max(0, Math.Min(available, Math.Min(480, ActualHeight * 0.59)));
            }
            hero.SizeChanged += (s, e) => FitPreview();
            actions.SizeChanged += (s, e) => FitPreview();

            // Keep the grid scrollable in small settings windows and at high display scaling.
            SizeChanged += (s, e) =>
            {
                double width = e.NewSize.Width;
                gameLabel.Visibility = width < 720 ? Visibility.Collapsed : Visibility.Visible;
                _games.Width = Math.Min(340, Math.Max(110, width * 0.39));
                bool compact = width < 640 || e.NewSize.Height < 475;
                heading.FontSize = width < 540 ? 16 : 21;
                card.Padding = new Thickness(compact ? 10 : 16);
                details.Margin = new Thickness(compact ? 12 : 22, 0, 0, 0);
                _label.Visibility = _hint.Visibility = compact ? Visibility.Collapsed : Visibility.Visible;
                // Reserve one row for the translated actions, keeping icons and tooltips in narrow windows.
                doneLabel.Visibility = width < 450 ? Visibility.Collapsed : Visibility.Visible;
                done.Padding = width < 450 ? _play.Padding : donePadding;
                playLabel.Visibility = width < 720 ? Visibility.Collapsed : Visibility.Visible;
                FitPreview();
                _title.FontSize = compact ? 17 : 25;
                _title.Margin = new Thickness(0, compact ? 0 : 4, 0, compact ? 5 : 0);
            };
            _games.SelectionChanged += (s, e) =>
            {
                bool active = IsVisible && IsLoaded;
                bool loading = active && ChosenGame != null;
                CancelGeneration();
                if (loading)
                {
                    // Fade out during the existing selection delay. Keep the labels and controls usable.
                    FadePictures(0, 170);
                    _progress.Maximum = _pictures.Count;
                    _progress.Value = 0;
                    _count.Text = $"0 / {_pictures.Count}";
                    _status.Visibility = Visibility.Visible;
                    _gameDelay.Start();
                }
                else
                {
                    RestoreSamples();
                }
                if (active)
                {
                    QueueSample();
                }
            };
            _gameDelay.Tick += (s, e) =>
            {
                _gameDelay.Stop();
                if (IsVisible && IsLoaded && ChosenGame is Game game)
                {
                    Generate(game);
                }
            };
            _delay.Tick += (s, e) =>
            {
                _delay.Stop();
                RenderSample();
            };
            _viewDelay.Tick += (s, e) =>
            {
                _viewDelay.Stop();
                if (_watching == _example && IsVisible && IsLoaded && (_host == null || _host.IsActive))
                {
                    _history?.MarkViewed(_example);
                }
            };
            Loaded += (s, e) =>
            {
                if (_history != null) _history.Viewed += OnViewed;
                _host = Window.GetWindow(this);
                if (_host != null)
                {
                    _host.Activated += ResumeViewing;
                    _host.Deactivated += PauseViewing;
                }
                if (IsVisible && ChosenGame == null && _pool.Length > 0)
                {
                    ShowCurrentStyle(queueSample: false);
                    ChooseRandomGame();
                }
                else
                {
                    ShowCurrentStyle();
                }
                Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
                {
                    if (IsVisible)
                    {
                        FocusTile(_visible.Contains(_index) ? _index : _visible[0]);
                    }
                }));
            };
            IsVisibleChanged += (s, e) =>
            {
                if (!IsVisible)
                {
                    LeaveGallery();
                }
                else if (IsLoaded)
                {
                    if (_pool.Length > 0)
                    {
                        FadePictures(0, 0);
                        ChooseRandomGame();
                    }
                    else
                    {
                        QueueSample();
                    }
                }
            };
            Unloaded += (s, e) =>
            {
                if (_history != null) _history.Viewed -= OnViewed;
                if (_host != null)
                {
                    _host.Activated -= ResumeViewing;
                    _host.Deactivated -= PauseViewing;
                    _host = null;
                }
                LeaveGallery();
            };
        }

        private void ConfigureGames(Func<IEnumerable<Game>> games)
        {
            AutomationProperties.SetName(_games, Loc.GalleryGame);
            // A non-editable selector commits a choice instead of autocompleting a game as the user types.
            _games.IsSynchronizedWithCurrentItem = false;
            _games.DisplayMemberPath = nameof(GameChoice.Name);
            _games.SelectedValuePath = nameof(GameChoice.Game);
            _games.IsTextSearchEnabled = true;
            _games.MaxDropDownHeight = 320;
            _games.Width = 240;
            _games.ItemsPanel = new ItemsPanelTemplate(new FrameworkElementFactory(typeof(VirtualizingStackPanel)));
            VirtualizingPanel.SetVirtualizationMode(_games, VirtualizationMode.Recycling);
            ScrollViewer.SetCanContentScroll(_games, true);
            List<Game> library = null;
            try
            {
                library = games?.Invoke()?.Where(g => g != null && !string.IsNullOrWhiteSpace(g.Name))
                    .OrderBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
            }
            catch (Exception ex)
            {
                Logger.Warn(ex, "Could not read the gallery game selection.");
            }

            if (library == null || library.Count == 0)
            {
                _games.IsEnabled = false;
                _games.DisplayMemberPath = string.Empty;
                _games.SelectedValuePath = string.Empty;
                _games.Items.Add(Loc.GallerySample);
                _games.SelectedIndex = 0;
                _games.ToolTip = Loc.PreviewNoGames;
                ToolTipService.SetShowOnDisabled(_games, true);
                return;
            }
            var choices = library.Select(g => new GameChoice { Game = g }).ToList();
            // Only inspect metadata here. Resolve files for the chosen game, never the whole library.
            bool Local(string path) => !string.IsNullOrWhiteSpace(path) && !IsRemote(path);
            var visible = choices.Where(c => !c.Game.Hidden).ToArray();
            _pool = visible.Where(c => Local(c.Game.BackgroundImage) || Local(c.Game.CoverImage)).ToArray();
            if (_pool.Length == 0) _pool = visible;
            choices.Insert(0, new GameChoice());
            _games.ItemsSource = choices;
            _games.SelectedIndex = 0;
        }

        private void ChooseRandomGame()
        {
            if (_pool.Length == 0) return;
            // Keep only an ID between visits. Never retain a game or an image after closing the page.
            var previous = ChosenGame?.Id ?? _lastPick;
            int skip = _pool.Length > 1 ? Array.FindIndex(_pool, choice => choice.Game.Id == previous) : -1;
            int index = _random.Next(_pool.Length - (skip >= 0 ? 1 : 0));
            if (skip >= 0 && index >= skip) index++;
            _lastPick = _pool[index].Game.Id;
            _games.SelectedItem = _pool[index];
        }

        private void Generate(Game game)
        {
            try
            {
                var options = new SplashSessionOptions
                {
                    GameInfo = SplashGameInfo.FromGame(game, game.Platforms?.FirstOrDefault()?.Name),
                    Images = SplashImageSources.ForGame(game),
                    Appearance = SplashAppearance.FromSettings(_settings)
                };
                // Ensure every image is hidden even if the UI missed the last animation frame.
                // Drop the previous game before rendering the new set.
                FadePictures(0, 0);
                ResetSources();
                var generation = _generation = new CancellationTokenSource();
                int done = 0;
                GalleryRenderer.Start(options, _styles, generation.Token, Dispatcher, (background, cover) =>
                {
                    if (_generation == generation)
                    {
                        StartShimmer(background, cover);
                    }
                }, (style, bitmap) =>
                {
                    if (_generation != generation)
                    {
                        return;
                    }
                    _pending[style] = bitmap ?? _images[style];
                    _progress.Value = ++done;
                    _count.Text = $"{done} / {_styles.Length}";
                }, () =>
                {
                    generation.Dispose();
                    if (_generation == generation)
                    {
                        _generation = null;
                        _status.Visibility = Visibility.Hidden;
                        StopShimmer(reveal: true);
                        // Publish the whole set in one UI turn.
                        if (done == _styles.Length)
                        {
                            foreach (var item in _pending)
                            {
                                _pictures[item.Key].Source = item.Value;
                            }
                        }
                        _pending.Clear();
                        FadePictures(1, 420);
                    }
                });
            }
            catch (Exception ex)
            {
                CancelGeneration();
                RestoreSamples();
                Logger.Warn(ex, "Could not start the gallery thumbnails.");
            }
        }

        private void StartShimmer(int background, int cover)
        {
            // A soft band in the game's colors. Keep even very bright artwork below the captions.
            Color Tint(int rgb, byte alpha) => Color.FromArgb(alpha, (byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
            var shade = Tint(background, 36);
            _shimmerStops = new GradientStopCollection
            {
                new GradientStop(shade, 0),
                new GradientStop(shade, 0.27),
                new GradientStop(Tint(background, 56), 0.37),
                new GradientStop(Tint(background, 96), 0.445),
                new GradientStop(Tint(cover, 135), 0.50),
                new GradientStop(Tint(cover, 87), 0.555),
                new GradientStop(Tint(background, 50), 0.64),
                new GradientStop(shade, 0.73),
                new GradientStop(shade, 1)
            };
            _shimmerStops.Freeze();
            LayoutShimmer(_scroll.ViewportWidth);
        }

        private void LayoutShimmer(double viewportWidth)
        {
            // All tiles see a different slice of ONE moving gradient. Include the gaps and
            // caption height in its projection so the diagonal continues across rows.
            int columns = _tiles.Columns;
            double cell = viewportWidth / columns;
            double width = Math.Max(1, cell - 22); // button margin and frame padding/border
            double height = width * 9 / 16;
            double pitch = cell / width;
            double rowPitch = (height + 55) / height;
            const double slope = 0.21;
            double period = Math.Max(3, columns * pitch + 1.6);
            double span = period / (1 + slope * slope);
            for (int i = 0; i < _visible.Length; i++)
            {
                double offset = (i % columns) * pitch + (i / columns) * rowPitch * slope;
                double start = -offset - period * 0.5 - 0.55;
                _artwork[_visible[i]].Background = new LinearGradientBrush(_shimmerStops,
                    new Point(start, 0), new Point(start + span, span * slope))
                {
                    SpreadMethod = GradientSpreadMethod.Repeat,
                    RelativeTransform = _shimmer
                };
            }

            _shimmer.BeginAnimation(TranslateTransform.XProperty, null);
            _shimmer.X = period * 0.45;
            if (SystemParameters.ClientAreaAnimation)
            {
                _shimmer.BeginAnimation(TranslateTransform.XProperty,
                    new DoubleAnimation(0, period, TimeSpan.FromSeconds(1.85))
                    {
                        RepeatBehavior = RepeatBehavior.Forever
                    });
            }
        }

        private void StopShimmer(bool reveal)
        {
            if (_shimmerStops == null)
            {
                return;
            }
            _shimmerStops = null;
            // Stop the moving light immediately. Fade its last frame under the incoming pictures.
            double position = _shimmer.X;
            _shimmer.BeginAnimation(TranslateTransform.XProperty, null);
            _shimmer.X = position;
            AnimationClock fade = reveal && SystemParameters.ClientAreaAnimation
                ? new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(240)) { FillBehavior = FillBehavior.Stop }.CreateClock()
                : null;
            foreach (var panel in _artwork)
            {
                if (fade == null || panel.Background == _placeholder)
                {
                    panel.Background = _placeholder;
                }
                else
                {
                    panel.Background.Opacity = 0;
                    panel.Background.ApplyAnimationClock(Brush.OpacityProperty, fade);
                }
            }
        }

        private void FadePictures(double target, int milliseconds)
        {
            // A single clock keeps the whole grid in sync, even on a slow rendering thread.
            double from = _pictures.Values.First().Opacity;
            AnimationClock clock = null;
            if (milliseconds > 0 && from != target && SystemParameters.ClientAreaAnimation)
            {
                clock = new DoubleAnimation(from, target, TimeSpan.FromMilliseconds(milliseconds))
                {
                    FillBehavior = FillBehavior.Stop,
                    EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseInOut }
                }.CreateClock();
            }
            // Zoom the artwork, leaving borders and labels still.
            // Keep the zoom running through a rapid fade-out and reset it once hidden.
            if (target == 1 || milliseconds == 0)
            {
                AnimationClock zoom = null;
                if (clock != null)
                {
                    zoom = new DoubleAnimation(0.935, 1, TimeSpan.FromMilliseconds(650))
                    {
                        FillBehavior = FillBehavior.Stop,
                        EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                    }.CreateClock();
                }
                _revealZoom.ApplyAnimationClock(ScaleTransform.ScaleXProperty, zoom);
                _revealZoom.ApplyAnimationClock(ScaleTransform.ScaleYProperty, zoom);
            }
            foreach (var picture in _pictures.Values)
            {
                picture.Opacity = target;
                picture.ApplyAnimationClock(OpacityProperty, clock);
            }
        }

        private void CancelGeneration()
        {
            _gameDelay.Stop();
            var old = _generation;
            _generation = null;
            old?.Cancel();
            StopShimmer(reveal: false);
            _pending.Clear();
        }

        private void ResetSources()
        {
            foreach (var item in _pictures)
            {
                item.Value.Source = _images[item.Key];
            }
        }

        private void RestoreSamples()
        {
            _status.Visibility = Visibility.Hidden;
            _progress.Value = 0;
            ResetSources();
            FadePictures(1, 0);
        }

        private void LeaveGallery()
        {
            _viewDelay.Stop();
            _watching = null;
            if (_games.SelectedIndex > 0)
            {
                _games.SelectedIndex = 0;
            }
            CancelGeneration();
            RestoreSamples();
            _delay.Stop();
            _stage.Child = null;
        }

        private void Select(int index)
        {
            // Only a deliberate selection starts the clock. Opening the gallery, hovering
            // and resolving a Random example all bypass Select.
            _viewDelay.Stop();
            _watching = _history?.IsNew(_styles[index]) == true ? _styles[index] : (SplashStyle?)null;
            if (_settings.Style != _styles[index]) _settings.Style = _styles[index];
            ShowCurrentStyle();
        }

        private void PauseViewing(object sender, EventArgs e) => _viewDelay.Stop();

        private void ResumeViewing(object sender = null, EventArgs e = null)
        {
            if (_watching == _example && IsLoaded && IsVisible && (_host == null || _host.IsActive))
            {
                _viewDelay.Start();
            }
        }

        private void OnViewed(SplashStyle style)
        {
            if (!_badges.TryGetValue(style, out var badge)) return;
            if (_watching == style)
            {
                _viewDelay.Stop();
                _watching = null;
            }
            int index = Array.IndexOf(_styles, style);
            AutomationProperties.SetName(_tileButtons[index], StyleList.Name(style));
            _refreshFilters();
            void Finish()
            {
                badge.Visibility = Visibility.Collapsed;
                if (IsLoaded && _filter == Filter.New)
                {
                    FilterTiles(Filter.New, index);
                }
            }
            if (!SystemParameters.ClientAreaAnimation || !badge.IsVisible)
            {
                Finish();
                return;
            }
            var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(210));
            fade.Completed += (s, e) => Finish();
            badge.BeginAnimation(OpacityProperty, fade);
        }

        private void ShowCurrentStyle(bool queueSample = true)
        {
            // Random has no tile. Show one eligible example without changing the saved selection.
            int previous = _index;
            _index = Array.IndexOf(_styles, _settings.Style);
            if (previous != _index && _visible.Length > 0)
            {
                _refresh[_visible.Contains(previous) ? previous : _visible[0]]();
            }
            if (_index >= 0) _refresh[_index]();
            _example = StyleList.Resolve(_settings.Style, _random, null, _settings.FavoriteStyles);
            _label.Text = _index < 0 ? Loc.Preview : Loc.MenuDefaultStyle;
            _title.Text = StyleList.Name(_example);
            _hint.Text = SplashAddonSettingsView.DescribeStyle(_example);
            if (queueSample) QueueSample();
        }

        // Debounce key repeats. Only the large preview ever owns a live scene.
        private void QueueSample()
        {
            _delay.Stop();
            if (!IsVisible)
            {
                return;
            }
            _play.IsEnabled = _preview != null && ChosenGame != null;
            if (ChosenGame != null)
            {
                _delay.Start();
            }
            else
            {
                ShowArtwork();
            }
        }

        private void ShowArtwork()
        {
            _stage.Child = new Image { Source = _images[_example] };
            ResumeViewing();
            _sample.Visibility = ChosenGame == null ? Visibility.Collapsed : Visibility.Visible;
            _replay.Visibility = Visibility.Hidden;
        }

        private void RenderSample()
        {
            if (!IsVisible || !(ChosenGame is Game game))
            {
                return;
            }

            try
            {
                var images = SplashImageSources.ForGame(game);
                // Browsing tiles must not trigger repeated downloads. The full preview still supports URLs.
                if (IsRemote(images.Background)) images.Background = null;
                if (IsRemote(images.Cover)) images.Cover = null;
                if (images.Background == null && images.Cover == null && images.Logo == null)
                {
                    ShowArtwork();
                    return;
                }
                ISplashScene scene = SplashSession.CreateScene(new SplashSessionOptions
                {
                    Style = _example,
                    GameInfo = SplashGameInfo.FromGame(game, game.Platforms?.FirstOrDefault()?.Name),
                    Images = images,
                    Appearance = SplashAppearance.FromSettings(_settings)
                });
                _stage.Child = scene.Root;
                ResumeViewing();
                scene.LoadImagesAsync(images, new MonitorArea { Width = 640, Height = 360 });
                _sample.Visibility = Visibility.Collapsed;
                _replay.Visibility = Visibility.Visible;
            }
            catch (Exception ex)
            {
                ShowArtwork();
                Logger.Warn(ex, "Could not show the inline style preview.");
            }
        }

        private static bool IsRemote(string path) => path?.StartsWith("http", StringComparison.OrdinalIgnoreCase) == true;

        private static Path Heart(double size) => new Path
        {
            Data = Geometry.Parse("M12,21 C10,19 2,14 2,8.5 C2,3 8,1 12,5.6 C16,1 22,3 22,8.5 C22,14 14,19 12,21 Z"),
            Width = size, Height = size, Stretch = Stretch.Uniform, StrokeLineJoin = PenLineJoin.Round,
            StrokeThickness = 1.6, VerticalAlignment = VerticalAlignment.Center
        };

        private DockPanel FilterBar()
        {
            var bar = new DockPanel { Margin = new Thickness(22, 0, 22, 3) };
            var tabs = new StackPanel { Orientation = Orientation.Horizontal };
            bar.Children.Add(tabs);
            var hint = Text("", 12, _theme.Soft);
            var space = new Grid { Margin = new Thickness(12, 0, 0, 0) };
            space.Children.Add(new StackPanel
            {
                Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Children = { hint }
            });
            bar.Children.Add(space);
            // At small widths the explanation remains available on the favorites tab.
            void FitHint(object sender, SizeChangedEventArgs args) => hint.Opacity = space.ActualWidth >= hint.ActualWidth ? 1 : 0;
            space.SizeChanged += FitHint;
            hint.SizeChanged += FitHint;
            _refreshFilters = () => hint.Text = _settings.FavoriteStyles.Count > 0 ? Loc.GalleryFavoritesActive : Loc.GalleryFavoritesHint;

            void Tab(Filter filter, string label)
            {
                bool favorites = filter == Filter.Favorites;
                bool recent = filter == Filter.New;
                var row = new StackPanel { Orientation = Orientation.Horizontal };
                var icon = favorites ? Heart(14) : null;
                if (icon != null)
                {
                    icon.Margin = new Thickness(0, 0, 6, 0);
                    row.Children.Add(icon);
                }
                var text = Text(label, 13, _theme.Ink, FontWeights.SemiBold);
                var count = Text("", 12, _theme.Soft);
                count.Margin = new Thickness(7, 0, 0, 0);
                row.Children.Add(text);
                row.Children.Add(count);
                var frame = new Border
                {
                    Child = row, CornerRadius = new CornerRadius(15), BorderThickness = new Thickness(1),
                    Padding = new Thickness(11, 0, 11, 0), Height = 30
                };
                var button = PlainButton(frame, label);
                button.Name = recent ? "NewStyles" : favorites ? "FavoriteStyles" : "AllStyles";
                button.Margin = new Thickness(0, 0, 4, 0);
                button.Click += (s, e) => FilterTiles(filter);
                SizeChanged += (s, e) =>
                {
                    bool compact = e.NewSize.Width < 440;
                    frame.Padding = new Thickness(compact ? 6 : 11, 0, compact ? 6 : 11, 0);
                    count.Visibility = compact && filter == Filter.All ? Visibility.Collapsed : Visibility.Visible;
                };
                void Refresh()
                {
                    bool active = filter == _filter;
                    int total = recent ? _history?.Count ?? 0 : favorites ? _settings.FavoriteStyles.Count : _styles.Length;
                    button.Visibility = recent && total == 0 ? Visibility.Collapsed : Visibility.Visible;
                    count.Text = total.ToString();
                    frame.Background = active ? _theme.Selected : button.IsMouseOver ? _theme.Surface : Brushes.Transparent;
                    frame.BorderBrush = button.IsKeyboardFocused ? _theme.Accent : Brushes.Transparent;
                    text.Foreground = recent ? _theme.NewStyle : active || button.IsMouseOver ? _theme.Ink : _theme.Soft;
                    if (recent) count.Foreground = _theme.NewStyle;
                    if (icon != null)
                    {
                        icon.Stroke = total > 0 ? _theme.Heart : _theme.Soft;
                        icon.Fill = total > 0 ? _theme.Heart : Brushes.Transparent;
                    }
                    button.IsEnabled = total > 0;
                    button.ToolTip = recent ? Loc.GalleryNewHint : favorites ? hint.Text : label;
                    ToolTipService.SetShowOnDisabled(button, true);
                    AutomationProperties.SetName(button, label + " " + count.Text);
                }
                button.MouseEnter += (s, e) => Refresh();
                button.MouseLeave += (s, e) => Refresh();
                button.IsKeyboardFocusedChanged += (s, e) => Refresh();
                _refreshFilters += Refresh;
                tabs.Children.Add(button);
            }
            Tab(Filter.All, Loc.GalleryAll);
            Tab(Filter.Favorites, Loc.GalleryFavorites);
            Tab(Filter.New, Loc.GalleryNew);
            return bar;
        }

        // Keep the original cells and images alive. Filtering never restarts thumbnail generation
        // or changes the default style, even when the selection is outside the visible subset.
        private void FilterTiles(Filter filter, int removed = -1)
        {
            int position = Array.IndexOf(_visible, removed);
            bool keepFocus = position >= 0 && _tiles.Children[removed].IsKeyboardFocusWithin;
            if ((filter == Filter.Favorites && _settings.FavoriteStyles.Count == 0)
                || (filter == Filter.New && (_history?.Count ?? 0) == 0))
            {
                filter = Filter.All;
            }
            _filter = filter;
            _visible = Enumerable.Range(0, _styles.Length).Where(i =>
                filter == Filter.All || (filter == Filter.New
                    ? _history.IsNew(_styles[i])
                    : _settings.FavoriteStyles.Contains(_styles[i]))).ToArray();
            _refreshFilters();
            for (int i = 0; i < _styles.Length; i++)
            {
                _tiles.Children[i].Visibility = _visible.Contains(i) ? Visibility.Visible : Visibility.Collapsed;
                _refresh[i]();
            }
            if (_shimmerStops != null) LayoutShimmer(_scroll.ViewportWidth);
            if (keepFocus)
            {
                FocusTile(filter == Filter.All ? removed : _visible[Math.Min(position, _visible.Length - 1)]);
            }
            else if (position < 0 || filter == Filter.All)
            {
                _scroll.ScrollToTop();
            }
        }

        private void ToggleFavorite(int index)
        {
            var favorites = _settings.FavoriteStyles;
            if (!favorites.Add(_styles[index])) favorites.Remove(_styles[index]);
            // The full preview reuses _example, so replace an ineligible sample immediately.
            if (_settings.Style == SplashStyle.Random && !StyleList.RandomChoices(favorites).Contains(_example))
            {
                ShowCurrentStyle();
            }
            if (_filter == Filter.Favorites)
            {
                FilterTiles(Filter.Favorites, index);
                return;
            }
            _refreshFilters();
            _refresh[index]();
        }

        private Grid Tile(int index)
        {
            SplashStyle style = _styles[index];
            var artwork = new Grid { Width = 352, Height = 198, Background = _placeholder };
            _artwork.Add(artwork);
            var content = new Image
            {
                Source = _images[style],
                Opacity = _pool.Length > 0 ? 0 : 1,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = _revealZoom
            };
            _pictures.Add(style, content);
            artwork.Children.Add(content);
            var image = new Viewbox { Child = artwork };
            image.SizeChanged += (s, e) => image.Clip = new RectangleGeometry(new Rect(e.NewSize), 5, 5);
            RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
            var name = Text(StyleList.Name(style), 13, _theme.Ink, FontWeights.SemiBold);
            var tick = Text("\uE73E", 14, _theme.Accent);
            tick.FontFamily = Symbols;
            tick.HorizontalAlignment = HorizontalAlignment.Right;
            tick.Visibility = Visibility.Hidden;
            var caption = new Grid { Margin = new Thickness(8, 7, 8, 7), Children = { name, tick } };
            var frame = new Border
            {
                BorderThickness = new Thickness(2), Padding = new Thickness(2), CornerRadius = new CornerRadius(9),
                Background = _theme.Surface, BorderBrush = Brushes.Transparent,
                Child = new StackPanel { Children = { image, caption } }
            };
            var button = PlainButton(frame, StyleList.Name(style));
            _tileButtons.Add(button);
            var icon = Heart(16);
            var disk = new Border
            {
                Width = 30, Height = 30, CornerRadius = new CornerRadius(15), Child = icon,
                BorderThickness = new Thickness(1), Background = _theme.Canvas,
                RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = new ScaleTransform()
            };
            var heart = PlainButton(disk, Loc.GalleryLove);
            heart.Name = "Favorite" + style;
            AutomationProperties.SetAcceleratorKey(heart, "F");
            heart.HorizontalAlignment = HorizontalAlignment.Right;
            heart.VerticalAlignment = VerticalAlignment.Top;
            heart.Margin = new Thickness(0, 10, 10, 0);
            // A sibling, so a click (including a double click) never selects a style or closes the gallery.
            var cell = new Grid { Margin = new Thickness(7), Children = { button, heart } };
            if (_history?.IsNew(style) == true)
            {
                var badge = new Border
                {
                    Background = _theme.NewStyle, CornerRadius = new CornerRadius(5),
                    BorderBrush = _theme.Canvas, BorderThickness = new Thickness(1),
                    Margin = new Thickness(10, 10, 0, 0), Padding = new Thickness(7, 2, 7, 3),
                    HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
                    Child = Text(Loc.GalleryNewBadge, 11, _theme.OnNewStyle, FontWeights.Bold),
                    IsHitTestVisible = false
                };
                _badges.Add(style, badge);
                cell.Children.Add(badge);
                AutomationProperties.SetName(button, StyleList.Name(style) + " · " + Loc.GalleryNewBadge);
            }
            void Toggle()
            {
                ToggleFavorite(index);
                if (SystemParameters.ClientAreaAnimation && heart.IsVisible)
                {
                    var pulse = new DoubleAnimation(1, 1.16, TimeSpan.FromMilliseconds(105))
                    {
                        AutoReverse = true, FillBehavior = FillBehavior.Stop,
                        EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
                    };
                    disk.RenderTransform.BeginAnimation(ScaleTransform.ScaleXProperty, pulse);
                    disk.RenderTransform.BeginAnimation(ScaleTransform.ScaleYProperty, pulse);
                }
            }
            heart.Click += (s, e) => Toggle();
            button.ToolTip = SplashAddonSettingsView.DescribeStyle(style);
            button.Click += (s, e) => Select(index);
            button.MouseDoubleClick += (s, e) =>
            {
                if (e.ChangedButton == MouseButton.Left && _index == index)
                {
                    e.Handled = true;
                    _back();
                }
            };
            cell.KeyDown += (s, e) =>
            {
                if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.None)
                {
                    e.Handled = true;
                    if (!e.IsRepeat) Toggle();
                    return;
                }
                int position = Array.IndexOf(_visible, index);
                int offset;
                switch (e.Key)
                {
                    case Key.Up: offset = -_tiles.Columns; break;
                    case Key.Down: offset = _tiles.Columns; break;
                    case Key.Left: offset = -1; break;
                    case Key.Right: offset = 1; break;
                    case Key.Home: offset = -position; break;
                    case Key.End: offset = _visible.Length - 1 - position; break;
                    default: return;
                }
                e.Handled = true;
                int next = _visible[Math.Max(0, Math.Min(_visible.Length - 1, position + offset))];
                if (next != index)
                {
                    Select(next);
                    FocusTile(next);
                }
            };
            void Refresh()
            {
                bool active = _index == index;
                bool favorite = _settings.FavoriteStyles.Contains(style);
                icon.Fill = favorite ? _theme.Heart : Brushes.Transparent;
                icon.Stroke = favorite ? _theme.Heart : _theme.Ink;
                disk.Background = heart.IsMouseOver ? _theme.Hover : _theme.Canvas;
                disk.BorderBrush = heart.IsKeyboardFocused ? _theme.Accent : Brushes.Transparent;
                heart.Opacity = favorite || active || cell.IsMouseOver || cell.IsKeyboardFocusWithin ? 1 : 0;
                string action = favorite ? Loc.GalleryUnlove : Loc.GalleryLove;
                heart.ToolTip = action + " (F)";
                AutomationProperties.SetName(heart, action + " · " + StyleList.Name(style));
                frame.Background = active ? _theme.Selected : cell.IsMouseOver ? _theme.Hover : _theme.Surface;
                frame.BorderBrush = active ? _theme.Accent : button.IsKeyboardFocused ? _theme.Ink : Brushes.Transparent;
                // Keep the artwork and caption in place as the selection moves.
                frame.BorderThickness = new Thickness(active ? 3 : 2);
                frame.Padding = new Thickness(active ? 1 : 2);
                tick.Visibility = active ? Visibility.Visible : Visibility.Hidden;
                name.FontWeight = active ? FontWeights.Bold : FontWeights.SemiBold;
                name.Foreground = active ? _theme.Accent : _theme.Ink;
                name.Margin = new Thickness(0, 0, active ? 20 : 0, 0);
                heart.IsTabStop = button.IsTabStop = active || (_visible.Length > 0 && _visible[0] == index && !_visible.Contains(_index));
            }
            cell.MouseEnter += (s, e) => Refresh();
            cell.MouseLeave += (s, e) => Refresh();
            heart.MouseEnter += (s, e) => Refresh();
            heart.MouseLeave += (s, e) => Refresh();
            button.IsKeyboardFocusedChanged += (s, e) => Refresh();
            heart.IsKeyboardFocusedChanged += (s, e) => Refresh();
            _refresh.Add(Refresh);
            return cell;
        }

        private void FocusTile(int index)
        {
            var tile = _tileButtons[index];
            tile.Focus();
            if (index == _visible[0]) _scroll.ScrollToTop();
            else tile.BringIntoView();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.Key == Key.Escape && !_games.IsDropDownOpen)
            {
                e.Handled = true;
                _back();
                return;
            }
            base.OnKeyDown(e);
        }

        private static Button PlainButton(Border content, string label)
        {
            // Keep the entire graphic clickable, independent of the current theme's default button padding.
            var button = new Button
            {
                Style = null, Content = content, Cursor = Cursors.Hand, FocusVisualStyle = null,
                Template = new ControlTemplate(typeof(Button)) { VisualTree = new FrameworkElementFactory(typeof(ContentPresenter)) }
            };
            AutomationProperties.SetName(button, label);
            return button;
        }

        private Button IconButton(string label, string icon, Action click, double size)
        {
            var glyph = Text(icon, size >= 44 ? 16 : 14, _theme.Ink);
            glyph.FontFamily = Symbols;
            var button = new Button
            {
                Content = glyph, Style = _theme.ActionButton(false),
                Width = size, Height = size, Padding = new Thickness(0),
                ToolTip = label
            };
            AutomationProperties.SetName(button, label);
            button.Click += (s, e) => click();
            return button;
        }

        private static TextBlock Text(string text, double size, Brush color, FontWeight? weight = null) => new TextBlock
        {
            Style = null, FontFamily = new FontFamily("Segoe UI"), FontSize = size, FontWeight = weight ?? FontWeights.Normal,
            VerticalAlignment = VerticalAlignment.Center, Text = text, Foreground = color, TextTrimming = TextTrimming.CharacterEllipsis
        };
    }
}
