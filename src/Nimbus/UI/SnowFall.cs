using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Nimbus.UI;

/// <summary>White flakes falling over the area this covers: behind the in-game widget menu and in its preview.</summary>
public sealed class SnowFall : Canvas
{
    private readonly List<Flake> _flakes = [];
    private readonly Random _random = new();
    private TimeSpan _lastFrame;

    public SnowFall()
    {
        IsHitTestVisible = false;
        ClipToBounds = true;
        Unloaded += (_, _) => Stop();
    }

    /// <summary>One flake per this many square pixels. The default gives about 110 on a 1080p window.</summary>
    public double AreaPerFlake { get; set; } = 18000;

    private sealed record Flake(Ellipse Shape, double Speed, double Drift, double Phase)
    {
        public double X { get; set; }
        public double Y { get; set; }
    }

    public void Start()
    {
        if (_flakes.Count > 0 || ActualWidth <= 0)
            return;

        // Capped so it stays light.
        int count = (int)Math.Clamp(ActualWidth * ActualHeight / AreaPerFlake, 30, 140);
        for (int i = 0; i < count; i++)
        {
            double size = 1.5 + _random.NextDouble() * 3;
            var shape = new Ellipse { Width = size, Height = size, Fill = Brushes.White, Opacity = 0.35 + _random.NextDouble() * 0.55 };
            var flake = new Flake(shape, 18 + size * 12 + _random.NextDouble() * 20, 8 + _random.NextDouble() * 18, _random.NextDouble() * Math.PI * 2)
            {
                X = _random.NextDouble() * ActualWidth,
                Y = _random.NextDouble() * ActualHeight,
            };
            _flakes.Add(flake);
            Children.Add(shape);
            SetLeft(shape, flake.X);
            SetTop(shape, flake.Y);
        }

        _lastFrame = TimeSpan.Zero;
        CompositionTarget.Rendering += Animate;
    }

    /// <summary>Freezes the flakes where they are (while the music card is dragged), and lets them fall again.</summary>
    public void Pause(bool pause)
    {
        if (_flakes.Count == 0)
            return;
        CompositionTarget.Rendering -= Animate;
        if (!pause)
        {
            _lastFrame = TimeSpan.Zero;
            CompositionTarget.Rendering += Animate;
        }
    }

    public void Stop()
    {
        CompositionTarget.Rendering -= Animate;
        _flakes.Clear();
        Children.Clear();
    }

    private void Animate(object? sender, EventArgs e)
    {
        var now = ((RenderingEventArgs)e).RenderingTime;
        double seconds = _lastFrame == TimeSpan.Zero ? 0 : Math.Min((now - _lastFrame).TotalSeconds, 0.1);
        _lastFrame = now;
        if (seconds <= 0)
            return;

        double t = now.TotalSeconds;
        foreach (var flake in _flakes)
        {
            flake.Y += flake.Speed * seconds;
            if (flake.Y > ActualHeight)
            {
                flake.Y = -6;
                flake.X = _random.NextDouble() * ActualWidth;
            }

            SetLeft(flake.Shape, flake.X + Math.Sin(t * 0.8 + flake.Phase) * flake.Drift);
            SetTop(flake.Shape, flake.Y);
        }
    }
}
