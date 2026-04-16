using System.Text.Json;

namespace gtasa_fixer
{
    internal sealed class ModCatalogEntry
    {
        public required string Name { get; init; }
        public required string Url { get; init; }
        public string? Sha256 { get; init; }
        public string? Homepage { get; init; }
    }

    internal sealed class ModCatalog
    {
        private readonly Dictionary<string, ModCatalogEntry> _entries;

        public ModCatalog(IEnumerable<ModCatalogEntry> entries)
        {
            _entries = entries.ToDictionary(entry => entry.Name, StringComparer.OrdinalIgnoreCase);
        }

        public IReadOnlyDictionary<string, ModCatalogEntry> Entries => _entries;

        public bool TryGetEntry(string name, out ModCatalogEntry entry)
        {
            return _entries.TryGetValue(name, out entry!);
        }
    }

    internal sealed class ModCatalogValidationResult
    {
        public List<string> Errors { get; } = new();
        public List<string> Warnings { get; } = new();
        public bool IsValid => Errors.Count == 0;
    }

    internal sealed class ModCatalogLoadResult
    {
        public ModCatalog? Catalog { get; init; }
        public required ModCatalogValidationResult Validation { get; init; }
    }

    internal static class ModCatalogLoader
    {
        public static ModCatalogLoadResult LoadFromFile(string path, IEnumerable<string>? requiredMods = null)
        {
            var validation = new ModCatalogValidationResult();
            if (string.IsNullOrWhiteSpace(path))
            {
                validation.Errors.Add("Catalog path is empty.");
                return new ModCatalogLoadResult { Validation = validation };
            }

            if (!File.Exists(path))
            {
                validation.Errors.Add($"Catalog file was not found: {path}");
                return new ModCatalogLoadResult { Validation = validation };
            }

            try
            {
                var json = File.ReadAllText(path);
                using var doc = JsonDocument.Parse(json);

                var parsedEntries = ParseCatalogEntries(doc.RootElement, validation);
                var duplicates = parsedEntries
                    .GroupBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
                    .Where(group => group.Count() > 1)
                    .Select(group => group.Key)
                    .ToList();

                foreach (var duplicate in duplicates)
                {
                    validation.Errors.Add($"Duplicate mod entry found in mods.json: '{duplicate}'.");
                }

                var uniqueEntries = parsedEntries
                    .GroupBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
                    .Select(group => group.First())
                    .ToList();

                foreach (var entry in uniqueEntries)
                {
                    ValidateEntry(entry, validation);
                }

                var catalog = new ModCatalog(uniqueEntries);
                ValidateRequiredMods(catalog, requiredMods, validation);

                return new ModCatalogLoadResult
                {
                    Catalog = validation.IsValid ? catalog : null,
                    Validation = validation
                };
            }
            catch (JsonException ex)
            {
                validation.Errors.Add($"Catalog JSON is invalid: {ex.Message}");
                return new ModCatalogLoadResult { Validation = validation };
            }
            catch (Exception ex)
            {
                validation.Errors.Add($"Failed to load catalog: {ex.Message}");
                return new ModCatalogLoadResult { Validation = validation };
            }
        }

        private static List<ModCatalogEntry> ParseCatalogEntries(JsonElement root, ModCatalogValidationResult validation)
        {
            var entries = new List<ModCatalogEntry>();

            if (root.ValueKind != JsonValueKind.Object)
            {
                validation.Errors.Add("Catalog root must be a JSON object.");
                return entries;
            }

            if (root.TryGetProperty("mods", out var modsArray))
            {
                if (modsArray.ValueKind != JsonValueKind.Array)
                {
                    validation.Errors.Add("'mods' must be an array.");
                    return entries;
                }

                foreach (var item in modsArray.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.Object)
                    {
                        validation.Errors.Add("Each entry inside 'mods' must be an object.");
                        continue;
                    }

                    var name = TryGetString(item, "name");
                    var url = TryGetString(item, "url");
                    if (string.IsNullOrWhiteSpace(name))
                    {
                        validation.Errors.Add("A catalog entry is missing 'name'.");
                        continue;
                    }

                    entries.Add(new ModCatalogEntry
                    {
                        Name = name.Trim(),
                        Url = url?.Trim() ?? string.Empty,
                        Sha256 = NormalizeOptionalString(TryGetString(item, "sha256")),
                        Homepage = NormalizeOptionalString(TryGetString(item, "homepage"))
                    });
                }

                return entries;
            }

            // Backward-compatible object map format:
            // { "Mod Name": "https://url" }
            // or { "Mod Name": { "url": "...", "sha256": "..." } }
            foreach (var property in root.EnumerateObject())
            {
                var modName = property.Name.Trim();
                if (string.IsNullOrWhiteSpace(modName))
                {
                    validation.Errors.Add("A catalog entry has an empty name.");
                    continue;
                }

                if (property.Value.ValueKind == JsonValueKind.String)
                {
                    entries.Add(new ModCatalogEntry
                    {
                        Name = modName,
                        Url = property.Value.GetString()?.Trim() ?? string.Empty
                    });
                    continue;
                }

                if (property.Value.ValueKind == JsonValueKind.Object)
                {
                    entries.Add(new ModCatalogEntry
                    {
                        Name = modName,
                        Url = TryGetString(property.Value, "url")?.Trim() ?? string.Empty,
                        Sha256 = NormalizeOptionalString(TryGetString(property.Value, "sha256")),
                        Homepage = NormalizeOptionalString(TryGetString(property.Value, "homepage"))
                    });
                    continue;
                }

                validation.Errors.Add($"Unsupported entry format for '{modName}'.");
            }

            return entries;
        }

        private static void ValidateRequiredMods(ModCatalog catalog, IEnumerable<string>? requiredMods, ModCatalogValidationResult validation)
        {
            if (requiredMods == null)
            {
                return;
            }

            foreach (var required in requiredMods)
            {
                if (!catalog.Entries.ContainsKey(required))
                {
                    validation.Errors.Add($"Required mod '{required}' is missing from mods.json.");
                }
            }
        }

        private static void ValidateEntry(ModCatalogEntry entry, ModCatalogValidationResult validation)
        {
            if (string.IsNullOrWhiteSpace(entry.Url))
            {
                validation.Errors.Add($"Entry '{entry.Name}' is missing a download URL.");
                return;
            }

            if (!Uri.TryCreate(entry.Url, UriKind.Absolute, out var uri))
            {
                validation.Errors.Add($"Entry '{entry.Name}' has an invalid URL.");
                return;
            }

            if (!uri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) &&
                !uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            {
                validation.Errors.Add($"Entry '{entry.Name}' must use http/https URL.");
            }

            if (!string.IsNullOrWhiteSpace(entry.Sha256) && !IsValidSha256(entry.Sha256))
            {
                validation.Errors.Add($"Entry '{entry.Name}' has an invalid sha256 value (expected 64 hex chars).");
            }
        }

        private static bool IsValidSha256(string value)
        {
            var candidate = value.Trim();
            if (candidate.Length != 64)
            {
                return false;
            }

            foreach (var ch in candidate)
            {
                var isHex = (ch >= '0' && ch <= '9')
                         || (ch >= 'a' && ch <= 'f')
                         || (ch >= 'A' && ch <= 'F');
                if (!isHex)
                {
                    return false;
                }
            }

            return true;
        }

        private static string? TryGetString(JsonElement obj, string propertyName)
        {
            if (!obj.TryGetProperty(propertyName, out var property))
            {
                return null;
            }

            return property.ValueKind == JsonValueKind.String ? property.GetString() : null;
        }

        private static string? NormalizeOptionalString(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
