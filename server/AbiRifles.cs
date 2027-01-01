using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Mod;

namespace Hawks.HighTableBattlePass;

public sealed partial class JohnWick
{
    private void RegisterAbiRifle(bool amb)
    {
        const string val = "57c44b372459772d2b39b8ce",
            m4 = "5447a9cd4bdc2dbd208b4567";
        const string upper = "55d355e64bdc2d962f8b4569",
            rail = "5dcbd6b46ec07c0c4347a564";
        const string tube = "5649be884bdc2d79388b4577",
            barrel = "55d3632e4bdc2d972f8b4569";
        const string front = "5bc09a30d4351e00367fb7c8",
            rear = "5bc09a18d4351e003562b68e";
        const string suppressor = "5cebec00d7f00c065c53522a";
        string source = amb ? val : m4,
            key = amb ? "amb17" : "banshee57";
        string model = amb ? "AMB-17" : "CMMG Banshee 5.7";
        string caliber = amb ? "9x39" : "5.7x28";
        string Key(string part) => part == "main" ? key : key + "_" + part;
        MongoId Part(string part) => Id(Key(part));
        var ammo = templates.Items[amb ? val : "5cc82d76e24e8d00134b4b83"].Properties!;
        var rounds = ammo.Chambers!.Single()
            .Properties!.Filters!.SelectMany(f => f.Filter!)
            .Distinct()
            .ToList();
        var gun = Part("main");
        Slot Port(
            string owner,
            string donor,
            string name,
            bool required = false,
            params string[] options
        )
        {
            var src = templates.Items[donor].Properties!.Slots!.Single(s => s.Name == name);
            return src with
            {
                Parent = Part(owner),
                Id = Id(Key(owner) + "/" + name),
                Required = required,
                Properties = src.Properties! with
                {
                    Filters = src
                        .Properties.Filters!.Select(f =>
                            f with
                            {
                                Filter =
                                    options.Length == 0
                                        ? [.. f.Filter!]
                                        :
                                        [
                                            .. options.Select(x =>
                                                x == suppressor ? (MongoId)x : Part(x)
                                            ),
                                        ],
                            }
                        )
                        .ToList(),
                },
            };
        }
        Slot Shared(string owner, string donor, string slot, bool required, params string[] parts)
        {
            var result = Port(owner, donor, slot, required);
            foreach (var filter in result.Properties!.Filters!)
                filter.Filter = [.. filter.Filter!.Concat(parts.Select(Part)).Distinct()];
            return result;
        }
        void OfferToCompatibleHosts(string slot, string original, params string[] parts)
        {
            var ids = parts.Select(Part).ToArray();
            foreach (var host in templates.Items.Values)
            {
                if (host.Name?.StartsWith("ht_banshee57") == true || host.Properties?.Slots == null)
                    continue;
                foreach (var port in host.Properties.Slots.Where(p => p.Name == slot))
                foreach (var filter in port.Properties?.Filters ?? [])
                    if (filter.Filter?.Contains((MongoId)original) == true)
                        filter.Filter = [.. filter.Filter.Concat(ids).Distinct()];
            }
        }
        TemplateItemProperties Create(
            string part,
            string donor,
            string en,
            string zh,
            string ja,
            params Slot[] slots
        )
        {
            var id = Part(part);
            var row = templates.Handbook.Items.Single(t => t.Id == donor);
            var isGun = part == "main";
            string prefix = amb ? "AMB " : "B57 ";
            (string En, string Zh, string Ja) label = part switch
            {
                "main" => (model, model, model),
                "mag" => ("30", "30发", "30連"),
                "charge" => ("CH", "拉机柄", "CH"),
                "stock" => ("Stock", "枪托", "ストック"),
                "barrel" => ("Bbl", "枪管", "銃身"),
                "barrelshort" => ("Bbl-S", "短管", "短銃身"),
                "barrellong" => ("Bbl-L", "长管", "長銃身"),
                "guard" => ("HG", "护木", "HG"),
                "guardshort" => ("HG-S", "短护木", "HG短"),
                "guardlong" => ("HG-L", "长护木", "HG長"),
                "muzzle" => ("SD", "消音器", "SD"),
                "adapter" => ("AK Adp", "AK转接", "AK変換"),
                "reciever" when amb => ("Cover", "机匣盖", "カバー"),
                "reciever" => ("Upper", "上机匣", "アッパー"),
                _ => throw new ArgumentOutOfRangeException(
                    nameof(part),
                    part,
                    "Missing short name"
                ),
            };
            var spec = AbiSpec(amb, part);
            var result = customItems.CreateItemFromClone(
                new NewItemFromCloneDetails
                {
                    ItemTplToClone = donor,
                    NewId = id,
                    NewItemName = "ht_" + Key(part),
                    ParentId = templates.Items[donor].Parent,
                    HandbookParentId = row.ParentId!,
                    HandbookPriceRoubles = spec.Price,
                    FleaPriceRoubles = spec.Price,
                    Locales = new()
                    {
                        ["en"] = new()
                        {
                            Name = model + " " + en,
                            ShortName = isGun ? model : prefix + label.En,
                            Description = isGun ? WeaponText(key, "en") : spec.En,
                        },
                        ["ch"] = new()
                        {
                            Name = model + " " + zh,
                            ShortName = isGun ? model : prefix + label.Zh,
                            Description = isGun ? WeaponText(key, "ch") : spec.Zh,
                        },
                        ["jp"] = new()
                        {
                            Name = model + " " + ja,
                            ShortName = isGun ? model : prefix + label.Ja,
                            Description = isGun ? WeaponText(key, "jp") : spec.Jp,
                        },
                    },
                }
            );
            if (!result.Success)
                throw new InvalidOperationException(string.Join(", ", result.Errors));
            var p = templates.Items[id].Properties!;
            p.Prefab = p.Prefab! with
            {
                Path = "ht_" + Key(part) + (isGun ? "_container" : "") + ".bundle",
            };
            p.Weight = spec.Kg;
            p.Ergonomics = spec.Ergo;
            if (!isGun)
                p.Recoil = spec.Recoil;
            p.ConflictingItems = [];
            p.CanSellOnRagfair = !isGun;
            p.Slots = slots;
            return p;
        }
        const string valMag = "65118f531b90b4fc77015083",
            coltHandle = "55d44fd14bdc2d962f8b456e";
        const string areTube = "5c793fb92e221644f31bfb64",
            sba3 = "628a85ee6b1d481ff772e9d5";
        const string raptorSd = "6895bf08e2d16810ba0bf43e";
        if (amb)
        {
            Create("charge", coltHandle, "charging handle", "拉机柄", "チャージングハンドル");
            Create("stock", "57c450252459772d28133253", "stock", "枪托", "ストック");
        }
        else
        {
            var mag = Create(
                "mag",
                "55802d5f4bdc2dac148b458e",
                caliber + " 30-round magazine",
                caliber + " 30发弹匣",
                caliber + " 30連マガジン"
            );
            mag.VisibleAmmoRangesString = "1-30";
            mag.Cartridges = mag.Cartridges!.Select(s =>
                    s with
                    {
                        Parent = Part("mag"),
                        Id = Id(key + "_mag/" + s.Name),
                        MaxCount = 30,
                        Properties = s.Properties! with
                        {
                            Filters = s
                                .Properties.Filters!.Select(f => f with { Filter = [.. rounds] })
                                .ToList(),
                        },
                    }
                )
                .ToList();
        }
        List<Slot> ports =
        [
            amb
                ? Port("main", val, "mod_magazine")
                : Port("main", m4, "mod_magazine", false, "mag"),
            Port("main", source, "mod_reciever", true, "reciever"),
            amb
                ? Port("main", source, "mod_charge", true, "charge")
                : Port("main", m4, "mod_charge", true),
        ];
        const string urx4 = "5df916dfbb49d91fb446d6b9";
        List<Slot> top =
        [
            Port("reciever", upper, "mod_scope"),
            Port("reciever", upper, "mod_sight_rear"),
        ];
        foreach (var size in amb ? new[] { "" } : new[] { "", "short", "long" })
        {
            var b = "barrel" + size;
            var h = "guard" + size;
            string en = size == "" ? "" : size + " ",
                zh = size == "" ? ""
                : size == "long" ? "长"
                : "短",
                ja = size == "" ? ""
                : size == "long" ? "ロング"
                : "ショート";
            var bp = Create(
                b,
                barrel,
                en + "barrel",
                zh + "枪管",
                ja + "バレル",
                amb ? [] : [Port(b, barrel, "mod_muzzle", false, suppressor)]
            );
            bp.ExtraSizeLeft =
                size == "long" ? 3
                : size == "short" ? 1
                : 2;
            List<Slot> mounts =
            [
                Port(h, rail, "mod_mount_000"),
                Port(h, rail, "mod_mount_001"),
                Port(h, rail, "mod_mount_002"),
            ];
            if (!amb)
            {
                mounts.Add(Port(h, rail, "mod_sight_front"));
                if (size == "long")
                    mounts.Add(Port(h, urx4, "mod_scope"));
                if (size != "short")
                {
                    // Single M-LOK opening on the standard guard, multiple on the long one.
                    var railSlot = Port(h, rail, "mod_mount_001") with
                    {
                        Name = "mod_mount_003",
                        Id = Id(Key(h) + "/mod_mount_003"),
                    };
                    MongoId segment =
                        size == "long" ? "5b7be47f5acfc400170e2dd2" : "669a6a4a525be1d2d004b8eb";
                    foreach (var filter in railSlot.Properties!.Filters!)
                        filter.Filter = [segment];
                    mounts.Add(railSlot);
                }
                else
                    mounts.Add(
                        Port(h, "5d123102d7ad1a004e475fe5", "mod_tactical_000") with
                        {
                            Name = "mod_tactical",
                            Id = Id(Key(h) + "/mod_tactical"),
                        }
                    );
            }
            Create(h, rail, en + "handguard", zh + "护木", ja + "ハンドガード", mounts.ToArray());
        }
        if (amb)
        {
            top.Add(Port("reciever", rail, "mod_sight_front"));
            top.Add(Port("reciever", urx4, "mod_tactical"));
            top.Add(Port("reciever", "680f47b20407db2e550c4311", "mod_mount_003"));
            Create("muzzle", "57c44dd02459772d2e0ae249", "suppressor", "消音器", "サプレッサー");
            Create(
                "adapter",
                tube,
                "AK stock adapter",
                "AK 枪托转接座",
                "AK ストックアダプター",
                Port("adapter", "5ac4cd105acfc40016339859", "mod_stock")
            );
            ports.AddRange([
                Port("main", val, "mod_stock", false, "stock", "adapter"),
                Port("main", upper, "mod_barrel", true, "barrel"),
                Port("main", val, "mod_muzzle", true, "muzzle"),
                Port("main", val, "mod_handguard", true, "guard"),
            ]);
        }
        else
        {
            top.Add(
                Shared("reciever", upper, "mod_handguard", true, "guard", "guardshort", "guardlong")
            );
            top.Add(
                Port("reciever", upper, "mod_barrel", true, "barrel", "barrelshort", "barrellong")
            );
            ports.AddRange([
                Port("main", m4, "mod_pistol_grip", true),
                Port("main", m4, "mod_stock", true),
            ]);
            OfferToCompatibleHosts(
                "mod_handguard",
                "5ae30db85acfc408fb139a05",
                "guard",
                "guardshort",
                "guardlong"
            );
            // Native AR conflicts from both sides. Shorter Banshee barrels use the compact subsets.
            void Exclude(MongoId item, params MongoId[] peers)
            {
                foreach (var peer in peers)
                {
                    if (!templates.Items.TryGetValue(peer, out var other))
                        continue;
                    var a = templates.Items[item].Properties!;
                    var b = other.Properties!;
                    a.ConflictingItems = [.. (a.ConflictingItems ?? []).Append(peer).Distinct()];
                    b.ConflictingItems = [.. (b.ConflictingItems ?? []).Append(item).Distinct()];
                }
            }
            Exclude(Part("guardlong"), Part("barrel"), Part("barrelshort"));
            Exclude(Part("guard"), Part("barrelshort"));
            Exclude(
                Part("barrelshort"),
                "5c0e2f5cd174af02a012cfc9",
                "619b5db699fb192e7430664f",
                "5b2cfa535acfc432ff4db7a0",
                "5ae30db85acfc408fb139a05",
                "5c9a25172e2216000f20314e",
                "55f84c3c4bdc2d5f408b4576",
                "588b56d02459771481110ae2",
                "5c9a26332e2216001219ea70",
                "5ea16ada09aa976f2e7a51be",
                "5ea16acdfadf1d18c87b0784",
                "55d459824bdc2d892f8b4573",
                "5d122e7bd7ad1a07102d6d7f",
                "5d123102d7ad1a004e475fe5",
                "5d4405f0a4b9361e6a4e6bd9",
                "5c78f2792e221600106f4683",
                "5c78f26f2e221601da3581d1",
                "5c78f2492e221600114c9f04",
                "5c78f2612e221600114c9f0d",
                "6034e3e20ddce744014cb878",
                "6034e3d953a60014f970617b",
                "6034e3cb0ddce744014cb870",
                "5c6d5d8b2e221644fc630b39",
                "5d00e0cbd7ad1a6c6566a42d",
                "5d00f63bd7ad1a59283b1c1e",
                "6087e0336d0bd7580617bb7a",
                "595cfa8b86f77427437e845b",
                "595cf16b86f77427440c32e2",
                "63888bbd28e5cc32cc09d2b6",
                "640b20359ab20e15ee445fa9",
                "647de824196bf69818044c93",
                "6895bd19d55f0ebf6a0c0306",
                "68a63cdac92ee33ffa01bf5f",
                "68a63cc0c92ee33ffa01bf5c",
                "68a63cb3e1fb670852024664",
                "68a63ccc8a85019a82087956",
                "68caac360bfe742288085e16",
                "68caac28f42a4476cf0be2ac",
                "68cc2ae66e59cb54f4054f47",
                "68c1707983e2d814b0093f7e",
                "68c170e383e2d814b0093f87",
                "6a147ad5eff5b3bf690c2c0d",
                "6a1567ce0cce01965f0bee01",
                "6a156a75cbb8d0c82606c525",
                "6a156a9407619a15b1023be7",
                "6a6759a5ca1e7d40a007a56f",
                "68a5dc4eed35a7eac1048ff6",
                "68a6f3b27279296357007cd7",
                "68a6fbb07279296357007ce2",
                "68a6fbfdd31595bb360c73bd"
            );
            Exclude(
                Part("barrel"),
                "5c0e2f5cd174af02a012cfc9",
                "619b5db699fb192e7430664f",
                "5b2cfa535acfc432ff4db7a0",
                "5c9a25172e2216000f20314e",
                "55f84c3c4bdc2d5f408b4576",
                "588b56d02459771481110ae2",
                "5c9a26332e2216001219ea70",
                "5ea16ada09aa976f2e7a51be",
                "5ea16acdfadf1d18c87b0784",
                "5d122e7bd7ad1a07102d6d7f",
                "5d4405f0a4b9361e6a4e6bd9",
                "5c78f26f2e221601da3581d1",
                "5c78f2492e221600114c9f04",
                "5c78f2612e221600114c9f0d",
                "6034e3e20ddce744014cb878",
                "6034e3d953a60014f970617b",
                "6034e3cb0ddce744014cb870",
                "5c6d5d8b2e221644fc630b39",
                "6087e0336d0bd7580617bb7a",
                "595cfa8b86f77427437e845b",
                "595cf16b86f77427440c32e2",
                "63888bbd28e5cc32cc09d2b6",
                "640b20359ab20e15ee445fa9",
                "6895bd19d55f0ebf6a0c0306",
                "68a63cdac92ee33ffa01bf5f",
                "68a63cc0c92ee33ffa01bf5c",
                "68a63cb3e1fb670852024664",
                "68caac360bfe742288085e16",
                "68caac28f42a4476cf0be2ac",
                "68cc2ae66e59cb54f4054f47",
                "68c1707983e2d814b0093f7e",
                "68c170e383e2d814b0093f87",
                "6a147ad5eff5b3bf690c2c0d",
                "6a1567ce0cce01965f0bee01",
                "6a156a75cbb8d0c82606c525",
                "6a156a9407619a15b1023be7",
                "6a6759a5ca1e7d40a007a56f",
                "68a5dc4eed35a7eac1048ff6",
                "68a6f3b27279296357007cd7",
                "68a6fbb07279296357007ce2",
                "68a6fbfdd31595bb360c73bd"
            );
            Exclude(
                Part("barrellong"),
                "5ae30db85acfc408fb139a05",
                "55d459824bdc2d892f8b4573",
                "5d4405f0a4b9361e6a4e6bd9",
                "5c78f2792e221600106f4683",
                "5c78f2612e221600114c9f0d",
                "5d00e0cbd7ad1a6c6566a42d",
                "5d00f63bd7ad1a59283b1c1e",
                "63f4ba71f31d4a33b87bd046",
                "647de824196bf69818044c93",
                "68a63cdac92ee33ffa01bf5f",
                "68a63cc0c92ee33ffa01bf5c",
                "68a63cb3e1fb670852024664",
                "68a63ccc8a85019a82087956",
                "68a5dc4eed35a7eac1048ff6",
                "68a6fbfdd31595bb360c73bd"
            );
            Exclude(Part("guardlong"), "55d35ee94bdc2d61338b4568", "68a86bd51d1284a8e20e39d5");
        }
        var receiver = Create(
            "reciever",
            upper,
            amb ? "receiver cover" : "upper receiver",
            amb ? "机匣盖" : "上机匣",
            amb ? "レシーバーカバー" : "アッパーレシーバー",
            top.ToArray()
        );
        // The integral grip occupies the same non-stacking row as a VAL magazine.
        if (amb)
        {
            receiver.ExtraSizeDown = 1;
            receiver.ExtraSizeForceAdd = false;
        }
        var rifle = Create(
            "main",
            source,
            caliber + " rifle",
            caliber + " 步枪",
            caliber + " ライフル",
            ports.ToArray()
        );
        rifle.BFirerate = amb ? 850 : 800;
        rifle.RecoilForceUp = amb ? 69 : 67;
        rifle.RecoilForceBack = amb ? 224.25 : 276;
        rifle.Velocity = 0;
        rifle.CenterOfImpact = 0.01;
        foreach (
            var suffix in amb ? new[] { "barrel" } : new[] { "barrelshort", "barrel", "barrellong" }
        )
        {
            var b = templates.Items[Part(suffix)].Properties!;
            (double velocity, double dispersion, double heat) = suffix switch
            {
                "barrelshort" => (-6.0, 0.108, 1.08),
                "barrellong" => (5.0, 0.056, 0.96),
                _ => amb ? (0.0, 0.091, 1.05) : (0.0, 0.081, 1.0),
            };
            b.Velocity = velocity;
            b.CenterOfImpact = dispersion;
            b.HeatFactor = heat;
        }
        rifle.AmmoCaliber = ammo.AmmoCaliber;
        rifle.DefAmmo = ammo.DefAmmo;
        rifle.DefMagType = amb ? (MongoId)valMag : Part("mag");
        rifle.Chambers = rifle
            .Chambers!.Select(s =>
                s with
                {
                    Parent = gun,
                    Id = Id(key + "/" + s.Name),
                    Properties = s.Properties! with
                    {
                        Filters = s
                            .Properties.Filters!.Select(f => f with { Filter = [.. rounds] })
                            .ToList(),
                    },
                }
            )
            .ToList();
        var family = globals.Configuration.Mastering.Single(g =>
            g.Templates.Contains((MongoId)source)
        );
        if (!family.Templates.Contains(gun))
            family.Templates = [.. family.Templates, gun];
        foreach (
            var s in templates
                .Items["55d7217a4bdc2d86028b456d"]
                .Properties!.Slots!.Where(s =>
                    s.Name is "FirstPrimaryWeapon" or "SecondPrimaryWeapon"
                )
        )
        foreach (var f in s.Properties!.Filters!)
            if (!f.Filter!.Contains(gun))
                f.Filter.Add(gun);
        List<Item> kit = [];
        Add(kit, key, null, null, gun);
        void Attach(string part, string parent, string slot) =>
            Add(kit, Key(part), Key(parent), slot, Part(part));
        Attach("reciever", "main", "mod_reciever");
        Add(kit, Key("mag"), key, "mod_magazine", rifle.DefMagType!.Value);
        Add(kit, Key("charge"), key, "mod_charge", amb ? Part("charge") : (MongoId)raptorSd);
        Attach("barrel", amb ? "main" : "reciever", "mod_barrel");
        Attach("guard", amb ? "main" : "reciever", "mod_handguard");
        if (amb)
        {
            Attach("muzzle", "main", "mod_muzzle");
            Attach("stock", "main", "mod_stock");
        }
        else
        {
            Add(kit, Key("grip"), key, "mod_pistol_grip", "55802f5d4bdc2dac148b458f");
            Add(kit, Key("tube"), key, "mod_stock", areTube);
            Add(kit, Key("stock"), Key("tube"), "mod_stock_000", sba3);
        }
        Add(kit, key + "_rear", Key("reciever"), "mod_sight_rear", rear);
        Add(kit, key + "_front", Key(amb ? "reciever" : "guard"), "mod_sight_front", front);
        PresetFor(key, model, kit);
    }

    private sealed record AbiItem(
        int Price,
        double Kg,
        double Ergo,
        double Recoil,
        string En,
        string Zh,
        string Jp
    );

    // Local balance values. Firearm descriptions are supplied by WeaponText.
    private static AbiItem AbiSpec(bool amb, string part) =>
        (amb, part) switch
        {
            (true, "main") => new(29800, 1.01, 45, 0, "", "", ""),
            (false, "main") => new(25600, .68, 51, 0, "", "", ""),
            (false, "mag") => new(
                4200,
                .155,
                -2,
                0,
                "A lightweight 30-round magazine for 5.7x28 mm cartridges.",
                "容纳30发5.7×28毫米弹药的轻型弹匣。",
                "5.7×28mm弾を30発収める軽量マガジン。"
            ),
            (true, "charge") => new(
                1800,
                .042,
                1,
                0,
                "A short side-mounted charging handle.",
                "安装在机身侧面的短拉机柄。",
                "側面に取り付ける短いコッキングハンドル。"
            ),
            (true, "stock") => new(
                7800,
                .345,
                11,
                -19,
                "A compact shoulder stock with a slender profile.",
                "外形纤细的紧凑型枪托。",
                "細身で取り回しのよい小型ストック。"
            ),
            (true, "reciever") => new(
                6300,
                .205,
                4,
                -1,
                "A protective top cover with an integral mounting rail.",
                "顶部带一体式导轨的机匣盖。",
                "上面にレールを備えたレシーバーカバー。"
            ),
            (false, "reciever") => new(
                12400,
                .295,
                5,
                -1,
                "An AR-pattern upper receiver with a continuous top rail.",
                "顶部带连续导轨的AR式上机匣。",
                "上面に連続したレールを備えたAR型アッパーレシーバー。"
            ),
            (true, "barrel") => new(
                15300,
                .395,
                -5,
                -4,
                "A compact barrel chambered in 9x39 mm.",
                "采用9×39毫米口径的紧凑型枪管。",
                "9×39mm弾用の短い銃身。"
            ),
            (false, "barrelshort") => new(
                10800,
                .235,
                -2,
                -2,
                "A 5-inch barrel that favors handling over muzzle velocity.",
                "5英寸短枪管，操控轻便，初速较低。",
                "初速を抑え、取り回しを優先した5インチ銃身。"
            ),
            (false, "barrel") => new(
                13600,
                .345,
                -5,
                -4,
                "An 8-inch barrel balancing handling and accuracy.",
                "兼顾操控和精度的8英寸枪管。",
                "取り回しと精度を両立した8インチ銃身。"
            ),
            (false, "barrellong") => new(
                18400,
                .565,
                -11,
                -7,
                "A 16-inch barrel offering higher velocity and tighter groups.",
                "16英寸长枪管，初速更高，散布更小。",
                "初速と集弾性に優れた16インチ銃身。"
            ),
            (true, "guard") => new(
                6700,
                .2,
                11,
                -1,
                "A ventilated handguard with side and lower mounting points.",
                "侧面和底部设有安装位的通风护木。",
                "側面と下面に取付部を備えた通気性の高いハンドガード。"
            ),
            (false, "guardshort") => new(
                5400,
                .14,
                15,
                0,
                "A short handguard that keeps weight off the front end.",
                "减轻前端重量的短护木。",
                "前方の重量を抑えた短いハンドガード。"
            ),
            (false, "guard") => new(
                8100,
                .21,
                13,
                -1,
                "A slim handguard with a slotted gripping surface.",
                "握持面开有长槽的纤细护木。",
                "握り部分に長穴を設けた細身のハンドガード。"
            ),
            (false, "guardlong") => new(
                11600,
                .365,
                10,
                -3,
                "An extended handguard with more room for a forward grip.",
                "握持区域更长的加长护木。",
                "前方まで広い握り幅を確保したロングハンドガード。"
            ),
            (true, "muzzle") => new(
                23600,
                .405,
                -10,
                -10,
                "A cylindrical suppressor that reduces muzzle blast and recoil.",
                "降低枪口噪声和后坐力的圆筒形消音器。",
                "発射音と反動を抑える円筒形サプレッサー。"
            ),
            (true, "adapter") => new(
                3500,
                .12,
                -2,
                0,
                "A rear adapter with an AK-pattern stock interface.",
                "采用AK式枪托接口的尾部转接座。",
                "AK規格の取付部を備えたストックアダプター。"
            ),
            _ => throw new ArgumentOutOfRangeException(nameof(part), part, "Unknown ABI part"),
        };
}
