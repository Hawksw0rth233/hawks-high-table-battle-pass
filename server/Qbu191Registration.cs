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

namespace Hawks.HighTableBattlePass;

[Injectable(TypePriority = OnLoadOrder.TraderRegistration - 1)]
public sealed class Qbu191Registration(CustomItemService items, TemplateTable templates) : IOnLoad
{
    const string Sage = "5addc7005acfc4001669f275",
        Upper = "69f9ecc5df2c2358a904185c",
        Trs = "69f9f1356b45e1d5210c6961",
        Barrel = "69fb18608a19a890b70a6ba4";

    // Keep template IDs stable for saves from the combined test build.
    static MongoId Id(string key) =>
        Convert.ToHexStringLower(
            SHA256.HashData(Encoding.UTF8.GetBytes("team.aminus.m14-qbu/" + key)).AsSpan(0, 12)
        );

    TemplateItemProperties Props(MongoId id) => templates.Items[id].Properties!;

    TemplateItemProperties Clone(
        string key,
        MongoId src,
        string shortName,
        (string name, string desc) en,
        (string name, string desc) ch,
        (string name, string desc) jp
    )
    {
        var row = templates.Handbook.Items.Single(x => x.Id == src);
        var result = items.CreateItemFromClone(
            new NewItemFromCloneDetails
            {
                ItemTplToClone = src,
                NewId = Id(key),
                NewItemName = "hawks_qbu191_" + key,
                ParentId = templates.Items[src].Parent,
                HandbookParentId = row.ParentId!,
                HandbookPriceRoubles = row.Price,
                FleaPriceRoubles = row.Price,
                Locales = new()
                {
                    ["en"] = new()
                    {
                        Name = en.name,
                        ShortName = shortName,
                        Description = en.desc,
                    },
                    ["ch"] = new()
                    {
                        Name = ch.name,
                        ShortName = shortName,
                        Description = ch.desc,
                    },
                    ["jp"] = new()
                    {
                        Name = jp.name,
                        ShortName = shortName,
                        Description = jp.desc,
                    },
                },
            }
        );
        if (!result.Success)
            throw new InvalidOperationException(string.Join(", ", result.Errors));
        var p = Props(Id(key));
        p.Prefab = p.Prefab! with { Path = "hawks_qbu191_" + key + ".bundle" };
        p.CanSellOnRagfair = key is not ("barrel" or "guard");
        return p;
    }

    Slot Port(string key, string src, string name, string? rename = null)
    {
        var slot = Props(src).Slots!.Single(x => x.Name == name);
        return slot with
        {
            Id = Id(key + "/" + (rename ?? name)),
            Parent = Id(key),
            Name = rename ?? name,
            Properties = slot.Properties! with
            {
                Filters = slot
                    .Properties.Filters!.Select(f => f with { Filter = [.. f.Filter!] })
                    .ToList(),
            },
        };
    }

    void Extend(MongoId host, string slot, string key)
    {
        foreach (var f in Props(host).Slots!.Single(s => s.Name == slot).Properties!.Filters!)
            f.Filter = [.. f.Filter!.Append(Id(key)).Distinct()];
    }

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        var barrel = Clone(
            "barrel",
            Barrel,
            "QBU-191 BBL",
            ("QBU-191 5.8x42 long barrel", "A 5.8x42 long barrel with an integral gas block."),
            ("QBU-191 5.8x42 长枪管", "采用一体式导气结构的 5.8x42 长枪管。"),
            ("QBU-191 5.8x42 ロングバレル", "ガスブロック一体型の5.8x42ロングバレル。")
        );
        barrel.Slots = [Port("barrel", Barrel, "mod_muzzle")];
        // Long barrel includes the gas block, unlike the separate QBZ parts.
        barrel.Weight = 1.00;
        barrel.Ergonomics = -36.5;
        barrel.Recoil = -10.4;
        barrel.Velocity = 4;
        barrel.HeatFactor = 0.945;
        barrel.CoolFactor = 0.968;
        barrel.ExtraSizeLeft = 4;
        barrel.CenterOfImpact = 1.25 * 2.9089 / 100; // Base MOA at full durability.
        var guard = Clone(
            "guard",
            Trs,
            "QBU-191 HG",
            (
                "QBU-191 extended handguard",
                "A long ventilated handguard with an upper accessory rail."
            ),
            ("QBU-191 加长护木", "带顶部导轨的加长护木，两侧设有散热孔。"),
            ("QBU-191 ロングハンドガード", "上面にレール、側面に放熱孔を備えた長いハンドガード。")
        );
        guard.Weight = 0.49;
        guard.Ergonomics = 17;
        guard.Recoil = 0;
        guard.Slots =
        [
            Port("guard", Trs, "mod_tactical"),
            Port("guard", Sage, "mod_tactical_001", "mod_tactical_000"),
            Port("guard", Sage, "mod_tactical_002", "mod_tactical_001"),
            Port("guard", Sage, "mod_tactical_003", "mod_tactical_002"),
            Port("guard", "69f9f111df2c2358a904186f", "mod_foregrip", "mod_mount"),
        ];
        guard.ConflictingItems = ["69f9ebf07596e93e340c0a16"];
        Extend(Upper, "mod_barrel", "barrel");
        Extend(Upper, "mod_handguard", "guard");
        return Task.CompletedTask;
    }
}
