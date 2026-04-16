using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace gtasa_fixer
{
    public class ModInstaller
    {
        private static readonly HashSet<string> ReplacementExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".dff",
            ".txd",
            ".img",
            ".dat",
            ".ide",
            ".ipl",
            ".col",
            ".ifp",
            ".gxt"
        };

        private static readonly string[] AsiCompanionExtensions =
        {
            ".ini",
            ".cfg",
            ".dat",
            ".json",
            ".dll"
        };

        private static readonly string[] CleoCompanionExtensions =
        {
            ".fxt",
            ".ini",
            ".cfg",
            ".dat"
        };

        private static readonly HashSet<string> RootInstallIgnoredExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".txt",
            ".md",
            ".pdf",
            ".nfo",
            ".url",
            ".jpg",
            ".jpeg",
            ".png",
            ".gif",
            ".bmp",
            ".exe",
            ".bat",
            ".cmd",
            ".msi",
            ".ps1"
        };

        private readonly string _gamePath;
        private readonly Action<string?> _statusCallback;

        public ModInstaller(string gamePath, Action<string?>? statusCallback = null)
        {
            _gamePath = gamePath ?? throw new ArgumentNullException(nameof(gamePath));
            _statusCallback = statusCallback ?? (_ => { });
        }

        /// <summary>
        /// Install the mod located at modRootPath. Supports cancellation and reports progress (0-100).
        /// </summary>
        public async Task<bool> InstallAsync(string modRootPath, string modName, ModType types, CancellationToken cancellationToken, IProgress<int>? progress = null)
        {
            if (string.IsNullOrEmpty(modRootPath) || !Directory.Exists(modRootPath))
            {
                return false;
            }

            try
            {
                var copyOperations = BuildAutoInstallOperations(modRootPath, modName, types);
                if (copyOperations.Count == 0)
                {
                    MessageBox.Show($"No installable files were found for {modName}.", "Install error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }

                await CopyOperationsAsync(copyOperations, $"Installing {modName}...", cancellationToken, progress);
                _statusCallback($"Installed {modName}.");
                return true;
            }
            catch (OperationCanceledException)
            {
                _statusCallback(null);
                return false;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error installing {modName}: {ex.Message}", "Install error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        public async Task<bool> InstallToGameRootAsync(string modRootPath, string modName, CancellationToken cancellationToken, IProgress<int>? progress = null)
        {
            if (string.IsNullOrEmpty(modRootPath) || !Directory.Exists(modRootPath))
            {
                return false;
            }

            try
            {
                var copyOperations = BuildGameRootOperations(modRootPath);
                if (copyOperations.Count == 0)
                {
                    MessageBox.Show($"No installable files were found for {modName}.", "Install error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }

                await CopyOperationsAsync(copyOperations, $"Installing required files for {modName}...", cancellationToken, progress);
                _statusCallback($"Installed {modName}.");
                return true;
            }
            catch (OperationCanceledException)
            {
                _statusCallback(null);
                return false;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error installing {modName}: {ex.Message}", "Install error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private List<CopyOperation> BuildAutoInstallOperations(string modRootPath, string modName, ModType types)
        {
            var operations = new List<CopyOperation>();
            var seenDestinations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if ((types & ModType.CLEO) != 0)
            {
                var cleoDir = Path.Combine(_gamePath, "CLEO");
                if (!Directory.Exists(cleoDir))
                {
                    MessageBox.Show($"CLEO scripts detected for '{modName}', but the CLEO folder was not found at '{cleoDir}'.\nPlease install CLEO or create the folder.", "CLEO folder missing", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                else
                {
                    foreach (var file in EnumerateFilesByExtensions(modRootPath, ".cleo", ".cs"))
                    {
                        AddOperation(operations, seenDestinations, file, Path.Combine(cleoDir, Path.GetFileName(file)));
                        AddSiblingFilesWithMatchingBaseName(operations, seenDestinations, file, cleoDir, CleoCompanionExtensions);
                    }
                }
            }

            if ((types & ModType.ASI) != 0)
            {
                foreach (var file in Directory.EnumerateFiles(modRootPath, "*.asi", SearchOption.AllDirectories))
                {
                    AddOperation(operations, seenDestinations, file, Path.Combine(_gamePath, Path.GetFileName(file)));
                    AddSiblingFilesWithMatchingBaseName(operations, seenDestinations, file, _gamePath, AsiCompanionExtensions);
                }
            }

            var destRoot = Path.Combine(_gamePath, "modloader", SanitizeFolderName(modName));
            if ((types & ModType.ModLoader) != 0)
            {
                foreach (var file in Directory.EnumerateFiles(modRootPath, "*.*", SearchOption.AllDirectories))
                {
                    if (ArchiveExtractor.IsSupportedArchive(file))
                    {
                        continue;
                    }

                    var rel = Path.GetRelativePath(modRootPath, file);
                    AddOperation(operations, seenDestinations, file, Path.Combine(destRoot, rel));
                }
            }
            else if ((types & ModType.Replacement) != 0)
            {
                foreach (var file in Directory.EnumerateFiles(modRootPath, "*.*", SearchOption.AllDirectories))
                {
                    if (!ReplacementExtensions.Contains(Path.GetExtension(file)))
                    {
                        continue;
                    }

                    var rel = Path.GetRelativePath(modRootPath, file);
                    AddOperation(operations, seenDestinations, file, Path.Combine(destRoot, rel));
                }
            }

            return operations;
        }

        private List<CopyOperation> BuildGameRootOperations(string modRootPath)
        {
            var operations = new List<CopyOperation>();
            var seenDestinations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var file in Directory.EnumerateFiles(modRootPath, "*.*", SearchOption.AllDirectories))
            {
                if (ShouldIgnoreGameRootFile(file))
                {
                    continue;
                }

                var rel = Path.GetRelativePath(modRootPath, file);
                AddOperation(operations, seenDestinations, file, Path.Combine(_gamePath, rel));
            }

            return operations;
        }

        private async Task CopyOperationsAsync(List<CopyOperation> operations, string statusMessage, CancellationToken cancellationToken, IProgress<int>? progress)
        {
            _statusCallback(statusMessage);

            long totalBytes = 0;
            foreach (var operation in operations)
            {
                try
                {
                    totalBytes += new FileInfo(operation.SourcePath).Length;
                }
                catch
                {
                    // Ignore files that disappear mid-operation.
                }
            }

            var transaction = new InstallTransaction(_gamePath);
            try
            {
                long bytesCopied = 0;
                foreach (var operation in operations)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    transaction.PrepareDestinationForWrite(operation.DestinationPath);
                    CopyFileWithProgress(operation.SourcePath, operation.DestinationPath, ref bytesCopied, totalBytes, cancellationToken, progress);
                }

                transaction.Commit();
                progress?.Report(100);
                await Task.Yield();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        private static void CopyFileWithProgress(string srcFile, string destFile, ref long bytesCopied, long totalBytes, CancellationToken cancellationToken, IProgress<int>? progress)
        {
            var destDir = Path.GetDirectoryName(destFile);
            if (!string.IsNullOrEmpty(destDir))
            {
                Directory.CreateDirectory(destDir);
            }

            const int bufferSize = 81920;
            using var sourceStream = new FileStream(srcFile, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var destStream = new FileStream(destFile, FileMode.Create, FileAccess.Write, FileShare.None);
            var buffer = new byte[bufferSize];
            int read;
            while ((read = sourceStream.Read(buffer, 0, buffer.Length)) > 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
                destStream.Write(buffer, 0, read);
                bytesCopied += read;
                if (totalBytes > 0 && progress != null)
                {
                    var percent = (int)((bytesCopied * 100L) / totalBytes);
                    progress.Report(percent);
                }
            }
        }

        private static IEnumerable<string> EnumerateFilesByExtensions(string rootPath, params string[] extensions)
        {
            var extensionSet = new HashSet<string>(extensions, StringComparer.OrdinalIgnoreCase);
            return Directory.EnumerateFiles(rootPath, "*.*", SearchOption.AllDirectories)
                .Where(path => extensionSet.Contains(Path.GetExtension(path)));
        }

        private static void AddSiblingFilesWithMatchingBaseName(List<CopyOperation> operations, HashSet<string> seenDestinations, string sourceFile, string destinationDirectory, params string[] extensions)
        {
            var siblingDirectory = Path.GetDirectoryName(sourceFile);
            if (string.IsNullOrEmpty(siblingDirectory))
            {
                return;
            }

            var baseName = Path.GetFileNameWithoutExtension(sourceFile);
            foreach (var extension in extensions)
            {
                var sibling = Path.Combine(siblingDirectory, baseName + extension);
                if (File.Exists(sibling))
                {
                    AddOperation(operations, seenDestinations, sibling, Path.Combine(destinationDirectory, Path.GetFileName(sibling)));
                }
            }
        }

        private static void AddOperation(List<CopyOperation> operations, HashSet<string> seenDestinations, string sourcePath, string destinationPath)
        {
            if (!seenDestinations.Add(destinationPath))
            {
                return;
            }

            operations.Add(new CopyOperation(sourcePath, destinationPath));
        }

        private static bool ShouldIgnoreGameRootFile(string path)
        {
            var fileName = Path.GetFileName(path);
            if (string.Equals(fileName, "modinfo.json", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (ArchiveExtractor.IsSupportedArchive(path))
            {
                return true;
            }

            return RootInstallIgnoredExtensions.Contains(Path.GetExtension(path));
        }

        private static string SanitizeFolderName(string name)
        {
            foreach (var c in Path.GetInvalidFileNameChars())
            {
                name = name.Replace(c, '_');
            }

            return name;
        }

        private sealed class InstallTransaction
        {
            private readonly string _gamePath;
            private readonly string _backupRoot;
            private readonly Dictionary<string, string> _backups = new(StringComparer.OrdinalIgnoreCase);
            private readonly HashSet<string> _newFiles = new(StringComparer.OrdinalIgnoreCase);
            private bool _committed;

            public InstallTransaction(string gamePath)
            {
                _gamePath = Path.GetFullPath(gamePath);
                _backupRoot = Path.Combine(Path.GetTempPath(), "gtasa_fixer", "rollback", Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(_backupRoot);
            }

            public void PrepareDestinationForWrite(string destinationPath)
            {
                destinationPath = Path.GetFullPath(destinationPath);
                if (_backups.ContainsKey(destinationPath) || _newFiles.Contains(destinationPath))
                {
                    return;
                }

                if (!File.Exists(destinationPath))
                {
                    _newFiles.Add(destinationPath);
                    return;
                }

                var relative = Path.GetRelativePath(_gamePath, destinationPath);
                if (relative.StartsWith("..", StringComparison.Ordinal))
                {
                    relative = Path.Combine("outside-game-path", Path.GetFileName(destinationPath));
                }

                var backupPath = Path.Combine(_backupRoot, relative);
                var backupDir = Path.GetDirectoryName(backupPath);
                if (!string.IsNullOrWhiteSpace(backupDir))
                {
                    Directory.CreateDirectory(backupDir);
                }

                File.Copy(destinationPath, backupPath, true);
                _backups[destinationPath] = backupPath;
            }

            public void Commit()
            {
                _committed = true;
                CleanupBackups();
            }

            public void Rollback()
            {
                if (_committed)
                {
                    return;
                }

                foreach (var destinationPath in _newFiles.OrderByDescending(path => path.Length))
                {
                    try
                    {
                        if (File.Exists(destinationPath))
                        {
                            File.Delete(destinationPath);
                        }
                    }
                    catch
                    {
                        // Best-effort rollback.
                    }
                }

                foreach (var backup in _backups)
                {
                    try
                    {
                        var destinationDir = Path.GetDirectoryName(backup.Key);
                        if (!string.IsNullOrWhiteSpace(destinationDir))
                        {
                            Directory.CreateDirectory(destinationDir);
                        }

                        File.Copy(backup.Value, backup.Key, true);
                    }
                    catch
                    {
                        // Best-effort rollback.
                    }
                }

                CleanupBackups();
            }

            private void CleanupBackups()
            {
                try
                {
                    if (Directory.Exists(_backupRoot))
                    {
                        Directory.Delete(_backupRoot, true);
                    }
                }
                catch
                {
                    // Cleanup errors are non-fatal.
                }
            }
        }

        private sealed record CopyOperation(string SourcePath, string DestinationPath);
    }
}
