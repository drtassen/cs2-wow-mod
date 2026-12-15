using System.Text.Json.Serialization;
using CounterStrikeSharp.API.Core;

namespace Cs2Wow;

public sealed class WowConfig : BasePluginConfig
{
    public override int Version { get; set; } = 1;

    [JsonPropertyName("database_type")] public string DatabaseType { get; set; } = "sqlite";
    [JsonPropertyName("database_connection")] public string DatabaseConnection { get; set; } = "";
}
