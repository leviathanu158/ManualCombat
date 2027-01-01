using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Meitou.Data.Gameplay.Combat;
using Meitou.Simulation;
using Meitou.Simulation.Combat;

namespace ManualCombat;

/// <summary>
/// The clip lengths of swings and defences. Since Meitou 0.59 a fight state keeps each one twice: whole ticks (AttackTicks, ReactTicks) and the exact
/// length, which the game goes by when it is set (0: the whole ticks count). So whoever changes a length has to change both, and whoever reads
/// one has to read the exact one first; that is done here. The same version keeps a plain block after it ended (HeldBlockTech: it still
/// stops blows until the fighter does something else) and gives up a swing to defend whatever the no-defence timer says; the hand-fought character
/// blocks only while the player does, and gives up a swing only when the player does. On an older Meitou none of this exists and nothing changes.
/// </summary>
static class Clips
{
    delegate void SlotAction(ref CombatSlot s);

    static AccessTools.StructFieldRef<CombatSlot, float>? s_attack, s_react;
    static SlotAction? s_clearHeld;
    static MethodInfo? s_aborts;
    static Func<CombatSystem, CombatTechnique, float, float, CharacterCold, float>? s_exactTicks;
    static Func<CombatSystem, CombatTechnique, float, float, CharacterCold, int>? s_ticks;
    static int s_redirected;

    /// <summary>This Meitou keeps the exact lengths (0.59 and later).</summary>
    public static bool Exact => s_attack is not null;

    /// <summary>A swing is given up whatever the no-defence timer says (0.59 and later): keeping that timer running no longer protects one.</summary>
    public static bool TimerIgnored => s_aborts is not null;

    /// <summary>Finds the members; what is missing goes into <paramref name="missing"/> (the mod then turns itself off).</summary>
    public static void Find(List<string> missing)
    {
        var cs = typeof(CombatSystem);
        var slot = typeof(CombatSlot);
        s_attack = s_react = null;
        s_clearHeld = null;
        s_aborts = null;
        s_exactTicks = null;
        s_ticks = null;
        try
        {
            var attack = AccessTools.Field(slot, "AttackExactTicks");
            var react = AccessTools.Field(slot, "ReactExactTicks");
            if (AccessTools.Method(cs, "ExactTicks") is { } exact)
                s_exactTicks = AccessTools.MethodDelegate<Func<CombatSystem, CombatTechnique, float, float, CharacterCold, float>>(exact);
            else if (AccessTools.Method(cs, "Ticks") is { } ticks)
                s_ticks = AccessTools.MethodDelegate<Func<CombatSystem, CombatTechnique, float, float, CharacterCold, int>>(ticks);
            else missing.Add("CombatSystem.ExactTicks / Ticks");

            if (attack is null != react is null) missing.Add("CombatSlot.AttackExactTicks / ReactExactTicks");
            else if (attack is not null)
            {
                s_attack = AccessTools.StructFieldRefAccess<CombatSlot, float>(attack);
                s_react = AccessTools.StructFieldRefAccess<CombatSlot, float>(react);
            }
            else if (s_exactTicks is not null) missing.Add("CombatSlot.AttackExactTicks");

            if (AccessTools.Field(slot, "HeldBlockTech") is not null)
            {
                if (AccessTools.Method(slot, "ClearHeldBlock") is { } clear)
                    s_clearHeld = (SlotAction)Delegate.CreateDelegate(typeof(SlotAction), clear);
                else missing.Add("CombatSlot.ClearHeldBlock");
            }

            // The older rule looked at the no-defence timer, which the mod keeps running through the player's swing; the newer one takes an "animal".
            if (AccessTools.Method(cs, "AbortsSwing") is { } aborts && aborts.GetParameters().Any(p => p.Name == "animal"))
            {
                if (aborts.IsStatic || !aborts.GetParameters().Select(p => p.ParameterType)
                        .SequenceEqual([slot.MakeByRefType(), typeof(bool), typeof(int), typeof(float)]))
                    missing.Add("CombatSystem.AbortsSwing's arguments");
                else s_aborts = aborts;
            }
        }
        catch (Exception e)
        {
            missing.Add("the clip lengths in CombatSystem (" + e.GetType().Name + ": " + e.Message + ")");
        }
    }

    public static string Patch(Harmony h)
    {
        if (s_aborts is null) return "swing give-up: this Meitou has the older rule, nothing to patch";
        s_redirected = 0;
        // As small as FacesBlow (TurnRules): the callers' calls are redirected, so it does not matter whether the JIT copies it into them.
        h.Patch(AccessTools.Method(typeof(CombatSystem), "SwingOn"), transpiler: new HarmonyMethod(AccessTools.Method(typeof(Clips), nameof(AbortCalls))));
        if (s_redirected == 0) throw new MissingMethodException("CombatSystem.SwingOn no longer calls AbortsSwing");
        foreach (string name in (string[])["MayAskOther", "MayDecide"])
            if (AccessTools.Method(typeof(CombatSystem), name) is { } caller)
                h.Patch(caller, transpiler: new HarmonyMethod(AccessTools.Method(typeof(Clips), nameof(AbortCalls))));
        return $"patched CombatSystem.SwingOn (your swing is given up only by you); {s_redirected} AbortsSwing calls redirected";
    }

    static IEnumerable<CodeInstruction> AbortCalls(IEnumerable<CodeInstruction> code)
    {
        var mine = AccessTools.Method(typeof(Clips), nameof(Aborts));
        foreach (var c in code)
        {
            if (c.Calls(s_aborts))
            {
                c.opcode = OpCodes.Call;
                c.operand = mine;
                s_redirected++;
            }
            yield return c;
        }
    }

    delegate bool AbortsCall(CombatSystem combat, in CombatSlot s, bool animal, int now, float incoming);
    static AbortsCall? s_abortsFn;

    /// <summary>Whether a fighter gives its swing up to defend: the game's answer, and never for the hand-fought character (a feint is the player's).</summary>
    static bool Aborts(CombatSystem combat, in CombatSlot s, bool animal, int now, float incoming)
    {
        s_abortsFn ??= AccessTools.MethodDelegate<AbortsCall>(s_aborts);
        if (!s_abortsFn(combat, in s, animal, now, incoming)) return false;
        try
        {
            if (ManualCombatSystem.ForCombat(combat) is not { Slot: >= 0 } mc) return true;
            CombatSlot[] write = CombatPatches.WriteSlots(combat), read = CombatPatches.ReadSlots(combat);
            ref var asked = ref Unsafe.AsRef(in s);
            bool own = mc.Slot < write.Length && Unsafe.AreSame(ref asked, ref write[mc.Slot])
                || mc.Slot < read.Length && Unsafe.AreSame(ref asked, ref read[mc.Slot]);
            return !own;
        }
        catch (Exception e)
        {
            ManualCombatMod.LogException("CombatSystem.AbortsSwing", e);
            return true;
        }
    }

    /// <summary>The length in ticks the game goes by for the swing under way.</summary>
    public static float Attack(in CombatSlot s) =>
        s_attack is { } f && f(ref Unsafe.AsRef(in s)) is > 0 and var exact ? exact : s.AttackTicks;

    /// <summary>The length in ticks the game goes by for the defence under way.</summary>
    public static float React(in CombatSlot s) =>
        s_react is { } f && f(ref Unsafe.AsRef(in s)) is > 0 and var exact ? exact : s.ReactTicks;

    /// <summary>Gives the swing under way a length of <paramref name="ticks"/> (the exact one is dropped, so this counts).</summary>
    public static void SetAttack(ref CombatSlot s, int ticks)
    {
        s.AttackTicks = ticks;
        if (s_attack is { } f) f(ref s) = 0;
    }

    /// <summary>Gives the defence under way a length of <paramref name="ticks"/>.</summary>
    public static void SetReact(ref CombatSlot s, int ticks)
    {
        s.ReactTicks = ticks;
        if (s_react is { } f) f(ref s) = 0;
    }

    /// <summary>Forgets a block that ended or was let go: it stops no more blows.</summary>
    public static void ForgetBlock(ref CombatSlot s) => s_clearHeld?.Invoke(ref s);

    /// <summary>The whole ticks a technique's clip takes at <paramref name="rate"/> (the combat system's own reckoning).</summary>
    public static int Ticks(CombatSystem combat, CombatTechnique tech, float rate, float dt, CharacterCold cold) =>
        s_exactTicks is { } exact ? Math.Max(2, (int)MathF.Ceiling(exact(combat, tech, rate, dt, cold))) : s_ticks!(combat, tech, rate, dt, cold);
}
