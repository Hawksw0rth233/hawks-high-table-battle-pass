using System;
using System.IO;
using System.Reflection;
using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;
using FC = EFT.Player.FirearmController;

namespace Hawks.HighTableBattlePass;

internal static partial class CompoundBow
{
    // Keep EFT's inventory transactions and magazine callbacks on the actual operation.
    internal sealed class SwapStart : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.DeclaredMethod(
                typeof(FC.ReloadExternalMagOperation),
                nameof(FC.ReloadExternalMagOperation.Start),
                new[] { typeof(FC.ReloadExternalMagResult), typeof(Comfort.Common.Callback) }
            )
            ?? throw new MissingMethodException(
                "ReloadExternalMagOperation.Start(ReloadExternalMagResult, Callback)"
            );

        [PatchPostfix]
        static void Postfix(FC.ReloadExternalMagOperation __instance)
        {
            if (
                __instance.Controller == null
                || !controllers.TryGetValue(__instance.Controller.Pointer, out var s)
                || s.stowing
            )
                return;
            if (IsReplica(s.Controller._player))
                return;
            s.Cancel();
            s.swapAt = Time.time;
            s.swap = __instance;
            s.stage = 0;
            s.Play("RX8Swap");
        }
    }

    sealed partial class State
    {
        // The bow has its own draw clip. Complete only the native draw that started this rig.
        internal IntPtr rxDraw;
        float drawAt;
        int drawStep;

        internal void WatchDraw(FC.SpawnOperation op)
        {
            drawAt = Time.time;
            if (
                !Controller._player.IsYourPlayer
                || Controller.Weapon.GetCurrentMagazine()?.TemplateId != "53e1102880c1ff94caf4d74e"
            )
                return;
            rxDraw = op.Pointer;
            log.LogInfo(
                $"RX8 draw: spawn={Controller.IsInSpawnOperation()}, loaded={Loaded}, arrows={Controller.Weapon.GetCurrentMagazine()?.Count}"
            );
        }

        bool FinishDraw()
        {
            if (rxDraw == IntPtr.Zero)
                return false;
            var current = Controller.CurrentOperation;
            if (current?.Pointer != rxDraw || !Controller.IsInSpawnOperation())
            {
                rxDraw = IntPtr.Zero;
                log.LogInfo(
                    $"RX8 draw complete: operation={current?.GetIl2CppType()?.Name}, loaded={Loaded}"
                );
                return false;
            }
            float duration = Rig != null ? Rig.Find("GetWeaponInitial").Duration : 112f / 60f;
            if (Time.time - drawAt < duration)
                return false;
            var op = current.TryCast<FC.SpawnOperation>();
            if (op == null)
                return false;
            if (drawStep == 0)
            {
                drawStep = 1;
                log.LogInfo("RX8 draw ended with pending SpawnOperation; completing native draw");
                op.FastForward();
            }
            else if (drawStep == 1)
            {
                drawStep = 2;
                op.OnIdleStartEvent();
            }
            else if (drawStep == 2)
            {
                drawStep = 3;
                log.LogWarning("RX8 still in SpawnOperation after native idle event");
            }
            else
                return false;
            return true;
        }

        internal FC.ReloadExternalMagOperation swap;
        internal float swapAt;
        internal int stage;
        IntPtr shotOperation;
        float shotEnd;
        const string RxMagazine = "53e1102880c1ff94caf4d74e";
        FC.InsertMagOperation inserting;
        float insertAt;
        int insertStage;

        // An in-place reload may chain PullOutMag -> InsertMag without a swap Start.
        // Follow the actual operation even while the visual rig is being rebuilt.
        bool AdvanceInsertion()
        {
            if (!Controller._player.IsYourPlayer)
                return false;
            var current = Controller.CurrentOperation;
            var op = current?.TryCast<FC.InsertMagOperation>();
            if (inserting != null && current?.Pointer != inserting.Pointer)
            {
                log.LogInfo(
                    $"RX8 insertion ended: next={current?.GetIl2CppType()?.Name}, loaded={Loaded}"
                );
                inserting = null;
                nextCheck = 0;
                if (!stowing && Action == "RX8Insert")
                    Play("Idle");
            }
            if (op == null)
                return false;
            if (inserting == null)
            {
                if (op._insertMagResult?.Magazine?.TemplateId != RxMagazine)
                    return false;
                Cancel();
                afterRelax = null;
                shotEnd = nextRxDraw = 0;
                swap = null;
                inserting = op;
                insertAt = Time.time;
                insertStage = 0;
                if (!stowing)
                    Play("RX8Insert");
            }
            bool Active() => Controller.CurrentOperation?.Pointer == op.Pointer;
            float time = 1.9333333f + Time.time - insertAt;
            if (Active() && insertStage == 0)
            {
                insertStage = 1;
                if (!op._magAppeared)
                    op.OnMagAppeared();
            }
            if (Active() && insertStage == 1 && time >= 2.2666392f)
            {
                insertStage = 2;
                if (!op._magInserted)
                    op.OnMagInsertedToWeapon();
                if (!stowing)
                    PlayCue("MagIn");
            }
            if (Active() && insertStage < 3 && (stowing || time >= 3.0464823f))
            {
                insertStage = 3;
                op.FastForward();
            }
            if (Active() && insertStage == 3 && time >= 116f / 30f && op._magInserted)
            {
                insertStage = 4;
                op.SwitchToIdlingState();
            }
            // A removal can have detached the visual carrier on this same rig.
            var fitted = Controller.Weapon.GetCurrentMagazine();
            if (
                !stowing
                && fitted?.TemplateId == RxMagazine
                && (Rig == null || magazine != fitted.Pointer)
            )
            {
                if (Rig != null)
                {
                    Rig.Dispose();
                    Rig = null;
                    Attempts = 0;
                }
                Bind();
            }
            if (!stowing && Rig != null && time < 116f / 30f)
            {
                Rig.Aiming = false;
                Rig.Pose(Rig.Find("FullBowOn"), 0, false, "RX8Swap", time);
            }
            return !stowing;
        }

        FC.PullOutMagOperation removing;
        float removeAt;
        bool removeCue;

        bool AdvanceRemoval()
        {
            if (IsReplica(Controller._player))
                return false;
            if (removing == null && magazine == IntPtr.Zero && Rig != null)
                return false;
            var op = Controller.CurrentOperation?.TryCast<FC.PullOutMagOperation>();
            if (
                op != null
                && removing == null
                && (
                    magazine != IntPtr.Zero
                    || Controller.Weapon.GetCurrentMagazine()?.TemplateId
                        == "53e1102880c1ff94caf4d74e"
                )
            )
            {
                Cancel();
                swap = null;
                shotEnd = nextRxDraw = 0;
                removing = op;
                removeAt = Time.time;
                removeCue = false;
                Play("RX8Remove");
            }
            if (removing == null)
                return false;
            float elapsed = Time.time - removeAt;
            bool Active() => Controller.CurrentOperation?.Pointer == removing.Pointer;
            if (Active() && !stowing && Rig != null && elapsed < 1.9333333f)
            {
                if (!removeCue && elapsed >= .4840219f)
                {
                    removeCue = true;
                    if (!removing._isMagPulledOut)
                        removing.OnMagPulledOutFromWeapon();
                    PlayCue("MagOut");
                }
                if (Active())
                {
                    Rig.Aiming = false;
                    Rig.Pose(Rig.Find("FullBowOn"), 0, false, "RX8Swap", elapsed);
                    return true;
                }
            }
            // Complete the real inventory operation, never manufacture a replacement item.
            if (Active() && removing._isMagPulledOut && !removing._isMagPutToRig)
                removing.OnMagPuttedToRig();
            if (Active())
                removing.FastForward();
            log.LogInfo(
                $"RX8 removal ended: next={Controller.CurrentOperation?.GetIl2CppType()?.Name}"
            );
            removing = null;
            if (!stowing && Rig != null && Controller.Weapon.GetCurrentMagazine() == null)
            {
                Rig.DetachCarrier();
                magazine = IntPtr.Zero;
                nextCheck = Time.time + .22f;
            }
            else
                nextCheck = 0;
            if (!stowing && Action == "RX8Remove")
                Play("Idle");
            return false;
        }

        bool Swapping => swap != null || removing != null || inserting != null;

        bool AdvanceSwap()
        {
            if (swap == null)
                return false;
            float time = Time.time - swapAt;
            if (
                stowing
                || (
                    time < 3.0464823f
                    && Controller._isInventoryOpened
                    && Controller.CurrentOperation?.Pointer != swap.Pointer
                )
            )
            {
                swap = null;
                Play("Idle");
                return false;
            }
            bool Active() => swap != null && Controller.CurrentOperation?.Pointer == swap.Pointer;
            if (stage == 0 && time >= .4840219f)
            {
                stage++;
                PlayCue("MagOut");
                if (Active() && !swap._magPulledOutFromWeapon)
                    swap.OnMagPulledOutFromWeapon();
            }
            if (stage == 1 && time >= 1.9333333f)
            {
                stage++;
                if (Active() && !swap._magPuttedToRig)
                    swap.OnMagPuttedToRig();
                if (Active() && !swap._magAppeared)
                    swap.OnMagAppeared();
            }
            if (stage == 2 && time >= 2.2666392f)
            {
                stage++;
                PlayCue("MagIn");
                if (Active() && !swap._magInsertedToWeapon)
                    swap.OnMagInsertedToWeapon();
            }
            if (Active() && stage == 3 && time >= 3.0464823f)
            {
                stage++;
                swap.FastForward();
            }
            if (time >= 116f / 30f && Active() && stage == 4)
            {
                stage = 5;
                swap.OnIdleStartEvent();
            }
            if (time >= 116f / 30f)
            {
                var next = Controller.Weapon.GetCurrentMagazine();
                if (magazine != IntPtr.Zero && next?.TemplateId == "53e1102880c1ff94caf4d74e")
                    magazine = next.Pointer;
                swap = null;
                Play("Idle");
                return false;
            }
            if (Rig == null)
                return true;
            Rig.Aiming = false;
            Rig.Pose(Rig.Find("FullBowOn"), 0, false, "RX8Swap", time);
            return true;
        }

        void FinishRX8Shot()
        {
            if (shotEnd <= 0 || Time.time < shotEnd)
                return;
            shotEnd = 0;
            if (!Controller._player.IsYourPlayer || stowing || Swapping)
                return;
            var op = Controller.CurrentOperation?.TryCast<FC.FireOperation>();
            if (op != null && op.Pointer == shotOperation)
                op.FastForward();
        }
    }

    // The profile renderer never enters FirearmController.SpawnOperation.
    internal sealed class MenuPosture : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.Method(typeof(MenuPlayerPoser), "LateUpdate");

        [PatchPostfix]
        static void Postfix(MenuPlayerPoser __instance)
        {
            var pose = __instance.GetComponent<BowMenuArms>();
            if (pose && pose.enabled)
                pose.Correct();
        }
    }

    internal sealed class MenuBow : ModulePatch
    {
        protected override MethodBase GetTargetMethod() =>
            AccessTools.Method(typeof(MenuPlayerPoser), "ChangeWeapon");

        // ChangeWeapon's sixth argument controls the menu's random action pool.
        // Pass the selection through this call only, including on pooled previews.
        [PatchPrefix]
        static void Prefix(TransformLinks __2, ref bool __5, out Transform __state)
        {
            __state = null;
            if (!__2)
                return;
            foreach (var node in __2.GetComponentsInChildren<Transform>(true))
            {
                if (node.name != "ht_compound_LOD0" && node.name != "ht_compound_LOD1")
                    continue;
                if (!__state)
                    __state = node;
                if (node.gameObject.activeInHierarchy)
                {
                    __state = node;
                    break;
                }
            }
            if (__state)
                __5 = false;
        }

        [PatchPostfix]
        static void Postfix(MenuPlayerPoser __instance, Transform __state)
        {
            var old = __instance.GetComponent<BowMenuArms>();
            if (old)
                old.enabled = false;
            if (!__state)
                return;
            var driver = old ? old : __instance.gameObject.AddComponent<BowMenuArms>();
            driver.Set(__instance, __state);
        }
    }
}

public sealed class BowMenuArms(IntPtr ptr) : MonoBehaviour(ptr)
{
    MenuPlayerPoser poser;
    Transform bow;
    Transform magSeat,
        magBody,
        limbSeat;
    Transform chamber,
        nockedHolder,
        nockedShaft;
    float nextMagSearch;
    readonly System.Collections.Generic.List<MeshFilter> menuArrows = new();
    int menuChildren = -1;

    internal void Set(MenuPlayerPoser p, Transform t)
    {
        poser = p;
        bow = t;
        enabled = true;
        limbSeat = t.parent.Find("mod_barrel");
        chamber = t.parent.Find("patron_in_weapon_000");
        nockedHolder = nockedShaft = null;
        magSeat = t.parent.Find("mod_magazine");
        magBody = null;
        nextMagSearch = 0;
        menuArrows.Clear();
        menuChildren = -1;
    }

    void SeatNockedArrow()
    {
        if (!chamber || !limbSeat || chamber.childCount == 0)
        {
            nockedHolder = nockedShaft = null;
            return;
        }
        // The chamber is independent of the detachable RX8. Rebind after pooling.
        if (
            !nockedHolder
            || nockedHolder.parent != chamber
            || !nockedShaft
            || !nockedShaft.IsChildOf(nockedHolder)
            || !nockedHolder.gameObject.activeInHierarchy
        )
        {
            nockedHolder = nockedShaft = null;
            foreach (var mesh in chamber.GetComponentsInChildren<MeshFilter>(true))
            {
                if (
                    !mesh.sharedMesh
                    || !mesh.sharedMesh.name.StartsWith(
                        "hawks_delta_arrow_",
                        StringComparison.Ordinal
                    )
                )
                    continue;
                var holder = mesh.transform;
                while (holder.parent && holder.parent != chamber)
                    holder = holder.parent;
                if (holder.parent != chamber || !holder.gameObject.activeInHierarchy)
                    continue;
                nockedHolder = holder;
                nockedShaft = mesh.transform;
                break;
            }
        }
        if (nockedShaft)
            CompoundBow.AlignNock(bow.parent, limbSeat, nockedHolder, nockedShaft);
    }

    void SeatRX8(Transform palm)
    {
        if (!limbSeat || !magSeat)
            return;
        // The menu poser can drive the magazine with the support hand.
        // Restore Mag_point relative to BowLimb_point after the arm solve.
        var body = bow.parent;
        var pos = body.TransformPoint(limbSeat.localPosition + new Vector3(0, .03773f, 0));
        magSeat.SetPositionAndRotation(
            pos,
            body.rotation * Quaternion.AngleAxis(-90f, Vector3.right)
        );
        if (!magBody || !magBody.gameObject.activeInHierarchy)
        {
            if (Time.unscaledTime < nextMagSearch)
                return;
            nextMagSearch = Time.unscaledTime + .5f;
            menuChildren = -1;
            magBody = FindMagazine(magSeat);
            if (!magBody && palm)
                magBody = FindMagazine(palm);
        }
        // EFT adds +90 degrees on mounting the magazine prefab.
        if (magBody && (magBody.IsChildOf(magSeat) || (palm && magBody.IsChildOf(palm))))
        {
            magBody.SetPositionAndRotation(pos, body.rotation);
            // The character selection model can receive its pooled rounds after ChangeWeapon.
            int count = magBody.hierarchyCount;
            if (menuChildren != count || Time.unscaledTime >= nextMagSearch)
            {
                menuChildren = count;
                nextMagSearch = Time.unscaledTime + .5f;
                menuArrows.Clear();
                foreach (var mesh in magBody.GetComponentsInChildren<MeshFilter>(true))
                    if (mesh.sharedMesh && mesh.sharedMesh.name.StartsWith("hawks_delta_arrow_"))
                        menuArrows.Add(mesh);
            }
            foreach (var mesh in menuArrows)
                if (mesh && mesh.transform.IsChildOf(magBody))
                    CompoundBow.SeatMagazineArrow(magBody, mesh, true);
        }
    }

    static Transform FindMagazine(Transform root)
    {
        foreach (var mesh in root.GetComponentsInChildren<MeshFilter>(false))
            if (mesh.name == "ht_bow_mag6_LOD0" || mesh.name == "ht_bow_mag6_LOD1")
                return mesh.transform.parent;
        return null;
    }

    internal void Correct()
    {
        if (!enabled || !poser || !bow || !bow.parent || !bow.parent.gameObject.activeInHierarchy)
            return;
        var bones = poser.PBones;
        if (bones == null)
            return;
        Lower(bones.RightPalm);
        Lower(bones.LeftPalm, true);
        SeatNockedArrow();
        SeatRX8(bones.LeftPalm);
    }

    void Lower(Transform hand, bool support = false)
    {
        if (!hand)
            return;
        Transform elbow = null;
        for (var t = hand.parent; t; t = t.parent)
        {
            if (t.name.EndsWith("Forearm1", StringComparison.Ordinal))
                elbow = t;
            if (!t.name.EndsWith("Upperarm", StringComparison.Ordinal))
                continue;
            if (!elbow)
                return;
            var axis = (hand.position - t.position).normalized;
            var pole = Vector3.ProjectOnPlane(elbow.position - t.position, axis);
            var down = Vector3.ProjectOnPlane(Vector3.down, axis);
            if (pole.sqrMagnitude < 1e-8f || down.sqrMagnitude < .01f)
                return;
            float angle = Vector3.SignedAngle(down, pole, axis);
            float limit =
                Mathf.Acos(
                    Mathf.Clamp(
                        Vector3.Dot(axis, elbow.position - t.position)
                            * axis.y
                            / (pole.magnitude * down.magnitude),
                        -1,
                        1
                    )
                ) * Mathf.Rad2Deg;
            limit = Mathf.Min(60f, limit);
            if (support)
            {
                // Profile and gear preview use a separate poser. Preserve the palm contact.
                var rest = Vector3.ProjectOnPlane(
                    Vector3.down - .48f * poser.transform.right,
                    axis
                );
                if (rest.sqrMagnitude > .01f)
                {
                    float target = Mathf.Clamp(
                        Vector3.SignedAngle(down, rest, axis),
                        -limit,
                        limit
                    );
                    var keep = hand.rotation;
                    t.rotation =
                        Quaternion.AngleAxis(Mathf.DeltaAngle(angle, target), axis) * t.rotation;
                    hand.rotation = keep;
                    return;
                }
            }
            if (Mathf.Abs(angle) <= limit)
                return;
            var wrist = hand.rotation;
            t.rotation =
                Quaternion.AngleAxis(Mathf.Clamp(angle, -limit, limit) - angle, axis) * t.rotation;
            hand.rotation = wrist;
            return;
        }
    }
}

internal sealed partial class BowRig
{
    internal void DetachCarrier()
    {
        if (!hasRX)
            return;
        int slot = Array.IndexOf(motion.Names, "delta_Spec_RX8Mag_36");
        if (slot >= 0)
            equipped.SetTriangles(Array.Empty<int>(), slot, false);
        hasRX = false;
        outline.Clear();
        ReleaseCopies();
    }

    float seatWeight;
    bool seated => seatWeight > 0;
    Transform rxBone,
        rxRelease,
        rxTrigger,
        rxPull;

    internal static class RxTracks
    {
        internal static readonly byte[] Labels;
        internal static readonly System.Collections.Generic.Dictionary<string, float[]> Poses =
                new(),
            Hands = new();

        static RxTracks()
        {
            using var br = new BinaryReader(
                typeof(BowRig).Assembly.GetManifestResourceStream("ht_rx8_motion")
            );
            Labels = br.ReadBytes(br.ReadInt32());
            int count = br.ReadInt32();
            for (int i = 0; i < count; i++)
            {
                int n = br.ReadInt32(),
                    frames = br.ReadInt32();
                string key = System.Text.Encoding.UTF8.GetString(br.ReadBytes(n));
                var fp = new float[frames * 121];
                var tp = new float[fp.Length];
                var poses = new float[frames * 21];
                for (int j = 0; j < frames; j++)
                {
                    Buffer.BlockCopy(br.ReadBytes(484), 0, fp, j * 484, 484);
                    Buffer.BlockCopy(br.ReadBytes(484), 0, tp, j * 484, 484);
                    Buffer.BlockCopy(br.ReadBytes(84), 0, poses, j * 84, 84);
                }
                Hands.Add("ht_compound_1P_" + key, fp);
                Hands.Add("ht_compound_3P_" + key, tp);
                Poses.Add(key, poses);
            }
            if (br.BaseStream.Position != br.BaseStream.Length)
                throw new InvalidDataException("RX8 motion");
        }

        internal static float Length(string action) =>
            Poses.TryGetValue("RX8" + action, out var values) ? (values.Length / 21 - 1) / 60f : 0f;
    }

    readonly Vector3[] fromPos = new Vector3[3];
    readonly Quaternion[] fromRot = new Quaternion[3];
    string priorRx;
    float blendStart,
        carrierTransition;

    void PositionMagazine(string action, float time)
    {
        seatWeight =
            action == "RX8Swap"
                ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(3.0464823f, 116f / 30f, time))
                : 0;
        if (!hasRX)
            return;
        if (!RxTracks.Poses.TryGetValue(action, out var carrier))
        {
            action = "RX8Idle";
            carrier = RxTracks.Poses[action];
        }
        bool change = action != priorRx;
        if (change)
        {
            blendStart = priorRx == null ? -1 : Time.time;
            carrierTransition = action == "RX8Swap" || priorRx == "RX8Swap" ? .18f : .085f;
        }
        priorRx = action;
        float blend = Mathf.SmoothStep(0, 1, (Time.time - blendStart) / carrierTransition);
        int last = carrier.Length / 21 - 1;
        float tick = Mathf.Clamp(time * 60, 0, last);
        int i = (int)tick,
            j = Math.Min(i + 1, last);
        Vector3 V(int k) => new(carrier[k], carrier[k + 1], carrier[k + 2]);
        Quaternion Q(int k) => new(carrier[k + 3], carrier[k + 4], carrier[k + 5], carrier[k + 6]);
        void Set(Transform tr, int index)
        {
            if (change)
            {
                fromPos[index] = tr.localPosition;
                fromRot[index] = tr.localRotation;
            }
            int a = i * 21 + index * 7,
                b = j * 21 + index * 7;
            tr.localPosition = Vector3.Lerp(
                fromPos[index],
                Vector3.Lerp(V(a), V(b), tick - i),
                blend
            );
            tr.localRotation = Quaternion.Slerp(
                fromRot[index],
                Quaternion.Slerp(Q(a), Q(b), tick - i),
                blend
            );
        }
        // The source carrier track is the draw stroke. Only magazine handling
        // detaches the housing. Unload uses the outgoing portion of RX8Swap.
        Set(rxPull, 0);
        Set(rxRelease, 1);
        Set(rxTrigger, 2);
        bool detached = action == "RX8Swap";
        rxBone.localPosition = detached ? rxPull.localPosition : Vector3.zero;
        rxBone.localRotation = detached ? rxPull.localRotation : Quaternion.identity;
    }
}
