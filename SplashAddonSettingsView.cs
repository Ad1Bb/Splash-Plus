using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;

namespace SplashAddonPlus
{
    /// <summary>
    /// Settings page built in code (no XAML), so the project builds without the WPF markup compiler.
    /// DataContext is the <see cref="SplashAddonSettings"/> instance.
    /// </summary>
    public class SplashAddonSettingsView : UserControl
    {
        private static readonly IValueConverter Inverse = new BoolConverter(false, true);
        private static readonly IValueConverter DimWhenDisabled = new BoolConverter(1.0, 0.72);
        private static readonly IValueConverter IntToDouble = new IntDoubleConverter();
        private static readonly IValueConverter StyleDescription = new StyleConverter(DescribeStyle);

        private readonly SettingsTheme _theme;

        // The library is read only when the gallery is opened.
        internal Func<IEnumerable<Playnite.SDK.Models.Game>> GalleryGames { get; set; }
        internal GalleryHistory History { get; set; }
        internal Action<Playnite.SDK.Models.Game, SplashStyle> GalleryPreview { get; set; }

        internal static string DescribeStyle(SplashStyle style)
        {
            switch (style)
            {
                case SplashStyle.Cinema: return Loc.StyleCinemaHint;
                case SplashStyle.Showcase: return Loc.StyleShowcaseHint;
                case SplashStyle.Gallery: return Loc.StyleGalleryHint;
                case SplashStyle.Plinth: return Loc.StylePlinthHint;
                case SplashStyle.Drawer: return Loc.StyleDrawerHint;
                case SplashStyle.Band: return Loc.StyleBandHint;
                case SplashStyle.TextMode: return Loc.StyleTextModeHint;
                case SplashStyle.TextModeDark: return Loc.StyleTextModeDarkHint;
                case SplashStyle.PopFrost: return Loc.StylePopFrostHint;
                case SplashStyle.SwingFrost: return Loc.StyleSwingFrostHint;
                case SplashStyle.MeetFrost: return Loc.StyleMeetFrostHint;
                case SplashStyle.RiseFrost: return Loc.StyleRiseFrostHint;
                case SplashStyle.LootDrop: return Loc.StyleLootDropHint;
                case SplashStyle.LockOn: return Loc.StyleLockOnHint;
                case SplashStyle.Showdown: return Loc.StyleShowdownHint;
                case SplashStyle.Focus: return Loc.StyleFocusHint;
                case SplashStyle.Slant: return Loc.StyleSlantHint;
                case SplashStyle.IrisGloss: return Loc.StyleIrisGlossHint;
                case SplashStyle.SlateGloss: return Loc.StyleSlateGlossHint;
                case SplashStyle.Inset: return Loc.StyleInsetHint;
                case SplashStyle.Wing: return Loc.StyleWingHint;
                case SplashStyle.Masthead: return Loc.StyleMastheadHint;
                case SplashStyle.Haze: return Loc.StyleHazeHint;
                case SplashStyle.Diptych: return Loc.StyleDiptychHint;
                case SplashStyle.Random: return Loc.StyleRandomHint;
                default: return Loc.StyleClassicHint;
            }
        }

        /// <summary>
        /// One page, most used first: the look, when the splash closes, games with their own settings; everything
        /// rarely changed sits in a collapsed Advanced section.
        /// </summary>
        /// <param name="resolveGameName">Name of a game in the library for a game ID, or null.</param>
        /// <param name="preview">Shows the splash screen with the current settings, or null when it cannot.</param>
        public SplashAddonSettingsView(IList<string> platforms, Func<string, string> resolveGameName, Action preview)
            : this(platforms, resolveGameName, preview, null)
        {
        }

        internal SplashAddonSettingsView(IList<string> platforms, Func<string, string> resolveGameName, Action preview, SettingsTheme theme)
        {
            _theme = theme ?? SettingsTheme.Resolve();
            var root = new StackPanel { Margin = new Thickness(22), MaxWidth = 1080 };
            root.Children.Add(Appearance(preview, out var galleryButton));

            // The look options, collapsed (most people never change them); shown only when Custom, the one style that
            // uses them, is the style or some game's own style.
            var options = new StackPanel { Margin = new Thickness(0, 14, 0, 0) };
            options.Children.Add(Choice(Loc.LogoPositionLabel, "LogoPosition",
                Option(LogoPlacement.BottomLeft, Loc.LogoBottomLeft),
                Option(LogoPlacement.BottomCenter, Loc.LogoBottomCenter),
                Option(LogoPlacement.BottomRight, Loc.LogoBottomRight),
                Option(LogoPlacement.Center, Loc.LogoCenter),
                Option(LogoPlacement.TopLeft, Loc.LogoTopLeft),
                Option(LogoPlacement.TopRight, Loc.LogoTopRight)));
            options.Children.Add(PercentSlider(Loc.LogoWidth, "LogoWidthPercent", Loc.LogoWidthHint));
            options.Children.Add(PercentSlider(Loc.BackgroundDim, "BackgroundDimPercent", null));
            options.Children.Add(Toggle(Loc.VignetteToggle, "BackgroundVignette"));
            options.Children.Add(Toggle(Loc.ZoomToggle, "BackgroundZoom"));
            var customize = new Expander { Header = Heading("\uE790", Loc.CustomizeStyle), Content = options };
            var customCard = Section(customize, 12);
            customCard.SetBinding(VisibilityProperty,
                new Binding("ShowCustomOptions") { Converter = new BoolConverter(Visibility.Visible, Visibility.Collapsed) });
            root.Children.Add(customCard);

            var closing = new StackPanel();
            closing.Children.Add(Heading("\uE916", Loc.SectionClosing));
            string group = "CloseMode" + Guid.NewGuid().ToString("N");
            var auto = ModeOption(Loc.CloseWhenAppears, CloseMode.WhenGameAppears, group);
            var fixedMode = ModeOption(Loc.CloseFixed, CloseMode.FixedTime, group);
            var modes = new UniformGrid { Columns = 2, Margin = new Thickness(-4, 12, -4, 8), Children = { auto, fixedMode } };
            modes.SizeChanged += (s, e) => modes.Columns = e.NewSize.Width < 425 ? 1 : 2;
            closing.Children.Add(modes);
            var fixedTime = NumberField(Loc.FixedTimeSeconds, "SplashScreenDuration", null);
            fixedTime.SetBinding(VisibilityProperty, new Binding("AutoDetectFullscreen")
                { Converter = new BoolConverter(Visibility.Collapsed, Visibility.Visible) });
            closing.Children.Add(fixedTime);
            var tip = Hint(Loc.ManualCloseHint);
            tip.Margin = new Thickness(8, 0, 0, 0);
            closing.Children.Add(new DockPanel { Children = { Icon("\uE946", _theme.Soft, 14), tip } });
            root.Children.Add(Section(closing));

            var exceptions = new StackPanel();
            exceptions.Children.Add(Heading("\uE7FC", Loc.SectionGames));
            var explanation = Hint(Loc.ExceptionsTip);
            explanation.Margin = new Thickness(0, 8, 0, 16);
            exceptions.Children.Add(explanation);
            exceptions.Children.Add(new GameExceptionsEditor(resolveGameName, _theme));
            root.Children.Add(Section(exceptions));

            // ---------- Advanced (collapsed) ----------
            var advanced = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };

            // Desktop mode only; the hint says plainly that Fullscreen mode is not affected.
            advanced.Children.Add(Choice(Loc.DesktopSplashSize, "DesktopSplashSize",
                Option(DesktopSplashSize.FullScreen, Loc.SizeFullScreen),
                Option(DesktopSplashSize.Large, Loc.SizeLarge),
                Option(DesktopSplashSize.Small, Loc.SizeSmall),
                Option(DesktopSplashSize.PlayniteWindow, Loc.SizePlayniteWindow)));
            TextBlock sizeHint = Hint(Loc.DesktopSplashSizeHint);
            sizeHint.Margin = new Thickness(0, -5, 0, 10);
            advanced.Children.Add(sizeHint);

            advanced.Children.Add(Label(Loc.SectionAutoDetect));
            advanced.Children.Add(NumberField(Loc.MaximumWait, "MaximumWaitSeconds", Loc.MaximumWaitHint));
            var detection = new StackPanel();
            BindEnabled(detection, "AutoDetectFullscreen", inverse: false);
            detection.Children.Add(NumberField(Loc.MinimumDisplay, "MinimumDisplaySeconds", Loc.MinimumDisplayHint));
            detection.Children.Add(NumberField(Loc.DetectionDelay, "DetectionDelaySeconds", Loc.DetectionDelayHint));
            detection.Children.Add(Toggle(Loc.WindowedToggle, "DetectWindowedGames"));
            detection.Children.Add(Hint(Loc.WindowedHint));
            detection.Children.Add(Label(Loc.IgnoredProcesses));
            detection.Children.Add(Hint(Loc.IgnoredProcessesHint));
            detection.Children.Add(MultilineBox("IgnoredProcessNamesText", 70));
            advanced.Children.Add(detection);

            var platformTimes = new StackPanel();
            BindEnabled(platformTimes, "AutoDetectFullscreen", inverse: true);
            platformTimes.Children.Add(Label(Loc.SectionPlatformTimes));
            platformTimes.Children.Add(Toggle(Loc.PlatformTimersToggle, "UsePlatformSpecificTimers"));
            var platformEditor = new PlatformListEditor(platforms, _theme);
            BindEnabled(platformEditor, "UsePlatformSpecificTimers", inverse: false);
            platformTimes.Children.Add(platformEditor);
            platformTimes.Children.Add(Hint(Loc.PriorityHint));
            advanced.Children.Add(platformTimes);

            advanced.Children.Add(Label(Loc.SectionDiagnostics));
            advanced.Children.Add(Toggle(Loc.DiagnosticsToggle, "EnableDiagnosticLogging"));
            advanced.Children.Add(Hint(Loc.DiagnosticsHint));

            root.Children.Add(Section(new Expander
            {
                Header = Heading("\uE713", Loc.SectionAdvanced), Content = advanced
            }, 12));

            var settingsPage = new ScrollViewer
            {
                Style = null, FontFamily = new FontFamily("Segoe UI"), FontSize = 14, Foreground = _theme.Ink,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = root
            };
            _theme.Apply(settingsPage);
            var pages = new Grid { Background = _theme.Canvas, Children = { settingsPage } };

            Content = pages;
            galleryButton.Click += (s, e) =>
            {
                if (!(DataContext is SplashAddonSettings settings))
                {
                    return;
                }

                StyleGallery gallery = null;
                gallery = new StyleGallery(settings, History, GalleryGames, GalleryPreview, _theme, () =>
                {
                    pages.Children.Remove(gallery);
                    settingsPage.Visibility = Visibility.Visible;
                    galleryButton.Focus();
                });
                settingsPage.Visibility = Visibility.Collapsed;
                pages.Children.Add(gallery);
            };
        }

        /// <summary>One option of the "when to close" choice.</summary>
        private static RadioButton ModeOption(string text, CloseMode mode, string group)
        {
            var option = new RadioButton
            {
                Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center },
                GroupName = group,
                Margin = new Thickness(4)
            };
            option.SetBinding(System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty,
                new Binding("CloseMode") { Converter = new ModeConverter(mode), UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
            return option;
        }

        private static KeyValuePair<object, string> Option(object value, string label) => new KeyValuePair<object, string>(value, label);

        /// <summary>Random, a line, the optional game reset and all styles, regardless of favorites.</summary>
        private static List<object> StyleChoices(bool withDefault, SettingsTheme theme)
        {
            var items = StyleList.Choices(withDefault)
                .Select(style => (object)Option(style, style.HasValue ? StyleList.Name(style.Value) : Loc.GameDefault))
                .ToList();
            items.Insert(1, new ComboBoxItem
            {
                Content = new Border
                {
                    Height = 1,
                    Background = theme.Edge,
                    Opacity = 0.7,
                    SnapsToDevicePixels = true,
                    Margin = new Thickness(0, 3, 0, 3)
                },
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                IsEnabled = false,
                Focusable = false,
                IsHitTestVisible = false,
                Padding = new Thickness(4, 0, 4, 0)
            });
            return items;
        }

        private static UIElement Choice(string label, string path, params KeyValuePair<object, string>[] options)
        {
            return Choice(label, path, (System.Collections.IEnumerable)options);
        }

        private static UIElement Choice(string label, string path, System.Collections.IEnumerable options)
        {
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock
            {
                Text = label,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 5)
            });

            var combo = new ComboBox
            {
                ItemsSource = options,
                DisplayMemberPath = "Value",
                SelectedValuePath = "Key",
                MaxWidth = 280, MinWidth = 200,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 0, 0, 10)
            };
            System.Windows.Automation.AutomationProperties.SetName(combo, label);
            combo.SetBinding(Selector.SelectedValueProperty,
                new Binding(path) { Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
            panel.Children.Add(combo);
            return panel;
        }

        /// <summary>A 0–90% slider with the current value shown next to it.</summary>
        private UIElement PercentSlider(string label, string path, string hint)
        {
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock
            {
                Text = label,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 5)
            });

            var row = new DockPanel { Margin = new Thickness(0, 0, 0, hint == null ? 15 : 5) };
            var slider = new Slider
            {
                Minimum = 0,
                Maximum = SplashAddonSettings.MaxPercent,
                SmallChange = 1,
                LargeChange = 5,
                TickFrequency = 1,
                IsSnapToTickEnabled = true,
                VerticalAlignment = VerticalAlignment.Center
            };
            slider.SetBinding(RangeBase.ValueProperty,
                new Binding(path) { Mode = BindingMode.TwoWay, Converter = IntToDouble, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
            System.Windows.Automation.AutomationProperties.SetName(slider, label);

            var value = new TextBlock { Width = 50, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            value.SetBinding(TextBlock.TextProperty, new Binding(path) { StringFormat = "{0}%" });
            DockPanel.SetDock(value, Dock.Right);
            value.Foreground = _theme.Accent;
            row.Children.Add(value);
            row.Children.Add(slider);
            panel.Children.Add(row);

            if (hint != null)
            {
                TextBlock hintBlock = Hint(hint);
                hintBlock.Margin = new Thickness(0, 0, 0, 15);
                panel.Children.Add(hintBlock);
            }

            return panel;
        }

        /// <summary>
        /// Games with their own settings in one table: each row shows the game's name, its style, whether its splash
        /// screen is as set for all games, off or has a fixed time (with the seconds), and a Remove button. Games are
        /// added from the game context menu.
        /// </summary>
        private sealed class GameExceptionsEditor : StackPanel
        {
            private readonly Func<string, string> _resolveName;
            private readonly SettingsTheme _theme;
            private readonly StackPanel _rows = new StackPanel();
            private readonly Grid _header = new Grid();
            private SplashAddonSettings _settings;

            public GameExceptionsEditor(Func<string, string> resolveName, SettingsTheme theme)
            {
                _resolveName = resolveName;
                _theme = theme;
                AddColumns(_header);
                _header.ClipToBounds = true;
                _header.SetValue(TextBlock.ForegroundProperty, _theme.Soft);
                AddToGrid(_header, new TextBlock { Text = Loc.GameColumn, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 5) }, 0, 0);
                AddToGrid(_header, new TextBlock { Text = Loc.StyleLabel, FontWeight = FontWeights.SemiBold, Margin = new Thickness(5, 0, 0, 5) }, 0, 1);
                AddToGrid(_header, new TextBlock { Text = Loc.SplashColumn, FontWeight = FontWeights.SemiBold, Margin = new Thickness(5, 0, 0, 5) }, 0, 2);
                AddToGrid(_header, new TextBlock { Text = Loc.TimeColumn, FontWeight = FontWeights.SemiBold, Margin = new Thickness(5, 0, 0, 5) }, 0, 3);
                Children.Add(_header);
                Children.Add(_rows);

                DataContextChanged += (s, e) => Attach(e.NewValue as SplashAddonSettings);
                Unloaded += (s, e) => Attach(null);
                Loaded += (s, e) =>
                {
                    if (_settings == null)
                    {
                        Attach(DataContext as SplashAddonSettings);
                    }
                };
            }

            private void Attach(SplashAddonSettings settings)
            {
                if (_settings != null)
                {
                    _settings.PropertyChanged -= OnSettingsChanged;
                }

                _settings = settings;
                if (_settings != null)
                {
                    _settings.PropertyChanged += OnSettingsChanged;
                }

                Rebuild();
            }

            // Changing a row, removing a game, or Cancel in the settings dialog replaces a whole list.
            private void OnSettingsChanged(object sender, PropertyChangedEventArgs e)
            {
                if (e.PropertyName == "GameSpecificDurations" || e.PropertyName == "ExcludedGameIds" || e.PropertyName == "GameStyles")
                {
                    Rebuild();
                }
            }

            private void Rebuild()
            {
                _rows.Children.Clear();
                if (_settings == null)
                {
                    return;
                }

                List<GameEntry> games = GameEntries.Sort(_settings.GamesWithOwnSettings, _resolveName);
                _header.Visibility = games.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
                if (games.Count == 0)
                {
                    TextBlock empty = Hint(Loc.NoGames, _theme);
                    empty.Margin = new Thickness(0, 0, 0, 5);
                    _rows.Children.Add(empty);
                    return;
                }

                foreach (GameEntry game in games)
                {
                    _rows.Children.Add(CreateRow(game));
                }
            }

            private static void AddColumns(Grid grid)
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                grid.ColumnDefinitions.Add(new ColumnDefinition());
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(157) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(148) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(77) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(39) });
                // Keep all actions in view on a narrow panel. Move the title above its controls.
                grid.SizeChanged += (sender, e) =>
                {
                    if (!e.WidthChanged || grid.Children.Count == 0) return;
                    bool narrow = e.NewSize.Width < 550;
                    if (grid.Parent is GameExceptionsEditor)
                    {
                        grid.Height = narrow ? 0 : double.NaN;
                        return;
                    }
                    var star = new GridLength(1, GridUnitType.Star);
                    grid.ColumnDefinitions[0].Width = narrow ? new GridLength(0) : star;
                    grid.ColumnDefinitions[1].Width = narrow ? star : new GridLength(157);
                    grid.ColumnDefinitions[2].Width = narrow ? star : new GridLength(148);
                    grid.ColumnDefinitions[3].Width = new GridLength(narrow ? 62 : 77);
                    var name = (TextBlock)grid.Children[0];
                    Grid.SetColumnSpan(name, narrow ? 5 : 1);
                    name.Margin = narrow ? new Thickness(5, 6, 0, 5) : new Thickness(0);
                    foreach (UIElement control in grid.Children)
                        Grid.SetRow(control, narrow && control != name ? 1 : 0);
                };
            }

            private UIElement CreateRow(GameEntry game)
            {
                GameSplashMode current = _settings.GetGameSplashMode(game.Id);
                var row = new Grid { Margin = new Thickness(0, 0, 0, 4) };
                AddColumns(row);

                AddToGrid(row, new TextBlock
                {
                    Text = game.Name ?? Loc.UnknownGame(game.Id),
                    ToolTip = game.Name ?? game.Id,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    VerticalAlignment = VerticalAlignment.Center,
                    Opacity = game.Name == null ? 0.6 : 1.0
                }, 0, 0);

                // The game's own style, or Default (the style from the settings). A game whose splash screen is off
                // shows none, so its style is greyed out.
                List<object> styles = StyleChoices(withDefault: true, _theme);
                SplashStyle? own = _settings.GetGameStyle(game.Id);
                var style = new ComboBox
                {
                    ItemsSource = styles,
                    DisplayMemberPath = "Value",
                    SelectedItem = styles.OfType<KeyValuePair<object, string>>().First(item => Equals(item.Key, own)),
                    ToolTip = Loc.StyleLabel,
                    Margin = new Thickness(5, 0, 0, 0),
                    IsEnabled = current != GameSplashMode.Off,
                    Opacity = current != GameSplashMode.Off ? 1.0 : 0.5
                };

                // Applied after the selection event, as it rebuilds the rows (and this combo box with them).
                style.SelectionChanged += (s, e) =>
                {
                    if (style.SelectedItem is KeyValuePair<object, string> picked)
                    {
                        var chosen = (SplashStyle?)picked.Key;
                        Dispatcher.BeginInvoke((Action)(() => _settings?.SetGameStyle(new[] { game.Id }, chosen)));
                    }
                };
                AddToGrid(row, style, 0, 1);

                var modes = new[] { GameSplashMode.Default, GameSplashMode.FixedTime, GameSplashMode.Off };
                var mode = new ComboBox
                {
                    ItemsSource = new[] { Loc.GameDefault, Loc.GameFixedTime, Loc.GameSplashOff },
                    SelectedIndex = Array.IndexOf(modes, current),
                    ToolTip = Loc.SplashColumn,
                    Margin = new Thickness(5, 0, 0, 0)
                };

                mode.SelectionChanged += (s, e) =>
                {
                    GameSplashMode chosen = modes[Math.Max(0, mode.SelectedIndex)];
                    Dispatcher.BeginInvoke((Action)(() => _settings?.SetGameSplashMode(game.Id, chosen)));
                };
                AddToGrid(row, mode, 0, 2);

                if (current == GameSplashMode.FixedTime)
                {
                    int seconds0;
                    _settings.GameSpecificDurations.TryGetValue(game.Id, out seconds0);
                    var seconds = new TextBox
                    {
                        Text = seconds0.ToString(CultureInfo.InvariantCulture),
                        ToolTip = Loc.TimeColumn,
                        TextAlignment = TextAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(5, 0, 0, 0)
                    };

                    // Written straight into the dictionary: replacing it would rebuild the rows and lose the caret.
                    // Invalid or zero values are reported by the settings check on Save.
                    seconds.TextChanged += (s, e) =>
                    {
                        if (_settings?.GameSpecificDurations != null && int.TryParse(seconds.Text.Trim(), out int value))
                        {
                            _settings.GameSpecificDurations[game.Id] = value;
                        }
                    };
                    AddToGrid(row, seconds, 0, 3);
                }

                var remove = RemoveButton(_theme);
                remove.Click += (s, e) => _settings?.ForgetGame(game.Id);
                AddToGrid(row, remove, 0, 4);
                return row;
            }
        }

        /// <summary>Rows of platform + seconds, with buttons to add and remove rows.</summary>
        private sealed class PlatformListEditor : StackPanel
        {
            private readonly IList<string> _platforms;
            private readonly SettingsTheme _theme;
            private readonly StackPanel _rows = new StackPanel();
            private SplashAddonSettings _settings;
            private ObservableCollection<PlatformDuration> _collection;

            public PlatformListEditor(IList<string> platforms, SettingsTheme theme)
            {
                _platforms = platforms ?? new List<string>();
                _theme = theme;
                Margin = new Thickness(0, 0, 0, 10);

                var header = new Grid();
                header.ColumnDefinitions.Add(new ColumnDefinition { MaxWidth = 310 });
                header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(92) });
                header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(39) });
                AddToGrid(header, new TextBlock { Text = Loc.PlatformColumn, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 5) }, 0, 0);
                AddToGrid(header, new TextBlock { Text = Loc.TimeColumn, FontWeight = FontWeights.SemiBold, Margin = new Thickness(5, 0, 0, 5) }, 0, 1);
                Children.Add(header);
                Children.Add(_rows);

                var add = new Button
                {
                    Content = Loc.AddPlatform,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    Padding = new Thickness(12, 4, 12, 4),
                    Margin = new Thickness(0, 6, 0, 0)
                };
                add.Click += (s, e) => _collection?.Add(new PlatformDuration());
                Children.Add(add);

                DataContextChanged += (s, e) => Attach(e.NewValue as SplashAddonSettings);

                // Let go of the settings when the dialog closes, so closed pages are not kept alive by event handlers.
                Unloaded += (s, e) => Attach(null);
                Loaded += (s, e) =>
                {
                    if (_settings == null)
                    {
                        Attach(DataContext as SplashAddonSettings);
                    }
                };
            }

            private void Attach(SplashAddonSettings settings)
            {
                if (_settings != null)
                {
                    _settings.PropertyChanged -= OnSettingsChanged;
                }

                _settings = settings;
                if (_settings != null)
                {
                    _settings.PropertyChanged += OnSettingsChanged;
                }

                AttachCollection(_settings?.PlatformDurations);
            }

            private void OnSettingsChanged(object sender, PropertyChangedEventArgs e)
            {
                // Cancel in the settings dialog replaces the whole collection.
                if (e.PropertyName == "PlatformDurations")
                {
                    AttachCollection(_settings?.PlatformDurations);
                }
            }

            private void AttachCollection(ObservableCollection<PlatformDuration> collection)
            {
                if (_collection != null)
                {
                    _collection.CollectionChanged -= OnCollectionChanged;
                }

                _collection = collection;
                if (_collection != null)
                {
                    _collection.CollectionChanged += OnCollectionChanged;
                }

                Rebuild();
            }

            private void OnCollectionChanged(object sender, NotifyCollectionChangedEventArgs e) => Rebuild();

            private void Rebuild()
            {
                _rows.Children.Clear();
                if (_collection == null)
                {
                    return;
                }

                foreach (PlatformDuration entry in _collection)
                {
                    _rows.Children.Add(CreateRow(entry));
                }
            }

            private UIElement CreateRow(PlatformDuration entry)
            {
                var row = new Grid { Margin = new Thickness(0, 0, 0, 4) };
                row.ColumnDefinitions.Add(new ColumnDefinition { MaxWidth = 310 });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(92) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var choices = new List<string>(_platforms);
                if (!string.IsNullOrEmpty(entry.Platform) && !choices.Contains(entry.Platform))
                {
                    choices.Add(entry.Platform);
                }

                var combo = new ComboBox { ItemsSource = choices };
                combo.SetBinding(Selector.SelectedItemProperty,
                    new Binding("Platform") { Source = entry, Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
                AddToGrid(row, combo, 0, 0);

                var seconds = new TextBox { Width = 80, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(5, 0, 0, 0) };
                seconds.SetBinding(TextBox.TextProperty,
                    new Binding("Seconds") { Source = entry, Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
                AddToGrid(row, seconds, 0, 1);

                var remove = RemoveButton(_theme);
                remove.Click += (s, e) => _collection?.Remove(entry);
                AddToGrid(row, remove, 0, 2);
                return row;
            }
        }

        private static void AddToGrid(Grid grid, UIElement element, int row, int column)
        {
            Grid.SetRow(element, row);
            Grid.SetColumn(element, column);
            grid.Children.Add(element);
        }

        private static void BindEnabled(FrameworkElement element, string path, bool inverse)
        {
            element.SetBinding(IsEnabledProperty, new Binding(path) { Converter = inverse ? Inverse : null });
            element.SetBinding(OpacityProperty, new Binding("IsEnabled")
            {
                RelativeSource = RelativeSource.Self,
                Converter = DimWhenDisabled
            });
        }

        private static TextBlock Icon(string glyph, Brush color, double size = 16) => new TextBlock
        {
            Style = null, Text = glyph, FontFamily = new FontFamily("Segoe MDL2 Assets"),
            Foreground = color, FontSize = size, VerticalAlignment = VerticalAlignment.Center
        };

        internal static Button ActionButton(string name, string glyph, bool primary, SettingsTheme theme, out TextBlock text)
        {
            var ink = primary ? theme.OnAccent : theme.Ink;
            text = new TextBlock
            {
                Text = name, Foreground = ink, FontSize = primary ? 15 : 14, FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(9, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center
            };
            var row = new StackPanel { Orientation = Orientation.Horizontal, Children = { Icon(glyph, ink), text } };
            var button = new Button
            {
                Style = theme.ActionButton(primary), Content = row, MinHeight = 44,
                Padding = new Thickness(primary ? 18 : 13, 6, primary ? 18 : 13, 6)
            };
            System.Windows.Automation.AutomationProperties.SetName(button, name);
            return button;
        }

        private Border Appearance(Action preview, out Button galleryButton)
        {
            var picker = new ComboBox
            {
                Name = "DefaultStyle", Style = _theme.Picker(heading: true),
                DisplayMemberPath = "Value", SelectedValuePath = "Key", ItemsSource = StyleChoices(withDefault: false, _theme),
                FontSize = 28, FontWeight = FontWeights.SemiBold, Margin = new Thickness(-2, 2, 0, 5),
                HorizontalAlignment = HorizontalAlignment.Left, ToolTip = Loc.StyleLabel
            };
            picker.SetBinding(Selector.SelectedValueProperty, new Binding("Style")
                { Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
            System.Windows.Automation.AutomationProperties.SetName(picker, Loc.MenuDefaultStyle);
            var hint = Hint(string.Empty);
            hint.Foreground = _theme.Soft;
            hint.Margin = new Thickness(0, 0, 0, 10);
            hint.SetBinding(TextBlock.TextProperty, new Binding("Style") { Converter = StyleDescription });

            var gallery = ActionButton(Loc.StyleGalleryTitle, "\uE80A", true, _theme, out _);
            gallery.Name = "OpenGallery";
            galleryButton = gallery;
            gallery.Margin = new Thickness(0, 5, 9, 0);
            var play = ActionButton(Loc.Preview, "\uE768", false, _theme, out _);
            play.Margin = new Thickness(0, 5, 0, 0);
            play.IsEnabled = preview != null;
            play.ToolTip = Loc.PreviewTooltip;
            play.Click += (s, e) => preview?.Invoke();
            var actions = new WrapPanel { Children = { gallery, play } };
            var eyebrow = new TextBlock
            {
                Text = Loc.MenuDefaultStyle, FontWeight = FontWeights.SemiBold,
                FontSize = 13, Foreground = _theme.Soft, TextWrapping = TextWrapping.Wrap
            };
            var copy = new StackPanel
            {
                VerticalAlignment = VerticalAlignment.Center, Children = { eyebrow, picker, hint, actions }
            };

            var artwork = GalleryArtwork.CreatePortal(_theme, picker);
            var sample = new Viewbox
            {
                Child = artwork, Stretch = Stretch.Uniform, Margin = new Thickness(24, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center, ToolTip = Loc.StyleGalleryTitle,
                Cursor = Cursors.Hand
            };
            sample.MouseLeftButtonUp += (s, e) =>
            {
                e.Handled = true;
                gallery.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            };
            RenderOptions.SetBitmapScalingMode(sample, BitmapScalingMode.HighQuality);
            var content = new Grid { Margin = new Thickness(0, 20, 0, 20) };
            content.ColumnDefinitions.Add(new ColumnDefinition());
            var artColumn = new ColumnDefinition { Width = new GridLength(0.89, GridUnitType.Star), MaxWidth = 355 };
            content.ColumnDefinitions.Add(artColumn);
            AddToGrid(content, copy, 0, 0);
            AddToGrid(content, sample, 0, 1);
            content.SizeChanged += (s, e) =>
            {
                double width = e.NewSize.Width;
                double min = gallery.DesiredSize.Width + play.DesiredSize.Width + 2;
                artColumn.MaxWidth = Math.Min(355, Math.Max(0, width - min));
                sample.Visibility = width - min < 185 ? Visibility.Collapsed : Visibility.Visible;
                if (sample.Visibility == Visibility.Collapsed) artColumn.MaxWidth = 0;
            };

            return Section(content, 0);
        }

        private Border Section(UIElement body, int vertical = 18) => new Border
        {
            Background = _theme.Surface, BorderBrush = _theme.Line, BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(9), Padding = new Thickness(20, vertical, 20, vertical),
            Margin = new Thickness(0, 0, 0, 16), Child = body
        };

        private DockPanel Heading(string glyph, string text)
        {
            var icon = Icon(glyph, _theme.Accent, 17);
            icon.Margin = new Thickness(0, 0, 10, 0);
            return new DockPanel
            {
                Children =
                {
                    icon, new TextBlock { Text = text, FontSize = 17, TextWrapping = TextWrapping.Wrap,
                        FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center }
                }
            };
        }

        private static Button RemoveButton(SettingsTheme theme)
        {
            var button = new Button
            {
                Content = Icon("\uE74D", theme.Soft, 14), ToolTip = Loc.Remove,
                Width = 33, Height = 33, Margin = new Thickness(6, 0, 0, 0)
            };
            System.Windows.Automation.AutomationProperties.SetName(button, Loc.Remove);
            return button;
        }

        private static TextBlock Label(string text)
        {
            return new TextBlock
            {
                Text = text,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 10, 0, 5)
            };
        }

        private TextBlock Hint(string text) => Hint(text, _theme);

        private static TextBlock Hint(string text, SettingsTheme theme)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = 13,
                Foreground = theme.Soft,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10)
            };
        }

        private static CheckBox Toggle(string text, string path, bool bold = false)
        {
            var checkBox = new CheckBox
            {
                Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center },
                FontWeight = bold ? FontWeights.Bold : FontWeights.Normal,
                Margin = new Thickness(0, 0, 0, 10)
            };
            checkBox.SetBinding(System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty,
                new Binding(path) { UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
            return checkBox;
        }

        private FrameworkElement NumberField(string label, string path, string hint)
        {
            var panel = new StackPanel { Margin = new Thickness(0, 3, 0, 9) };
            var box = new TextBox { Width = 84, TextAlignment = TextAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
            System.Windows.Automation.AutomationProperties.SetName(box, label);
            box.SetBinding(TextBox.TextProperty, new Binding(path) { UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
            DockPanel.SetDock(box, Dock.Right);
            var title = new TextBlock
            {
                Text = label, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap,
                VerticalAlignment = VerticalAlignment.Center
            };
            panel.Children.Add(new DockPanel { Children = { box, title } });
            if (hint != null)
            {
                TextBlock hintBlock = Hint(hint);
                hintBlock.Margin = new Thickness(0, 0, 0, 5);
                panel.Children.Add(hintBlock);
            }
            return panel;
        }

        private static TextBox MultilineBox(string path, double height)
        {
            var box = new TextBox
            {
                Height = height,
                AcceptsReturn = true,
                AcceptsTab = false,
                TextWrapping = TextWrapping.NoWrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Top,
                Padding = new Thickness(5),
                FontFamily = new FontFamily("Consolas"),
                Margin = new Thickness(0, 0, 0, 10)
            };
            box.SetBinding(TextBox.TextProperty, new Binding(path) { UpdateSourceTrigger = UpdateSourceTrigger.LostFocus });

            // The settings dialog may treat Enter as "Save"; keep Enter inside the text box instead.
            box.PreviewKeyDown += (sender, e) =>
            {
                if (e.Key != Key.Enter && e.Key != Key.Return)
                {
                    return;
                }

                int caret = box.SelectionStart;
                box.SelectedText = Environment.NewLine;
                box.SelectionLength = 0;
                box.CaretIndex = caret + Environment.NewLine.Length;
                e.Handled = true;
            };

            return box;
        }

        /// <summary>Slider values are doubles, the settings store whole percents.</summary>
        private sealed class IntDoubleConverter : IValueConverter
        {
            public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            {
                return value is int number ? (double)number : 0.0;
            }

            public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            {
                return value is double number ? (int)Math.Round(number) : 0;
            }
        }

        /// <summary>One-way: a value derived from the selected style.</summary>
        private sealed class StyleConverter : IValueConverter
        {
            private readonly Func<SplashStyle, object> _convert;

            public StyleConverter(Func<SplashStyle, object> convert)
            {
                _convert = convert;
            }

            public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            {
                return _convert(value is SplashStyle style ? style : SplashStyle.Classic);
            }

            public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            {
                return Binding.DoNothing;
            }
        }

        /// <summary>A radio button of the "when to close" choice: checked for its own mode, checking it selects that mode.</summary>
        private sealed class ModeConverter : IValueConverter
        {
            private readonly CloseMode _mode;

            public ModeConverter(CloseMode mode)
            {
                _mode = mode;
            }

            public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            {
                return value is CloseMode mode && mode == _mode;
            }

            public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            {
                return value is bool isChecked && isChecked ? (object)_mode : Binding.DoNothing;
            }
        }

        private sealed class BoolConverter : IValueConverter
        {
            private readonly object _whenTrue;
            private readonly object _whenFalse;

            public BoolConverter(object whenTrue, object whenFalse)
            {
                _whenTrue = whenTrue;
                _whenFalse = whenFalse;
            }

            public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            {
                return value is bool b && b ? _whenTrue : _whenFalse;
            }

            public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            {
                return Equals(value, _whenTrue);
            }
        }
    }
}
