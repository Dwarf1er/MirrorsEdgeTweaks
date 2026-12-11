using System.IO;

namespace MirrorsEdgeTweaks.Helpers
{
    // Fork: outside Windows, Environment.GetFolderPath returns an empty path for a folder that does not exist yet,
    // such as ~/.local/share on a fresh Linux account. Upstream's caches, backups and logs then end up relative to the working
    // directory, and AssetUrlProvider fails at startup when that clashes with the executable's name.
    // Program creates the folders before anything looks them up, so every lookup returns the real path.
    internal static class UserDataFolders
    {
        private static readonly Environment.SpecialFolder[] Folders =
        {
            Environment.SpecialFolder.LocalApplicationData,
            Environment.SpecialFolder.ApplicationData,
        };

        public static void EnsureExist()
        {
            foreach (Environment.SpecialFolder folder in Folders)
            {
                string path = Environment.GetFolderPath(folder, Environment.SpecialFolderOption.DoNotVerify);
                if (string.IsNullOrEmpty(path) || !Path.IsPathRooted(path))
                    continue;

                try
                {
                    Directory.CreateDirectory(path);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    // The lookup then stays empty, as it would without this, so nothing new can fail here.
                }
            }
        }
    }
}
