using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace Hawks.HighTableBattlePass;

[Injectable(TypePriority = OnLoadOrder.Preload + 1)]
public sealed class StandardSuit(TemplateTable templates, LocaleTable locales) : IOnLoad
{
    private const string Upper = "686a04000000000000ab7101";
    private const string Hands = "686a04000000000000ab7102";
    private const string Lower = "686a04000000000000ab7103";
    private const string UpperSuite = "686a04000000000000ab7104";
    private const string LowerSuite = "686a04000000000000ab7105";

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        AddPart(Upper, "5cde95d97d6c8b647a3769b0", "High Table jacket");
        AddPart(Hands, "5cde95fa7d6c8b04737c2d13", "High Table gloves");
        AddPart(Lower, "5cde95ef7d6c8b04713c4f2d", "High Table trousers");
        AddSuite(UpperSuite, "5cde9ec17d6c8b04723cf479", "High Table jacket", upper: true);
        AddSuite(LowerSuite, "5cde9e957d6c8b0474535da7", "High Table trousers", upper: false);
        AddLocales();
        return Task.CompletedTask;
    }

    private void AddPart(string id, string donorId, string name)
    {
        var donor = templates.Customization[donorId];
        templates.Customization.Add(
            id,
            new()
            {
                Id = id,
                Type = donor.Type,
                Parent = donor.Parent,
                Prototype = donor.Prototype,
                Name = name,
                Properties = new()
                {
                    Name = name,
                    ShortName = name,
                    Description = name,
                    Side = ["Usec", "Bear"],
                    ProfileVersions = [],
                    AvailableAsDefault = false,
                    BodyPart = donor.Properties.BodyPart,
                    Prefab = new PrefabOrName(
                        new Prefab
                        {
                            Path =
                                id == Upper ? "ht_suit_upper.bundle"
                                : id == Hands ? "ht_suit_hands.bundle"
                                : "ht_suit_lower.bundle",
                            Rcid = "",
                        }
                    ),
                },
            }
        );
        templates.Character.Add(id);
    }

    private void AddSuite(string id, string donorId, string name, bool upper)
    {
        var donor = templates.Customization[donorId];
        templates.Customization.Add(
            id,
            new()
            {
                Id = id,
                Type = donor.Type,
                Parent = donor.Parent,
                Prototype = donor.Prototype,
                Name = name,
                Properties = new()
                {
                    Name = name,
                    ShortName = name,
                    Description = name,
                    Side = ["Usec", "Bear"],
                    ProfileVersions = [],
                    Game = [],
                    AvailableAsDefault = false,
                },
            }
        );
        var props = templates.Customization[id].Properties;
        if (upper)
        {
            props.Body = Upper;
            props.Hands = Hands;
        }
        else
        {
            props.Feet = Lower;
        }
        templates.Character.Add(id);
    }

    private void AddLocales()
    {
        foreach (
            var (language, jacket, trousers, gloves) in new[]
            {
                (
                    "en",
                    "High Table black suit jacket",
                    "High Table black suit trousers",
                    "High Table gloves"
                ),
                ("ch", "高桌黑色西装上衣", "高桌黑色西裤", "高桌手套"),
                (
                    "jp",
                    "ハイテーブル ブラックスーツジャケット",
                    "ハイテーブル ブラックスラックス",
                    "ハイテーブル グローブ"
                ),
            }
        )
        {
            locales
                .Global[language]
                .AddTransformer(data =>
                {
                    foreach (
                        var (id, name) in new[]
                        {
                            (Upper, jacket),
                            (UpperSuite, jacket),
                            (Lower, trousers),
                            (LowerSuite, trousers),
                            (Hands, gloves),
                        }
                    )
                    {
                        data![id + " Name"] = name;
                        data[id + " ShortName"] = name;
                        data[id + " Description"] = name;
                    }
                    return data;
                });
        }
    }
}
