using Avalonia;
using Avalonia.Controls;
using System.Windows.Input;

namespace MirrorsEdgeTweaks.Controls
{
    // Shows a bold label in a fixed 190px column, then the content and an optional info button.
    // Its control theme is in App.axaml.
    public class SettingRow : ContentControl
    {
        public static readonly StyledProperty<string> LabelProperty =
            AvaloniaProperty.Register<SettingRow, string>(nameof(Label), string.Empty);

        public string Label
        {
            get => GetValue(LabelProperty);
            set => SetValue(LabelProperty, value);
        }

        public static readonly StyledProperty<ICommand?> InfoCommandProperty =
            AvaloniaProperty.Register<SettingRow, ICommand?>(nameof(InfoCommand));

        public ICommand? InfoCommand
        {
            get => GetValue(InfoCommandProperty);
            set => SetValue(InfoCommandProperty, value);
        }

        public static readonly StyledProperty<object?> InfoParameterProperty =
            AvaloniaProperty.Register<SettingRow, object?>(nameof(InfoParameter));

        public object? InfoParameter
        {
            get => GetValue(InfoParameterProperty);
            set => SetValue(InfoParameterProperty, value);
        }

        // The info button is hidden when there is no info command.
        public static readonly DirectProperty<SettingRow, bool> HasInfoProperty =
            AvaloniaProperty.RegisterDirect<SettingRow, bool>(nameof(HasInfo), o => o.HasInfo);

        private bool _hasInfo;

        public bool HasInfo
        {
            get => _hasInfo;
            private set => SetAndRaise(HasInfoProperty, ref _hasInfo, value);
        }

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);
            if (change.Property == InfoCommandProperty)
                HasInfo = InfoCommand != null;
        }
    }
}
