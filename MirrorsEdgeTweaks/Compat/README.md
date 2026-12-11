# WPF compatibility layer (fork only)

Upstream's view models and services call a small part of WPF: the application dispatcher,
media brushes, a theme resource lookup and MaterialDesign's `DialogHost`.
The types in this folder provide that part on top of Avalonia, under the WPF names,
so those upstream files compile unchanged and merge without conflicts.

Only what upstream code uses is here. When an upstream merge fails to build because it
calls a WPF member that is missing, add that member here rather than editing the upstream file.

| File | Stands in for |
| --- | --- |
| `WpfApplication.cs` | `System.Windows.Application.Current` (`Dispatcher`, `TryFindResource`) |
| `WpfThreading.cs` | `System.Windows.Threading` (`Dispatcher`, `DispatcherPriority`, `DispatcherTimer`) |
| `WpfMedia.cs` | `System.Windows.Media` (`Brush`, `SolidColorBrush`, `Brushes`, `Color`, `ColorConverter`) |
| `MaterialDesignDialogHost.cs` | `MaterialDesignThemes.Wpf.DialogHost.Show` |
| `GlobalUsings.cs` | `System.Diagnostics.FileVersionInfo`, which cannot read Windows executables on Linux or macOS |
