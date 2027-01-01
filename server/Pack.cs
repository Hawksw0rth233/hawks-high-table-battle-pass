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
public sealed partial class JohnWick(
    SPTarkov.Server.Core.Utils.JsonUtil jsonUtil,
    CustomItemService customItems,
    TemplateTable templates,
    GlobalTable globals,
    LocaleTable locales,
    BotTable deltaBots
) : IOnLoad
{
    // Keep the original template and preset IDs in existing saves.
    internal static MongoId Id(string key) =>
        Convert.ToHexStringLower(
            SHA256
                .HashData(Encoding.UTF8.GetBytes("team.aminus.john-wick-pack/" + key))
                .AsSpan(0, 12)
        );

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        {
            var build = new List<Item>();
            Register(
                "k_main",
                "5f36a0e5fbf956000b716b65",
                "Kimber Custom TLE/RL II .45 ACP pistol",
                "Kimber TLE/RL II",
                "A full-size, single-action .45 ACP pistol built by Kimber on the 1911 platform. The TLE/RL II features a checkered front strap and a railed steel frame.",
                21000
            );
            Add(build, "k_main", null, null, Id("k_main"));
            Register(
                "k_barrel",
                "5f3e7801153b8571434a924c",
                "Kimber TLE/RL II barrel",
                "TLE Bbl",
                "A barrel for the Kimber TLE/RL II.",
                12500
            );
            Add(build, "k_barrel", "k_main", "mod_barrel", Id("k_barrel"));
            Register(
                "k_pistol_grip",
                "5f3e778efcd9b651187d7201",
                "Kimber TLE/RL II grip panels (Wood)",
                "TLE Grip",
                "A grip for the Kimber TLE/RL II.",
                3900
            );
            Add(build, "k_pistol_grip", "k_main", "mod_pistol_grip", Id("k_pistol_grip"));
            Register(
                "k_reciever",
                "5f3e7823ddc4f03b010e2045",
                "Kimber TLE/RL II slide",
                "TLE Sld",
                "A slide for the Kimber TLE/RL II.",
                14500
            );
            Add(build, "k_reciever", "k_main", "mod_reciever", Id("k_reciever"));
            Register(
                "k_sight_rear",
                "5f3e7897ddc4f03b010e204a",
                "Kimber TLE/RL II rear sight",
                "TLE RS",
                "A rear sight for the Kimber TLE/RL II.",
                2400
            );
            Add(build, "k_sight_rear", "k_reciever", "mod_sight_rear", Id("k_sight_rear"));
            Register(
                "k_sight_front",
                "5f3e78a7fbf956000b716b8e",
                "Kimber TLE/RL II front sight",
                "TLE FS",
                "A front sight for the Kimber TLE/RL II.",
                1800
            );
            Add(build, "k_sight_front", "k_reciever", "mod_sight_front", Id("k_sight_front"));
            Register(
                "k_magazine",
                "5f3e77b26cda304dcc634057",
                "Kimber TLE/RL II 8-round magazine",
                "TLE 8",
                "A 8-round magazine for the Kimber TLE/RL II.",
                4200
            );
            Add(build, "k_magazine", "k_main", "mod_magazine", ColtMag);
            Register(
                "k_trigger",
                "5f3e772a670e2a7b01739a52",
                "Kimber TLE/RL II trigger",
                "TLE Trig",
                "A trigger for the Kimber TLE/RL II.",
                3600
            );
            Add(build, "k_trigger", "k_main", "mod_trigger", Id("k_trigger"));
            Register(
                "k_hammer",
                "5f3e76d86cda304dcc634054",
                "Kimber TLE/RL II hammer",
                "TLE Hmr",
                "A hammer for the Kimber TLE/RL II.",
                3200
            );
            Add(build, "k_hammer", "k_main", "mod_hammer", Id("k_hammer"));
            Register(
                "k_catch",
                "5f3e777688ca2d00ad199d25",
                "Kimber TLE/RL II slide stop",
                "TLE Stop",
                "A slide stop for the Kimber TLE/RL II.",
                2000
            );
            Add(build, "k_catch", "k_main", "mod_catch", Id("k_catch"));
            PresetFor("k_main", "Kimber TLE/RL II", build);
        }
        {
            var build = new List<Item>();
            Register(
                "c_main",
                "5f36a0e5fbf956000b716b65",
                "STI 2011 TTI Combat Master 9x19 pistol",
                "Combat Master",
                "A double-stack 9x19 competition pistol developed by STI and Taran Tactical Innovations. The Combat Master combines a single-action mechanism with a modular frame.",
                38000
            );
            Add(build, "c_main", null, null, Id("c_main"));
            Register(
                "c_barrel",
                "5f3e7801153b8571434a924c",
                "Combat Master barrel",
                "CM Bbl",
                "A barrel for the Combat Master.",
                20500
            );
            Add(build, "c_barrel", "c_main", "mod_barrel", Id("c_barrel"));
            Register(
                "c_pistol_grip",
                "5f3e778efcd9b651187d7201",
                "Combat Master grip",
                "CM Grip",
                "A grip for the Combat Master.",
                8600
            );
            Add(build, "c_pistol_grip", "c_main", "mod_pistol_grip", Id("c_pistol_grip"));
            Register(
                "c_reciever",
                "5f3e7823ddc4f03b010e2045",
                "Combat Master slide",
                "CM Sld",
                "A slide for the Combat Master.",
                26200
            );
            Add(build, "c_reciever", "c_main", "mod_reciever", Id("c_reciever"));
            Register(
                "c_sight_rear",
                "5f3e7897ddc4f03b010e204a",
                "Combat Master rear sight",
                "CM RS",
                "A rear sight for the Combat Master.",
                4100
            );
            Add(build, "c_sight_rear", "c_reciever", "mod_sight_rear", Id("c_sight_rear"));
            Register(
                "c_sight_front",
                "5f3e78a7fbf956000b716b8e",
                "Combat Master front sight",
                "CM FS",
                "A front sight for the Combat Master.",
                3600
            );
            Add(build, "c_sight_front", "c_reciever", "mod_sight_front", Id("c_sight_front"));
            Register(
                "c_magazine",
                "5f3e77b26cda304dcc634057",
                "Combat Master 20-round magazine",
                "TTI CM 20",
                "A 20-round magazine for the Combat Master.",
                7500
            );
            Add(build, "c_magazine", "c_main", "mod_magazine", Id("c_magazine"));
            Register(
                "c_trigger",
                "5f3e772a670e2a7b01739a52",
                "Combat Master trigger",
                "CM Trig",
                "A trigger for the Combat Master.",
                6200
            );
            Add(build, "c_trigger", "c_main", "mod_trigger", Id("c_trigger"));
            Register(
                "c_hammer",
                "5f3e76d86cda304dcc634054",
                "Combat Master hammer",
                "CM Hmr",
                "A hammer for the Combat Master.",
                5400
            );
            Add(build, "c_hammer", "c_main", "mod_hammer", Id("c_hammer"));
            Register(
                "c_catch",
                "5f3e777688ca2d00ad199d25",
                "Combat Master slide stop",
                "CM Stop",
                "A slide stop for the Combat Master.",
                3200
            );
            Add(build, "c_catch", "c_main", "mod_catch", Id("c_catch"));
            PresetFor("c_main", "Combat Master", build);
        }
        {
            var build = new List<Item>();
            Register(
                "v_main",
                "5f36a0e5fbf956000b716b65",
                "TTI Pit Viper 9x19 pistol",
                "Pit Viper",
                "A double-stack 9x19 competition pistol developed by Taran Tactical Innovations. The Pit Viper combines a single-action mechanism with a full-length dust cover.",
                44000
            );
            Add(build, "v_main", null, null, Id("v_main"));
            Register(
                "v_barrel",
                "5f3e7801153b8571434a924c",
                "Pit Viper barrel",
                "PV Bbl",
                "A barrel for the Pit Viper.",
                20500
            );
            Add(build, "v_barrel", "v_main", "mod_barrel", Id("v_barrel"));
            Register(
                "v_pistol_grip",
                "5f3e778efcd9b651187d7201",
                "Pit Viper grip",
                "PV Grip",
                "A grip for the Pit Viper.",
                8600
            );
            Add(build, "v_pistol_grip", "v_main", "mod_pistol_grip", Id("v_pistol_grip"));
            Register(
                "v_reciever",
                "5f3e7823ddc4f03b010e2045",
                "Pit Viper slide",
                "PV Sld",
                "A slide for the Pit Viper.",
                26200
            );
            Add(build, "v_reciever", "v_main", "mod_reciever", Id("v_reciever"));
            Add(build, "v_sight_rear", "v_reciever", "mod_sight_rear", Id("c_sight_rear"));
            Register(
                "v_sight_front",
                "5f3e78a7fbf956000b716b8e",
                "Pit Viper front sight",
                "PV FS",
                "A front sight for the Pit Viper.",
                3600
            );
            Add(build, "v_sight_front", "v_reciever", "mod_sight_front", Id("v_sight_front"));
            Add(build, "v_magazine", "v_main", "mod_magazine", Id("c_magazine"));
            Register(
                "v_trigger",
                "5f3e772a670e2a7b01739a52",
                "Pit Viper trigger (Silver)",
                "PV Trig",
                "A trigger for the Pit Viper.",
                6200
            );
            Add(build, "v_trigger", "v_main", "mod_trigger", Id("v_trigger"));
            Register(
                "v_hammer",
                "5f3e76d86cda304dcc634054",
                "Pit Viper hammer (Bronze)",
                "PV Hmr",
                "A hammer for the Pit Viper.",
                5400
            );
            Add(build, "v_hammer", "v_main", "mod_hammer", Id("v_hammer"));
            Add(build, "v_catch", "v_main", "mod_catch", Id("c_catch"));
            PresetFor("v_main", "Pit Viper", build);
        }
        {
            var build = new List<Item>();
            Register(
                "d_main",
                "5f36a0e5fbf956000b716b65",
                "TTI Sand Viper 9x19 pistol",
                "Sand Viper",
                "A bronze-finished, double-stack 9x19 competition pistol developed by Taran Tactical Innovations.",
                44000
            );
            Register(
                "d_barrel",
                "5f3e7801153b8571434a924c",
                "Viper barrel (Black)",
                "Viper black",
                "A black-finished 9x19 barrel for the Viper series.",
                20500
            );
            Register(
                "d_pistol_grip",
                "5f3e778efcd9b651187d7201",
                "Sand Viper grip",
                "SV Grip",
                "A textured competition grip with a flared bronze magazine well.",
                8600
            );
            Register(
                "d_optic_slide",
                "5f3e7823ddc4f03b010e2045",
                "Sand Viper optics-ready slide",
                "SV OR slide",
                "A bronze competition slide with a recessed mounting surface.",
                29500
            );
            Register(
                "d_magazine",
                "5f3e77b26cda304dcc634057",
                "Sand Viper 20-round magazine",
                "TTI SV 20",
                "A double-stack 20-round 9x19 magazine with a bronze base pad.",
                7500
            );
            Add(build, "d_main", null, null, Id("d_main"));
            Add(build, "d_barrel", "d_main", "mod_barrel", Id("d_barrel"));
            Add(build, "d_pistol_grip", "d_main", "mod_pistol_grip", Id("d_pistol_grip"));
            Add(build, "d_optic_slide", "d_main", "mod_reciever", Id("d_optic_slide"));
            Add(build, "d_magazine", "d_main", "mod_magazine", Id("d_magazine"));
            Add(build, "d_trigger", "d_main", "mod_trigger", Id("c_trigger"));
            Add(build, "d_hammer", "d_main", "mod_hammer", Id("c_hammer"));
            Add(build, "d_catch", "d_main", "mod_catch", Id("c_catch"));
            PresetFor("d_main", "Sand Viper", build);
        }
        Register(
            "c_adapter",
            "5926e16e86f7742f5a0f7ecb",
            "Combat Master 9x19 muzzle adapter",
            "CM adapter",
            "A compact threaded steel adapter for the Combat Master.",
            4800
        );
        Register(
            "c_optic_slide",
            "5f3e7823ddc4f03b010e2045",
            "Combat Master optics-ready slide",
            "CM OR slide",
            "A competition slide with a recessed mounting surface and a continuous front profile.",
            29500
        );
        Register(
            "v_optic_slide",
            "5f3e7823ddc4f03b010e2045",
            "Pit Viper optics-ready slide",
            "PV OR slide",
            "A competition slide with a recessed mounting surface and a continuous front profile.",
            29500
        );
        Register(
            "c_rmr",
            "5d7b6bafa4b93652786f4c76",
            "TTI 2011 dovetail reflex sight mount",
            "2011 RMR",
            "A low-profile machined optics plate for the 2011 platform.",
            6800
        );
        {
            var build = new List<Item>();
            Register(
                "l_main",
                "5f36a0e5fbf956000b716b65",
                "Kimber Custom TLE/RL II .45 ACP pistol (LAPD)",
                "Kimber TLE/RL II LAPD",
                "A full-size, single-action .45 ACP pistol built by Kimber on the 1911 platform. The TLE/RL II features a checkered front strap and a railed steel frame.",
                23600
            );
            Add(build, "l_main", null, null, Id("l_main"));
            Add(build, "l_barrel", "l_main", "mod_barrel", Id("k_barrel"));
            Register(
                "l_pistol_grip",
                "5f3e778efcd9b651187d7201",
                "Kimber TLE/RL II grip panels (Black, dark screws)",
                "LAPD Grip",
                "A grip for the Kimber TLE/RL II LAPD.",
                4200
            );
            Add(build, "l_pistol_grip", "l_main", "mod_pistol_grip", Id("l_pistol_grip"));
            Register(
                "l_reciever",
                "5f3e7823ddc4f03b010e2045",
                "Kimber TLE/RL II LAPD slide",
                "LAPD Sld",
                "A slide for the Kimber TLE/RL II LAPD.",
                15800
            );
            Add(build, "l_reciever", "l_main", "mod_reciever", Id("l_reciever"));
            Add(build, "l_sight_rear", "l_reciever", "mod_sight_rear", Id("k_sight_rear"));
            Add(build, "l_sight_front", "l_reciever", "mod_sight_front", Id("k_sight_front"));
            Add(build, "l_magazine", "l_main", "mod_magazine", ColtMag);
            Add(build, "l_trigger", "l_main", "mod_trigger", Id("k_trigger"));
            Register(
                "l_hammer",
                "5f3e76d86cda304dcc634054",
                "Kimber TLE/RL II LAPD hammer",
                "LAPD Hmr",
                "A hammer for the Kimber TLE/RL II LAPD.",
                3700
            );
            Add(build, "l_hammer", "l_main", "mod_hammer", Id("l_hammer"));
            Register(
                "l_catch",
                "5f3e777688ca2d00ad199d25",
                "Kimber TLE/RL II LAPD slide stop",
                "LAPD Stop",
                "A slide stop for the Kimber TLE/RL II LAPD.",
                2200
            );
            Add(build, "l_catch", "l_main", "mod_catch", Id("l_catch"));
            PresetFor("l_main", "Kimber TLE/RL II LAPD", build);
        }
        {
            var build = new List<Item>();
            Register(
                "s_main",
                "5f36a0e5fbf956000b716b65",
                "Kimber Custom TLE/RL II .45 ACP pistol (Stainless)",
                "Kimber TLE/RL II Stainless",
                "A full-size, single-action .45 ACP pistol built by Kimber on the 1911 platform. The TLE/RL II features a checkered front strap and a railed steel frame.",
                25500
            );
            Add(build, "s_main", null, null, Id("s_main"));
            Add(build, "s_barrel", "s_main", "mod_barrel", Id("k_barrel"));
            Register(
                "s_pistol_grip",
                "5f3e778efcd9b651187d7201",
                "Kimber TLE/RL II grip panels (Black, stainless screws)",
                "TLE SS Grip",
                "A grip for the Kimber TLE/RL II Stainless.",
                4500
            );
            Add(build, "s_pistol_grip", "s_main", "mod_pistol_grip", Id("s_pistol_grip"));
            Register(
                "s_reciever",
                "5f3e7823ddc4f03b010e2045",
                "Kimber TLE/RL II Stainless slide",
                "TLE SS Sld",
                "A slide for the Kimber TLE/RL II Stainless.",
                16900
            );
            Add(build, "s_reciever", "s_main", "mod_reciever", Id("s_reciever"));
            Register(
                "s_sight_rear",
                "5f3e7897ddc4f03b010e204a",
                "Kimber TLE/RL II Stainless rear sight",
                "TLE SS RS",
                "A rear sight for the Kimber TLE/RL II Stainless.",
                2600
            );
            Add(build, "s_sight_rear", "s_reciever", "mod_sight_rear", Id("s_sight_rear"));
            Add(build, "s_sight_front", "s_reciever", "mod_sight_front", Id("k_sight_front"));
            Register(
                "s_magazine",
                "5f3e77b26cda304dcc634057",
                "Kimber TLE/RL II Stainless 8-round magazine",
                "TLE SS 8",
                "A 8-round magazine for the Kimber TLE/RL II Stainless.",
                4700
            );
            Add(build, "s_magazine", "s_main", "mod_magazine", ColtMag);
            Add(build, "s_trigger", "s_main", "mod_trigger", Id("k_trigger"));
            Add(build, "s_hammer", "s_main", "mod_hammer", Id("l_hammer"));
            Register(
                "s_catch",
                "5f3e777688ca2d00ad199d25",
                "Kimber TLE/RL II Stainless slide stop",
                "TLE SS Stop",
                "A slide stop for the Kimber TLE/RL II Stainless.",
                2400
            );
            Add(build, "s_catch", "s_main", "mod_catch", Id("s_catch"));
            PresetFor("s_main", "Kimber TLE/RL II Stainless", build);
        }

        foreach (var key in new[] { "5e81c3cbac2bb513793cdc75", "5f36a0e5fbf956000b716b65" })
        {
            var p = templates.Items[key].Properties!;
            p.Slots = p.Slots!.Select(s =>
                    s.Name is not null && Shared.TryGetValue(s.Name, out var extra)
                        ? s with
                        {
                            Properties = s.Properties! with
                            {
                                Filters = s
                                    .Properties.Filters!.Select(f =>
                                        f with
                                        {
                                            Filter = [.. f.Filter!.Concat(extra).Distinct()],
                                        }
                                    )
                                    .ToList(),
                            },
                        }
                        : s
                )
                .ToList();
        }
        RegisterCoin(
            "continental",
            "5d235b4d86f7742e017bc88a",
            35000,
            10,
            0.032,
            "Continental gold coin",
            "Continental",
            "A gold coin accepted throughout the Continental network. Its value lies in the services and obligations it represents.",
            "大陆酒店金币",
            "大陆币",
            "大陆酒店体系内通用的金币。它的价值在于持有者凭此可以换取的服务与承诺。"
        );
        RegisterCoin(
            "adjudicator",
            "5bc9bdb8d4351e003562b8a1",
            125000,
            1,
            0.024,
            "High Table Adjudicator medallion",
            "Adjudicator",
            "A dark metal medallion bearing the seal of the Adjudicator. It identifies its bearer as an agent of the High Table.",
            "高桌执行官硬币",
            "执行官币",
            "铸有执行官徽记的深色金属硬币，代表持有者受高桌委派的身份。"
        );
        RegisterCoin(
            "blood_oath",
            "5bc9bdb8d4351e003562b8a1",
            2987450,
            1,
            0.16,
            "Blood Oath Marker",
            "Marker",
            "An ornate medallion bearing a gilded skull. A thumbprint in blood seals a debt that must be honored when the holder calls it in.",
            "血契徽章",
            "血契",
            "一枚饰有镀金骷髅的精雕徽章。以鲜血按下指印的人，须在持有人提出要求时履行承诺。"
        );
        RegisterValuables();
        RegisterStiletto();
        RegisterPencil();
        RegisterContender();
        RegisterMk23();
        RegisterLuger();
        RegisterDetonics();
        RegisterLongPistol(true);
        RegisterLongPistol(false);
        RegisterRifle(true);
        RegisterRifle(false);
        RegisterAbiRifle(true);
        RegisterAbiRifle(false);
        RegisterDelta();
        RegisterSuper45();
        GoldDogTag.Register(customItems, templates, locales);
        RegisterPistolMastery(globals);
        ApplyWeaponText();
        return Task.CompletedTask;
    }

    private void RegisterCoin(
        string key,
        MongoId donor,
        int price,
        int stack,
        double weight,
        string name,
        string shortName,
        string description,
        string zh,
        string shortZh,
        string descriptionZh
    )
    {
        var row = templates.Handbook.Items.Single(x => x.Id == donor);
        var result = customItems.CreateItemFromClone(
            new NewItemFromCloneDetails
            {
                ItemTplToClone = donor,
                NewId = Id(key),
                NewItemName = "hawks_jw_" + key,
                ParentId = templates.Items[donor].Parent,
                HandbookParentId = row.ParentId!,
                HandbookPriceRoubles = price,
                FleaPriceRoubles = price,
                Locales = new()
                {
                    ["en"] = new()
                    {
                        Name = name,
                        ShortName = shortName,
                        Description = description,
                    },
                    ["ch"] = new()
                    {
                        Name = zh,
                        ShortName = shortZh,
                        Description = descriptionZh,
                    },
                },
            }
        );
        if (!result.Success)
            throw new InvalidOperationException(string.Join(", ", result.Errors));
        var props = templates.Items[Id(key)].Properties!;
        props.Prefab = props.Prefab! with { Path = $"hawks_jw_{key}.bundle" };
        props.StackMaxSize = stack;
        props.StackObjectsCount = 1;
        props.Weight = weight;
        props.CanSellOnRagfair = key == "continental";
    }

    internal static void RegisterPistolMastery(GlobalTable table)
    {
        var group = table.Configuration.Mastering.First(g =>
            g.Templates.Contains((MongoId)"5e81c3cbac2bb513793cdc75")
        );
        MongoId[] pistols =
        [
            Id("k_main"),
            Id("l_main"),
            Id("s_main"),
            Id("c_main"),
            Id("v_main"),
            Id("d_main"),
        ];
        group.Templates = [.. group.Templates, .. pistols.Except(group.Templates)];
    }

    private const string ColtMag = "5e81c4ca763d9f754677befa";
    private static readonly Dictionary<string, MongoId[]> Shared = new()
    {
        ["mod_pistol_grip"] = [Id("k_pistol_grip"), Id("l_pistol_grip"), Id("s_pistol_grip")],
        ["mod_hammer"] = [Id("k_hammer"), Id("l_hammer")],
        ["mod_reciever"] = [Id("k_reciever"), Id("l_reciever"), Id("s_reciever")],
        ["mod_trigger"] = [Id("k_trigger")],
        ["mod_magazine"] = [Id("k_magazine"), Id("s_magazine")],
        ["mod_barrel"] = [Id("k_barrel")],
    };

    private static void Add(
        List<Item> build,
        string key,
        string? parent,
        string? slot,
        MongoId template
    ) =>
        build.Add(
            new Item
            {
                Id = Id("build/" + key),
                Template = template,
                ParentId = parent == null ? null : Id("build/" + parent).ToString(),
                SlotId = slot,
            }
        );

    private void PresetFor(string key, string title, List<Item> build)
    {
        var preset = Id("preset/" + key);
        globals.ItemPresets[preset] = new Preset
        {
            Id = preset,
            Type = "Preset",
            Name = title,
            Encyclopedia = Id(key),
            Parent = Id("build/" + key),
            ChangeWeaponName = false,
            Items = build,
        };
    }

    private void Register(
        string key,
        MongoId donor,
        string label,
        string shortName,
        string description,
        int price
    )
    {
        var row = templates.Handbook.Items.First(x => x.Id == donor);

        var result = customItems.CreateItemFromClone(
            new NewItemFromCloneDetails
            {
                ItemTplToClone = donor,
                NewId = Id(key),
                NewItemName = "hawks_jw_" + key,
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

        var family = key[..2];
        var direct = key is "c_optic_slide" or "v_optic_slide" or "d_optic_slide";
        var group = direct ? "reciever" : key[2..];
        var viper = family is "v_" or "d_";
        var competition = viper || family == "c_";
        // Balance the default assemblies, including the shared Colt magazine.
        var stats = group switch
        {
            // Mass in kg, ergonomics, recoil modifier, accuracy modifier.
            "adapter" => (0.019, -1, 0, 0),
            "rmr" => (0.026, -1, 0, 0),
            "main" when viper => (0.267, 84, 0, 0),
            "reciever" when viper => (0.286, 4, -2, 0),
            "barrel" when viper => (0.144, -1, -3, 0),
            "main" => competition ? (0.208, 85, 0, 0) : (0.315, 84, 0, 0),
            "barrel" => competition ? (0.161, -1, -3, 0) : (0.115, -1, -2, 0),
            "pistol_grip" => competition
                ? (0.132, 5, -2, 0)
                : (key == "k_pistol_grip" ? 0.056 : 0.061, 3, -1, 0),
            "reciever" => competition ? (0.317, 4, -2, 0) : (0.363, 3, -1, 0),
            "sight_rear" => competition ? (0.012, 0, 0, 0) : (0.009, 0, 0, 0),
            "sight_front" => competition ? (0.003, 1, 0, 0) : (0.003, 0, 0, 0),
            "magazine" => competition ? (0.116, -2, 0, 0) : (0.082, -1, 0, 0),
            "trigger" => competition ? (0.010, 3, 0, 0) : (0.012, 2, 0, 0),
            "hammer" => competition ? (0.014, 1, 0, 0) : (0.015, 1, 0, 0),
            "catch" => competition ? (0.011, 1, 0, 0) : (0.010, 1, 0, 0),
            _ => throw new InvalidOperationException(key),
        };
        props.Weight = stats.Item1;
        props.Ergonomics = stats.Item2;
        if (group != "main")
        {
            props.Recoil = stats.Item3;
            props.Accuracy = stats.Item4;
        }
        else
        {
            var recoilScale = viper ? 0.95 * 0.85 : 0.85;
            props.RecoilForceUp = competition ? 323 * recoilScale : 432;
            props.RecoilForceBack = competition ? 255 * recoilScale : 320;
        }
        if (group == "barrel")
        {
            props.CenterOfImpact = competition ? 0.21 : 0.27;
            props.Velocity = competition ? 1 : -1;
        }
        var suffix = group == "main" ? "_container" : "";
        props.Prefab = props.Prefab! with { Path = $"hawks_jw_{key}{suffix}.bundle" };
        if (group == "main")
        {
            // Register the default once. Later flea policy mods may override it.
            props.CanSellOnRagfair = false;
            props.DefMagType =
                key == "d_main" ? Id("d_magazine")
                : competition ? Id("c_magazine")
                : ColtMag;
            if (competition)
            {
                var nine = templates.Items["5cadc190ae921500103bb3b6"].Properties!;
                props.AmmoCaliber = nine.AmmoCaliber;
                props.DefAmmo = nine.DefAmmo;
                props.Chambers = nine.Chambers;
            }
            props.Chambers = props
                .Chambers?.Select(s => s with { Parent = Id(key), Id = Id(key + "/" + s.Name) })
                .ToList();
        }
        if (group == "magazine")
        {
            props.VisibleAmmoRangesString = competition ? "1-3" : "1-8";
            if (competition)
                props.Cartridges = templates
                    .Items["5cadc2e0ae9215051e1c21e7"]
                    .Properties!
                    .Cartridges;
            props.Cartridges = props
                .Cartridges!.Select(s =>
                    s with
                    {
                        Parent = Id(key),
                        Id = Id(key + "/" + s.Name),
                        MaxCount = competition ? 20 : 8,
                    }
                )
                .ToList();
        }
        var colt = group == "main" ? "5e81c3cbac2bb513793cdc75" : "5e81edc13397a21db957f6a1";
        IEnumerable<MongoId> ColtFilter(string name) =>
            templates
                .Items[colt]
                .Properties!.Slots?.FirstOrDefault(s => s.Name == name)
                ?.Properties?.Filters?.SelectMany(f => f.Filter ?? [])
            ?? [];
        var slotSource =
            direct ? templates.Items["5d7b6bafa4b93652786f4c76"].Properties!
            : key == "c_barrel" ? templates.Items["5cadc1c6ae9215000f2775a4"].Properties!
            : templates.Items[donor].Properties!;
        props.Slots = (slotSource.Slots ?? [])
            .Where(s => !direct || s.Name == "mod_scope")
            .Where(s => s.Name != "mod_muzzle" || !competition || key is "c_barrel" or "c_adapter")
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
                                    Filter = s.Name switch
                                    {
                                        "mod_muzzle" when key == "c_barrel" => [Id("c_adapter")],
                                        "mod_muzzle" when key == "c_adapter" =>
                                        [
                                            "5a32a064c4a28200741e22de",
                                            "5a33a8ebc4a282000c5a950d",
                                            "5c6165902e22160010261b28",
                                            "5c7e8fab2e22165df16b889b",
                                        ],
                                        "mod_reciever" when key == "d_main" =>
                                        [
                                            Id("d_optic_slide"),
                                        ],
                                        "mod_barrel" when viper => [Id("v_barrel"), Id("d_barrel")],
                                        "mod_pistol_grip" when viper =>
                                        [
                                            Id("v_pistol_grip"),
                                            Id("d_pistol_grip"),
                                        ],
                                        "mod_reciever" when competition =>
                                        [
                                            Id(family + "reciever"),
                                            Id(family + "optic_slide"),
                                        ],
                                        "mod_scope" when direct || key == "c_rmr" =>
                                        [
                                            .. templates
                                                .Items["5a33b2c9c4a282000c5a9511"]
                                                .Properties!.Slots!.Single(slot =>
                                                    slot.Name == "mod_scope"
                                                )
                                                .Properties!.Filters!.SelectMany(filter =>
                                                    filter.Filter!
                                                )
                                                .Distinct(),
                                        ],
                                        "mod_sight_rear" when competition =>
                                        [
                                            Id("c_sight_rear"),
                                            Id("c_rmr"),
                                        ],
                                        "mod_trigger" when competition =>
                                        [
                                            Id("c_trigger"),
                                            Id("v_trigger"),
                                        ],
                                        "mod_hammer" when competition =>
                                        [
                                            Id("c_hammer"),
                                            Id("v_hammer"),
                                        ],
                                        "mod_catch" when competition => [Id("c_catch")],
                                        "mod_magazine" when competition =>
                                        [
                                            Id("c_magazine"),
                                            Id("d_magazine"),
                                        ],
                                        "mod_mount_000" or "mod_muzzle" => [.. f.Filter!],
                                        "mod_sight_front" when !competition =>
                                        [
                                            Id("k_sight_front"),
                                        ],
                                        "mod_sight_rear" when !competition =>
                                        [
                                            Id("k_sight_rear"),
                                            Id("s_sight_rear"),
                                        ],
                                        "mod_catch" when !competition =>
                                        [
                                            .. f.Filter!.Concat(ColtFilter(s.Name!))
                                                .Concat(
                                                    new[]
                                                    {
                                                        Id("k_catch"),
                                                        Id("l_catch"),
                                                        Id("s_catch"),
                                                    }
                                                )
                                                .Distinct(),
                                        ],
                                        _ when !competition
                                                && s.Name is not null
                                                && Shared.TryGetValue(s.Name, out var extra) =>
                                        [
                                            .. f.Filter!.Concat(ColtFilter(s.Name!))
                                                .Concat(extra)
                                                .Distinct(),
                                        ],
                                        "mod_barrel"
                                        or "mod_pistol_grip"
                                        or "mod_sight_front" when competition =>
                                        [
                                            Id(family + s.Name![4..]),
                                        ],
                                        // Unknown slots belong to the donor or another mod. Keep their filters.
                                        _ => f.Filter is null ? [] : [.. f.Filter],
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
