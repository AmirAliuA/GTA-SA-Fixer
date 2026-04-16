using Microsoft.Win32;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace gtasa_fixer
{
    public partial class MainForm : Form
    {
        private static readonly HashSet<string> MustHaveLibraries = new(StringComparer.OrdinalIgnoreCase)
        {
            "Mod Loader",
            "CLEO4",
            "GInput"
        };

        private static readonly string[] KnownModKeys =
        {
            "Mod Loader",
            "CLEO4",
            "GInput",
            "SilentPatch",
            "Widescreen Fix",
            "SkyGFX",
            "Open Limit Adjuster",
            "Project2DFX",
        };

        private static readonly Dictionary<string, string> ModDescriptions = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Mod Loader"] = "Framework that loads mods from the modloader folder without replacing original game files.",
            ["CLEO4"] = "Script runtime required by many GTA SA fixes and gameplay scripts.",
            ["GInput"] = "Improves gamepad support with modern mappings and better analog/controller behavior.",
            ["SilentPatch"] = "Core bug-fix pack that resolves many original GTA SA engine issues.",
            ["Widescreen Fix"] = "Fixes aspect ratio, HUD and FOV behavior on modern widescreen resolutions.",
            ["SkyGFX"] = "Restores PS2-like visual effects, color grading, and post-processing.",
            ["Open Limit Adjuster"] = "Raises internal engine limits to improve stability with modded setups.",
            ["Project2DFX"] = "Adds distant lights/coronas and extended draw detail for better long-range visuals."
        };

        private CancellationTokenSource? _cts;
        private Label? _selectedCountLabel;
        private Label? _pathValidationLabel;
        private RichTextBox? _installLogBox;
        private string? _lastLoggedStatus;
        private readonly ModCatalog _catalog;
        private readonly IReadOnlyList<string> _startupCatalogWarnings;
        private string[] _lastSelectedMods = Array.Empty<string>();

        public MainForm() : this(null, null)
        {
        }

        internal MainForm(ModCatalog? catalog, IReadOnlyList<string>? startupCatalogWarnings)
        {
            InitializeComponent();

            _catalog = catalog ?? LoadCatalogOrFallback();
            _startupCatalogWarnings = startupCatalogWarnings ?? Array.Empty<string>();

            ConfigureModernLayout();
            ApplyAvailableCatalogUi();
            ReflowVisibleCheckBoxes(groupBox1);
            ReflowVisibleCheckBoxes(groupBox2);
            EnsureMustHaveLibrarySelection();
            InitializeModTooltips();
            WireSelectionTracking();
            UpdateSelectionSummary();
            textBox1.TextChanged += (_, _) => UpdatePatchAvailability();
            UpdatePatchAvailability();
            ReportStartupCatalogWarningsIfAny();

            pathLocateButton.Click += pathLocateButton_Click;
            button1.Click += browseButton_Click;
            button3.Click += patchButton_Click;
            cancelButton.Click += (s, e) =>
            {
                if (_cts != null && !_cts.IsCancellationRequested)
                {
                    _cts.Cancel();
                    cancelButton.Enabled = false;
                    UpdateStatus("Cancellation requested...");
                }
            };
        }

        private static ModCatalog LoadCatalogOrFallback()
        {
            var catalogPath = Path.Combine(AppContext.BaseDirectory, "mods.json");
            var result = ModCatalogLoader.LoadFromFile(catalogPath, MustHaveLibraries);
            if (result.Catalog != null)
            {
                return result.Catalog;
            }

            var fallbackEntries = KnownModKeys.Select(key => new ModCatalogEntry
            {
                Name = key,
                Url = string.Empty
            });

            return new ModCatalog(fallbackEntries);
        }

        private Dictionary<string, ModCatalogEntry> BuildCatalogLookup()
        {
            var lookup = new Dictionary<string, ModCatalogEntry>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in _catalog.Entries.Values)
            {
                lookup[entry.Name] = entry;
            }

            foreach (var key in KnownModKeys)
            {
                if (!lookup.ContainsKey(key))
                {
                    lookup[key] = new ModCatalogEntry
                    {
                        Name = key,
                        Url = string.Empty
                    };
                }
            }

            return lookup;
        }

        private void ReportStartupCatalogWarningsIfAny()
        {
            if (_startupCatalogWarnings.Count == 0)
            {
                return;
            }

            AppendLogEntry("Catalog warnings detected:");
            foreach (var warning in _startupCatalogWarnings)
            {
                AppendLogEntry("- " + warning);
            }
        }

        private void creditsfileToolStripMenuItem(object sender, EventArgs e)
        {
            using var creditsForm = new CreditsForm();
            creditsForm.ShowDialog();
        }

        private void creditsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            using var creditsForm = new CreditsForm();
            creditsForm.ShowDialog(this);
        }

        private void browseButton_Click(object? sender, EventArgs e)
        {
            using var dlg = new FolderBrowserDialog
            {
                Description = "Select GTA San Andreas game folder",
                UseDescriptionForTitle = true
            };

            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                textBox1.Text = dlg.SelectedPath;
                var exe = Path.Combine(dlg.SelectedPath, "gta_sa.exe");
                UpdateStatus(File.Exists(exe) ? "Game path set." : "Selected folder doesn't contain gta_sa.exe");
            }
        }

        private void ConfigureModernLayout()
        {
            SuspendLayout();

            button1.Text = "Browse...";
            pathLocateButton.Text = "Autolocate";
            button3.Text = "Install Selected";
            groupBox1.Text = "Required";
            groupBox2.Text = "Optional";
            infoGroupBox.Text = "Overview";
            infoLabel.AutoSize = false;
            infoLabel.Dock = DockStyle.Fill;
            infoLabel.Text =
                "Install essential fixes for GTA San Andreas (2004 PC) quickly and safely.\r\n\r\n" +
                "1. Select your game folder.\r\n" +
                "2. Review required and optional mods.\r\n" +
                "3. Click Install Selected.\r\n\r\n" +
                "Required libraries are always installed.";

            groupBox3.Visible = false;
            groupBox3.Enabled = false;

            var rootLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(12, 6, 12, 12),
                ColumnCount = 2,
                RowCount = 3
            };
            rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 390F));
            rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 88F));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F));

            var modsGroup = new GroupBox
            {
                Text = "Mods",
                Dock = DockStyle.Fill
            };

            var modsLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(6)
            };
            modsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 190F));
            modsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            modsLayout.Controls.Add(groupBox1, 0, 0);
            modsLayout.Controls.Add(groupBox2, 1, 0);
            modsGroup.Controls.Add(modsLayout);

            var logGroup = new GroupBox
            {
                Text = "Install Log",
                Dock = DockStyle.Fill
            };

            _installLogBox = new RichTextBox
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                BorderStyle = BorderStyle.None,
                BackColor = SystemColors.Window,
                WordWrap = false
            };
            logGroup.Controls.Add(_installLogBox);

            var rightTopLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2
            };
            rightTopLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 72F));
            rightTopLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 28F));
            rightTopLayout.Controls.Add(modsGroup, 0, 0);
            rightTopLayout.Controls.Add(logGroup, 0, 1);

            groupBox4.Text = "Game Path";
            groupBox4.Controls.Clear();
            var pathLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 2,
                Padding = new Padding(6, 4, 6, 6)
            };
            pathLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            pathLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110F));
            pathLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120F));
            pathLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30F));
            pathLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            textBox1.Dock = DockStyle.Fill;
            button1.Dock = DockStyle.Fill;
            pathLocateButton.Dock = DockStyle.Fill;
            pathLayout.Controls.Add(textBox1, 0, 0);
            pathLayout.Controls.Add(button1, 1, 0);
            pathLayout.Controls.Add(pathLocateButton, 2, 0);

            _pathValidationLabel = new Label
            {
                Dock = DockStyle.Fill,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleLeft
            };
            pathLayout.Controls.Add(_pathValidationLabel, 0, 1);
            pathLayout.SetColumnSpan(_pathValidationLabel, 3);
            groupBox4.Controls.Add(pathLayout);

            var actionBar = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 5,
                RowCount = 1
            };
            actionBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32F));
            actionBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30F));
            actionBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 13F));
            actionBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 10F));
            actionBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 15F));

            label3.AutoSize = false;
            label3.Dock = DockStyle.Fill;
            label3.TextAlign = ContentAlignment.MiddleLeft;
            label3.Text = "Status: Ready";

            progressBar1.Dock = DockStyle.Fill;
            progressBar1.Margin = new Padding(8, 18, 8, 18);

            _selectedCountLabel = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoSize = false
            };

            cancelButton.Dock = DockStyle.Fill;
            cancelButton.Margin = new Padding(8, 12, 8, 12);

            button3.Dock = DockStyle.Fill;
            button3.Margin = new Padding(8, 10, 0, 10);

            actionBar.Controls.Add(label3, 0, 0);
            actionBar.Controls.Add(progressBar1, 1, 0);
            actionBar.Controls.Add(_selectedCountLabel, 2, 0);
            actionBar.Controls.Add(cancelButton, 3, 0);
            actionBar.Controls.Add(button3, 4, 0);

            rootLayout.Controls.Add(infoGroupBox, 0, 0);
            rootLayout.Controls.Add(rightTopLayout, 1, 0);
            rootLayout.Controls.Add(groupBox4, 0, 1);
            rootLayout.Controls.Add(actionBar, 0, 2);
            rootLayout.SetColumnSpan(groupBox4, 2);
            rootLayout.SetColumnSpan(actionBar, 2);

            Controls.Add(rootLayout);
            rootLayout.BringToFront();
            menuStrip1.BringToFront();

            ResumeLayout(true);
        }

        private void WireSelectionTracking()
        {
            foreach (var checkBox in groupBox1.Controls.OfType<CheckBox>()
                         .Concat(groupBox2.Controls.OfType<CheckBox>()))
            {
                checkBox.CheckedChanged += OnModSelectionChanged;
            }
        }

        private void OnModSelectionChanged(object? sender, EventArgs e)
        {
            UpdateSelectionSummary();
        }

        private void UpdateSelectionSummary()
        {
            if (_selectedCountLabel == null)
            {
                return;
            }

            var required = GetCheckedItems(groupBox1).Count;
            var optional = GetCheckedItems(groupBox2).Count;
            _selectedCountLabel.Text = $"Selected: {required + optional} ({optional} optional)";
        }

        private void UpdatePatchAvailability()
        {
            var path = textBox1.Text?.Trim();
            var valid = IsValidGamePath(path);
            button3.Enabled = valid;

            if (_pathValidationLabel == null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(path))
            {
                _pathValidationLabel.Text = "Choose your GTA San Andreas folder to continue.";
                _pathValidationLabel.ForeColor = System.Drawing.Color.Firebrick;
                return;
            }

            if (valid)
            {
                _pathValidationLabel.Text = "Game path looks valid.";
                _pathValidationLabel.ForeColor = System.Drawing.Color.SeaGreen;
            }
            else
            {
                _pathValidationLabel.Text = "Folder is missing gta_sa.exe.";
                _pathValidationLabel.ForeColor = System.Drawing.Color.Firebrick;
            }
        }

        private void InitializeModTooltips()
        {
            toolTip1.AutoPopDelay = 15000;
            toolTip1.InitialDelay = 180;
            toolTip1.ReshowDelay = 80;
            toolTip1.ShowAlways = true;

            ApplyTooltipsToCheckBoxes(groupBox1);
            ApplyTooltipsToCheckBoxes(groupBox2);
            AddHelpBadges(groupBox1);
            AddHelpBadges(groupBox2);
        }

        private void ApplyTooltipsToCheckBoxes(Control container)
        {
            foreach (var checkBox in container.Controls.OfType<CheckBox>())
            {
                toolTip1.SetToolTip(checkBox, GetTooltipText(checkBox.Text));
            }
        }

        private void AddHelpBadges(Control container)
        {
            foreach (var oldBadge in container.Controls.OfType<Label>()
                         .Where(label => string.Equals(label.Tag as string, "mod-help-badge", StringComparison.Ordinal))
                         .ToList())
            {
                container.Controls.Remove(oldBadge);
                oldBadge.Dispose();
            }

            var visibleCheckBoxes = container.Controls.OfType<CheckBox>()
                .Where(cb => cb.Visible)
                .OrderBy(cb => cb.Top)
                .ThenBy(cb => cb.Left)
                .ToList();

            foreach (var checkBox in visibleCheckBoxes)
            {
                var badge = CreateHelpBadge();
                var x = Math.Max(6, container.ClientSize.Width - badge.Width - 8);
                var y = checkBox.Top + Math.Max(0, (checkBox.Height - badge.Height) / 2);
                badge.Location = new Point(x, y);
                toolTip1.SetToolTip(badge, GetTooltipText(checkBox.Text));
                container.Controls.Add(badge);
                badge.BringToFront();
            }
        }

        private static Label CreateHelpBadge()
        {
            var badge = new Label
            {
                Width = 18,
                Height = 18,
                Tag = "mod-help-badge",
                Cursor = Cursors.Help,
                Margin = Padding.Empty,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };

            badge.Paint += (_, paintArgs) =>
            {
                paintArgs.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var rect = new Rectangle(0, 0, badge.Width - 1, badge.Height - 1);
                using var background = new SolidBrush(Color.WhiteSmoke);
                using var border = new Pen(Color.DimGray);

                paintArgs.Graphics.FillEllipse(background, rect);
                paintArgs.Graphics.DrawEllipse(border, rect);
                TextRenderer.DrawText(
                    paintArgs.Graphics,
                    "?",
                    badge.Font,
                    rect,
                    Color.Black,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            };

            return badge;
        }

        private static string GetTooltipText(string modName)
        {
            if (ModDescriptions.TryGetValue(modName, out var description))
            {
                return $"{modName}\r\n{description}";
            }

            return $"{modName}\r\nDescription coming soon.";
        }

        private void ExtractNestedArchives(string directory)
        {
            try
            {
                var pending = new Queue<string>(
                    Directory.EnumerateFiles(directory, "*.*", SearchOption.AllDirectories)
                        .Where(ArchiveExtractor.IsSupportedArchive));

                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                while (pending.Count > 0)
                {
                    var archivePath = pending.Dequeue();
                    if (!seen.Add(archivePath) || !File.Exists(archivePath))
                    {
                        continue;
                    }

                    try
                    {
                        var destination = Path.GetDirectoryName(archivePath) ?? directory;
                        ArchiveExtractor.ExtractToDirectory(archivePath, destination);
                        File.Delete(archivePath);

                        foreach (var nested in Directory.EnumerateFiles(destination, "*.*", SearchOption.AllDirectories)
                                     .Where(ArchiveExtractor.IsSupportedArchive))
                        {
                            if (!seen.Contains(nested))
                            {
                                pending.Enqueue(nested);
                            }
                        }
                    }
                    catch
                    {
                        // Ignore nested extraction errors and continue with what we have.
                    }
                }
            }
            catch
            {
                // Ignore nested extraction scan errors.
            }
        }

        private void pathLocateButton_Click(object? sender, EventArgs e)
        {
            UpdateStatus("Autolocating...");
            var found = AutolocateGamePath();
            if (!string.IsNullOrEmpty(found))
            {
                textBox1.Text = found;
                UpdateStatus("Autolocate: GTA San Andreas found.");
            }
            else
            {
                UpdateStatus("Autolocate failed: could not find GTA San Andreas.");
                MessageBox.Show(this, "Could not autolocate GTA San Andreas. Please browse to the game folder manually.", "Autolocate", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private async void patchButton_Click(object? sender, EventArgs e)
        {
            var gamePath = textBox1.Text?.Trim();
            if (!IsValidGamePath(gamePath))
            {
                MessageBox.Show(this, "Please select a valid GTA San Andreas installation folder that contains gta_sa.exe.", "Invalid game folder", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                UpdateStatus("Invalid game folder.");
                return;
            }

            var normalizedGamePath = gamePath!;

            var enhancements = GetCheckedItems(groupBox2);
            var catalogEntries = BuildCatalogLookup();
            var modsDir = Path.Combine(normalizedGamePath, "mods");
            Directory.CreateDirectory(modsDir);

            using var http = new HttpClient();
            http.DefaultRequestHeaders.UserAgent.ParseAdd("GTA-SA-Fixer/1.0");

            _cts = new CancellationTokenSource();
            cancelButton.Enabled = true;
            progressBar1.Value = 0;

            var token = _cts.Token;
            IProgress<int> progress = new Progress<int>(value =>
            {
                try
                {
                    progressBar1.Value = Math.Max(0, Math.Min(100, value));
                }
                catch
                {
                    // Ignore UI race conditions during shutdown/cancel.
                }
            });

            var downloadedFiles = new List<string>();
            var downloadedMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var allSelected = MustHaveLibraries
                .Concat(enhancements)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            _lastSelectedMods = allSelected.ToArray();

            var confirmationText = BuildSelectionConfirmationText(allSelected);
            var confirmationResult = ShowMessage(
                confirmationText,
                "Confirm installation",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (confirmationResult != DialogResult.Yes)
            {
                UpdateStatus("Installation cancelled by user.");
                return;
            }

            var hadIssues = false;

            try
            {
                foreach (var item in allSelected)
                {
                    var required = MustHaveLibraries.Contains(item);
                    var ok = await DownloadIfNeededAsync(item, required);
                    if (!ok)
                    {
                        UpdateStatus(required ? $"Required download failed: {item}." : "Operation cancelled or failed.");
                        return;
                    }
                }

                var analyzer = new ModAnalyzer();
                var installer = new ModInstaller(normalizedGamePath, status =>
                {
                    if (!string.IsNullOrWhiteSpace(status))
                    {
                        UpdateStatus(status);
                    }
                });

                foreach (var archivePath in downloadedFiles)
                {
                    var selectedName = downloadedMap.TryGetValue(archivePath, out var originalName)
                        ? originalName
                        : Path.GetFileNameWithoutExtension(archivePath);
                    var displayName = selectedName;
                    var required = MustHaveLibraries.Contains(selectedName);

                    UpdateStatus($"Extracting {displayName}...");

                    var tempRoot = Path.Combine(
                        Path.GetTempPath(),
                        "gtasa_fixer",
                        Path.GetFileNameWithoutExtension(archivePath) + "_" + Guid.NewGuid().ToString("N"));

                    Directory.CreateDirectory(tempRoot);

                    try
                    {
                        ArchiveExtractor.ExtractToDirectory(archivePath, tempRoot);
                        ExtractNestedArchives(tempRoot);
                    }
                    catch (Exception ex)
                    {
                        ShowMessage($"Failed to extract {displayName}: {ex.Message}", "Extraction error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        TryDeleteDirectory(tempRoot);
                        if (required)
                        {
                            UpdateStatus($"Required extraction failed: {displayName}.");
                            return;
                        }

                        hadIssues = true;
                        continue;
                    }

                    var extractRoot = GetPrimaryExtractRoot(tempRoot);
                    displayName = TryReadFriendlyModName(extractRoot) ?? displayName;

                    var installed = false;
                    if (required)
                    {
                        installed = await installer.InstallToGameRootAsync(extractRoot, displayName, token, progress);
                    }
                    else
                    {
                        var types = analyzer.Analyze(extractRoot, out _);
                        if (types == ModType.Unknown)
                        {
                            ShowMessage($"Could not determine mod type for '{displayName}'. The installer will skip this item.", "Unknown mod type", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            TryDeleteDirectory(tempRoot);
                            hadIssues = true;
                            continue;
                        }

                        installed = await installer.InstallAsync(extractRoot, displayName, types, token, progress);
                    }

                    TryDeleteDirectory(tempRoot);

                    if (!installed)
                    {
                        if (required)
                        {
                            UpdateStatus($"Required installation failed: {displayName}.");
                            return;
                        }

                        hadIssues = true;
                        continue;
                    }
                }

                if (hadIssues)
                {
                    ShowMessage("Downloads and installations finished, but some optional items were skipped or failed. Check the status messages above and retry any missing mods.", "Completed with issues", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    UpdateStatus("Completed with some skipped or failed optional items.");
                }
                else
                {
                    ShowMessage("Selected downloads and installations completed.", "Done", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    UpdateStatus("All selected downloads and installations completed.");
                }
            }
            catch (OperationCanceledException)
            {
                UpdateStatus("Operation cancelled.");
            }
            finally
            {
                _cts?.Dispose();
                _cts = null;
                cancelButton.Enabled = false;
                progressBar1.Value = 0;
            }

            async Task<bool> DownloadIfNeededAsync(string displayName, bool required)
            {
                catalogEntries.TryGetValue(displayName, out var catalogEntry);
                var url = catalogEntry?.Url ?? string.Empty;
                var expectedSha256 = catalogEntry?.Sha256;
                var existingArchive = FindExistingArchivePath(modsDir, displayName);

                if (!string.IsNullOrWhiteSpace(existingArchive))
                {
                    var decision = ShowMessage(
                        $"'{displayName}' is already downloaded at:\n{existingArchive}\nDo you want to re-download it?",
                        "Already downloaded",
                        MessageBoxButtons.YesNoCancel,
                        MessageBoxIcon.Question);

                    if (decision == DialogResult.Cancel)
                    {
                        return false;
                    }

                    if (decision == DialogResult.No)
                    {
                        var shouldValidateChecksum = !string.IsNullOrWhiteSpace(expectedSha256);
                        if (!shouldValidateChecksum)
                        {
                            UpdateStatus($"Skipped {displayName} (already downloaded).");
                            downloadedFiles.Add(existingArchive);
                            downloadedMap[existingArchive] = displayName;
                            return true;
                        }

                        if (!TryGetSha256(existingArchive, out var existingHash) ||
                            !existingHash.Equals(expectedSha256, StringComparison.OrdinalIgnoreCase))
                        {
                            ShowMessage(
                                $"The existing archive for '{displayName}' failed checksum validation.\nA fresh download is required.",
                                "Checksum mismatch",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Warning);
                        }
                        else
                        {
                            UpdateStatus($"Skipped {displayName} (already downloaded).");
                            downloadedFiles.Add(existingArchive);
                            downloadedMap[existingArchive] = displayName;
                            return true;
                        }
                    }
                }

                if (string.IsNullOrWhiteSpace(url))
                {
                    if (required)
                    {
                        ShowMessage($"'{displayName}' is required, but no download URL is configured in mods.json.", "Missing URL", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return false;
                    }

                    var decision = ShowMessage(
                        $"No download URL is configured for '{displayName}'.\nSkip downloading this item?",
                        "No URL",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Warning);

                    return decision == DialogResult.Yes;
                }

                try
                {
                    UpdateStatus($"Downloading {displayName}...");
                    using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
                    if (!response.IsSuccessStatusCode)
                    {
                        ShowMessage($"Failed to download {displayName}: HTTP {(int)response.StatusCode}", "Download error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return false;
                    }

                    if (!TryResolveArchiveExtension(response, url, out var archiveExtension))
                    {
                        ShowMessage(
                            $"The download URL for '{displayName}' did not return a supported archive.\nUse a direct .zip, .rar, or .7z release link in mods.json.",
                            "Unsupported download",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                        return false;
                    }

                    var targetFile = Path.Combine(modsDir, SanitizeFileName(displayName) + archiveExtension);
                    var tempFile = targetFile + ".download";
                    var contentLength = response.Content.Headers.ContentLength ?? -1L;

                    await using var contentStream = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
                    await using (var fs = new FileStream(tempFile, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        var buffer = new byte[81920];
                        long totalRead = 0;
                        int read;

                        while ((read = await contentStream.ReadAsync(buffer, 0, buffer.Length, token).ConfigureAwait(false)) > 0)
                        {
                            await fs.WriteAsync(buffer, 0, read, token).ConfigureAwait(false);
                            totalRead += read;

                            if (contentLength > 0)
                            {
                                var percent = (int)((totalRead * 100L) / contentLength);
                                progress.Report(percent);
                                UpdateStatus($"Downloading {displayName}: {percent}%");
                            }
                        }
                    }

                    var downloadedHash = string.Empty;
                    if (!string.IsNullOrWhiteSpace(expectedSha256) &&
                        !TryGetSha256(tempFile, out downloadedHash))
                    {
                        File.Delete(tempFile);
                        ShowMessage($"Unable to compute checksum for '{displayName}'.", "Checksum error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return false;
                    }

                    if (!string.IsNullOrWhiteSpace(expectedSha256) &&
                        !downloadedHash.Equals(expectedSha256, StringComparison.OrdinalIgnoreCase))
                    {
                        File.Delete(tempFile);
                        ShowMessage(
                            $"Checksum validation failed for '{displayName}'.\nExpected: {expectedSha256}\nActual: {downloadedHash}",
                            "Checksum mismatch",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                        return false;
                    }

                    if (File.Exists(targetFile))
                    {
                        File.Delete(targetFile);
                    }

                    File.Move(tempFile, targetFile);
                    if (!string.IsNullOrWhiteSpace(existingArchive) &&
                        !existingArchive.Equals(targetFile, StringComparison.OrdinalIgnoreCase) &&
                        File.Exists(existingArchive))
                    {
                        File.Delete(existingArchive);
                    }

                    UpdateStatus($"Downloaded {displayName}.");
                    downloadedFiles.Add(targetFile);
                    downloadedMap[targetFile] = displayName;
                    progress.Report(0);
                    return true;
                }
                catch (OperationCanceledException)
                {
                    UpdateStatus("Download cancelled.");
                    return false;
                }
                catch (Exception ex)
                {
                    var reportPath = WriteDiagnosticReport("Download", ex, _lastSelectedMods, catalogEntries);
                    ShowMessage(
                        $"Error downloading {displayName}: {ex.Message}\n\nDiagnostic report:\n{reportPath}",
                        "Download error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                    return false;
                }
            }
        }

        private static Dictionary<string, string> LoadDownloadUrls()
        {
            var downloadUrls = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                var cfgPath = Path.Combine(AppContext.BaseDirectory, "mods.json");
                if (File.Exists(cfgPath))
                {
                    var txt = File.ReadAllText(cfgPath);
                    var dict = JsonSerializer.Deserialize<Dictionary<string, string>>(txt);
                    if (dict != null)
                    {
                        foreach (var kv in dict)
                        {
                            downloadUrls[kv.Key] = kv.Value ?? string.Empty;
                        }
                    }
                }
            }
            catch
            {
                // Ignore config errors and fall back to empty defaults.
            }

            if (downloadUrls.TryGetValue("Mugetsugaâ€™s Fixes", out var legacyMugetsugaUrl) &&
                !downloadUrls.ContainsKey("Mugetsuga\u2019s Fixes"))
            {
                downloadUrls["Mugetsuga\u2019s Fixes"] = legacyMugetsugaUrl;
            }

            foreach (var key in KnownModKeys)
            {
                downloadUrls.TryAdd(key, string.Empty);
            }

            return downloadUrls;
        }

        private static List<string> GetCheckedItems(Control container)
        {
            var items = new List<string>();
            foreach (Control control in container.Controls)
            {
                if (control is CheckBox checkBox && checkBox.Checked)
                {
                    items.Add(checkBox.Text);
                }
            }

            return items;
        }

        private void ApplyAvailableCatalogUi()
        {
            var downloadUrls = BuildCatalogLookup();
            var availableMods = new HashSet<string>(
                downloadUrls
                    .Where(kv => HasConfiguredDownloadUrl(kv.Value.Url))
                    .Select(kv => kv.Key),
                StringComparer.OrdinalIgnoreCase);

            ConfigureCheckBoxes(groupBox1, availableMods);
            ConfigureCheckBoxes(groupBox2, availableMods);
            ConfigureCheckBoxes(groupBox3, availableMods);
        }

        private static void ConfigureCheckBoxes(Control container, HashSet<string> availableMods)
        {
            foreach (Control control in container.Controls)
            {
                if (control is not CheckBox checkBox)
                {
                    continue;
                }

                var isAvailable = availableMods.Contains(checkBox.Text);
                checkBox.Visible = isAvailable;
                checkBox.Enabled = isAvailable;
                if (!isAvailable)
                {
                    checkBox.Checked = false;
                }
            }
        }

        private static void ReflowVisibleCheckBoxes(Control container)
        {
            var y = 22;
            var left = 6;
            var verticalSpacing = 6;
            var reservedRightSpace = 26;
            var availableWidth = Math.Max(80, container.ClientSize.Width - (left * 2) - reservedRightSpace);

            foreach (var checkBox in container.Controls.OfType<CheckBox>()
                         .Where(cb => cb.Visible)
                         .OrderBy(cb => cb.Top)
                         .ThenBy(cb => cb.Left))
            {
                checkBox.Left = left;
                checkBox.Top = y;
                checkBox.Width = availableWidth;
                checkBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                y += checkBox.Height + verticalSpacing;
            }
        }

        private void EnsureMustHaveLibrarySelection()
        {
            foreach (Control control in groupBox1.Controls)
            {
                if (control is not CheckBox checkBox)
                {
                    continue;
                }

                if (MustHaveLibraries.Contains(checkBox.Text))
                {
                    checkBox.Visible = true;
                    checkBox.Checked = true;
                    checkBox.CheckState = CheckState.Checked;
                    checkBox.Enabled = false;
                }
            }
        }

        private static string BuildSelectionConfirmationText(List<string> allSelected)
        {
            var required = allSelected
                .Where(item => MustHaveLibraries.Contains(item))
                .OrderBy(item => item, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var optional = allSelected
                .Where(item => !MustHaveLibraries.Contains(item))
                .OrderBy(item => item, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var sb = new StringBuilder();
            sb.AppendLine("You selected these mods/libraries:");
            sb.AppendLine();
            sb.AppendLine("Required libraries:");
            foreach (var item in required)
            {
                sb.AppendLine($"- {item}");
            }

            sb.AppendLine();
            sb.AppendLine("Optional mods:");
            if (optional.Count == 0)
            {
                sb.AppendLine("- (none)");
            }
            else
            {
                foreach (var item in optional)
                {
                    sb.AppendLine($"- {item}");
                }
            }

            sb.AppendLine();
            sb.Append("Are you sure you want to continue and install?");
            return sb.ToString();
        }

        private static string GetPrimaryExtractRoot(string tempRoot)
        {
            try
            {
                var topEntries = Directory.GetFileSystemEntries(tempRoot);
                if (topEntries.Length == 1 && Directory.Exists(topEntries[0]))
                {
                    return topEntries[0];
                }
            }
            catch
            {
                // Fall back to the temp root when discovery fails.
            }

            return tempRoot;
        }

        private static string? TryReadFriendlyModName(string extractRoot)
        {
            try
            {
                var modInfoPath = Path.Combine(extractRoot, "modinfo.json");
                if (!File.Exists(modInfoPath))
                {
                    return null;
                }

                var txt = File.ReadAllText(modInfoPath);
                using var doc = JsonDocument.Parse(txt);
                if (doc.RootElement.TryGetProperty("name", out var nameElement))
                {
                    var value = nameElement.GetString();
                    if (!string.IsNullOrWhiteSpace(value))
                    {
                        return value;
                    }
                }
            }
            catch
            {
                // Ignore modinfo parsing errors.
            }

            return null;
        }

        private static string? FindExistingArchivePath(string directory, string displayName)
        {
            var baseName = SanitizeFileName(displayName);
            foreach (var extension in ArchiveExtractor.ArchiveExtensions)
            {
                var candidate = Path.Combine(directory, baseName + extension);
                if (File.Exists(candidate))
                {
                    return candidate;
                }
            }

            return null;
        }

        private static string SanitizeFileName(string name)
        {
            var builder = new StringBuilder(name.Length);
            foreach (var ch in name)
            {
                if (!Path.GetInvalidFileNameChars().Contains(ch))
                {
                    builder.Append(ch);
                }
            }

            return builder.Length > 0 ? builder.ToString() : "download";
        }

        private static bool TryResolveArchiveExtension(HttpResponseMessage response, string requestUrl, out string extension)
        {
            foreach (var candidate in GetArchiveNameCandidates(response, requestUrl))
            {
                if (ArchiveExtractor.TryGetArchiveExtension(candidate, out extension))
                {
                    return true;
                }
            }

            var mediaType = response.Content.Headers.ContentType?.MediaType?.ToLowerInvariant();
            extension = mediaType switch
            {
                "application/vnd.rar" => ".rar",
                "application/x-rar-compressed" => ".rar",
                "application/x-7z-compressed" => ".7z",
                "application/x-tar" => ".tar",
                "application/gzip" => ".gz",
                "application/x-gzip" => ".gz",
                "application/x-bzip2" => ".bz2",
                "application/x-xz" => ".xz",
                "application/zip" => ".zip",
                "application/octet-stream" => ".zip",
                _ => ".zip"
            };

            return !string.IsNullOrWhiteSpace(mediaType) &&
                   !mediaType.StartsWith("text/html", StringComparison.OrdinalIgnoreCase);
        }

        private static IEnumerable<string> GetArchiveNameCandidates(HttpResponseMessage response, string requestUrl)
        {
            var contentDisposition = response.Content.Headers.ContentDisposition;
            if (!string.IsNullOrWhiteSpace(contentDisposition?.FileNameStar))
            {
                yield return contentDisposition.FileNameStar!;
            }

            if (!string.IsNullOrWhiteSpace(contentDisposition?.FileName))
            {
                yield return contentDisposition.FileName!;
            }

            if (response.RequestMessage?.RequestUri is Uri finalUri)
            {
                yield return Path.GetFileName(finalUri.AbsolutePath);
            }

            if (Uri.TryCreate(requestUrl, UriKind.Absolute, out var originalUri))
            {
                yield return Path.GetFileName(originalUri.AbsolutePath);
            }
        }

        private static bool HasConfiguredDownloadUrl(string? url)
        {
            return !string.IsNullOrWhiteSpace(url);
        }

        private static bool TryGetSha256(string filePath, out string hash)
        {
            hash = string.Empty;
            try
            {
                using var sha256 = SHA256.Create();
                using var stream = File.OpenRead(filePath);
                var digest = sha256.ComputeHash(stream);
                hash = Convert.ToHexString(digest);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static string WriteDiagnosticReport(string stage, Exception exception, IReadOnlyList<string>? selectedMods, IReadOnlyDictionary<string, ModCatalogEntry>? catalogEntries)
        {
            try
            {
                var diagnosticsDir = Path.Combine(Path.GetTempPath(), "gtasa_fixer", "diagnostics");
                Directory.CreateDirectory(diagnosticsDir);

                var reportPath = Path.Combine(
                    diagnosticsDir,
                    $"diagnostic_{DateTime.UtcNow:yyyyMMdd_HHmmss}_{Guid.NewGuid():N}.log");

                var assemblyVersion = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "unknown";
                var builder = new StringBuilder();
                builder.AppendLine("GTA San Andreas Fixer - Diagnostic Report");
                builder.AppendLine($"TimestampUtc: {DateTime.UtcNow:O}");
                builder.AppendLine($"Stage: {stage}");
                builder.AppendLine($"AppVersion: {assemblyVersion}");
                builder.AppendLine($"OSVersion: {Environment.OSVersion}");
                builder.AppendLine($"ProcessArchitecture: {(Environment.Is64BitProcess ? "x64" : "x86")}");
                builder.AppendLine();

                builder.AppendLine("Selected Mods:");
                if (selectedMods == null || selectedMods.Count == 0)
                {
                    builder.AppendLine("- (none)");
                }
                else
                {
                    foreach (var mod in selectedMods)
                    {
                        builder.AppendLine($"- {mod}");
                    }
                }

                builder.AppendLine();
                builder.AppendLine("Catalog Entries:");
                if (catalogEntries == null || catalogEntries.Count == 0)
                {
                    builder.AppendLine("- (none)");
                }
                else
                {
                    foreach (var entry in catalogEntries.Values.OrderBy(value => value.Name, StringComparer.OrdinalIgnoreCase))
                    {
                        builder.AppendLine($"- {entry.Name}: {entry.Url}");
                        if (!string.IsNullOrWhiteSpace(entry.Sha256))
                        {
                            builder.AppendLine($"  sha256: {entry.Sha256}");
                        }
                    }
                }

                builder.AppendLine();
                builder.AppendLine("Exception:");
                builder.AppendLine(exception.ToString());

                File.WriteAllText(reportPath, builder.ToString(), Encoding.UTF8);
                return reportPath;
            }
            catch
            {
                return "Failed to write diagnostic report.";
            }
        }

        private static void TryDeleteDirectory(string path)
        {
            try
            {
                if (Directory.Exists(path))
                {
                    Directory.Delete(path, true);
                }
            }
            catch
            {
                // Temp cleanup failures are not fatal.
            }
        }

        private static bool IsValidGamePath(string? path)
        {
            return !string.IsNullOrWhiteSpace(path)
                && Directory.Exists(path)
                && File.Exists(Path.Combine(path, "gta_sa.exe"));
        }

        private string? AutolocateGamePath()
        {
            var installKeyCandidates = new[]
            {
                (RegistryHive.LocalMachine, RegistryView.Registry64, @"SOFTWARE\Rockstar Games\GTA San Andreas"),
                (RegistryHive.LocalMachine, RegistryView.Registry32, @"SOFTWARE\Rockstar Games\GTA San Andreas"),
                (RegistryHive.CurrentUser, RegistryView.Registry64, @"SOFTWARE\Rockstar Games\GTA San Andreas"),
                (RegistryHive.CurrentUser, RegistryView.Registry32, @"SOFTWARE\Rockstar Games\GTA San Andreas"),
                (RegistryHive.LocalMachine, RegistryView.Registry64, @"SOFTWARE\Wow6432Node\Rockstar Games\GTA San Andreas"),
                (RegistryHive.CurrentUser, RegistryView.Registry64, @"SOFTWARE\Wow6432Node\Rockstar Games\GTA San Andreas")
            };

            foreach (var (hive, view, subKey) in installKeyCandidates)
            {
                try
                {
                    using var baseKey = RegistryKey.OpenBaseKey(hive, view);
                    using var key = baseKey.OpenSubKey(subKey);
                    if (key == null)
                    {
                        continue;
                    }

                    foreach (var valueName in new[] { "InstallFolder", "InstallPath", "InstallLocation" })
                    {
                        var candidate = key.GetValue(valueName)?.ToString();
                        if (IsValidGamePath(candidate))
                        {
                            return candidate;
                        }
                    }
                }
                catch
                {
                    // Ignore registry access errors and keep trying.
                }
            }

            foreach (var uninstallRoot in new[]
                     {
                         (RegistryHive.LocalMachine, RegistryView.Registry64, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"),
                         (RegistryHive.LocalMachine, RegistryView.Registry32, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"),
                         (RegistryHive.CurrentUser, RegistryView.Registry64, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"),
                         (RegistryHive.CurrentUser, RegistryView.Registry32, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall")
                     })
            {
                try
                {
                    using var baseKey = RegistryKey.OpenBaseKey(uninstallRoot.Item1, uninstallRoot.Item2);
                    using var root = baseKey.OpenSubKey(uninstallRoot.Item3);
                    if (root == null)
                    {
                        continue;
                    }

                    foreach (var subKeyName in root.GetSubKeyNames())
                    {
                        using var key = root.OpenSubKey(subKeyName);
                        if (key == null)
                        {
                            continue;
                        }

                        var displayName = key.GetValue("DisplayName")?.ToString();
                        if (string.IsNullOrWhiteSpace(displayName) ||
                            displayName.IndexOf("San Andreas", StringComparison.OrdinalIgnoreCase) < 0)
                        {
                            continue;
                        }

                        var installLocation = key.GetValue("InstallLocation")?.ToString();
                        if (IsValidGamePath(installLocation))
                        {
                            return installLocation;
                        }
                    }
                }
                catch
                {
                    // Ignore uninstall-key access errors and continue.
                }
            }

            var commonPaths = new[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Rockstar Games", "GTA San Andreas"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Rockstar Games", "GTA San Andreas"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam", "steamapps", "common", "Grand Theft Auto San Andreas"),
                Path.Combine("C:", "GTA San Andreas")
            };

            return commonPaths.FirstOrDefault(IsValidGamePath);
        }

        private void UpdateStatus(string text)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<string>(UpdateStatus), text);
                return;
            }

            label3.Text = $"Status: {text}";
            AppendLogEntry(text);
        }

        private void AppendLogEntry(string text)
        {
            if (_installLogBox == null || string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            if (string.Equals(_lastLoggedStatus, text, StringComparison.Ordinal))
            {
                return;
            }

            _lastLoggedStatus = text;

            if (text.Contains("%", StringComparison.Ordinal))
            {
                return;
            }

            var timestamp = DateTime.Now.ToString("HH:mm:ss");
            _installLogBox.AppendText($"[{timestamp}] {text}{Environment.NewLine}");
            _installLogBox.SelectionStart = _installLogBox.TextLength;
            _installLogBox.ScrollToCaret();
        }

        private DialogResult ShowMessage(string text, string caption, MessageBoxButtons buttons, MessageBoxIcon icon)
        {
            if (InvokeRequired)
            {
                return (DialogResult)Invoke(new Func<DialogResult>(() => MessageBox.Show(this, text, caption, buttons, icon)));
            }

            return MessageBox.Show(this, text, caption, buttons, icon);
        }
    }
}
