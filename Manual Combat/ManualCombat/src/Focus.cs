using HarmonyLib;
using Meitou.Simulation;
using Meitou.Simulation.Combat;

namespace ManualCombat;

/// <summary>
/// The target lock under Meitou 0.60's rules (0.9.48). A fight the player picked (CombatSlot.Picked) remembers whom in TaskSlot: the game now
/// turns such a fighter on whoever yields to it or is blocked by it and brings it back to TaskSlot at its next pick, and ends the whole fight
/// when TaskSlot goes down. So the mod's lock has to name its target there too, stays on it (the older rule), and is given up when that target
/// goes down, so the fight goes on with the next enemy. On an older Meitou nothing here does anything.
/// </summary>
static class Focus
{
    /// <summary>This Meitou returns a picked fight to TaskSlot (0.60 and later).</summary>
    public static bool Tasked { get; private set; }
    /// <summary>This Meitou keeps a full swing going until the no-defence timer (DefendReadyTick) has run out (0.61 and later).</summary>
    public static bool SwingWaits { get; private set; }

    public static string Patch(Harmony h)
    {
        var cs = typeof(CombatSystem);
        Tasked = AccessTools.Method(cs, "ValidTarget") is not null;
        SwingWaits = AccessTools.Method(cs, "SwingEnd") is { IsStatic: false };
        if (!Tasked) return "target lock: this Meitou has the older rule, nothing to patch";
        if (AccessTools.Method(cs, "TurnOnYielder") is not { } turn || turn.ReturnType != typeof(bool)
            || !new[] { "s", "cold", "fighting" }.All(n => turn.GetParameters().Any(p => p.Name == n)))
            return "target lock: CombatSystem.TurnOnYielder not found, an enemy that yields may take the lock for a tick";
        h.Patch(turn, prefix: new HarmonyMethod(AccessTools.Method(typeof(Focus), nameof(TurnOnYielderPrefix))));
        return "patched CombatSystem.TurnOnYielder (the target lock holds)";
    }

    /// <summary>The hand-fought character with a locked target is not turned on an enemy that yielded to it.</summary>
    static bool TurnOnYielderPrefix(World world, ref CombatSlot s, CharacterCold cold, bool fighting, ref bool __result)
    {
        try
        {
            if (!fighting || !s.Picked) return true;
            if (ManualCombatSystem.For(world) is not { Slot: >= 0 } mc || !ReferenceEquals(world.Characters.Cold(mc.Slot), cold)) return true;
            __result = true;
            return false;
        }
        catch (Exception e)
        {
            ManualCombatMod.LogException("TurnOnYielder prefix", e);
            return true;
        }
    }

    /// <summary>The mod's lock on <paramref name="pick"/>.</summary>
    public static void Lock(ref CombatSlot s, int pick, int generation)
    {
        if (Tasked) (s.TaskSlot, s.TaskGeneration) = (pick, generation);
    }

    /// <summary>
    /// Once a tick, before the fighters act: a lock whose target is down is given up when it is the mod's own (<paramref name="own"/>; a fight the
    /// game's attack order picked ends with its target, as in Kenshi), and a turn the game made away from the lock (a blocked attacker) is undone.
    /// </summary>
    public static void Keep(World world, CombatSlot[] read, ref CombatSlot s, bool own)
    {
        if (!Tasked || !s.Picked || s.TargetSlot < 0) return;
        if (!Standing(world, read, s.TaskSlot, s.TaskGeneration))
        {
            if (own) s.Picked = false;
        }
        else if (s.AttackTech < 0 && (s.TargetSlot != s.TaskSlot || s.TargetGeneration != s.TaskGeneration))
        {
            (s.TargetSlot, s.TargetGeneration) = (s.TaskSlot, s.TaskGeneration);
            s.Engaged = false;
        }
    }

    /// <summary>The game's own test of a target (CombatSystem.ValidTarget).</summary>
    static bool Standing(World world, CombatSlot[] read, int slot, int generation)
    {
        var prev = world.Characters.Previous;
        return (uint)slot < (uint)prev.Length && slot < read.Length && prev[slot].Alive && prev[slot].Generation == generation && !read[slot].Down
            && world.Characters.Cold(slot) is { IsImprisoned: false, CarriedBy.IsNone: true, Medical.Incapacitated: false };
    }
}
