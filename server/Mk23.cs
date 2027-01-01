using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Mod;

namespace Hawks.HighTableBattlePass;

public sealed partial class JohnWick
{
    private void RegisterMk23()
    {
        List<Item> build = [];
        void Part(
            string part,
            MongoId donor,
            string name,
            string shortName,
            string description,
            int price,
            double kg,
            int ergo,
            int recoil = 0,
            int accuracy = 0,
            string parent = "main"
        )
        {
            var key = "mk23_" + part;
            var id = Id(key);
            var row = templates.Handbook.Items.First(x => x.Id == donor);
            var result = customItems.CreateItemFromClone(
                new NewItemFromCloneDetails
                {
                    ItemTplToClone = donor,
                    NewId = id,
                    NewItemName = "hawks_" + key,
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
                    },
                }
            );
            if (!result.Success)
                throw new InvalidOperationException(string.Join(", ", result.Errors));
            var p = templates.Items[id].Properties!;
            p.Prefab = p.Prefab! with
            {
                Path = "hawks_" + key + (part == "main" ? "_container" : "") + ".bundle",
            };
            p.Weight = kg;
            p.Ergonomics = ergo;
            p.Slots = p
                .Slots?.Select(s =>
                    s with
                    {
                        Id = Id(key + "/" + s.Name),
                        Parent = id,
                        Properties = s.Properties! with
                        {
                            Filters = s
                                .Properties.Filters!.Select(f =>
                                    f with
                                    {
                                        Filter = s.Name switch
                                        {
                                            "mod_barrel"
                                            or "mod_reciever"
                                            or "mod_magazine"
                                            or "mod_trigger"
                                            or "mod_hammer"
                                            or "mod_catch"
                                            or "mod_mount_000"
                                            or "mod_muzzle"
                                            or "mod_sight_rear"
                                            or "mod_sight_front" => [Id("mk23_" + s.Name[4..])],
                                            _ => f.Filter is null ? [] : [.. f.Filter],
                                        },
                                    }
                                )
                                .ToList(),
                        },
                    }
                )
                .ToList();
            if (part == "main")
            {
                p.CanSellOnRagfair = false;
                p.DefMagType = Id("mk23_magazine");
                p.Chambers = p.Chambers!.Select(s =>
                        s with
                        {
                            Parent = id,
                            Id = Id(key + "/" + s.Name),
                        }
                    )
                    .ToList();
                p.RecoilForceUp = 375;
                p.RecoilForceBack = 274;
                Add(build, key, null, null, id);
                return;
            }
            p.Recoil = recoil;
            p.Accuracy = accuracy;
            if (part == "magazine")
            {
                p.VisibleAmmoRangesString = "1-1";
                p.Cartridges = p.Cartridges!.Select(s =>
                        s with
                        {
                            Parent = id,
                            Id = Id(key + "/" + s.Name),
                            MaxCount = 12,
                        }
                    )
                    .ToList();
            }
            if (part == "barrel")
            {
                // Default build, neutral ammunition. DeviationMax multiplies fresh MOA at zero durability.
                const double freshMoa = 2.21;
                p.CenterOfImpact = freshMoa * 2.9089 / (100 - accuracy);
                p.DeviationMax = 7.95 / freshMoa;
                p.Velocity = 2;
            }
            Add(build, key, "mk23_" + parent, "mod_" + part, id);
        }

        Part(
            "main",
            "6193a720f8ee7e52e42109ed",
            "HK Mark 23 .45 ACP pistol",
            "MK23",
            "A full-size .45 ACP pistol developed by Heckler & Koch for the US Special Operations Command. The Mark 23 combines a double-action mechanism with a recoil reduction system and a corrosion-resistant finish.",
            28500,
            .342,
            74
        );
        Part(
            "barrel",
            "6194efe07c6c7b169525f11b",
            "HK Mark 23 .45 ACP threaded barrel",
            "MK23 barrel",
            "A long, threaded .45 ACP barrel with polygonal rifling for the HK Mark 23.",
            16400,
            .178,
            -2,
            -2,
            1
        );
        Part(
            "reciever",
            "6193d382ed0429009f543e65",
            "HK Mark 23 slide",
            "MK23 slide",
            "A heavy steel slide with rear cocking serrations for the HK Mark 23.",
            19800,
            .512,
            2
        );
        Part(
            "sight_rear",
            "6194f2912d2c397d6600348d",
            "HK Mark 23 rear sight",
            "MK23 rear",
            "A fixed rear sight with a square notch for the HK Mark 23.",
            2500,
            .008,
            0,
            parent: "reciever"
        );
        Part(
            "sight_front",
            "6194f35c18a3974e5e7421e6",
            "HK Mark 23 front sight",
            "MK23 front",
            "A fixed front sight for the HK Mark 23.",
            1900,
            .004,
            0,
            parent: "reciever"
        );
        Part(
            "magazine",
            "6193d338de3cdf1d2614a6fc",
            "HK Mark 23 .45 ACP 12-round magazine",
            "MK23 12",
            "A double-stack steel magazine holding 12 rounds of .45 ACP for the HK Mark 23.",
            4600,
            .105,
            -1
        );
        Part(
            "trigger",
            "6193d3cded0429009f543e6a",
            "HK Mark 23 trigger",
            "MK23 trigger",
            "A curved trigger for the HK Mark 23.",
            3200,
            .016,
            1
        );
        Part(
            "hammer",
            "6193d3be7c6c7b169525f0da",
            "HK Mark 23 hammer",
            "MK23 hammer",
            "An exposed steel hammer for the HK Mark 23.",
            3100,
            .024,
            1
        );
        Part(
            "catch",
            "6193d5d4f8ee7e52e4210a1b",
            "HK Mark 23 slide stop",
            "MK23 stop",
            "An extended slide stop lever for the HK Mark 23.",
            2250,
            .021,
            1
        );
        Part(
            "muzzle",
            "5fc4b9b17283c4046c5814d7",
            "HK Mark 23 .45 ACP sound suppressor",
            "MK23 SD",
            "A cylindrical .45 ACP sound suppressor designed for the HK Mark 23.",
            33500,
            .32,
            -12,
            -4,
            0,
            "barrel"
        );
        Part(
            "mount_000",
            "5d2369418abbc306c62e0c80",
            "HK Mark 23 laser aiming module",
            "MK23 LAM",
            "A laser aiming module for the HK Mark 23 with a white light and visible and infrared aiming modes.",
            24600,
            .205,
            -4
        );

        PresetFor("mk23_main", "HK Mark 23", build);
        var mastery = globals.Configuration.Mastering.Single(g =>
            g.Templates.Contains((MongoId)"6193a720f8ee7e52e42109ed")
        );
        if (!mastery.Templates.Contains(Id("mk23_main")))
            mastery.Templates = [.. mastery.Templates, Id("mk23_main")];
    }
}
