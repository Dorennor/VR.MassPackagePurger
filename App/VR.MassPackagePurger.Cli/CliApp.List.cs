namespace VR.MassPackagePurger.Cli
{
    public sealed partial class CliApp
    {
        private async Task<int> ListAsync(CliOptions options, CliOutput output)
        {
            var apps = await this.ScanAsync(output);

            if (options.Format is not null)
            {
                CliOutput.Data(this.exporter.Serialize(apps, options.Format == "json"));

                return CliExitCodes.Success;
            }

            CliOutput.Data($"{"Display Name",-40}  {"Version",-20}  {"Publisher",-30}  Source");
            CliOutput.Data(new string('-', 110));

            foreach (var app in apps)
                CliOutput.Data($"{Cut(app.Name, 40),-40}  {Cut(app.Version, 20),-20}  {Cut(app.Publisher, 30),-30}  {app.Source}");

            return CliExitCodes.Success;
        }

        private static string Cut(string text, int length)
        {
            if (text.Length <= length)
                return text;

            return text[..(length - 1)] + "…";
        }
    }
}