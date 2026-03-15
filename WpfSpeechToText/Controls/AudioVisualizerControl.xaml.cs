using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace WpfSpeechToText.Controls;

public partial class AudioVisualizerControl : UserControl
{
    private const int BarCount = 24;
    private const double BarWidth = 6;
    private const double BarGap = 4;
    private const double MinBarHeight = 8;
    private const double MaxBarHeight = 140;

    private readonly Rectangle[] _bars = new Rectangle[BarCount];
    private readonly double[] _targetHeights = new double[BarCount];
    private readonly double[] _currentHeights = new double[BarCount];
    private readonly Random _random = new();
    private DispatcherTimer? _animationTimer;

    public static readonly DependencyProperty IsActiveProperty =
        DependencyProperty.Register(nameof(IsActive), typeof(bool), typeof(AudioVisualizerControl),
            new PropertyMetadata(false, OnIsActiveChanged));

    public static readonly DependencyProperty AudioLevelProperty =
        DependencyProperty.Register(nameof(AudioLevel), typeof(float), typeof(AudioVisualizerControl),
            new PropertyMetadata(0f));

    public bool IsActive
    {
        get => (bool)GetValue(IsActiveProperty);
        set => SetValue(IsActiveProperty, value);
    }

    public float AudioLevel
    {
        get => (float)GetValue(AudioLevelProperty);
        set => SetValue(AudioLevelProperty, value);
    }

    public AudioVisualizerControl()
    {
        InitializeComponent();
        CreateBars();
    }

    private void CreateBars()
    {
        double totalWidth = BarCount * (BarWidth + BarGap) - BarGap;

        for (int i = 0; i < BarCount; i++)
        {
            var bar = new Rectangle
            {
                Width = BarWidth,
                Height = MinBarHeight,
                RadiusX = 3,
                RadiusY = 3,
                Fill = new SolidColorBrush(Color.FromRgb(161, 161, 170)) // zinc-400
            };

            double x = (ActualWidth - totalWidth) / 2 + i * (BarWidth + BarGap);
            Canvas.SetLeft(bar, x);
            Canvas.SetBottom(bar, (MaxBarHeight - MinBarHeight) / 2);

            _bars[i] = bar;
            _currentHeights[i] = MinBarHeight;
            _targetHeights[i] = MinBarHeight;
            VisualizerCanvas.Children.Add(bar);
        }

        SizeChanged += (_, _) => RepositionBars();
    }

    private void RepositionBars()
    {
        double totalWidth = BarCount * (BarWidth + BarGap) - BarGap;
        for (int i = 0; i < BarCount; i++)
        {
            double x = (ActualWidth - totalWidth) / 2 + i * (BarWidth + BarGap);
            Canvas.SetLeft(_bars[i], x);
        }
    }

    private static void OnIsActiveChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is AudioVisualizerControl control)
        {
            if ((bool)e.NewValue)
                control.StartAnimation();
            else
                control.StopAnimation();
        }
    }

    private void StartAnimation()
    {
        _animationTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(50)
        };
        _animationTimer.Tick += AnimationTick;
        _animationTimer.Start();
    }

    private void StopAnimation()
    {
        _animationTimer?.Stop();
        _animationTimer = null;

        for (int i = 0; i < BarCount; i++)
        {
            _bars[i].Height = MinBarHeight;
            _currentHeights[i] = MinBarHeight;
            Canvas.SetBottom(_bars[i], (MaxBarHeight - MinBarHeight) / 2);
        }
    }

    private void AnimationTick(object? sender, EventArgs e)
    {
        float level = Math.Clamp(AudioLevel, 0f, 1f);
        float amplifiedLevel = Math.Min(level * 3f, 1f);

        for (int i = 0; i < BarCount; i++)
        {
            double variation = _random.NextDouble();
            double baseHeight = MinBarHeight + (MaxBarHeight - MinBarHeight) * amplifiedLevel * variation;

            // Add wave-like pattern based on position
            double wave = Math.Sin((i / (double)BarCount) * Math.PI * 2 + Environment.TickCount / 200.0) * 0.3 + 0.7;
            _targetHeights[i] = Math.Clamp(baseHeight * wave, MinBarHeight, MaxBarHeight);

            // Smooth interpolation
            _currentHeights[i] += (_targetHeights[i] - _currentHeights[i]) * 0.3;

            _bars[i].Height = _currentHeights[i];
            Canvas.SetBottom(_bars[i], (MaxBarHeight - _currentHeights[i]) / 2);
        }
    }
}
