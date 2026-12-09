using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;

namespace MirrorsEdgeTweaks.Services
{
    public interface IFolderPickerService
    {
        Task<string?> PickFolderAsync(string description, string? initialPath);
    }

    public class FolderPickerService : IFolderPickerService
    {
        public async Task<string?> PickFolderAsync(string description, string? initialPath)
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
