using System;
using System.Linq;
using System.Reflection;
using EFT.InputSystem;
using EFT.UI;
using EFT.UI.Seasons;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;
using UnityEngine.UI;
using Inputs = Il2CppSystem.Collections.Generic.List<EFT.InputSystem.InputNode>;
using Object = UnityEngine.Object;

namespace Hawks.HighTableBattlePass;

// The controller and profile stay with EFT. Only UI objects are duplicated.
internal static class HighTableHub
{
    static GameObject root;
    static SeasonsHubScreen owner;
    static BattlePassPanel original,
        panel;
    static Inputs savedInputs,
        inputs;
    static object third;
    static Type passHub;
    static MethodInfo setRoot,
        listen,
        attach;
    static FieldInfo first,
        current,
        rootField,
        viewField,
        buttonField;
    static readonly MethodInfo copy = typeof(object).GetMethod(
        "MemberwiseClone",
        BindingFlags.NonPublic | BindingFlags.Instance
    );

    internal static void Enable(bool backport)
    {
        if (!backport)
        {
            new Native().Enable();
            return;
        }
        var asm = AppDomain
            .CurrentDomain.GetAssemblies()
            .Single(a => a.GetName().Name == "SPTushonka.SeasonBackport.Client");
        passHub = asm.GetType("SPTushonka.SeasonBackport.Screens.Passes.PassHub", true);
        FieldInfo Field(Type t, string n) =>
            AccessTools.Field(t, n) ?? throw new MissingFieldException(t.Name, n);
        MethodInfo Method(Type t, string n) =>
            AccessTools.Method(t, n) ?? throw new MissingMethodException(t.Name, n);
        first = Field(passHub, "_firstRoot");
        current = Field(passHub, "_root");
        var type = first.FieldType;
        rootField = Field(type, "_root");
        viewField = Field(type, "<View>k__BackingField");
        buttonField = Field(type, "<ListButton>k__BackingField");
        listen = Method(passHub, "Listen");
        setRoot = Method(passHub, "SetRoot");
        attach = Method(type, "Attach");
        new Select().Enable();
    }

    // Resolve components in the duplicate by sibling index, including equal names.
    static Transform Twin(Transform source, Transform dest, Transform part)
    {
        if (part == source)
            return dest;
        if (!part || !part.IsChildOf(source))
            throw new InvalidOperationException("External hub reference");
        return Twin(source, dest, part.parent).GetChild(part.GetSiblingIndex());
    }

    static T Map<T>(Transform source, Transform dest, T item)
        where T : Component
    {
        if (!item)
            return null;
        var result = Twin(source, dest, item.transform).GetComponent<T>();
        if (!result || result == item)
            throw new InvalidOperationException("Unmapped " + item.name);
        return result;
    }

    static Inputs MapInputs(Transform source, Transform dest, Inputs old, bool shared)
    {
        var list = new Inputs();
        for (int i = 0; i < old.Count; i++)
        {
            var item = old[i];
            if (
                shared
                && item
                && original._rewardReceivedPanel
                && item.transform.IsChildOf(original._rewardReceivedPanel.transform)
            )
                list.Add(
                    Map(
                        original._rewardReceivedPanel.transform,
                        panel._rewardReceivedPanel.transform,
                        item
                    )
                );
            else if (!item || (shared && !item.transform.IsChildOf(source)))
                list.Add(item);
            else
                list.Add(Map(source, dest, item));
        }
        return list;
    }

    static void Drop()
    {
        if (root)
        {
            root.SetActive(false);
            Object.Destroy(root);
        }
        root = null;
        owner = null;
        third = null;
        original = panel = null;
        inputs = savedInputs = null;
    }

    static void Build(SeasonsHubScreen screen, object template)
    {
        Drop();
        var source = ((GameObject)rootField.GetValue(template)).transform;
        var holder = Plugin.Box(source.parent, "HT staging", 0, 0, 0, 0, 0).gameObject;
        holder.SetActive(false);
        try
        {
            root = Object.Instantiate(source.gameObject, holder.transform, false);
            root.name = "HighTableHub";
            root.SetActive(false);
            var dest = root.transform;
            third = copy.Invoke(template, null);
            var view = copy.Invoke(viewField.GetValue(template), null);
            foreach (
                var field in view.GetType()
                    .GetFields(BindingFlags.NonPublic | BindingFlags.Instance)
            )
            {
                var value = field.GetValue(view);
                if (value is Inputs old)
                    field.SetValue(view, MapInputs(source, dest, old, false));
                else if (value is Component child && child)
                {
                    Component peer = child switch
                    {
                        DefaultUIButton x => Map(source, dest, x),
                        Tab x => Map(source, dest, x),
                        SeasonsAboutTab x => Map(source, dest, x),
                        SeasonsLeaguesTab x => Map(source, dest, x),
                        BattlePassPanel x => Map(source, dest, x),
                        _ => throw new InvalidOperationException(
                            "Unknown hub binding " + field.Name
                        ),
                    };
                    if (!peer)
                        throw new InvalidOperationException("Missing " + field.Name);
                    field.SetValue(view, peer);
                }
            }
            var selector = Map(source, dest, (Button)buttonField.GetValue(template));
            if (!selector)
                throw new InvalidOperationException("Missing High Table selector");
            rootField.SetValue(third, root);
            viewField.SetValue(third, view);
            buttonField.SetValue(third, selector);
            panel = Map(source, dest, screen._battlePassTab);
            if (
                !panel
                || !panel._rewardReceivedPanel
                || !panel._rewardReceivedPanel.transform.IsChildOf(dest)
            )
                throw new InvalidOperationException("Reward panel not isolated");
            // All backdrop elements here belong to the private copy.
            for (int i = 0; i < dest.childCount; i++)
            {
                var part = dest.GetChild(i);
                if (part.name is "Background" or "Image")
                    part.gameObject.SetActive(false);
            }
            dest.SetParent(source.parent, false);
            listen.Invoke(null, new[] { third });
            owner = screen;
        }
        finally
        {
            Object.Destroy(holder);
        }
    }

    sealed class Select : ModulePatch
    {
        protected override MethodBase GetTargetMethod() => AccessTools.Method(passHub, "Prepare");

        [PatchPostfix]
        static void After(SeasonsHubScreen __0, SeasonsHubScreen.SeasonsHubScreenController __1)
        {
            if (!Plugin.WantsHigh(__1.BattlePassController))
                return;
            var template = first.GetValue(null);
            if (template == null || current.GetValue(null) != template)
                return;
            try
            {
                if (owner != __0 || !root)
                    Build(__0, template);
                setRoot.Invoke(null, new[] { third });
                attach.Invoke(third, new object[] { __0, false });
                if (__0._battlePassTab != panel)
                    throw new InvalidOperationException("Unexpected panel");
                Debug.Log("HighTableHub: SeasonBackport attached " + PassPage.High);
            }
            catch (Exception e)
            {
                Debug.LogError("HighTableHub: " + e);
                setRoot.Invoke(null, new[] { template });
                attach.Invoke(template, new object[] { __0, false });
                Drop();
            }
        }
    }

    // Standalone EFT keeps navigation on its screen. Give the pass its own
    // panel and receipt, and route its input nodes only while it is selected.
    sealed class Native : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.Method(
                typeof(SeasonsHubScreen),
                "Show",
                new[] { typeof(SeasonsHubScreen.SeasonsHubScreenController) }
            );

        [PatchPrefix]
        static void Before(
            SeasonsHubScreen __instance,
            SeasonsHubScreen.SeasonsHubScreenController __0
        )
        {
            var screen = __instance;
            if (owner != screen)
                Drop();
            if (!Plugin.WantsHigh(__0.BattlePassController))
            {
                if (root && screen._battlePassTab == panel)
                {
                    root.SetActive(false);
                    screen._battlePassTab = original;
                    screen._children = savedInputs;
                }
                return;
            }
            try
            {
                if (!root)
                {
                    original = screen._battlePassTab;
                    savedInputs = screen._children;
                    var box = Plugin.Box(screen.transform, "HighTableHub", 0, 0, 0, 0, 0);
                    root = box.gameObject;
                    root.SetActive(false);
                    box.anchorMin = Vector2.zero;
                    box.anchorMax = Vector2.one;
                    box.offsetMin = box.offsetMax = Vector2.zero;
                    var tabs = screen.transform.Find("TabsContainer");
                    box.SetSiblingIndex((tabs ? tabs : original.transform).GetSiblingIndex());
                    panel = Object
                        .Instantiate(original.gameObject, box, false)
                        .GetComponent<BattlePassPanel>();
                    panel.gameObject.name = "BattlePassPanel";
                    var receipt = original._rewardReceivedPanel;
                    if (receipt && panel._rewardReceivedPanel == receipt)
                        panel._rewardReceivedPanel = Object
                            .Instantiate(receipt.gameObject, box, false)
                            .GetComponent<BattlePassRewardReceivedPanel>();
                    inputs = MapInputs(original.transform, panel.transform, savedInputs, true);
                    owner = screen;
                }
                screen._battlePassTab = panel;
                screen._children = inputs;
                root.SetActive(true);
            }
            catch (Exception e)
            {
                if (original)
                    screen._battlePassTab = original;
                if (savedInputs != null)
                    screen._children = savedInputs;
                Drop();
                Debug.LogError("HighTableHub standalone: " + e);
            }
        }
    }
}
