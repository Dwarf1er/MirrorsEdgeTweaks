using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using Avalonia.Threading;

namespace MirrorsEdgeTweaks.Services
{
    public interface IFolderPickerService
    {
        string? PickFolder(string description, string? initialPath);
    }

    // Avalonia's folder picker is asynchronous, so PickFolder waits for it in a nested dispatcher frame,
    // as the modal Windows Forms dialog upstream uses does. The UI keeps rendering while the picker is open.
    public class FolderPickerService : IFolderPickerService
    {
        public string? PickFolder(string description, string? initialPath)
        {
            Task<string?> pick = PickFolderAsync(description, initialPath);
            if (!pick.IsCompleted)
            {
                var frame = new DispatcherFrame();
                pick.ContinueWith(_ => frame.Continue = false, TaskScheduler.FromCurrentSynchronizationContext());
                Dispatcher.UIThread.PushFrame(frame);
            }
            return pick.GetAwaiter().GetResult();
        }

        private static async Task<string?> PickFolderAsync(string description, string? initialPath)
        {
            var window = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
            if (window == null)
            {
                return null;
            }

            IStorageProvider storage = TopLevel.GetTopLevel(window)!.StorageProvider;
            var options = new FolderPickerOpenOptions
            {
                Title = description,
                AllowMultiple = false
            };

            if (!string.IsNullOrEmpty(initialPath) && Directory.Exists(initialPath))
            {
                options.SuggestedStartLocation = await storage.TryGetFolderFromPathAsync(initialPath);
            }

            IReadOnlyList<IStorageFolder> folders = await storage.OpenFolderPickerAsync(options);
            string? selectedPath = folders.Count > 0 ? folders[0].TryGetLocalPath() : null;
            return string.IsNullOrWhiteSpace(selectedPath) ? null : selectedPath;
        }
    }
}
