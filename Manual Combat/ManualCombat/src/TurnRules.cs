using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Meitou.Simulation;
using Meitou.Simulation.Combat;

namespace ManualCombat;

/// <summary>
/// The turn-taking Meitou has since 0.44-0.49 (as in Kenshi itself): a fighter asks its target before it swings (CombatSystem.Asks), one told to
/// defend asks nobody for half a second (CombatSlot.AskTick), one that may not swing yet circles and asks from there (CirclesIn), and the winner of
/// an ask walks in to swing (Approaching). The hand-fought character does none of this by itself: it asks only for a press of the player's, and an
/// asked swing starts under the mod's own rules. On an older Meitou there is nothing to patch (<see cref="On"/> is false); the new members are named
/// only in methods that never run there.
/// </summary>
static class TurnRules
{
    /// <summary>This Meitou takes turns the new way.</summary>
    public static bool On { get; private set; }

    static MethodInfo s_asks = null!, s_circlesIn = null!, s_facesBlow = null!, s_incoming = null!;
    static Func<CombatSystem, int, bool> s_inMeleeFight = null!;
    static Func<CombatSystem, World, int, int, CharacterCold, int, bool> s_hasSlot = null!;
    static Func<CombatSystem, World, int, int, int, bool> s_facesBlowFn = null!;

    /// <summary>Finds the new members; what is missing goes into <paramref name="missing"/> (the mod then turns itself off).</summary>
    public static void Find(List<string> missing)
    {
        On = false;
        var slot = typeof(CombatSlot);
        if (slot.GetField("AskTick") is null) return;
        if (slot.GetField("Approaching") is null) missing.Add("CombatSlot.Approaching");

        var cs = typeof(CombatSystem);
        s_asks = Need(cs, "Asks", missing, "world", "i", "s", "cold", "now");
        s_circlesIn = Need(cs, "CirclesIn", missing, "world", "i");
        s_facesBlow = Need(cs, "FacesBlow", missing, "world", "asker", "t");
        s_incoming = Need(cs, "Incoming", missing, "world", "i", "now");
        if (s_incoming is not null && s_incoming.ReturnType != typeof(float)) missing.Add("CombatSystem.Incoming's answer");
        try
        {
            s_inMeleeFight = AccessTools.MethodDelegate<Func<CombatSystem, int, bool>>(AccessTools.Method(cs, "InMeleeFight", [typeof(int)]));
            s_hasSlot = AccessTools.MethodDelegate<Func<CombatSystem, World, int, int, CharacterCold, int, bool>>(AccessTools.Method(cs, "HasSlot"));
            s_facesBlowFn = AccessTools.MethodDelegate<Func<CombatSystem, World, int, int, int, bool>>(s_facesBlow);
        }
        catch (Exception e)
        {
            missing.Add("CombatSystem.InMeleeFight / HasSlot / FacesBlow (" + e.GetType().Name + ")");
        }
        On = missing.Count == 0;
    }

    static MethodInfo Need(Type type, string name, List<string> missing, params string[] parameters)
    {
        var m = AccessTools.Method(type, name);
        if (m is null) missing.Add("CombatSystem." + name);
        else
            foreach (string p in parameters)
                if (!m.GetParameters().Any(q => q.Name == p)) missing.Add($"CombatSystem.{name}'s {p}");
        return m!;
    }

    public static string Patch(Harmony h)
    {
        if (!On) return "turn-taking: this Meitou has the older rules, nothing to patch";
        // FacesBlow is so small that the JIT copies it into its callers, where a patch on it never runs: each caller's call is redirected instead.
        var faces = new HarmonyMethod(AccessTools.Method(typeof(TurnRules), nameof(FacesBlowCalls)));
        s_redirected = 0;
        h.Patch(s_asks, postfix: new HarmonyMethod(AccessTools.Method(typeof(TurnRules), nameof(AsksPostfix))), transpiler: faces);
        bool asks = s_redirected > 0;
        h.Patch(s_circlesIn, prefix: new HarmonyMethod(AccessTools.Method(typeof(TurnRules), nameof(CirclesInPrefix))), transpiler: faces);
        foreach (string name in (string[])["CircleTakesSlot", "MayAskOther"])
            if (AccessTools.Method(typeof(CombatSystem), name) is { } caller) h.Patch(caller, transpiler: faces);
        h.Patch(s_incoming, postfix: new HarmonyMethod(AccessTools.Method(typeof(TurnRules), nameof(IncomingPostfix))));
        return "patched CombatSystem.Asks / CirclesIn / Incoming (turn-taking); "
            + (asks ? $"{s_redirected} FacesBlow calls redirected" : "enemies taking their turn against a held swing unavailable in this Meitou version (FacesBlow)");
    }

    /// <summary>The player asked for a swing: a wait to ask again is over, and the character does not circle but goes for it.</summary>
    public static void ReadyToAsk(ref CombatSlot s)
    {
        if (On) ReadyNow(ref s);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void ReadyNow(ref CombatSlot s)
    {
        s.AskTick = 0;
        s.CircleState = false;
    }

    /// <summary>The fighter's wait before it asks again is dropped (an enemy let off to take its turn).</summary>
    public static void ClearWait(ref CombatSlot s)
    {
        if (On) ClearNow(ref s);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void ClearNow(ref CombatSlot s) => s.AskTick = 0;

    /// <summary>Ticks until the fighter may ask for its turn again (the test report's); 0 on an older Meitou.</summary>
    public static int AskIn(in CombatSlot s, int now) => On ? AskLeft(in s, now) : 0;
    [MethodImpl(MethodImplOptions.NoInlining)]
    static int AskLeft(in CombatSlot s, int now) => s.AskTick - now;

    /// <summary>The hand-fought character never walks in to swing by itself (that would also keep it from blocking): the mod's own step-in does.</summary>
    public static void NoApproach(ref CombatSlot s)
    {
        if (On) NoApproachNow(ref s);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void NoApproachNow(ref CombatSlot s) => s.Approaching = false;

    /// <summary>
    /// The hand-fought character's ask, turned down by the game, is granted under the mod's rules: out of ask range with "Swing even out of reach"
    /// (a whiff), into a blow on its way with chambering on (a chamber in time, a hit taken if late). Never through a wall or closed door. Its target
    /// is not told to defend (it did not answer), so its own swing goes on.
    /// </summary>
    static void AsksPostfix(CombatSystem __instance, World world, int i, ref CombatSlot s, int now, ref bool __result)
    {
        try
        {
            if (__result) return;
            var mc = ManualCombatSystem.For(world);
            if (mc is null || !mc.Controls(world, i) || !mc.SkipInitiative) return;
            int t = s.TargetSlot;
            if ((uint)t >= (uint)world.Characters.Previous.Length || world.Characters.Cold(t) is not { } tc) return;
            if (!s.Ranged && !__instance.SteersAt(world, i, t)) return;
            if (!mc.SwingAnyway && CombatPatches.AskedOutOfReach) return;
            if (s_inMeleeFight(__instance, t))
            {
                if (!s_hasSlot(__instance, world, i, t, tc, now)) return;
                if (!mc.ChamberOn && s_facesBlowFn(__instance, world, i, t, now)) return;
            }

            __result = true;
            s.SlotFree = true;   // the target granted no attack slot
            s.AskTick = 0;
            if (s.YieldTo == t) s.YieldUntil = now;
        }
        catch (Exception e)
        {
            ManualCombatMod.LogException("CombatSystem.Asks postfix", e);
        }
    }

    /// <summary>
    /// Circling, a fighter asks its target every tick, which tells the target to defend when it wins. The hand-fought character circles whenever the
    /// player asks for nothing, so it never asks here (it would keep its enemy on the defence for good); a press goes through StartAttack.
    /// </summary>
    static bool CirclesInPrefix(World world, int i, ref bool __result)
    {
        try
        {
            if (ManualCombatSystem.For(world) is not { } mc || !mc.Controls(world, i)) return true;
            __result = false;
            return false;
        }
        catch (Exception e)
        {
            ManualCombatMod.LogException("CombatSystem.CirclesIn prefix", e);
            return true;
        }
    }

    /// <summary>
    /// A swing the player has held past the enemies' guard time is no blow on its way any more (<see cref="ManualCombatSystem.HeldReady"/>): the
    /// enemies may ask for their turn.
    /// </summary>
    static bool Faces(CombatSystem combat, World world, int asker, int t, int now)
    {
        bool faces = s_facesBlowFn(combat, world, asker, t, now);
        try
        {
            return faces && !(ManualCombatSystem.For(world) is { HeldReady: true } mc && mc.Controls(world, t) && !mc.Controls(world, asker));
        }
        catch (Exception e)
        {
            ManualCombatMod.LogException("CombatSystem.FacesBlow", e);
            return faces;
        }
    }

    static int s_redirected;

    static IEnumerable<CodeInstruction> FacesBlowCalls(IEnumerable<CodeInstruction> code)
    {
        var mine = AccessTools.Method(typeof(TurnRules), nameof(Faces));
        foreach (var c in code)
        {
            if (c.Calls(s_facesBlow))
            {
                c.opcode = System.Reflection.Emit.OpCodes.Call;
                c.operand = mine;
                s_redirected++;
            }
            yield return c;
        }
    }

    /// <summary>
    /// The same for how far the most advanced swing at a fighter is: a blow on its way keeps a fighter from walking in to swing, so an enemy out of
    /// its weapon's reach would stand guarding against a held swing for as long as it is held. Any other swing at it still counts. (Its guard goes
    /// by the swing itself, so it still blocks when the player lets go.)
    /// </summary>
    static void IncomingPostfix(CombatSystem __instance, World world, int i, int now, ref float __result)
    {
        try
        {
            if (__result <= 0 || ManualCombatSystem.For(world) is not { HeldReady: true } mc || mc.Controls(world, i)) return;
            var read = CombatPatches.ReadSlots(__instance);
            var prev = world.Characters.Previous;
            int me = mc.Slot, generation = prev[i].Generation;
            if ((uint)me >= (uint)read.Length || read[me].TargetSlot != i || read[me].TargetGeneration != generation) return;

            const float reach2 = CombatTuning.ReactionScanRadius * CombatTuning.ReactionScanRadius;
            float most = -1;
            for (int c = 0; c < read.Length && c < prev.Length; c++)
            {
                if (c == i || c == me) continue;
                ref readonly var a = ref read[c];
                if (a.TargetSlot != i || a.TargetGeneration != generation || a.AttackTech < 0 || a.NextBlow == 0 || a.AttackTicks <= 0) continue;
                float dx = prev[c].Position.X - prev[i].Position.X, dz = prev[c].Position.Z - prev[i].Position.Z;
                if (dx * dx + dz * dz > reach2 || CombatPatches.Technique(__instance, a.AttackTech) is not { } tech) continue;
                float strike = tech.StrikeProgress(a.NextBlow), clip = Math.Clamp((now - a.AttackStart) / Clips.Attack(in a), 0, 1);
                float v = strike > 0 ? clip / strike : 1;
                if (v is > 0 and < 1) most = MathF.Max(most, v);
            }
            __result = most;
        }
        catch (Exception e)
        {
            ManualCombatMod.LogException("CombatSystem.Incoming postfix", e);
        }
    }
}
