using System.Security.Cryptography;
using System.Text;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Modding.Custom;

namespace Hawks.Banshee;

[Injectable(TypePriority = OnLoadOrder.TraderRegistration - 1)]
public sealed class Banshee(
    CustomItemService customItems,
    TemplateTable templates,
    GlobalTable globals
) : IOnLoad
{
    private const string Tube = "606587e18900dc2d9a55b65f";

    private static MongoId Template(string key, bool sand) =>
        Convert.ToHexStringLower(
            SHA256
                .HashData(
                    Encoding.UTF8.GetBytes("team.aminus.banshee/" + (sand ? "sand/" : "") + key)
                )
                .AsSpan(0, 12)
        );

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        RegisterFinish(false);
        RegisterFinish(true);
        return Task.CompletedTask;
    }

    private void RegisterFinish(bool sand)
    {
        MongoId Id(string key) => Template(key, sand);
        Register(
            sand,
            "barrel",
            "603372b4da11d6478d5a07ff",
            "CMMG Banshee 9x19 8 inch barrel",
            "B9 8in",
            "A short, threaded 9x19 barrel for the CMMG Banshee.",
            12500
        );
        Register(
            sand,
            "guard",
            "6034e3cb0ddce744014cb870",
            "CMMG Banshee short M-LOK handguard",
            "B9 M-LOK",
            "A compact, free-floating handguard for the CMMG Banshee with M-LOK slots along both sides and the underside.",
            8500
        );
        Register(
            sand,
            "upper",
            "602e63fb6335467b0c5ac94d",
            "CMMG Banshee 9x19 upper receiver",
            "B9 Upper",
            "An upper receiver for the CMMG Banshee 9x19 carbine with an integral Picatinny rail.",
            13500
        );
        Register(
            sand,
            "lower",
            "60339954d62c9b14ed777c06",
            "CMMG Banshee 9x19 carbine",
            "Banshee",
            "The CMMG Banshee is a compact 9x19 carbine with AR-style controls. It offers semi-automatic and fully automatic fire, with a cyclic rate of 850 rounds per minute.",
            23500
        );

        var mastery = globals.Configuration.Mastering.First(g =>
            g.Templates.Contains((MongoId)"60339954d62c9b14ed777c06")
        );
        if (!mastery.Templates.Contains(Id("lower")))
            mastery.Templates = [.. mastery.Templates, Id("lower")];

        var items = new List<Item>
        {
            new() { Id = Id("build/lower"), Template = Id("lower") },
        };
        void Attach(string parent, string slot, string key, MongoId tpl) =>
            items.Add(
                new()
                {
                    Id = Id("build/" + key),
                    ParentId = Id("build/" + parent).ToString(),
                    SlotId = slot,
                    Template = tpl,
                }
            );
        Attach("lower", "mod_reciever", "upper", Id("upper"));
        Attach("upper", "mod_barrel", "barrel", Id("barrel"));
        Attach("barrel", "mod_muzzle", "muzzle", "5fbbc3324e8a554c40648348");
        Attach("upper", "mod_handguard", "guard", Id("guard"));
        Attach("lower", "mod_stock_001", "tube", Tube);
        Attach("tube", "mod_stock_000", "brace", "628a85ee6b1d481ff772e9d5");
        Attach("lower", "mod_pistol_grip", "grip", "55802f5d4bdc2dac148b458f");
        Attach("lower", "mod_charge", "handle", "6895bf08e2d16810ba0bf43e");
        Attach("lower", "mod_magazine", "mag", "5a7ad2e851dfba0016153692");
        var preset = Id("preset");
        globals.ItemPresets[preset] = new Preset
        {
            Id = preset,
            Type = "Preset",
            Name = sand ? "CMMG Banshee (FDE)" : "CMMG Banshee",
            Encyclopedia = Id("lower"),
            Parent = Id("build/lower"),
            ChangeWeaponName = false,
            Items = items,
        };
    }

    private void Register(
        bool sand,
        string key,
        MongoId donor,
        string label,
        string shortName,
        string description,
        int price
    )
    {
        MongoId Id(string name) => Template(name, sand);
        var prefix = sand ? "hawks_bansand_" : "hawks_banshee_";
        if (sand)
        {
            label += " (FDE)";
            shortName += " FDE";
        }
        var row = templates.Handbook.Items.First(x => x.Id == donor);

        var result = customItems.CreateItemFromClone(
            new NewItemFromCloneDetails
            {
                ItemTplToClone = donor,
                NewId = Id(key),
                NewItemName = prefix + key,
                ParentId = templates.Items[donor].Parent,
                HandbookParentId = row.ParentId!,
                HandbookPriceRoubles = price,
                FleaPriceRoubles = price,
                Locales = new()
                {
                    ["en"] = new()
                    {
                        Name = label,
                        ShortName = shortName,
                        Description = description,
                    },
                },
            }
        );
        if (!result.Success)
            throw new InvalidOperationException(string.Join(", ", result.Errors));
        var props = templates.Items[Id(key)].Properties!;
        // Keep the STM-9 action and magazine rules. Tune only the Banshee parts.
        switch (key)
        {
            case "lower":
                props.CanSellOnRagfair = false;
                // Balance this variant against the 9x19 MPX. Never edit the donor's set in place.
                props.WeapFireType = ["single", "fullauto"];
                props.BFirerate = 850;
                props.SingleFireRate = 450;
                props.Weight = 0.35;
                props.Ergonomics = 50;
                break;
            case "upper":
                props.Weight = 0.26;
                props.Ergonomics = 4;
                break;
            case "guard":
                props.Weight = 0.14;
                props.Ergonomics = 13;
                break;
            case "barrel":
                props.Weight = 0.32;
                props.Ergonomics = -1;
                props.Recoil = -5;
                props.Velocity = -2;
                props.CenterOfImpact = 0.14;
                // Long Soyuz-TM rails list the STM barrel on the rail side only.
                props.ConflictingItems =
                [
                    .. props.ConflictingItems!,
                    "6034e3e20ddce744014cb878",
                    "6034e3d953a60014f970617b",
                ];
                break;
        }
        var suffix = key == "lower" ? "_container" : "";
        props.Prefab = props.Prefab! with { Path = $"{prefix}{key}{suffix}.bundle" };
        props.Slots = (templates.Items[donor].Properties!.Slots ?? [])
            .Select(s =>
                key == "guard" && s.Name == "mod_tactical"
                    ? templates
                        .Items["5d123102d7ad1a004e475fe5"]
                        .Properties!.Slots!.Single(t => t.Name == "mod_tactical_000") with
                    {
                        Name = "mod_tactical",
                    }
                    : s
            )
            .Where(s => key != "lower" || s.Name != "mod_tactical_000")
            .Select(s =>
                s with
                {
                    Id = Id(key + "/" + s.Name),
                    Parent = Id(key),
                    Properties = s.Properties! with
                    {
                        Filters = s
                            .Properties.Filters!.Select(f =>
                                f with
                                {
                                    Filter = (key, s.Name) switch
                                    {
                                        ("lower", "mod_reciever") => [Id("upper")],
                                        ("upper", "mod_barrel") => [.. f.Filter!, Id("barrel")],
                                        ("upper", "mod_handguard") => [.. f.Filter!, Id("guard")],
                                        ("lower", "mod_stock_001") => [.. f.Filter!, Tube],
                                        _ => [.. f.Filter!],
                                    },
                                }
                            )
                            .ToList(),
                    },
                }
            )
            .ToList();
    }
}
