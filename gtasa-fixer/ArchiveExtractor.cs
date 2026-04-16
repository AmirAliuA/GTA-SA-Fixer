using SharpCompress.Archives;

namespace gtasa_fixer
{
    internal static class ArchiveExtractor
    {
        private static readonly string[] SupportedExtensions =
        {
            ".tar.gz",
            ".tar.bz2",
            ".tar.xz",
            ".zip",
            ".rar",
            ".7z",
            ".tar",
            ".gz",
            ".bz2",
            ".xz"
        };

        public static IReadOnlyList<string> ArchiveExtensions => SupportedExtensions;

        public static bool IsSupportedArchive(string path)
        {
            return TryGetArchiveExtension(path, out _);
        }

        public static bool TryGetArchiveExtension(string? path, out string extension)
        {
            extension = string.Empty;
            if (string.IsNullOrWhiteSpace(path))
            {
                return false;
            }

            var fileName = Path.GetFileName(path.Trim().Trim('"'));
            foreach (var candidate in SupportedExtensions.OrderByDescending(value => value.Length))
            {
                if (fileName.EndsWith(candidate, StringComparison.OrdinalIgnoreCase))
                {
                    extension = candidate;
                    return true;
                }
            }

            return false;
        }

        public static void ExtractToDirectory(string archivePath, string destinationDirectory)
        {
            if (string.IsNullOrWhiteSpace(archivePath))
            {
                throw new ArgumentException("Archive path is required.", nameof(archivePath));
            }

            if (string.IsNullOrWhiteSpace(destinationDirectory))
            {
                throw new ArgumentException("Destination directory is required.", nameof(destinationDirectory));
            }

            Directory.CreateDirectory(destinationDirectory);
            var destinationRoot = Path.GetFullPath(destinationDirectory);

            using var stream = File.OpenRead(archivePath);
            using var archive = ArchiveFactory.Open(stream);

            foreach (var entry in archive.Entries.Where(entry => !entry.IsDirectory))
            {
                var relativePath = NormalizeEntryPath(entry.Key);
                if (string.IsNullOrEmpty(relativePath))
                {
                    continue;
                }

                var destinationPath = Path.GetFullPath(Path.Combine(destinationRoot, relativePath));
                if (!destinationPath.StartsWith(destinationRoot, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException($"Archive entry '{entry.Key}' would extract outside the destination folder.");
                }

                var directory = Path.GetDirectoryName(destinationPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                using var entryStream = entry.OpenEntryStream();
                using var fileStream = new FileStream(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None);
                entryStream.CopyTo(fileStream);
            }
        }

        private static string NormalizeEntryPath(string? rawPath)
        {
            if (string.IsNullOrWhiteSpace(rawPath))
            {
                return string.Empty;
            }

            var normalized = rawPath
                .Replace('/', Path.DirectorySeparatorChar)
                .Replace('\\', Path.DirectorySeparatorChar)
                .TrimStart(Path.DirectorySeparatorChar);

            if (Path.IsPathRooted(normalized))
            {
                return string.Empty;
            }

            var parts = normalized
                .Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries)
                .Where(part => part != ".")
                .ToArray();

            if (parts.Length == 0 || parts.Any(part => part == ".."))
            {
                return string.Empty;
            }

            return Path.Combine(parts);
        }
    }
}
