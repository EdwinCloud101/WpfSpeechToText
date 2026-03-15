using System.Windows;
using System.Windows.Media.Animation;
using WpfSpeechToText.ViewModels;

namespace WpfSpeechToText;

public partial class MainWindow : Window
{
    private Storyboard? _spinnerStoryboard;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;

        SetupSpinnerAnimation();
    }

    private void SetupSpinnerAnimation()
    {
        var animation = new DoubleAnimation
        {
            From = 0,
            To = 360,
            Duration = TimeSpan.FromSeconds(1),
            RepeatBehavior = RepeatBehavior.Forever
        };

        _spinnerStoryboard = new Storyboard();
        _spinnerStoryboard.Children.Add(animation);
        Storyboard.SetTargetName(animation, "SpinnerRotation");
        Storyboard.SetTargetProperty(animation, new PropertyPath(System.Windows.Media.RotateTransform.AngleProperty));

        if (DataContext is MainViewModel vm)
        {
            vm.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(MainViewModel.IsProcessing))
                {
                    if (vm.IsProcessing)
                        _spinnerStoryboard.Begin(this, true);
                    else
                        _spinnerStoryboard.Stop(this);
                }
            };
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        if (DataContext is MainViewModel vm)
            vm.Dispose();

        base.OnClosed(e);
    }
}
