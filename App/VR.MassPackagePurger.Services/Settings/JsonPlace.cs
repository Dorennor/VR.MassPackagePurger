using System.Text.Json.Nodes;

namespace VR.MassPackagePurger.Services.Settings
{
    /// <summary>
    /// A value in a JSON tree and how to take it out. The value of a JSON null is null, so the node alone is not enough.
    /// </summary>
    internal sealed record JsonPlace(string Path, JsonNode? Value, Action Remove);
}
