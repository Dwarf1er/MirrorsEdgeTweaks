using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using MirrorsEdgeTweaks.ViewModels;

namespace MirrorsEdgeTweaks
{
    public partial class MainWindow : Window
    {
        private static bool _comboBoxItemHandlerRegistered;

        private readonly MainViewModel _viewModel;

        // Used by the XAML previewer only.
        public MainWindow() : this(null!) { }

        public MainWindow(MainViewModel viewModel)
        {
            _viewModel = viewModel;

            InitializeComponent();

            RenderResolutionSlider.AddHandler(Thumb.DragStartedEvent, RenderResolutionSlider_DragStarted);
            RenderResolutionSlider.AddHandler(Thumb.DragCompletedEvent, RenderResolutionSlider_DragCompleted);

            DataContext = viewModel;

            if (!_comboBoxItemHandlerRegistered)
            {
                _comboBoxItemHandlerRegistered = true;
                InputElement.PointerReleasedEvent.AddClassHandler<ComboBoxItem>(OnComboBoxItemPointerReleased, RoutingStrategies.Bubble, handledEventsToo: true);
            }

            Loaded += Window_Loaded;
        }

        // Startup exceptions reach App's UnhandledException handler, which logs them and tells the user.
        private async void Window_Loaded(object? sender, RoutedEventArgs e)
        {
            Loaded -= Window_Loaded;
            if (_viewModel != null)
                await _viewModel.InitializeAsync();
        }

        private void RenderResolutionSlider_DragStarted(object? sender, VectorEventArgs e)
            => _viewModel.Graphics.BeginRenderResolutionDrag();

        private void RenderResolutionSlider_DragCompleted(object? sender, VectorEventArgs e)
            => _viewModel.Graphics.EndRenderResolutionDrag();

        // Clicking the selected combo box item again re-applies its setting.
        // The bound SelectedIndex and SelectedItem only notify the view model when the value changes,
        // so the selection is cleared and then restored.
        // Every combo box's apply path ignores the brief -1.
        private static void OnComboBoxItemPointerReleased(ComboBoxItem item, PointerReleasedEventArgs e)
        {
            if (ItemsControl.ItemsControlFromItemContainer(item) is not ComboBox comboBox)
                return;

            int selectedIndex = comboBox.SelectedIndex;
            if (selectedIndex >= 0 && comboBox.IndexFromContainer(item) == selectedIndex)
            {
                comboBox.SelectedIndex = -1;
                comboBox.SelectedIndex = selectedIndex;
            }
        }
    }
}
