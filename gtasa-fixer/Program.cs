namespace gtasa_fixer
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();

            var catalogPath = Path.Combine(AppContext.BaseDirectory, "mods.json");
            var requiredMods = new[] { "Mod Loader", "CLEO4", "GInput" };
            var loadResult = ModCatalogLoader.LoadFromFile(catalogPath, requiredMods);

            if (!loadResult.Validation.IsValid || loadResult.Catalog == null)
            {
                var errorText = string.Join(Environment.NewLine, loadResult.Validation.Errors.Select(error => $"- {error}"));
                MessageBox.Show(
                    "The mod catalog is invalid and the app cannot continue.\n\n" + errorText,
                    "Invalid mods.json",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return;
            }

            Application.Run(new MainForm(loadResult.Catalog, loadResult.Validation.Warnings));
        }
    }
}
