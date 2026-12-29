using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace OpenNetMeter.Screenshots;

/// <summary>One composed image the run produced.</summary>
internal sealed record Composed(Composition Composition, string Path, int Width, int Height, bool Changed);

/// <summary>
/// Puts captured images on a branded background with a headline: the Store's screenshots, the cards shown when a
/// link is shared, the Store's art. They are drawn by the same renderer as the app, at exactly the size asked for.
/// </summary>
/// <param name="languageFont">The font the app uses for the run's language, when that is not the default one.</param>
internal sealed class Composer(string rawDirectory, string outDirectory, string logoPath, string? languageFont = null)
{
    public const string ProductName = "OpenNetMeter";

    // The website's colours (app/globals.css there): slate and teal, with peach for what should stand out.
    private static readonly Color Slate900 = Color.Parse("#0F172A");
    private static readonly Color Slate800 = Color.Parse("#1E293B");
    private static readonly Color Teal950 = Color.Parse("#0A2F2D");
    private static readonly IBrush White = Brushes.White;
    private static readonly IBrush Muted = new SolidColorBrush(Color.Parse("#CBD5E1"));
    private static readonly IBrush Accent = new SolidColorBrush(Color.Parse("#FB923C"));
    private readonly FontFamily font = new(languageFont is null ? "Segoe UI" : $"{languageFont}, Segoe UI");

    // The logo's largest drawing is 256 pixels; larger than that it would blur.
    private const double LogoPixels = 256;

    public Composed Compose(Composition composition)
    {
        var width = (int)composition.Size[0];
        var height = (int)composition.Size[1];
        // Everything is sized for a 1920 x 1080 image and follows from there.
        var unit = Math.Min(width / 1920.0, height / 1080.0);

        var images = new List<Bitmap>();
        try
        {
            foreach (var shot in composition.Shots)
            {
                var file = Path.Combine(rawDirectory, shot + ".png");
                if (!File.Exists(file))
                    throw new FileNotFoundException($"Composition \"{composition.Id}\" uses {shot}.png, which hasn't been captured; run without --only first.");
                images.Add(new Bitmap(file));
            }

            using var logo = new Bitmap(logoPath);
            Control content = composition.Layout switch
            {
                CompositionLayout.Side => Side(composition, images, logo, unit),
                CompositionLayout.Stack => Stack(composition, images, logo, unit),
                CompositionLayout.Logo => LogoOnly(composition, logo, Math.Min(width, height) / 1080.0),
                _ => throw new InvalidOperationException($"Unknown layout {composition.Layout}.")
            };

            var window = new Window
            {
                Width = width,
                Height = height,
                SystemDecorations = SystemDecorations.None,
                Background = new LinearGradientBrush
                {
                    StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                    EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                    GradientStops = { new GradientStop(Slate900, 0), new GradientStop(Slate800, 0.55), new GradientStop(Teal950, 1) }
                },
                FontFamily = font,
                Content = content
            };
            RenderOptions.SetTextRenderingMode(window, TextRenderingMode.Antialias);

            try
            {
                window.Show();
                using var bitmap = Renderer.Capture(window);
                if (bitmap.PixelSize.Width != width || bitmap.PixelSize.Height != height)
                    throw new InvalidOperationException($"Composition \"{composition.Id}\" came out {bitmap.PixelSize.Width} x {bitmap.PixelSize.Height} instead of {width} x {height}.");

                var path = Path.Combine(outDirectory, composition.Id.Replace('/', Path.DirectorySeparatorChar) + ".png");
                return new Composed(composition, path, width, height, Renderer.Save(bitmap, path));
            }
            finally
            {
                window.Close();
                Renderer.Pump();
            }
        }
        finally
        {
            foreach (var image in images)
                image.Dispose();
        }
    }

    private static Control Side(Composition composition, List<Bitmap> images, Bitmap logo, double unit)
    {
        if (images.Count != 1)
            throw new InvalidDataException($"Composition \"{composition.Id}\": the side layout shows exactly one image; use \"layout\": \"stack\" for several.");

        var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 28 * unit };
        words.Children.Add(Brand(logo, unit));
        AddWords(words, composition, unit, TextAlignment.Left);

        var grid = new Grid
        {
            Margin = new Thickness(88 * unit, 72 * unit),
            ColumnDefinitions = new ColumnDefinitions("32*,68*")
        };
        grid.Children.Add(words);
        var picture = Picture(images[0], unit);
        picture.Margin = new Thickness(64 * unit, 0, 0, 0);
        picture.HorizontalAlignment = HorizontalAlignment.Right;
        Grid.SetColumn(picture, 1);
        grid.Children.Add(picture);
        return grid;
    }

    private static Control Stack(Composition composition, List<Bitmap> images, Bitmap logo, double unit)
    {
        if (images.Count == 0)
            throw new InvalidDataException($"Composition \"{composition.Id}\": the stack layout needs at least one image in \"shots\".");

        var words = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Spacing = 22 * unit };
        var brand = Brand(logo, unit);
        brand.HorizontalAlignment = HorizontalAlignment.Center;
        words.Children.Add(brand);
        AddWords(words, composition, unit, TextAlignment.Center);

        var pictures = new StackPanel
        {
            Spacing = 44 * unit,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        foreach (var image in images)
        {
            var picture = Picture(image, unit);
            picture.HorizontalAlignment = HorizontalAlignment.Center;
            pictures.Children.Add(picture);
        }

        var grid = new Grid
        {
            Margin = new Thickness(88 * unit, 72 * unit),
            RowDefinitions = new RowDefinitions("Auto,*")
        };
        grid.Children.Add(words);
        // Small images (the widget) are shown as they are; large ones shrink to the room that is left.
        var room = new Viewbox { Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, Child = pictures, Margin = new Thickness(0, 48 * unit, 0, 0) };
        Grid.SetRow(room, 1);
        grid.Children.Add(room);
        return grid;
    }

    private static Control LogoOnly(Composition composition, Bitmap logo, double unit)
    {
        var size = Math.Min(LogoPixels, 256 * unit);
        var panel = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Spacing = 36 * unit };
        panel.Children.Add(LogoImage(logo, size));
        panel.Children.Add(new TextBlock
        {
            Text = ProductName,
            FontSize = 92 * unit,
            FontWeight = FontWeight.SemiBold,
            Foreground = White,
            HorizontalAlignment = HorizontalAlignment.Center
        });
        if (!string.IsNullOrWhiteSpace(composition.Headline))
        {
            panel.Children.Add(new TextBlock
            {
                Text = composition.Headline,
                FontSize = 40 * unit,
                Foreground = Muted,
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center,
                MaxWidth = 860 * unit,
                HorizontalAlignment = HorizontalAlignment.Center
            });
        }

        return panel;
    }

    private static StackPanel Brand(Bitmap logo, double unit)
    {
        var brand = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16 * unit };
        brand.Children.Add(LogoImage(logo, 60 * unit));
        brand.Children.Add(new TextBlock
        {
            Text = ProductName,
            FontSize = 34 * unit,
            FontWeight = FontWeight.SemiBold,
            Foreground = White,
            VerticalAlignment = VerticalAlignment.Center
        });
        return brand;
    }

    private static void AddWords(StackPanel panel, Composition composition, double unit, TextAlignment alignment)
    {
        if (!string.IsNullOrWhiteSpace(composition.Headline))
        {
            panel.Children.Add(new TextBlock
            {
                Text = composition.Headline,
                FontSize = 62 * unit,
                FontWeight = FontWeight.Bold,
                LineHeight = 72 * unit,
                Foreground = White,
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = alignment
            });
            panel.Children.Add(new Border
            {
                Width = 72 * unit,
                Height = 6 * unit,
                CornerRadius = new CornerRadius(3 * unit),
                Background = Accent,
                HorizontalAlignment = alignment == TextAlignment.Center ? HorizontalAlignment.Center : HorizontalAlignment.Left
            });
        }

        if (!string.IsNullOrWhiteSpace(composition.Text))
        {
            panel.Children.Add(new TextBlock
            {
                Text = composition.Text,
                FontSize = 30 * unit,
                LineHeight = 44 * unit,
                Foreground = Muted,
                TextWrapping = TextWrapping.Wrap,
                TextAlignment = alignment,
                MaxWidth = alignment == TextAlignment.Center ? 1300 * unit : double.PositiveInfinity
            });
        }
    }

    private static Image LogoImage(Bitmap logo, double size)
    {
        var image = new Image { Source = logo, Width = size, Height = size };
        RenderOptions.SetBitmapInterpolationMode(image, BitmapInterpolationMode.HighQuality);
        return image;
    }

    /// <summary>A captured image with a soft shadow, never drawn larger than its own pixels.</summary>
    private static Border Picture(Bitmap bitmap, double unit)
    {
        var image = new Image
        {
            Source = bitmap,
            Stretch = Stretch.Uniform,
            StretchDirection = StretchDirection.DownOnly
        };
        RenderOptions.SetBitmapInterpolationMode(image, BitmapInterpolationMode.HighQuality);

        return new Border
        {
            Child = image,
            VerticalAlignment = VerticalAlignment.Center,
            BoxShadow = new BoxShadows(new BoxShadow
            {
                OffsetY = 24 * unit,
                Blur = 64 * unit,
                Color = Color.FromArgb(0x80, 0, 0, 0)
            })
        };
    }
}
