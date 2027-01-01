using SPTarkov.Server.Core.Models.Spt.Mod;

namespace Hawks.HighTableBattlePass;

public record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "team.aminus.high-table-battle-pass";
    public string Name { get; init; } = "Hawks's Battlepass : The High Table";
    public string Author { get; init; } = "Hawks";
    public List<string>? Contributors { get; init; }
    public SemanticVersioning.Version Version { get; init; } = new("0.3.0");
    public SemanticVersioning.Range SptVersion { get; init; } = new("~5.0.0");
    public List<string>? Incompatibilities { get; init; } = [];
    public Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; }
    public string? Url { get; init; }
    public string License { get; init; } =
        "Source and third-party assets retain their respective rights";
    public bool HasPrepatcher { get; init; } = false;
}
