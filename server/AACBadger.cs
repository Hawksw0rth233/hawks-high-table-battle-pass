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

namespace Hawks.HoneyBadger;

[Injectable(TypePriority = OnLoadOrder.TraderRegistration - 1)]
public sealed class Registration(
    CustomItemService items,
    TemplateTable templates,
    GlobalTable globals
) : IOnLoad
{
    static MongoId Id(string key) =>
        Convert.ToHexStringLower(
            SHA256.HashData(Encoding.UTF8.GetBytes("team.aminus.honeybadger/" + key)).AsSpan(0, 12)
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
                NewItemName = "hawks_honeybadger_" + key,
                ParentId = templates.Items[src].Parent,
                HandbookParentId = row.ParentId!,
                HandbookPriceRoubles = key == "barrel" ? 88017 : row.Price,
                FleaPriceRoubles = key == "barrel" ? 88017 : row.Price,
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
        p.Prefab = p.Prefab! with
        {
            Path =
                key == "main"
                    ? "hawks_honeybadger_container.bundle"
                    : "hawks_honeybadger_" + key + ".bundle",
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
            guard = "5dcbd6b46ec07c0c4347a564",
            barrel = "55d3632e4bdc2d972f8b4569",
            stock = "55d4ae6c4bdc2d8b2f8b456e",
            raptorSD = "6895bf08e2d16810ba0bf43e",
            mcx = "5fbcc1d9016cce60e8341ab3";
        if (templates.Items.ContainsKey(Id("main")))
            return Task.CompletedTask;
        var gun = Clone(
            "main",
            m4,
            "Q Honey Badger",
            (
                "Q Honey Badger .300 Blackout assault rifle",
                "The Honey Badger is a compact, select-fire rifle from Q chambered in .300 AAC Blackout. Its AR-style controls are familiar to M4 users, while its short overall length suits close quarters."
            ),
            (
                "Q Honey Badger .300 Blackout 突击步枪",
                "Honey Badger 是 Q 公司推出的紧凑型突击步枪，使用 .300 AAC Blackout 弹药，可切换半自动和全自动射击。它沿用了 AR 系列的操作布局，紧凑的枪身便于在狭窄空间内使用。"
            ),
            (
                "Q Honey Badger .300 Blackout アサルトライフル",
                "Q社が開発した .300 AAC Blackout 弾仕様の小型自動小銃。セミオートとフルオートを切り替えられ、AR系の操作性と狭い場所での取り回しの良さを兼ね備える。"
            )
        );
        TemplateItemProperties Part(
            string key,
            string donor,
            string label,
            string en,
            string zh,
            string jp,
            double kg,
            double ergo,
            double recoil
        )
        {
            var t = Clone(
                key,
                donor,
                "HB " + label,
                ("Q Honey Badger " + en, "The " + en + " for the Q Honey Badger."),
                ("Q Honey Badger " + zh, "Q Honey Badger 的" + zh + "。"),
                ("Q Honey Badger " + jp, "Q Honey Badger用の" + jp + "。")
            );
            t.Slots = [];
            t.ConflictingItems = [];
            t.Weight = kg;
            t.Ergonomics = ergo;
            t.Recoil = recoil;
            return t;
        }
        var u = Part(
            "reciever",
            upper,
            "Upper",
            "flat-top upper receiver",
            "平顶上机匣",
            "フラットトップアッパーレシーバー",
            .27,
            5,
            -1
        );
        var h = Part("guard", guard, "HG", "handguard", "护木", "ハンドガード", .25, 11, 0);
        var b = Clone(
            "barrel",
            barrel,
            "HB 7 SD",
            (
                "Q Honey Badger 7-inch .300 BLK integrally suppressed barrel",
                "This compact 7-inch .300 Blackout barrel incorporates a permanently attached suppressor. Its expansion chambers soften the report and reduce felt recoil, at the cost of extra weight up front and faster heat buildup during sustained fire."
            ),
            (
                "Q Honey Badger 7 英寸 .300 BLK 一体消音枪管",
                "这根 7 英寸 .300 Blackout 短枪管采用一体式消音结构。膨胀室能降低枪声、缓和后坐，但也增加了前端重量，持续射击时热量积聚更快。"
            ),
            (
                "Q Honey Badger 7インチ .300 BLK サプレッサー一体型バレル",
                "サプレッサーを一体化した7インチの .300 Blackout 用短銃身。膨張室が発射音と反動を抑える一方で、前方に重量が加わり、連射時には熱がこもりやすい。"
            )
        );
        b.Slots = [];
        b.ConflictingItems = [];
        b.Weight = .67;
        b.Ergonomics = -18;
        b.Recoil = -14;
        var s = Clone(
            "stock",
            stock,
            "HB Stock",
            (
                "Q Honey Badger telescoping stock",
                "Two sliding rails run along the sides of the receiver, keeping the stock compact when retracted. The narrow buttplate provides a firm point of contact at the shoulder."
            ),
            (
                "Q Honey Badger 伸缩枪托",
                "两根导杆沿机匣两侧的凹槽滑动，收起时能缩短整枪长度。窄小的抵肩板为射击提供稳定支撑。"
            ),
            (
                "Q Honey Badger 伸縮式ストック",
                "レシーバー両側の溝に沿って2本のガイドロッドがスライドし、収納時の全長を抑える。細身のバットプレートが肩にしっかりと密着する。"
            )
        );
        s.Slots = [];
        s.ConflictingItems = [];
        s.Weight = .35;
        s.Ergonomics = 6;
        s.Recoil = -20.5;
        // Combined HB barrel and suppressor. Retain the short MCX dispersion baseline.
        b.IsSilencer = true;
        b.Loudness = -21;
        b.Accuracy = 0;
        b.Velocity = -3.3;
        b.HeatFactor = 1.02 * 1.13;
        b.CoolFactor = 1.03;
        b.DurabilityBurnModificator = 0.96 * 1.66;
        // 707 mm assembled. The handguard overlaps the integral barrel.
        b.ExtraSizeLeft = 3;
        b.Width = 2;
        b.ExtraSizeForceAdd = false;
        h.ExtraSizeLeft = 2;
        h.Width = 2;
        h.ExtraSizeForceAdd = false;
        s.ExtraSizeRight = 1;
        b.CenterOfImpact = Props("5fbbfabed5cb881a7363194e").CenterOfImpact;
        var pistol = Port("main", m4, "mod_pistol_grip");
        var latch = Port("main", m4, "mod_charge");
        gun.Slots =
        [
            pistol,
            Port("main", m4, "mod_magazine"),
            Only("main", m4, "mod_reciever", "reciever"),
            Port("main", m4, "mod_stock"),
            latch,
            Port("main", m4, "mod_charge_001"),
        ];
        // Use the AR handguard list plus the recessed HB handguard.
        var handguards = Port("reciever", upper, "mod_handguard");
        handguards.Required = true;
        foreach (var filter in handguards.Properties!.Filters!)
            filter.Filter = [.. filter.Filter!.Append(Id("guard")).Distinct()];
        u.Slots =
        [
            Port("reciever", upper, "mod_scope"),
            Only("reciever", upper, "mod_barrel", "barrel"),
            handguards,
            Port("reciever", upper, "mod_sight_rear"),
        ];
        h.Slots =
        [
            .. new[]
            {
                "mod_mount_000",
                "mod_mount_001",
                "mod_mount_002",
                "mod_tactical",
                "mod_sight_front",
            }.Select(x => Port("guard", guard, x)),
        ];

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
            "Honey Badger SD",
            (Id("main"), -1, null),
            (Id("reciever"), 0, "mod_reciever"),
            (Id("guard"), 1, "mod_handguard"),
            (Id("barrel"), 1, "mod_barrel"),
            (raptorSD, 0, "mod_charge"),
            ("55802f5d4bdc2dac148b458f", 0, "mod_pistol_grip"),
            (Id("stock"), 0, "mod_stock"),
            ("55802d5f4bdc2dac148b458e", 0, "mod_magazine"),
            ("5bc09a30d4351e00367fb7c8", 2, "mod_sight_front"),
            ("5bc09a18d4351e003562b68e", 1, "mod_sight_rear")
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
            Name = "Q Honey Badger",
            Parent = build[0].Id,
            Encyclopedia = Id("main"),
            ChangeWeaponName = false,
            Items = build,
        };
    }
}
