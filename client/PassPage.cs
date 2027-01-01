using System;
using System.Collections.Generic;
using System.Reflection;
using EFT.SeasonBP;
using EFT.UI.Seasons;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hawks.HighTableBattlePass;

public sealed class PageLifetime(IntPtr ptr) : MonoBehaviour(ptr)
{
    void OnDisable() => PassPage.Leave(gameObject);
}

internal static class PassPage
{
    internal const string High = "745a2fe79a592c82ed841af6";
    static GameObject owner;
    static readonly List<Action> undo = new();
    static readonly HashSet<int> touched = new();
    static readonly Color brass = new(1f, .805f, .425f, 1);

    internal static void Leave(GameObject panel)
    {
        if (owner == panel)
            Reset();
    }

    internal static void Reset()
    {
        if (owner)
            GoldGlow.Set(owner, false);
        owner = null;
        for (int i = undo.Count - 1; i >= 0; i--)
            undo[i]();
        undo.Clear();
        touched.Clear();
    }

    static void Style(Image image)
    {
        if (!image || !touched.Add(image.GetInstanceID()))
            return;
        var old = image.material;
        undo.Add(() =>
        {
            if (image)
                image.material = old;
        });
        image.material = GoldTheme.Metal;
    }

    static Material stone,
        glass,
        stampInk;
    static Sprite stamp;

    static bool LoadStone()
    {
        if (stone && glass)
            return true;
        AssetBundle bundle = null;
        try
        {
            var folder = System.IO.Path.GetDirectoryName(typeof(Plugin).Assembly.Location);
            bundle = AssetBundle.LoadFromFile(
                System.IO.Path.Combine(folder, "high_table_stone.bundle")
            );
            if (!bundle)
                throw new InvalidOperationException("Missing High Table marble bundle");
            var shader = bundle.LoadAsset("assets/stone.shader").Cast<Shader>();
            var texture = bundle.LoadAsset("assets/marble.png").Cast<Texture2D>();
            if (!shader || !shader.isSupported || !texture || texture.mipmapCount < 6)
                throw new InvalidOperationException("Invalid High Table marble or shader");
            stone = new Material(shader)
            {
                name = "High Table marble",
                hideFlags = HideFlags.HideAndDontSave,
            };
            stone.SetTexture("_Stone", texture);
            glass = new Material(stone)
            {
                name = "High Table frosted glass",
                hideFlags = HideFlags.HideAndDontSave,
            };
            glass.SetFloat("_Frost", 1f);
            var stencil = bundle.LoadAsset("assets/hightableissued.png").Cast<Texture2D>();
            if (stencil)
            {
                stamp = Sprite.Create(
                    stencil,
                    new Rect(0, 0, stencil.width, stencil.height),
                    new Vector2(.5f, .5f),
                    100,
                    0,
                    SpriteMeshType.FullRect
                );
                stamp.name = "HighTableIssued";
                stampInk = new Material(shader)
                {
                    name = "High Table worn gold ink",
                    hideFlags = HideFlags.HideAndDontSave,
                };
                stampInk.SetFloat("_Issued", 1f);
            }
            return true;
        }
        catch (Exception error)
        {
            UnityEngine.Debug.LogWarning("High Table background: " + error);
            return false;
        }
        finally
        {
            if (bundle)
                bundle.Unload(false);
        }
    }

    static void Surface(Image image, Material material)
    {
        if (!image || !touched.Add(image.GetInstanceID()))
            return;
        var old = image.material;
        undo.Add(() =>
        {
            if (image && image.material == material)
                image.material = old;
        });
        image.material = material;
    }

    static void ThemeSurfaces(Transform panel)
    {
        if (!LoadStone())
            return;
        // Keep navigation and all interactive controls above our marble.
        var hub = panel.parent;
        var tabs = hub.Find("TabsContainer");
        var back = hub.Find("BackButton");
        int index = panel.GetSiblingIndex();
        if (tabs)
            index = Math.Min(index, tabs.GetSiblingIndex());
        if (back)
            index = Math.Min(index, back.GetSiblingIndex());
        var rect = Plugin.Box(hub, "HighTable_Marble", .5f, 0, 0, 0, 0);
        undo.Add(() =>
        {
            if (!rect)
                return;
            rect.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(rect.gameObject);
        });
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        rect.SetSiblingIndex(index);
        var backdrop = rect.gameObject.AddComponent<RawImage>();
        backdrop.raycastTarget = false;
        backdrop.texture = stone.GetTexture("_Stone");
        backdrop.material = stone;
        backdrop.color = Color.white;
        int count = 0;
        foreach (
            var path in new[]
            {
                "RewardPages/Background",
                "MiddleBlock/RewardInfo/Background",
                "RightBlock/TopRightBlock/RightBackground",
            }
        )
        {
            var node = panel.Find("Content/Rewards/" + path);
            var image = node ? node.GetComponent<Image>() : null;
            if (!image)
            {
                Debug.LogWarning("High Table marble: missing " + path);
                continue;
            }
            Surface(image, glass);
            if (image.material == glass)
                count++;
        }
        Debug.Log(
            "High Table marble: hub="
                + hub.name
                + " layer="
                + rect.GetSiblingIndex()
                + " active="
                + rect.gameObject.activeInHierarchy
                + " texture="
                + backdrop.texture.name
                + " frosted="
                + count
                + "/3"
        );
    }

    // Keep the game-owned claimed state, layout position and visibility.
    static void ClaimStamp(Transform panel)
    {
        if (!stamp || !stampInk)
            return;
        var node = panel.Find(
            "Content/Rewards/RightBlock/TopRightBlock/RewardCost/RewardClaimedSign/RewardClaimedImage"
        );
        var image = node ? node.GetComponent<Image>() : null;
        var layout = node ? node.GetComponent<LayoutElement>() : null;
        if (!image || !layout)
        {
            Debug.LogWarning("HighTableHub: missing RewardClaimedImage or layout");
            return;
        }
        var sprite = image.sprite;
        var aspect = image.preserveAspect;
        var width = layout.preferredWidth;
        var height = layout.preferredHeight;
        undo.Add(() =>
        {
            if (image)
            {
                image.sprite = sprite;
                image.preserveAspect = aspect;
            }
            if (layout)
            {
                layout.preferredWidth = width;
                layout.preferredHeight = height;
            }
        });
        image.sprite = stamp;
        image.preserveAspect = true;
        layout.preferredWidth = layout.preferredHeight = 160f;
        Surface(image, stampInk);
    }

    static void Caption(TMP_Text label, bool title)
    {
        var color = label.color;
        if (!title && color.r >= Math.Max(color.g, color.b))
            return;
        var text = label.text;
        undo.Add(() =>
        {
            if (label)
            {
                label.color = color;
                if (title)
                    label.text = text;
            }
        });
        if (title)
            label.text = "HIGH\nTABLE";
        var tint = brass;
        tint.a = color.a;
        label.color = tint;
    }

    static void DecorateCard(BattleBassRewardView card)
    {
        foreach (var img in card.GetComponentsInChildren<Image>(true))
            if (img != card._image)
                Style(img);
    }

    internal static void Show(BattlePassPanel panel)
    {
        if (panel._battlePass?.Id.ToString() != High || !GoldTheme.Metal)
            return;
        owner = panel.gameObject;
        GoldGlow.Set(owner, true);
        if (!owner.GetComponent<PageLifetime>())
            owner.AddComponent<PageLifetime>();
        ThemeSurfaces(panel.transform);
        ClaimStamp(panel.transform);
        var crestText = panel.transform.Find("LeftSideIconContainer/Text (TMP)");
        foreach (var label in panel.GetComponentsInChildren<TMP_Text>(true))
            Caption(label, label.transform == crestText);
        foreach (var img in panel.GetComponentsInChildren<Image>(true))
        {
            if (img == panel._rewardView._image || img.name is "ItemIcon" or "InactiveItemIcon")
                continue;
            if (img.GetComponentInParent<BattleBassRewardView>(true))
                continue;
            Style(img);
        }
        foreach (var card in panel.GetComponentsInChildren<BattleBassRewardView>(true))
            DecorateCard(card);
    }

    internal sealed class Card : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.Method(typeof(BattlePassRewardPageView), "InitRewardView");

        [PatchPostfix]
        static void Postfix(BattlePassReward __0, BattleBassRewardView __1)
        {
            if (
                owner
                && __0?.BattlePass?.Id.ToString() == High
                && __1.transform.IsChildOf(owner.transform)
            )
                DecorateCard(__1);
        }
    }
}
