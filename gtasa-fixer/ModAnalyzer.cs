using System;
using System.Collections.Generic;
using System.IO;

namespace gtasa_fixer
{
    [Flags]
    public enum ModType
    {
        Unknown = 0,
        CLEO = 1,
        ASI = 2,
        ModLoader = 4,
        Replacement = 8
    }

    public class ModAnalyzer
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

        private static readonly HashSet<string> ModLoaderDirectoryNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "models",
            "data",
            "txd",
            "textures",
            "scripts",
            "anim",
            "audio",
            "effects",
            "cleo"
        };

        /// <summary>
        /// Analyze extracted mod folder and return detected types.
        /// Also returns a list of interesting files detected (for diagnostics).
        /// </summary>
        public ModType Analyze(string rootPath, out List<string> discoveredFiles)
        {
            discoveredFiles = new List<string>();
            if (string.IsNullOrEmpty(rootPath) || !Directory.Exists(rootPath))
                return ModType.Unknown;

            var types = ModType.Unknown;

            try
            {
                var allFiles = Directory.EnumerateFiles(rootPath, "*.*", SearchOption.AllDirectories);
                foreach (var f in allFiles)
                {
                    var ext = Path.GetExtension(f).ToLowerInvariant();
                    discoveredFiles.Add(f);

                    if (ext == ".cleo" || ext == ".cs")
                        types |= ModType.CLEO;
                    if (ext == ".asi")
                        types |= ModType.ASI;
                    if (ReplacementExtensions.Contains(ext))
                        types |= ModType.Replacement;
                }

                // Look for modloader-like folders
                var dirQueue = new Queue<string>();
                dirQueue.Enqueue(rootPath);
                while (dirQueue.Count > 0)
                {
                    var d = dirQueue.Dequeue();
                    foreach (var sub in Directory.GetDirectories(d))
                    {
                        var name = Path.GetFileName(sub).ToLowerInvariant();
                        if (ModLoaderDirectoryNames.Contains(name))
                        {
                            types |= ModType.ModLoader;
                        }
                        dirQueue.Enqueue(sub);
                    }
                }
            }
            catch
            {
                // Ignore analyzer errors; return what we have
            }

            if (types == ModType.Unknown)
                types = ModType.Unknown;

            return types;
        }
    }
}
