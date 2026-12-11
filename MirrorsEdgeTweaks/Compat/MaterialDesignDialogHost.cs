namespace MaterialDesignThemes.Wpf
{
    // Fork: MaterialDesign's DialogHost.Show, which upstream's DialogService calls, on top of DialogHost.Avalonia (see Compat/README.md).
    // The main window's DialogHost uses the same "RootDialog" identifier as upstream's.
    public static class DialogHost
    {
        public static Task<object?> Show(object content, object dialogIdentifier) =>
            DialogHostAvalonia.DialogHost.Show(content, dialogIdentifier.ToString());
    }
}
