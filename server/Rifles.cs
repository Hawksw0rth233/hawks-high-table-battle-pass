using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Mod;

namespace Hawks.HighTableBattlePass;

public sealed partial class JohnWick
{
    private void RegisterRifle(bool hk)
    {
        const string mcx = "5fbcc1d9016cce60e8341ab3",
            mdr = "5dcbd56fdbd3d91b3e5468d5";
        const string spear = "65290f395ae2ae97b80fdf2d",
            barrel = "5fbbfacda56d053a3543f799";
        const string guard = "5fbc226eca32ed67276c155d",
            grip = "5fbcbd6c187fea44d52eda14";
        const string front = "5fc0fa362770a0045c59c677",
            rear = "5fc0fa957283c4046c58147e";
        var key = hk ? "hk437" : "rm277";
        var model = hk ? "HK437" : "RM277";
        var caliber = hk ? ".300 BLK" : "6.8x51";
        var origin = hk ? mcx : mdr;
        var reference = templates.Items[hk ? mcx : spear].Properties!;
        var gun = Id(key);
        MongoId Part(string suffix) => Id(key + "_" + suffix);
        Slot Port(
            string owner,
            string donor,
            string slot,
            bool required = false,
            string? child = null
        )
        {
            var source = templates.Items[donor].Properties!.Slots!.Single(x => x.Name == slot);
            return source with
            {
                Id = Id(owner + "/" + slot),
                Parent = Id(owner),
                Required = required,
                Properties = source.Properties! with
                {
                    Filters = source
                        .Properties.Filters!.Select(f =>
                            f with
                            {
                                Filter = child == null ? [.. f.Filter!] : [Part(child)],
                            }
                        )
                        .ToList(),
                },
            };
        }
        Slot Compatible(
            string owner,
            string donor,
            string slot,
            bool required,
            params string[] options
        )
        {
            var port = Port(owner, donor, slot, required);
            foreach (var filter in port.Properties!.Filters!)
                filter.Filter = [.. filter.Filter!.Concat(options.Select(Part)).Distinct()];
            return port;
        }

        const string rail = "5dcbd6b46ec07c0c4347a564";
        const string heavyGuard = "680f47b20407db2e550c4311";
        const string spearTube = "652910565ae2ae97b80fdf35";
        const string extendedTube = "681245a31eb182c02f0d7f09";
        const string flash = "5dcbe965e4ed22586443a79d";
        const string standardMag = "55d4887d4bdc2d962f8b4570";
        const string pmGen2 = "5c6d450c2e221600114c997d";
        const string lancer = "65293c38fc460e50a509cb25";
        string[] magazines = hk ? ["mag45"] : [];
        string[] tips = hk ? ["muzzle"] : ["muzzle", "muzzle119"];
        TemplateItemProperties Create(
            string suffix,
            string donor,
            string title,
            string zh,
            string shortName,
            string description,
            string zhDescription,
            params Slot[] slots
        )
        {
            var itemKey = suffix.Length == 0 ? key : key + "_" + suffix;
            var row = templates.Handbook.Items.Single(t => t.Id == donor);
            var result = customItems.CreateItemFromClone(
                new NewItemFromCloneDetails
                {
                    ItemTplToClone = donor,
                    NewId = Id(itemKey),
                    NewItemName = "ht_" + itemKey,
                    ParentId = templates.Items[donor].Parent,
                    HandbookParentId = row.ParentId!,
                    HandbookPriceRoubles = row.Price,
                    FleaPriceRoubles = row.Price,
                    Locales = new()
                    {
                        ["en"] = new()
                        {
                            Name = title,
                            ShortName = shortName,
                            Description = description,
                        },
                        ["ch"] = new()
                        {
                            Name = zh,
                            ShortName = shortName,
                            Description = zhDescription,
                        },
                    },
                }
            );
            if (!result.Success)
                throw new InvalidOperationException(string.Join(", ", result.Errors));
            var p = templates.Items[Id(itemKey)].Properties!;
            p.Prefab = p.Prefab! with
            {
                Path = "ht_" + itemKey + (suffix.Length == 0 ? "_container" : "") + ".bundle",
            };
            p.ConflictingItems = [];
            p.Slots = slots;
            p.CanSellOnRagfair = suffix.Length != 0;
            return p;
        }

        if (hk)
        {
            Create(
                "front",
                front,
                model + " folding front sight",
                model + " 折叠准星",
                model + " FS",
                "A folding front post for the " + model + ".",
                model + " 折叠式前准星。"
            );
            Create(
                "rear",
                rear,
                model + " folding rear sight",
                model + " 折叠照门",
                model + " RS",
                "A folding aperture sight for the " + model + ".",
                model + " 折叠式觇孔照门。"
            );
        }
        void Magazine(string suffix, int capacity, string donor)
        {
            var mag = Create(
                suffix,
                donor,
                $"{model} {caliber} {capacity}-round magazine",
                $"{model} {caliber} {capacity} 发弹匣",
                $"{model} {capacity}",
                $"A detachable {capacity}-round magazine for the {model}.",
                $"{model} 使用的 {capacity} 发可拆卸式弹匣。"
            );
            var source = templates.Items[standardMag].Properties!.Cartridges!.First();
            mag.Cartridges = mag.Cartridges!.Select(c =>
                    c with
                    {
                        Id = Id(key + "_" + suffix + "/" + c.Name),
                        Parent = Part(suffix),
                        MaxCount = capacity,
                        Properties = c.Properties! with
                        {
                            Filters = source
                                .Properties!.Filters!.Select(f =>
                                    f with
                                    {
                                        Filter = [.. f.Filter!],
                                    }
                                )
                                .ToList(),
                        },
                    }
                )
                .ToList();
        }
        if (hk)
        {
            Magazine("mag45", 45, "544a37c44bdc2d25388b4567");
        }
        Create(
            "grip",
            grip,
            model + " pistol grip",
            model + " 手枪式握把",
            model + " PG",
            "The standard pistol grip for the " + model + ".",
            model + " 标准握把。"
        );
        Create(
            "grippro",
            grip,
            model + " Pro pistol grip",
            model + " Pro 握把",
            model + " Pro",
            "A contoured pistol grip for the " + model + ".",
            model + " 曲面握把。"
        );

        void Guard(string suffix, string label, string zh)
        {
            var owner = key + "_" + suffix;
            List<Slot> ports =
            [
                hk
                    ? Compatible(owner, rail, "mod_sight_front", false, "front")
                    : Port(owner, rail, "mod_sight_front"),
                hk
                    ? Port(owner, "5b7be4895acfc400170e2dd5", "mod_foregrip")
                    : Port(owner, rail, "mod_mount_000"),
                Port(owner, rail, "mod_mount_001"),
                Port(owner, rail, "mod_mount_002"),
            ];
            const string urx4 = "5df916dfbb49d91fb446d6b9";
            ports.Add(Port(owner, urx4, "mod_scope"));
            ports.Add(Port(owner, urx4, "mod_tactical"));
            if (suffix == "guardbip")
                ports.Add(Port(owner, heavyGuard, "mod_bipod", false, "bipod"));
            Create(
                suffix,
                suffix == "guardbip" ? heavyGuard : guard,
                model + " " + label,
                model + " " + zh,
                model
                    + (
                        suffix switch
                        {
                            "guardlong" => " HG-L",
                            "guardshort" => " HG-S",
                            "guardbip" => " HG-B",
                            _ => " HG",
                        }
                    ),
                $"A ventilated {label} for the {model}.",
                model + " 通风式" + zh + "。",
                ports.ToArray()
            );
        }
        Guard("guard", "handguard", "护木");
        Guard("guardlong", "extended handguard", "加长护木");
        if (hk)
        {
            Guard("guardshort", "short handguard", "短护木");
        }
        else
        {
            Guard("guardbip", "bipod handguard", "脚架型护木");
            Create(
                "bipod",
                "680f7e4aeee716732708e84e",
                "RM277 folding bipod",
                "RM277 折叠脚架",
                "RM277 bipod",
                "A folding bipod for the RM277.",
                "RM277 折叠式两脚架。"
            );
            Create(
                "muzzle119",
                flash,
                "RM277 6.8x51 wide muzzle device",
                "RM277 6.8x51 宽体枪口装置",
                "RM277 wide",
                "A wide-bodied muzzle device for the RM277.",
                "RM277 宽体枪口装置。"
            );
            foreach (
                var (part, title, cn) in new[]
                {
                    ("pad", "buttpad", "托底板"),
                    ("padshort", "short buttpad", "短托底板"),
                    ("cheek", "cheek rest", "托腮板"),
                    ("cheekalt", "compact cheek rest", "紧凑型托腮板"),
                }
            )
                Create(
                    part,
                    part.StartsWith("pad")
                        ? "58d2912286f7744e27117493"
                        : "68badc0366a72211fe004bc7",
                    "RM277 " + title,
                    "RM277 " + cn,
                    part switch
                    {
                        "pad" => "RM277 Pad",
                        "padshort" => "RM277 Pad-S",
                        "cheek" => "RM277 Cheek",
                        _ => "RM277 CR-C",
                    },
                    $"A {title} for the RM277.",
                    "RM277 " + cn + "。"
                );
        }
        Create(
            "muzzle",
            flash,
            model + " muzzle device",
            model + " 枪口装置",
            model + " MD",
            "The standard muzzle device for the " + model + ".",
            model + " 标准枪口装置。"
        );
        void Barrel(string suffix, int length)
        {
            var owner = key + "_" + suffix;
            if (hk && length == 200)
            {
                var sd = Create(
                    suffix,
                    barrel,
                    "HK437 .300 BLK 200mm integrally suppressed barrel",
                    "HK437 .300 BLK 200毫米一体消音枪管",
                    "437 200 SD",
                    "A 200mm barrel with integral sound suppression.",
                    "一体式消音枪管，长度为200毫米。"
                );
                sd.IsSilencer = true;
                sd.Loudness = 10 - 24;
                sd.ExtraSizeLeft = 1;
                sd.ExtraSizeRight = 0;
                return;
            }
            var muzzle = Compatible(
                owner,
                hk ? extendedTube : spearTube,
                "mod_muzzle",
                false,
                tips
            );
            if (hk)
                foreach (var f in muzzle.Properties!.Filters!)
                foreach (var id in new[] { barrel, "5fbbfabed5cb881a7363194e" })
                foreach (
                    var tip in Port(owner, id, "mod_muzzle").Properties!.Filters!.First().Filter!
                )
                    if (!f.Filter!.Contains(tip))
                        f.Filter.Add(tip);
            var tube = Create(
                suffix,
                hk ? barrel : spearTube,
                $"{model} {caliber} {length}mm barrel",
                $"{model} {caliber} {length} 毫米枪管",
                $"{model} {length}mm",
                $"A {length}mm barrel for the {model}.",
                $"{model} 使用的 {length} 毫米枪管。",
                muzzle
            );
            tube.ExtraSizeLeft = tube.ExtraSizeRight = 0;
        }
        Barrel("barrel", hk ? 230 : 469);
        foreach (var mm in hk ? new[] { 200, 210, 330 } : new[] { 515 })
            Barrel("barrel" + mm, mm);
        void Conflict(string a, string b)
        {
            foreach (var (x, y) in new[] { (a, b), (b, a) })
            {
                var p = templates.Items[Part(x)].Properties!;
                p.ConflictingItems = [.. p.ConflictingItems!, Part(y)];
            }
        }
        if (hk)
            Conflict("guardlong", "barrel210");
        else
        {
            Conflict("guardlong", "barrel");
            Conflict("guardlong", "muzzle119");
        }
        Slot Limited(string donor, string slot, bool required, params string[] options)
        {
            var port = Port(key, donor, slot, required);
            foreach (var f in port.Properties!.Filters!)
                f.Filter = options.Select(Part).ToHashSet();
            return port;
        }
        var magazinePort = Compatible(key, hk ? mcx : spear, "mod_magazine", false, magazines);
        var chamberAmmo = reference
            .Chambers!.SelectMany(c => c.Properties!.Filters!)
            .SelectMany(f => f.Filter!)
            .ToHashSet();
        foreach (var filter in magazinePort.Properties!.Filters!)
            filter.Filter!.RemoveWhere(id =>
                templates.Items.TryGetValue(id, out var item)
                && item.Properties?.Cartridges is { } stacks
                && !stacks.Any(c =>
                    c.Properties?.Filters?.Any(f => f.Filter?.Overlaps(chamberAmmo) == true) == true
                )
            );
        var gripPort = Compatible(
            key,
            hk ? mcx : spear,
            "mod_pistol_grip",
            true,
            "grip",
            "grippro"
        );
        if (!hk)
            foreach (var f in gripPort.Properties!.Filters!)
                if (f.Filter!.Contains("5fbcbd6c187fea44d52eda14"))
                    f.Filter.UnionWith([Id("hk437_grip"), Id("hk437_grippro")]);
        List<Slot> ports =
        [
            magazinePort,
            gripPort,
            Limited(
                mdr,
                "mod_handguard",
                true,
                "guard",
                "guardlong",
                hk ? "guardshort" : "guardbip"
            ),
            Limited(
                mdr,
                "mod_barrel",
                true,
                hk ? ["barrel", "barrel210", "barrel330", "barrel200"] : ["barrel", "barrel515"]
            ),
            Port(key, mdr, "mod_scope"),
            hk
                ? Compatible(key, mdr, "mod_sight_rear", false, "rear")
                : Port(key, mdr, "mod_sight_rear"),
        ];
        if (!hk)
        {
            ports.Add(Limited(mcx, "mod_stock", false, "pad", "padshort"));
            ports.Add(
                Limited("68badb6458dbe419740b1520", "mod_stock_000", false, "cheek", "cheekalt")
            );
        }
        if (hk)
        {
            Create(
                "stock",
                "5fbcc437d724d907e2077d5c",
                "HK437 buttstock",
                "HK437 枪托",
                "HK437 stock",
                "The standard shoulder stock for the HK437.",
                "HK437 标准枪托。"
            );
            Create(
                "charge",
                "5fbcc640016cce60e8341acc",
                "HK437 charging handle",
                "HK437 拉机柄",
                "HK437 CH",
                "A side-mounted charging handle for the HK437.",
                "HK437 侧置拉机柄。"
            );
            const string hinge = "58ac1bf086f77420ed183f9f";
            Create(
                "railadapter",
                hinge,
                "HK437 rear rail adapter",
                "HK437 尾部导轨转接座",
                "HK437 rail",
                "A receiver-mounted rear rail for the HK437.",
                "HK437 机匣尾部导轨转接座。",
                Port(key + "_railadapter", mcx, "mod_stock")
            );
            Create(
                "tubeadapter",
                hinge,
                "HK437 buffer tube adapter",
                "HK437 缓冲管转接座",
                "HK437 tube",
                "A threaded stock adapter for the HK437.",
                "HK437 螺纹枪托转接座。",
                Port(key + "_tubeadapter", hinge, "mod_stock")
            );
            ports.Add(Limited(mcx, "mod_stock", false, "stock", "railadapter", "tubeadapter"));
            ports.Add(Port(key, mcx, "mod_charge", true, "charge"));
        }
        var rifle = Create(
            "",
            origin,
            hk
                ? "Heckler & Koch HK437 .300 Blackout assault rifle"
                : "General Dynamics RM277 6.8x51 assault rifle",
            hk ? "黑克勒-科赫 HK437 .300 Blackout 突击步枪" : "通用动力 RM277 6.8×51 突击步枪",
            model,
            hk
                ? "A compact German assault rifle based on the HK433 design, chambered in .300 Blackout."
                : "An American bullpup rifle developed for the Next Generation Squad Weapon program.",
            hk
                ? "以 HK433 为基础研制的德国紧凑型突击步枪，使用 .300 Blackout 弹药。"
                : "为美国下一代班组武器项目研制的无托式步枪。",
            ports.ToArray()
        );
        rifle.Width = hk ? 3 : 5;
        rifle.Height = 1;

        TemplateItemProperties Tune(string suffix, double kg, double ergo, double recoil)
        {
            var part = templates.Items[Part(suffix)].Properties!;
            part.Weight = kg;
            part.Ergonomics = ergo;
            part.Recoil = recoil;
            return part;
        }

        // Velocity is relative to the selected cartridge.
        void Tube(
            string suffix,
            double kg,
            double ergo,
            double recoil,
            double velocity,
            double dispersion,
            double heat
        )
        {
            var tube = Tune(suffix, kg, ergo, recoil);
            tube.Velocity = velocity;
            tube.CenterOfImpact = dispersion;
            tube.HeatFactor = heat;
        }

        if (hk)
        {
            // Standard 9-inch build without sights or magazine totals 3.140 kg.
            rifle.Weight = 1.615;
            rifle.BFirerate = 850;
            rifle.Ergonomics = 36;
            rifle.RecoilForceUp = 125 - 6 / 0.66;
            rifle.RecoilForceBack = 345 - 6 / 0.66;

            Tune("front", 0.045, 0, 0);
            Tune("rear", 0.065, 0, 0);
            Tune("charge", 0.040, 0, 0);
            Tune("stock", 0.470, 16, -22);
            Tune("railadapter", 0.115, -1, 0);
            Tune("tubeadapter", 0.155, -2, 0);
            Tune("muzzle", 0.115, -2, -6).Accuracy = 1;
            Tune("grip", 0.090, 4, 0);
            Tune("grippro", 0.105, 6, 0);
            Tune("guardshort", 0.235, 15, 0);
            Tune("guard", 0.320, 13, -1);
            Tune("guardlong", 0.405, 11, -2);

            var extended = Tune("mag45", 0.245, -4, 0);
            extended.LoadUnloadModifier = 5;
            extended.CheckTimeModifier = 6;
            extended.MalfunctionChance = 0.18;

            Tube("barrel210", 0.450, -3, -4, -1.5, 0.082, 1.05);
            Tube("barrel", 0.490, -4, -5, 0, 0.074, 1.02);
            Tube("barrel330", 0.600, -9, -6.5, 4.5, 0.063, 0.98);
            // Integral SD matches the 210 mm tube + SureFire SFMB + SOCOM762-MINI2.
            // Keep the assembled stats on one item with no extra muzzle slot.
            Tube("barrel200", 1.042, -16, -13.5, -0.4, 0.082, 1.05 * 0.99 * 1.11);
            var integral = templates.Items[Part("barrel200")].Properties!;
            integral.Accuracy = 3;
            integral.DurabilityBurnModificator = 0.95 * 1.62;
        }
        else
        {
            // RM277-R: use the midpoint of the 500-600 rpm range.
            // The bullpup receiver includes the stock and recoil system.
            rifle.Weight = 2.116;
            rifle.BFirerate = 550;
            rifle.Ergonomics = 54;
            rifle.RecoilForceUp = 94 - 5 / 0.80;
            rifle.RecoilForceBack = 288 * (94 - 5 / 0.80) / 94;
            rifle.RecolDispersion = 8;
            rifle.RecoilCamera = 0.036;
            rifle.RecoilReturnSpeedHandRotation = 2.9;
            if (rifle.WeaponRecoilSettings is { Values: { } tracks } recoilSettings)
            {
                rifle.WeaponRecoilSettings = recoilSettings with
                {
                    Values = tracks
                        .Select(track =>
                            track.Target == "CameraRotation" && track.Process is { } camera
                                ? track with
                                {
                                    Process = camera with
                                    {
                                        CurveValueMultiply = 0.12,
                                        CurveAimingValueMultiply = 0.07,
                                    },
                                }
                                : track
                        )
                        .ToList(),
                };
            }
            rifle.HeatFactorByShot = 1.48;

            Tune("grip", 0.100, 4, 0);
            Tune("grippro", 0.115, 6, 0);
            Tune("guard", 0.310, 11, -1);
            Tune("guardlong", 0.425, 9, -2);
            Tune("guardbip", 0.465, 8, -2.5);
            Tune("bipod", 0.280, -3, 0);
            Tune("pad", 0.090, 1, -4);
            Tune("padshort", 0.055, 3, -2);
            Tune("cheek", 0.056, 2, -1);
            Tune("cheekalt", 0.035, 3, 0);
            Tune("muzzle", 0.220, -4, -7).Accuracy = 1;
            Tune("muzzle119", 0.335, -7, -10).Accuracy = 1;
            Tube("barrel", 0.840, -10, -7, 2, 0.041, 1.00);
            Tube("barrel515", 1.015, -14, -9, 4, 0.037, 0.94);
        }
        rifle.AmmoCaliber = reference.AmmoCaliber;
        rifle.DefAmmo = reference.DefAmmo;
        rifle.DefMagType = hk ? (MongoId)pmGen2 : (MongoId)lancer;
        rifle.Chambers = reference
            .Chambers!.Select(c => c with { Id = Id(key + "/" + c.Name), Parent = gun })
            .ToList();
        var family = globals.Configuration.Mastering.Single(x =>
            x.Templates.Contains((MongoId)origin)
        );
        if (!family.Templates.Contains(gun))
            family.Templates = [.. family.Templates, gun];
        foreach (
            var primary in templates
                .Items["55d7217a4bdc2d86028b456d"]
                .Properties!.Slots!.Where(s =>
                    s.Name is "FirstPrimaryWeapon" or "SecondPrimaryWeapon"
                )
        )
        foreach (var f in primary.Properties!.Filters!)
            if (!f.Filter!.Contains(gun))
                f.Filter.Add(gun);
        List<Item> kit = [];
        Add(kit, key, null, null, gun);
        foreach (
            var port in ports.Where(x =>
                x.Required == true || x.Name is "mod_magazine" or "mod_stock"
            )
        )
        {
            var suffix = port.Name switch
            {
                "mod_magazine" => "mag",
                "mod_pistol_grip" => "grip",
                "mod_handguard" => "guard",
                "mod_barrel" => "barrel",
                "mod_stock" => hk ? "stock" : "pad",
                "mod_charge" => "charge",
                _ => throw new InvalidOperationException(port.Name),
            };
            Add(
                kit,
                key + "_" + suffix,
                key,
                port.Name,
                port.Name == "mod_magazine"
                    ? (hk ? (MongoId)pmGen2 : (MongoId)lancer)
                    : Part(suffix)
            );
        }
        if (!hk)
            Add(kit, key + "_cheek", key, "mod_stock_000", Part("cheek"));
        Add(kit, key + "_muzzle", key + "_barrel", "mod_muzzle", Part("muzzle"));
        if (hk)
        {
            Add(kit, key + "_front", key + "_guard", "mod_sight_front", Part("front"));
            Add(kit, key + "_rear", key, "mod_sight_rear", Part("rear"));
        }
        else
        {
            Add(
                kit,
                key + "_mbus_front",
                key + "_guard",
                "mod_sight_front",
                "5c18b90d2e2216152142466b"
            );
            Add(kit, key + "_mbus_rear", key, "mod_sight_rear", "5c18b9192e2216398b5a8104");
        }
        PresetFor(key, model, kit);
        if (!hk)
            RegisterRifleInterfaces();
    }

    private void RegisterRifleInterfaces()
    {
        const string standardMag = "55d4887d4bdc2d962f8b4570";
        const string flash = "5dcbe965e4ed22586443a79d";
        const string front = "5fc0fa362770a0045c59c677",
            rear = "5fc0fa957283c4046c58147e",
            grip = "5fbcbd6c187fea44d52eda14";
        foreach (var item in templates.Items.Values)
        {
            if (
                item.Properties?.Slots == null
                || item.Properties.Prefab?.Path?.StartsWith("ht_") == true
            )
                continue;
            foreach (var slot in item.Properties.Slots)
            {
                if (slot.Properties?.Filters == null)
                    continue;
                foreach (var f in slot.Properties.Filters)
                {
                    if (f.Filter == null)
                        continue;
                    bool Accepts(string template) => f.Filter.Contains((MongoId)template);
                    void Offer(params string[] names)
                    {
                        foreach (var option in names)
                            f.Filter.Add(Id(option));
                    }
                    switch (slot.Name)
                    {
                        case "mod_magazine":
                            if (Accepts(standardMag))
                                Offer("hk437_mag45");
                            break;
                        case "mod_sight_front" when Accepts(front):
                            Offer("hk437_front");
                            break;
                        case "mod_sight_rear" when Accepts(rear):
                            Offer("hk437_rear");
                            break;
                        case "mod_pistol_grip" when Accepts(grip):
                            Offer("hk437_grip", "hk437_grippro");
                            break;
                        case "mod_muzzle":
                            if (Accepts(flash) || Accepts("5dfa3cd1b33c0951220c079b"))
                                Offer("hk437_muzzle");
                            if (Accepts(flash))
                                Offer("rm277_muzzle", "rm277_muzzle119");
                            break;
                    }
                }
            }
        }
    }
}
