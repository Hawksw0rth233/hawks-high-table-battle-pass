using HarmonyLib;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Controllers;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.BattlePass;
using SPTarkov.Server.Core.Models.Eft.ItemEvent;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Image;
using SPTarkov.Server.Core.Utils;

namespace Hawks.HighTableBattlePass;

[Injectable(TypePriority = OnLoadOrder.TraderRegistration + 1)]
public sealed class SidePass(
    LocaleTable locales,
    SeasonTable seasons,
    TemplateTable templates,
    ImageRouterService images,
    JsonUtil json,
    HttpResponseUtil responses
) : IOnLoad
{
    internal static readonly MongoId High = "745a2fe79a592c82ed841af6";
    internal static readonly MongoId Coin = "b464a2bb4c95bb015824f620";
    private static HttpResponseUtil errors = null!;

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        var passes = seasons.BattlePass.BattlePasses;
        if (passes.Any(p => p.Id == High))
            return Task.CompletedTask;
        if (!templates.Items.TryGetValue(Coin, out var coin))
        {
            Console.WriteLine("[High Table] Continental coin missing. High Table disabled.");
            return Task.CompletedTask;
        }
        using var stream = typeof(SidePass).Assembly.GetManifestResourceStream(
            "Hawks.HighTableBattlePass.pass.json"
        ) ?? throw new InvalidOperationException("Missing second pass data");
        using var reader = new StreamReader(stream);
        var pass = json.Deserialize<BattlePass>(reader.ReadToEnd())!;
        var doc = pass.Documents.Single();
        if (
            pass.Id != High
            || doc.ItemId != Coin
            || passes.SelectMany(p => p.Documents).Any(d => d.Id == doc.Id || d.ItemId == Coin)
        )
            throw new InvalidOperationException("Coin scheme conflict");
        // One coin per reward card, regardless of size or number of grants.
        foreach (var page in pass.Pages)
        foreach (var card in page.Rewards ?? [])
            card.Cost = new() { [doc.Id] = 1 };
        errors = responses;
        var harmony = new Harmony("team.aminus.high-table-battle-pass.coin");
        harmony.Patch(
            AccessTools.Method(typeof(BattlePassController), "FindPaymentProblem"),
            prefix: new HarmonyMethod(typeof(SidePass), nameof(Validate))
        );
        harmony.Patch(
            AccessTools.Method(typeof(BattlePassController), "Exchange"),
            prefix: new HarmonyMethod(typeof(SidePass), nameof(BlockExchange))
        );
        // The native inventory only indexes BattlePassItem instances. Retain the
        // original item ID and carry the original currency storage rules across.
        MongoId money = "543be5dd4bdc2deb348b4569";
        foreach (var item in templates.Items.Values)
        foreach (var grid in item.Properties?.Grids ?? [])
        foreach (var filter in grid.Properties?.Filters ?? [])
        {
            if (filter.Filter?.Contains(money) == true)
                filter.Filter.Add(Coin);
            if (filter.ExcludedFilter?.Contains(money) == true)
                filter.ExcludedFilter.Add(Coin);
        }
        templates.Items[Coin] = coin with { Parent = "6a28212a0368f4438b0d0a45" };
        images.AddRoute(
            "/files/documents/hawks_continental",
            Path.Combine(
                Path.GetDirectoryName(typeof(SidePass).Assembly.Location)!,
                "Continental.png"
            )
        );
        var folder = Path.GetDirectoryName(typeof(SidePass).Assembly.Location)!;
        images.AddRoute(
            "/files/battle-pass/hawks_gold_usec_card",
            Path.Combine(folder, "hawks_gold_usec_card.png")
        );
        images.AddRoute(
            "/files/battle-pass/hawks_gold_usec_big",
            Path.Combine(folder, "hawks_gold_usec_big.png")
        );
        images.AddRoute(
            "/files/battle-pass/hawks_kimber_duo_card",
            Path.Combine(folder, "hawks_kimber_duo_card.png")
        );
        images.AddRoute(
            "/files/battle-pass/hawks_kimber_duo_big",
            Path.Combine(folder, "hawks_kimber_duo_big.png")
        );
        foreach (
            var asset in new[]
            {
                "hawks_combat_master_card",
                "hawks_combat_master_big",
                "hawks_banshee_duo_card",
                "hawks_banshee_duo_big",
                "hawks_mk23_card",
                "hawks_mk23_big",
                "hawks_adjudicator_card",
                "hawks_adjudicator_big",
                "hawks_kimber_lapd_card",
                "hawks_kimber_lapd_big",
                "hawks_dp12_card",
                "hawks_dp12_big",
                "hawks_pit_viper_card",
                "hawks_pit_viper_big",
                "hawks_sand_viper_card",
                "hawks_sand_viper_big",
                "hawks_compound_bow_card",
                "hawks_compound_bow_big",
                "hawks_diamond_card",
                "hawks_diamond_big",
                "hawks_stiletto_card",
                "hawks_stiletto_big",
                "hawks_gold_bar_card",
                "hawks_gold_bar_big",
                "hawks_contender_card",
                "hawks_contender_big",
                "hawks_qbz95_card",
                "hawks_qbz95_big",
                "hawks_p08_card",
                "hawks_p08_big",
                "hawks_pencil_card",
                "hawks_pencil_big",
                "hawks_p30l_card",
                "hawks_p30l_big",
                "hawks_hk437_card",
                "hawks_hk437_big",
                "hawks_duo_card",
                "hawks_duo_big",
                "hawks_detonics_card",
                "hawks_detonics_big",
                "hawks_wildey_card",
                "hawks_wildey_big",
                "hawks_rm277_card",
                "hawks_rm277_big",
                "hawks_dd_card",
                "hawks_dd_big",
                "hawks_qbu_card",
                "hawks_qbu_big",
                "hawks_m14_card",
                "hawks_m14_big",
                "hawks_hb_card",
                "hawks_hb_big",
                "hawks_upper_card",
                "hawks_upper_big",
                "hawks_lower_card",
                "hawks_lower_big",
                "hawks_blood_card",
                "hawks_blood_big",
                "hawks_coins_card",
                "hawks_coins_big",
            }
        )
            images.AddRoute("/files/battle-pass/" + asset, Path.Combine(folder, asset + ".png"));
        foreach (var (lang, locale) in locales.Global)
        {
            locale.AddTransformer(data =>
            {
                var words = lang switch
                {
                    "ch" => (
                        "大陆币",
                        "收集并提交大陆币",
                        "提交大陆币后即可领取奖励",
                        "兑换大陆币"
                    ),
                    "jp" => (
                        "コンチネンタル金貨",
                        "金貨を集めて納品する",
                        "金貨を納品すると報酬を受け取れます",
                        "金貨を交換"
                    ),
                    _ => (
                        "Continental coins",
                        "Collect and submit Continental coins",
                        "Submit Continental coins to receive your reward",
                        "EXCHANGE COINS"
                    ),
                };
                data!["HighTable/Coin/Balance"] = words.Item1;
                data["HighTable/Coin/Requirement"] = words.Item2;
                data["HighTable/Coin/Claim"] = words.Item3;
                data["HighTable/Coin/Exchange"] = words.Item4;
                string fallback = lang switch
                {
                    "ch" => "大陆金币",
                    "jp" => "コンチネンタル金貨",
                    _ => "Continental gold coin",
                };
                var label = lang is "ch" or "jp"
                    ? fallback
                    : data!.GetValueOrDefault(Coin + " Name") ?? fallback;
                var note = data!.GetValueOrDefault(Coin + " Description");
                data![doc.Id + " name"] =
                    "<b>" + label + "</b>" + (string.IsNullOrWhiteSpace(note) ? "" : "\n\n" + note);
                return data;
            });
        }
        passes.Add(pass);
        return Task.CompletedTask;
    }

    static bool Validate(
        BattlePass pass,
        BattlePassPageReward reward,
        BattlePassUnlockRewardRequest request,
        ref string? __result
    )
    {
        if (pass.Id != High)
            return true;
        if (
            request.UniversalDocuments == 0
            && request.Items is { Count: > 0 } items
            && items.All(i => i.Count > 0)
            && items.Select(i => i.Id).Distinct().Count() == items.Count
            && reward.Cost is { Count: 1 } cost
            && cost.TryGetValue(pass.Documents.Single().Id, out var price)
            && items.Sum(i => (long)i.Count) == price
        )
            return true; // Native owner, quantity and template checks still run.
        __result = "The High Table accepts Continental gold coins only.";
        return false;
    }

    static bool BlockExchange(
        BattlePass pass,
        MongoId receivedTemplate,
        BattlePassExchangeDocumentsRequest request,
        ItemEventRouterResponse output,
        ref ItemEventRouterResponse __result
    )
    {
        if (pass.Id != High)
            return true;
        if (
            receivedTemplate != Coin
            && receivedTemplate == pass.ItemExchangeSettings?.ItemId
            && request.Items is { Count: > 0 } items
            && items.All(i => i.Count > 0)
            && items.Select(i => i.Id).Distinct().Count() == items.Count
        )
            return true;
        __result = errors.AppendErrorToOutput(output, "No document exchange on The High Table.");
        return false;
    }
}
