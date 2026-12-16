using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Playnite.SDK;

namespace SplashAddonPlus
{
    /// <summary>
    /// One short-lived STA per confirmed game choice. No windows, file cache or Playnite API access.
    /// Only color values and frozen bitmaps leave this thread. A normal splash and the large preview keep their own clocks.
    /// </summary>
    internal sealed class GalleryRenderer
    {
        private const int Width = 352;
        private const int Height = 198;
        private static readonly ILogger Logger = LogManager.GetLogger();

        [ThreadStatic]
        private static GalleryRenderer _current;
        internal static GalleryRenderer Current => _current;

        private readonly Dictionary<string, BitmapSource> _images = new Dictionary<string, BitmapSource>();
        private readonly Dictionary<(BitmapSource, double), BitmapSource> _blurs =
            new Dictionary<(BitmapSource, double), BitmapSource>();

        public static void Start(SplashSessionOptions options, SplashStyle[] styles, CancellationToken token,
            Dispatcher ui, Action<int, int> paletteReady, Action<SplashStyle, BitmapSource> ready, Action finished)
        {
            var thread = new Thread(() =>
            {
                try
                {
                    var renderer = new GalleryRenderer();
                    var sources = options.Images;
                    sources.Background = renderer.Prepare(sources.Background, token);
                    sources.Cover = renderer.Prepare(sources.Cover, token);
                    sources.Logo = renderer.Prepare(sources.Logo, token);
                    if (sources.Background == null && sources.Cover == null && sources.Logo == null)
                    {
                        return;
                    }

                    _current = renderer;
                    // Sample the decoded artwork once, entirely off the UI thread.
                    token.ThrowIfCancellationRequested();
                    int? background = ImageLoader.TintOf(renderer.ImageFor(sources.Background, 32));
                    int? cover = ImageLoader.TintOf(renderer.ImageFor(sources.Cover, 32));
                    int? logo = background == null && cover == null
                        ? ImageLoader.TintOf(renderer.ImageFor(sources.Logo, 32)) : null;
                    int primary = background ?? cover ?? logo ?? RarityTint.Neutral;
                    int secondary = cover ?? primary;
                    DispatcherOperation pending = ui.InvokeAsync(() => paletteReady(primary, secondary),
                        DispatcherPriority.Background, token);
                    foreach (SplashStyle style in styles)
                    {
                        if (token.IsCancellationRequested || ui.HasShutdownStarted)
                        {
                            return;
                        }
                        BitmapSource frame = null;
                        try
                        {
                            options.Style = style;
                            frame = Capture(options);
                        }
                        catch (Exception ex)
                        {
                            Logger.Warn(ex, "Could not render gallery thumbnail: " + style);
                        }

                        // Prepare the next image while the UI presents the previous one. Never build up a backlog.
                        pending.Task.Wait(token);
                        pending = ui.InvokeAsync(() => ready(style, frame), DispatcherPriority.Background, token);
                    }
                    pending.Task.Wait(token);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested) { }
                catch (Exception ex)
                {
                    Logger.Warn(ex, "Could not generate the gallery thumbnails.");
                }
                finally
                {
                    _current = null;
                    if (!ui.HasShutdownStarted)
                    {
                        // The owner also disposes cancelled requests after the worker stops using the token.
                        ui.InvokeAsync(finished, DispatcherPriority.Background);
                    }
                    Dispatcher.FromThread(Thread.CurrentThread)?.InvokeShutdown();
                }
            })
            {
                Name = "Splash Plus gallery",
                IsBackground = true,
                Priority = ThreadPriority.BelowNormal
            };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
        }

        // Decode each available local file once. Cap both dimensions, including tall covers.
        private string Prepare(string path, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            if (string.IsNullOrEmpty(path) || path.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
            if (!_images.ContainsKey(path))
            {
                _images[path] = ImageLoader.Load(path, 480, 480, cover: false);
            }
            return _images[path] == null ? null : path;
        }

        public BitmapSource ImageFor(string path, int width = 0)
        {
            if (path == null || !_images.TryGetValue(path, out BitmapSource image) || image == null)
            {
                return null;
            }

            // The palette and tint samplers deliberately ask for very small inputs.
            if (width > 0 && width <= 32 && image.PixelWidth > width)
            {
                double scale = (double)width / image.PixelWidth;
                var tiny = new TransformedBitmap(image, new ScaleTransform(scale, scale));
                tiny.Freeze();
                return tiny;
            }
            return image;
        }

        public BitmapSource Blur(BitmapSource source, double radius)
        {
            if (!_blurs.TryGetValue((source, radius), out BitmapSource bitmap))
            {
                bitmap = StyleKit.RenderBlur(source, radius);
                _blurs.Add((source, radius), bitmap);
            }
            return bitmap;
        }

        private static BitmapSource Capture(SplashSessionOptions options)
        {
            ISplashScene scene = SplashSession.CreateScene(options);
            var root = (FrameworkElement)scene.Root;
            RenderOptions.SetBitmapScalingMode(root, BitmapScalingMode.HighQuality);
            root.Width = Width;
            root.Height = Height;
            root.Measure(new Size(Width, Height));
            root.Arrange(new Rect(0, 0, Width, Height));
            root.UpdateLayout();
            scene.LoadImagesAsync(options.Images, new MonitorArea { Width = Width, Height = Height });
            root.UpdateLayout();
            var bitmap = new RenderTargetBitmap(Width, Height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(root);
            bitmap.Freeze();
            return bitmap;
        }
    }

    internal static class SceneAnimation
    {
        // Sample WPF's own easing and keyframes without playing the intro or advancing any global clock.
        private static readonly TimeSpan FrameTime = TimeSpan.FromSeconds(3.2);

        public static void PlayAnimation(this IAnimatable target, DependencyProperty property, AnimationTimeline animation)
        {
            if (GalleryRenderer.Current == null || animation == null)
            {
                target.BeginAnimation(property, animation);
                return;
            }

            if (!animation.BeginTime.HasValue || animation.BeginTime.Value > FrameTime)
            {
                return;
            }

            var element = (DependencyObject)target;
            object initial = element.GetValue(property);
            var clock = animation.CreateClock();
            clock.Controller.SeekAlignedToLastTick(FrameTime - animation.BeginTime.Value, TimeSeekOrigin.BeginTime);
            if (clock.CurrentState != ClockState.Stopped)
            {
                element.SetValue(property, clock.GetCurrentValue(initial, initial));
            }
            clock.Controller.Remove();
        }
    }
}
