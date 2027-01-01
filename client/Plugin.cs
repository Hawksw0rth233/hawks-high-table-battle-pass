using System;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx;
using EFT.SeasonBP;
using EFT.UI;
using EFT.UI.Seasons;
using HarmonyLib;
using Il2CppInterop.Runtime;
using SPTushonka.Reflection.Patching;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hawks.HighTableBattlePass;

[BepInDependency("com.fika.core", BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency(
    "com.sptushonka.seasonbackport.client",
    BepInDependency.DependencyFlags.SoftDependency
)]
[BepInPlugin("team.aminus.high-table-battle-pass", "Hawks's Battlepass : The High Table", "0.3.0")]
public sealed class Plugin : BepInEx.Unity.IL2CPP.BasePlugin
{
    const string Extra = PassPage.High;
    static string selectedId;
    internal static bool Backport { get; private set; }
    static BepInEx.Logging.ManualLogSource logger;
    static Switcher current;
    static Texture2D art;

    public override void Load()
    {
        logger = Log;
        Hawks.DP12.Bootstrap.Instance = this;
        AddComponent<Hawks.DP12.Cycle>();
        new CompoundBow.BowShellSound().Enable();
        ModelView.Load();
        BowSettings.Bind(Config);
        CoinRates.Bind(Config);
        CompoundBow.Load(Log);
        if (BepInEx.Unity.IL2CPP.IL2CPPChainloader.Instance.Plugins.ContainsKey("com.fika.core"))
        {
            try
            {
                var path = Path.Combine(
                    Path.GetDirectoryName(typeof(Plugin).Assembly.Location),
                    "Hawks.HighTableBattlePass.Fika.bytes"
                );
                Assembly
                    .Load(File.ReadAllBytes(path))
                    .GetType("Hawks.HighTableBattlePass.Sync.Link", true)
                    .GetMethod("Start")
                    .Invoke(null, null);
            }
            catch (Exception e)
            {
                CompoundBow.NetworkRequired = true;
                Log.LogError("Fika sync unavailable. Raid arrow spawning disabled: " + e);
            }
        }
        Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<PageLifetime>();
        Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<GoldGlow>();
        Il2CppInterop.Runtime.Injection.ClassInjector.RegisterTypeInIl2Cpp<ReceiptLifetime>();
        new Open().Enable();
        new Menu().Enable();
        new Refresh().Enable();
        new CoinPayment.Crates().Enable();
        new CoinPayment.Button().Enable();
        new CoinPayment.Icon().Enable();
        new PassPage.Card().Enable();
        new GoldReceipt().Enable();
        new StilettoInspect().Enable();
        Backport = BepInEx.Unity.IL2CPP.IL2CPPChainloader.Instance.Plugins.ContainsKey(
            "com.sptushonka.seasonbackport.client"
        );
        try
        {
            HighTableHub.Enable(Backport);
        }
        catch (Exception ex)
        {
            Log.LogError("HighTableHub unavailable: " + ex);
        }
        if (Backport)
        {
            try
            {
                new SelectionCard().Enable();
            }
            catch (Exception ex)
            {
                logger.LogWarning("SeasonBackport card styling unavailable: " + ex);
            }
        }
    }

    // SeasonBackport keeps a separate item per pass ID. Style only that instance,
    // leaving the shared prefab and other passes intact.
    sealed class SelectionCard : ModulePatch
    {
        static FieldInfo root;
        static PropertyInfo id;
        static Sprite title,
            cover;
        static bool warned;

        protected override MethodBase GetTargetMethod()
        {
            var assembly = AppDomain
                .CurrentDomain.GetAssemblies()
                .Single(a => a.GetName().Name == "SPTushonka.SeasonBackport.Client");
            var item = assembly.GetType("EFT.UI.Seasons.BattlePassListItem", true);
            var data = assembly.GetType("EFT.UI.Seasons.BattlePassListCardData", true);
            root = AccessTools.Field(item, "_root") ?? throw new MissingFieldException("_root");
            id = AccessTools.Property(data, "Id") ?? throw new MissingMemberException("Id");
            return AccessTools.DeclaredMethod(item, "Show", new[] { data })
                ?? throw new MissingMethodException("Show");
        }

        [PatchPostfix]
        static void Style(object __instance, object __0)
        {
            try
            {
                if (__0 == null || id.GetValue(__0) as string != Extra)
                    return;
                var card = (GameObject)root.GetValue(__instance);
                if (!card)
                    return;
                var layers = card.transform.Find("BPItemListButton/ArtContainer");
                if (!layers)
                    return;
                var label = layers.Find("SeasonNameImage")?.GetComponent<Image>();
                if (!label)
                    return;
                var main = layers.Find("BattlePassMainImage")?.GetComponent<Image>();
                var locked = layers.Find("BattlePassMainImage/LockedArt")?.GetComponent<Image>();
                if (
                    title
                    && cover
                    && label.sprite == title
                    && main
                    && main.sprite == cover
                    && (!locked || locked.sprite == cover)
                )
                    return;
                var menuLogo = LoadArt();
                if (!GoldTheme.Metal)
                    GoldTheme.Build(menuLogo);
                if (!title)
                {
                    var logo = ReadArt("HighTable_1380x460.png", true);
                    title = Sprite.Create(
                        logo,
                        new Rect(0, 0, logo.width, logo.height),
                        new Vector2(.5f, .5f),
                        100,
                        0,
                        SpriteMeshType.FullRect
                    );
                    title.name = "HighTableSelectionTitle";
                }
                foreach (var image in layers.GetComponentsInChildren<Image>(true))
                {
                    switch (image.name)
                    {
                        case "InnerGlow":
                        case "Borders":
                        case "HoverFrame":
                        case "CornerBottomRight":
                        case "CornerBottomLeft":
                        case "CornerTopRight":
                        case "CornerTopLeft":
                            image.material = GoldTheme.Metal;
                            break;
                    }
                }
                label.type = Image.Type.Simple;
                label.preserveAspect = true;
                label.sprite = title;
                if (!main)
                    return;
                if (!cover)
                {
                    var texture = ReadArt("HighTableCover.png", true);
                    cover = Sprite.Create(
                        texture,
                        new Rect(0, 0, texture.width, texture.height),
                        new Vector2(.5f, .5f),
                        100,
                        0,
                        SpriteMeshType.FullRect
                    );
                    cover.name = "HighTableSelectionCover";
                }
                main.sprite = cover;
                if (locked)
                    locked.sprite = cover;
            }
            catch (Exception ex)
            {
                if (!warned)
                    logger.LogWarning("High Table selection card: " + ex);
                warned = true;
            }
        }
    }

    static BattlePass Find(BattlePassController controller, string id)
    {
        var list = controller?._battlePasses;
        if (list != null)
            for (int i = 0; i < list.Count; i++)
                if (list[i].Id.ToString() == id)
                    return list[i];
        return null;
    }

    sealed class Open : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            typeof(BattlePassPanel)
                .GetMethods()
                .Single(x => x.Name == "Show" && x.GetParameters().Length == 3);

        [PatchPrefix]
        static void Prefix(ref BattlePass __0, BattlePassController __1)
        {
            PassPage.Reset();
            CoinPayment.Prepare();
            if (!Backport && selectedId != null && Find(__1, Extra) != null)
                __0 = Find(__1, selectedId) ?? __0;
            if (__0?.Id.ToString() == Extra && !GoldTheme.Metal)
            {
                try
                {
                    GoldTheme.Build(LoadArt());
                }
                catch (Exception ex)
                {
                    logger.LogError(ex);
                }
            }
        }

        [PatchPostfix]
        static void Postfix(BattlePassPanel __instance)
        {
            CoinPayment.Show(__instance);
            PassPage.Show(__instance);
        }
    }

    sealed class Menu : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            typeof(MenuScreen)
                .GetMethods()
                .Single(x => x.Name == "Show" && x.GetParameters().Length == 5);

        [PatchPostfix]
        static void Postfix(MenuScreen __instance, EFT.Profile __3) =>
            Bind(__instance._seasonWidget, __3);
    }

    sealed class Refresh : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.Method(typeof(MenuScreen), "RefreshSeasonWidget");

        [PatchPostfix]
        static void Postfix(MenuScreen __instance, EFT.Profile __0) =>
            Bind(__instance._seasonWidget, __0);
    }

    static void Bind(SeasonWidget widget, EFT.Profile profile)
    {
        if (!widget)
            return;
        try
        {
            var controller = profile?.BattlePass;
            var list = controller?._battlePasses;
            var extra = Find(controller, Extra);
            if (extra == null || (Backport && list.Count != 1))
            {
                selectedId = null;
                if (current?.Widget == widget)
                    current.Hide();
                return;
            }
            if (Backport)
                selectedId = null;
            else if (Find(controller, selectedId) == null)
            {
                selectedId = Extra;
                for (int i = 0; i < list.Count; i++)
                    if (list[i].Id.ToString() != Extra)
                    {
                        selectedId = list[i].Id.ToString();
                        break;
                    }
            }
            LoadArt();
            if (current?.Widget != widget)
                current = new Switcher(widget);
            current.Show(controller);
        }
        catch (Exception ex)
        {
            selectedId = null;
            logger.LogError(ex);
        }
    }

    internal static bool WantsHigh(BattlePassController controller)
    {
        var list = controller?._battlePasses;
        if (list == null || list.Count == 0)
            return false;
        var pass = Backport ? list[0] : Find(controller, selectedId) ?? list[0];
        return pass?.Id.ToString() == Extra;
    }

    static Texture2D LoadArt()
    {
        if (art)
            return art;
        return art = ReadArt("HighTable_336x112.png", false);
    }

    static Texture2D ReadArt(string filename, bool mipmaps)
    {
        var file = Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location), filename);
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, mipmaps);
        if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(file), false))
            throw new IOException(file);
        texture.wrapMode = TextureWrapMode.Clamp;
        if (mipmaps)
            texture.filterMode = FilterMode.Trilinear;
        return texture;
    }

    internal static RectTransform Box(
        Transform parent,
        string name,
        float anchor,
        float x,
        float y,
        float w,
        float h
    )
    {
        var go = new GameObject(name, new Il2CppSystem.Type[] { Il2CppType.Of<RectTransform>() });
        var r = go.GetComponent<RectTransform>();
        r.SetParent(parent, false);
        go.AddComponent<LayoutElement>().ignoreLayout = true;
        r.anchorMin = r.anchorMax = new Vector2(anchor, .5f);
        r.sizeDelta = new Vector2(w, h);
        r.anchoredPosition = new Vector2(x, y);
        return r;
    }

    sealed class Switcher
    {
        public readonly SeasonWidget Widget;
        readonly GameObject left,
            right,
            logo;
        BattlePassController controller;
        readonly TextMeshProUGUI position;
        readonly CanvasGroup nativeLogo;
        readonly GoldTheme theme;
        bool hidden;
        float originalAlpha;

        public Switcher(SeasonWidget widget)
        {
            Widget = widget;
            var container = widget.transform.Find(
                "ContentContainer/LogoIconContainer/LogoContainer"
            );
            if (!container)
                throw new InvalidOperationException("Missing SeasonWidget logo group");
            nativeLogo = container.GetComponent<CanvasGroup>();
            if (!nativeLogo)
                nativeLogo = container.gameObject.AddComponent<CanvasGroup>();
            var root = Box(widget.transform, "HighTable", 0, 238, 0, 336, 112);
            logo = root.gameObject;
            // Leave the upper-right quadrant for live text at the menu's UI scale.
            Slice(root, 0, 0, 209, 112);
            Slice(root, 209, 0, 127, 64);
            var label = Text(Box(root, "Pass", .5f, 95, 21, 108, 18), "BATTLE PASS", 13);
            label.characterSpacing = 4;
            label.enableAutoSizing = true;
            label.fontSizeMin = 10;
            label.fontSizeMax = 13;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            theme = new GoldTheme(widget, root, art);
            logo.SetActive(false);
            GoldGlow.Set(logo, true);
            left = Arrow(0, -21);
            right = Arrow(1, 21);
            position = Text(Box(Widget.transform, "PassPosition", 1, -24, 0, 46, 24), "", 13);
            position.gameObject.SetActive(false);
        }

        static void Slice(RectTransform parent, float x, float y, float w, float h)
        {
            var img = Box(parent, "Art", 0, x + w / 2, y + h / 2 - 56, w, h)
                .gameObject.AddComponent<RawImage>();
            img.texture = art;
            img.uvRect = new Rect(x / 336, y / 112, w / 336, h / 112);
            img.raycastTarget = false;
        }

        TextMeshProUGUI Text(RectTransform rect, string value, float size)
        {
            var t = rect.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = Widget._battlePassRewardsLabel.font;
            t.text = value;
            t.fontSize = size;
            t.alignment = TextAlignmentOptions.Center;
            t.color = new Color(1, .82f, .4f, 1);
            t.raycastTarget = false;
            return t;
        }

        GameObject Arrow(float anchor, float offset)
        {
            var box = Box(Widget.transform, "PassSwitch" + anchor, anchor, offset, 0, 38, 64);
            var hit = box.gameObject.AddComponent<Image>();
            hit.color = new Color(.32f, .34f, .32f, .8f);
            var button = box.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            var colors = button.colors;
            colors.normalColor = new Color(.25f, .3f, .27f, .34f);
            colors.highlightedColor = new Color(.9f, .72f, .36f, .7f);
            colors.pressedColor = new Color(.95f, .82f, .53f, .9f);
            button.colors = colors;
            for (int i = -1; i <= 1; i += 2)
            {
                var arm = Box(box, "Chevron", .5f, 0, i * 4, 12, 2);
                arm.localRotation = Quaternion.Euler(0, 0, (anchor == 0 ? 45 : -45) * i);
                var line = arm.gameObject.AddComponent<Image>();
                line.raycastTarget = false;
                line.color = new Color(.78f, .81f, .76f, 1);
            }
            button.onClick.AddListener(
                (UnityEngine.Events.UnityAction)(Action)(() => Cycle(anchor == 0 ? -1 : 1))
            );
            return box.gameObject;
        }

        static int NextIndex(int index, int direction, int count) =>
            (index + direction + count) % count;

        void Cycle(int direction)
        {
            var list = controller?._battlePasses;
            if (Backport || list == null || list.Count < 2)
                return;
            for (int i = 0; i < list.Count; i++)
                if (list[i].Id.ToString() == selectedId)
                {
                    selectedId = list[NextIndex(i, direction, list.Count)].Id.ToString();
                    Render();
                    return;
                }
        }

        public void Show(BattlePassController source)
        {
            controller = source;
            bool arrows = !Backport && controller._battlePasses.Count > 1;
            left.SetActive(arrows);
            right.SetActive(arrows);
            Render();
        }

        public void Hide()
        {
            position.gameObject.SetActive(false);
            left.SetActive(false);
            right.SetActive(false);
            SetLogo(false);
            controller = null;
        }

        void SetLogo(bool active)
        {
            theme.Apply(active);
            logo.SetActive(active);
            if (active == hidden)
                return;
            if (active)
                theme.StartSweep();
            if (active)
                originalAlpha = nativeLogo.alpha;
            nativeLogo.alpha = active ? 0 : originalAlpha;
            hidden = active;
        }

        void Render()
        {
            var pass = Find(controller, Backport ? Extra : selectedId);
            if (pass == null)
                return;
            bool showHigh = pass.Id.ToString() == Extra;
            var list = controller._battlePasses;
            position.gameObject.SetActive(!Backport && list.Count > 2);
            if (position.gameObject.activeSelf)
                for (int i = 0; i < list.Count; i++)
                    if (list[i].Id.ToString() == selectedId)
                    {
                        position.text = $"{i + 1}/{list.Count}";
                        break;
                    }
            var pages = pass._pages;
            int count = 0,
                done = 0;
            for (int i = 0; i < pages.Count; i++)
            {
                count += pages[i].RewardCount;
                done += pages[i].RewardsClaimed;
            }
            Widget._data = new SeasonWidgetData(done, count, Widget._data.AvailableSeasonalRewards);
            Widget.UpdateBattlePassRewards();
            SetLogo(showHigh);
        }
    }
}
