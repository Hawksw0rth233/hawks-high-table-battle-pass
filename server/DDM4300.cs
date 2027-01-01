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

namespace Hawks.DDM4300;

[Injectable(TypePriority = OnLoadOrder.TraderRegistration - 1)]
public sealed class Registration(
    CustomItemService items,
    TemplateTable templates,
    GlobalTable globals
) : IOnLoad
{
    static MongoId Id(string key) =>
        Convert.ToHexStringLower(
            SHA256.HashData(Encoding.UTF8.GetBytes("team.aminus.ddm4300/" + key)).AsSpan(0, 12)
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
                NewItemName = "hawks_ddm4300_" + key,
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
        if (!key.StartsWith("barrel", StringComparison.Ordinal))
            p.Prefab = p.Prefab! with
            {
                Path =
                    key == "main"
                        ? "hawks_ddm4300_container.bundle"
                        : "hawks_ddm4300_" + key + ".bundle",
            };
        p.CanSellOnRagfair = key != "main";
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

    Slot Only(string owner, string donor, string slot, string part)
    {
        var port = Port(owner, donor, slot);
        port.Required = true;
        foreach (var filter in port.Properties!.Filters!)
            filter.Filter = [Id(part)];
        return port;
    }

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        const string m4 = "5447a9cd4bdc2dbd208b4567",
            upper = "55d355e64bdc2d962f8b4569",
            barrel = "55d35ee94bdc2d61338b4568",
            mcx = "5fbcc1d9016cce60e8341ab3";
        if (templates.Items.ContainsKey(Id("main")))
            return Task.CompletedTask;
        var gun = Clone(
            "main",
            m4,
            "DDM4 .300",
            (
                "Daniel Defense DDM4 .300 Blackout assault rifle",
                "A compact .300 AAC Blackout rifle in the Daniel Defense DDM4 family. Its familiar AR controls and short profile make it easy to handle in tight quarters. This select-fire variant offers both semi-automatic and fully automatic fire."
            ),
            (
                "Daniel Defense DDM4 .300 Blackout 突击步枪",
                "丹尼尔防务 DDM4 系列的紧凑型突击步枪，使用 .300 AAC Blackout 弹药。它沿用了 AR 平台的操作布局，短小的枪身便于在狭窄空间内转向。本型号可切换半自动和全自动射击。"
            ),
            (
                "Daniel Defense DDM4 .300 Blackout アサルトライフル",
                "ダニエル・ディフェンスのDDM4シリーズに属する小型の自動小銃。使用弾薬は .300 AAC Blackout。AR系の操作性を受け継ぎ、狭い屋内でも取り回しやすい。セミオートとフルオートを切り替えられる。"
            )
        );
        var u = Clone(
            "upper",
            upper,
            "DDM4 Upper",
            ("DDM4 .300 BLK upper receiver", "A black anodized flat-top upper receiver."),
            ("DDM4 .300 BLK 上机匣", "黑色阳极氧化处理的平顶上机匣。"),
            (
                "DDM4 .300 BLK アッパーレシーバー",
                "黒色アルマイト仕上げのフラットトップ型アッパーレシーバー。"
            )
        );
        var marked = Clone(
            "marked",
            upper,
            "DDM4 300 S",
            (
                "Daniel Defense DDM4 300 S upper receiver",
                "A black anodized upper receiver with white factory-style model and caliber markings."
            ),
            (
                "Daniel Defense DDM4 300 S 上机匣",
                "黑色阳极氧化上机匣，侧面带有白色型号和口径印字。"
            ),
            (
                "Daniel Defense DDM4 300 S アッパーレシーバー",
                "側面に型式と口径が白色で印字された黒色アルマイト仕上げのアッパーレシーバー。"
            )
        );
        var b = Clone(
            "barrel",
            barrel,
            "DD .300 260",
            (
                "DDM4 .300 BLK 260mm barrel",
                "A compact 260 mm barrel chambered in .300 AAC Blackout."
            ),
            ("DDM4 .300 BLK 260 毫米枪管", "一根 260 毫米长的 .300 AAC Blackout 短枪管。"),
            ("DDM4 .300 BLK 260mm バレル", ".300 AAC Blackout 弾用の全長260mmのショートバレル。")
        );
        gun.Slots =
        [
            Port("main", m4, "mod_pistol_grip"),
            Port("main", m4, "mod_magazine"),
            Only("main", m4, "mod_reciever", "upper"),
            Port("main", m4, "mod_stock"),
            Port("main", m4, "mod_charge"),
            Port("main", m4, "mod_charge_001"),
        ];
        foreach (var filter in gun.Slots.Single(x => x.Name == "mod_reciever").Properties!.Filters!)
            filter.Filter = [Id("upper"), Id("marked")];
        marked.Slots =
        [
            Port("marked", upper, "mod_scope"),
            Only("marked", upper, "mod_barrel", "barrel"),
            Port("marked", upper, "mod_handguard"),
            Port("marked", upper, "mod_sight_rear"),
        ];
        u.Slots =
        [
            Port("upper", upper, "mod_scope"),
            Only("upper", upper, "mod_barrel", "barrel"),
            Port("upper", upper, "mod_handguard"),
            Port("upper", upper, "mod_sight_rear"),
        ];
        b.Slots =
        [
            Port("barrel", barrel, "mod_gas_block"),
            Port("barrel", "5fbbfacda56d053a3543f799", "mod_muzzle"),
        ];
        void MatchConflicts(string key, string source)
        {
            MongoId donor = source;
            var part = Props(Id(key));
            part.ConflictingItems =
            [
                .. (Props(donor).ConflictingItems ?? [])
                    .Concat(
                        templates
                            .Items.Where(x =>
                                x.Value.Properties?.ConflictingItems?.Contains(donor) == true
                            )
                            .Select(x => x.Key)
                    )
                    .Distinct(),
            ];
            foreach (var other in part.ConflictingItems)
                if (templates.Items.ContainsKey(other))
                    Props(other).ConflictingItems =
                    [
                        .. (Props(other).ConflictingItems ?? []).Append(Id(key)).Distinct(),
                    ];
        }
        b.Velocity = 1.5;
        b.CenterOfImpact = .076;
        MatchConflicts("barrel", barrel);
        foreach (
            var (key, src, length, velocity, spread) in new[]
            {
                ("barrel115", "68a86bd51d1284a8e20e39d5", "11.5", 2.9, .072),
                ("barrel137", "63d3ce0446bd475bcb50f55f", "13.7", 5.4, .065),
                ("barrel145", "55d3632e4bdc2d972f8b4569", "14.5", 6.3, .061),
                ("barrel160", "63d3d44a2a49307baf09386d", "16", 8.0, .058),
            }
        )
        {
            var part = Clone(
                key,
                src,
                $".300 {length}in",
                (
                    $"AR-15 .300 Blackout {length} inch barrel",
                    $"A {length}-inch AR-15 barrel chambered in .300 AAC Blackout."
                ),
                (
                    $"AR-15 .300 Blackout {length} 英寸枪管",
                    $"一根采用 .300 AAC Blackout 口径的 AR-15 枪管，全长 {length} 英寸。"
                ),
                (
                    $"AR-15 .300 Blackout {length}インチ バレル",
                    $".300 AAC Blackout 弾用の全長{length}インチのAR-15バレル。"
                )
            );
            part.Slots =
            [
                Port(key, src, "mod_gas_block"),
                Port(key, "5fbbfacda56d053a3543f799", "mod_muzzle"),
            ];
            part.Velocity = velocity;
            part.CenterOfImpact = spread;
            MatchConflicts(key, src);
        }
        var ammo = Props(mcx);
        gun.AmmoCaliber = ammo.AmmoCaliber;
        gun.DefAmmo = ammo.DefAmmo;
        gun.Chambers =
        [
            .. ammo.Chambers!.Select(x =>
                x with
                {
                    Parent = Id("main"),
                    Id = Id("main/" + x.Name),
                    Properties = x.Properties! with
                    {
                        Filters =
                        [
                            .. x.Properties.Filters!.Select(f =>
                                f with
                                {
                                    Filter = [.. f.Filter!],
                                }
                            ),
                        ],
                    },
                }
            ),
        ];
        var group = globals.Configuration.Mastering.Single(x => x.Templates.Contains((MongoId)m4));
        group.Templates = [.. group.Templates.Append(Id("main")).Distinct()];
        foreach (
            var slot in Props("55d7217a4bdc2d86028b456d")
                .Slots!.Where(x => x.Name is "FirstPrimaryWeapon" or "SecondPrimaryWeapon")
        )
        foreach (var f in slot.Properties!.Filters!)
            if (!f.Filter!.Contains(Id("main")))
                f.Filter.Add(Id("main"));
        DefaultBuild(
            "DDM4 .300 BLK",
            (Id("main"), -1, null),
            (Id("marked"), 0, "mod_reciever"),
            (Id("barrel"), 1, "mod_barrel"),
            ("56eabcd4d2720b66698b4574", 2, "mod_gas_block"),
            ("5fbc22ccf24b94483f726483", 2, "mod_muzzle"),
            ("6a147ad5eff5b3bf690c2c0d", 1, "mod_handguard"),
            ("6a147ae25071bc42610640b5", 5, "mod_handguard"),
            ("6a1577a0bf497aade1002754", 0, "mod_pistol_grip"),
            ("5c793fb92e221644f31bfb64", 0, "mod_stock"),
            ("6516e91f609aaf354b34b3e2", 8, "mod_stock_000"),
            ("651bf5617b3b552ef6712cb7", 0, "mod_charge"),
            ("55802d5f4bdc2dac148b458e", 0, "mod_magazine"),
            ("6a15785370efdef7be017253", 5, "mod_sight_front"),
            ("6a1578658d059ca69c0a7853", 1, "mod_sight_rear"),
            ("5fbcbd10ab884124df0cd563", 4, "mod_muzzle_000")
        );
        ConnectAR300();
        return Task.CompletedTask;
    }

    // Either registration may run first. Only link templates already present.
    void ConnectAR300()
    {
        static MongoId Key(string project, string part) =>
            Convert.ToHexStringLower(
                SHA256
                    .HashData(Encoding.UTF8.GetBytes("team.aminus." + project + "/" + part))
                    .AsSpan(0, 12)
            );
        static MongoId HB(string part) => Key("honeybadger", part);
        static MongoId DD(string part) => Key("ddm4300", part);
        void Allow(MongoId owner, string slot, params MongoId[] parts)
        {
            if (!templates.Items.ContainsKey(owner))
                return;
            foreach (var f in Props(owner).Slots!.Single(s => s.Name == slot).Properties!.Filters!)
                f.Filter =
                [
                    .. f.Filter!.Concat(parts.Where(templates.Items.ContainsKey)).Distinct(),
                ];
        }
        foreach (var receiver in new[] { DD("upper"), DD("marked"), HB("reciever") })
            Allow(
                receiver,
                "mod_barrel",
                DD("barrel"),
                DD("barrel115"),
                DD("barrel137"),
                DD("barrel145"),
                DD("barrel160"),
                HB("barrel")
            );
        if (!templates.Items.ContainsKey(HB("main")))
            return;
        Allow(HB("main"), "mod_stock", HB("stock"));

        // The SD shroud covers the muzzle on short unsuppressed barrels.
        foreach (var barrel in new[] { DD("barrel"), DD("barrel115") })
        {
            if (!templates.Items.ContainsKey(barrel))
                continue;
            Props(barrel).ConflictingItems =
            [
                .. (Props(barrel).ConflictingItems ?? []).Append(HB("guard")).Distinct(),
            ];
            Props(HB("guard")).ConflictingItems =
            [
                .. (Props(HB("guard")).ConflictingItems ?? []).Append(barrel).Distinct(),
            ];
        }
    }

    void DefaultBuild(string key, params (MongoId tpl, int parent, string? slot)[] parts)
    {
        var preset = Id("preset/" + key); // Preserve the original preset ID.
        var build = parts
            .Select(
                (p, i) =>
                    new Item
                    {
                        Id = Id("build/" + key + i),
                        Template = p.tpl,
                        ParentId = i == 0 ? null : Id("build/" + key + p.parent).ToString(),
                        SlotId = p.slot,
                    }
            )
            .ToList();
        globals.ItemPresets[preset] = new Preset
        {
            Id = preset,
            Type = "Preset",
            Name = "Daniel Defense DDM4 .300 BLK",
            Parent = build[0].Id,
            Encyclopedia = Id("main"),
            ChangeWeaponName = false,
            Items = build,
        };
    }
}
