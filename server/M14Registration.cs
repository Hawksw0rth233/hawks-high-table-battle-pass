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
public sealed class M14Registration(
    CustomItemService items,
    TemplateTable templates,
    GlobalTable globals
) : IOnLoad
{
    const string M1 = "5aafa857e5b5b00018480968",
        Sage = "5addc7005acfc4001669f275",
        Trs = "69f9f1356b45e1d5210c6961";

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
                NewItemName = "hawks_m14_" + key,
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
        p.Prefab = p.Prefab! with
        {
            Path = key == "m14" ? "hawks_m14_container.bundle" : "hawks_m14_" + key + ".bundle",
        };
        p.CanSellOnRagfair = key is not ("m14" or "chassis");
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
        var gun = Clone(
            "m14",
            M1,
            "M14",
            (
                "M14 7.62x51 rifle",
                "The M14 entered US service in the late 1950s. Its gas-operated action and rotating bolt trace their lineage to the M1 Garand. The selector lets the shooter switch between semi-automatic and fully automatic fire."
            ),
            (
                "M14 7.62x51 步枪",
                "M14 于 20 世纪 50 年代末在美军服役，沿用了 M1 加兰德的导气式工作原理和回转闭锁结构。快慢机可在半自动和全自动射击之间切换。"
            ),
            (
                "M14 7.62x51 ライフル",
                "1950年代末に米軍が採用した小銃。M1ガーランドの流れをくむガス作動方式と回転式ボルトを備える。セレクターでセミオートとフルオートを切り替えられる。"
            )
        );
        // Reduce view kick only. Preserve the physical recoil and snap.
        Props(M1).RecoilCamera = 0.04;
        var spear = Props("65290f395ae2ae97b80fdf2d");
        gun.RecoilCamera = spear.RecoilCamera;
        gun.CameraSnap = spear.CameraSnap;
        gun.CameraToWeaponAngleSpeedRange = spear.CameraToWeaponAngleSpeedRange;
        gun.CameraToWeaponAngleStep = spear.CameraToWeaponAngleStep;
        gun.MountCameraSnapMultiplier = spear.MountCameraSnapMultiplier;
        var cameraTracks = spear.WeaponRecoilSettings!.Values!.Where(v =>
            v.Target == "CameraRotation"
        );
        gun.WeaponRecoilSettings = gun.WeaponRecoilSettings! with
        {
            Values = gun
                .WeaponRecoilSettings.Values!.Where(v => v.Target != "CameraRotation")
                .Concat(cameraTracks)
                .ToList(),
        };
        gun.WeapFireType = ["single", "fullauto"];
        gun.Slots = [.. Props(M1).Slots!.Select(s => Port("m14", M1, s.Name!))];
        var group = globals.Configuration.Mastering.Single(g => g.Templates.Contains((MongoId)M1));
        group.Templates = [.. group.Templates.Append(Id("m14")).Distinct()];
        var chassis = Clone(
            "chassis",
            Sage,
            "M14 M-LOK",
            ("M14 M-LOK chassis", "A replacement chassis with a ventilated M-LOK forend."),
            ("M14 M-LOK 底盘", "带有 M-LOK 开孔和散热槽的一体式底盘。"),
            ("M14 M-LOK シャーシ", "放熱用の開口部とM-LOKスロットを備えたシャーシ。")
        );
        var bottom = Port("chassis", Trs, "mod_mount_002");
        foreach (var filter in bottom.Properties!.Filters!)
            filter.Filter = ["5b7be47f5acfc400170e2dd2", "669a6a4a525be1d2d004b8eb"];
        chassis.Slots =
        [
            Port("chassis", Sage, "mod_stock"),
            Port("chassis", Trs, "mod_mount_000"),
            Port("chassis", Trs, "mod_mount_001"),
            bottom,
        ];
        chassis.ConflictingItems = ["5addbfef5acfc400185c2857"];
        Extend(M1, "mod_stock", "chassis");
        Extend(Id("m14"), "mod_stock", "chassis");
        const string arms = "5addbfe15acfc4001a5fc58b",
            longRail = "5addbfef5acfc400185c2857";
        var bridge = Clone(
            "bridge",
            arms,
            "#18 Ext.",
            (
                "M14 extended low-profile scope mount",
                "An extended steel scope mount with a low sight line. Five additional rail slots provide more room to adjust eye relief."
            ),
            (
                "M14 加长型低位镜桥",
                "这款钢制镜桥采用低位设计。前端增加了五道导轨槽，为调整出瞳距离留出更多空间。"
            ),
            (
                "M14 延長型ロープロファイルマウント",
                "照準線を低く保つスチール製マウント。前方にレールを5スロット延長し、アイレリーフの調整幅を広げている。"
            )
        );
        bridge.Weight = .26;
        bridge.Ergonomics = -2;
        var optic = Port("bridge", arms, "mod_scope");
        var extended = Port("bridge", longRail, "mod_scope");
        foreach (var f in optic.Properties!.Filters!)
            f.Filter =
            [
                .. f.Filter!.Concat(extended.Properties!.Filters!.SelectMany(x => x.Filter!))
                    .Distinct(),
            ];
        bridge.Slots = [optic];
        Extend(M1, "mod_mount", "bridge");
        Extend(Id("m14"), "mod_mount", "bridge");
        DefaultBuild(
            "M14",
            (Id("m14"), -1, null),
            ("5aaf8a0be5b5b00015693243", 0, "mod_magazine"),
            (Id("chassis"), 0, "mod_stock"),
            ("5addc7ac5acfc400194dbd90", 2, "mod_stock"),
            ("5addc7db5acfc4001669f279", 3, "mod_pistol_grip"),
            ("5aaf9d53e5b5b00015042a52", 0, "mod_barrel"),
            ("5aafa1c2e5b5b00015042a56", 5, "mod_muzzle"),
            ("5aafa49ae5b5b00015042a58", 6, "mod_sight_front"),
            ("5abcbb20d8ce87001773e258", 0, "mod_sight_rear")
        );

        return Task.CompletedTask;
    }

    void DefaultBuild(string key, params (MongoId tpl, int parent, string? slot)[] parts)
    {
        var preset = Id("preset/" + key);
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
            Name = key,
            Parent = build[0].Id,
            Encyclopedia = Id("m14"),
            ChangeWeaponName = false,
            Items = build,
        };
    }
}
