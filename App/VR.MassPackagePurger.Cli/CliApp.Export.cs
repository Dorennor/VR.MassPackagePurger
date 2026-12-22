namespace VR.MassPackagePurger.Cli
{
    public sealed partial class CliApp
    {
        /// <summary>
        /// BCU: xml unless /F=json. A name ending in .json or .csv picks that format too (as in the GUI).
        /// </summary>
        private async Task<int> ExportAsync(CliOptions options, CliOutput output)
        {
            var path = Path.GetFullPath(options.Path!);
            var extension = Path.GetExtension(path).ToLowerInvariant();

            if (options.Format == "json" && extension != ".json")
                path += ".json";
            else if (options.Format == "xml" && extension != ".xml")
                path += ".xml";
            else if (options.Format is null && extension is not (".json" or ".csv" or ".xml"))
                path += ".xml";

            var apps = await this.ScanAsync(output);
            output.Line("Exporting data...");
            this.exporter.ExportData(apps, path);
            output.Line("Saved to " + path);

            return CliExitCodes.Success;
        }
    }
}