// Manual Combat for Meitou. GPLv3 or later.
// Directional dodges (0.9.37, his design): Kenshi's dodges carry no side ("attack direction 1" is 1 on every dodge and the game picks one at
// random), so each dodge is sorted by where its own clip moves the character: its root motion, the same data Meitou moves the character by
// (AnimationLengths.Root, from the character's own animation files, so animation mods' dodges are sorted as they are). Measured for the
// character as soon as it is taken over (before any fight), cached per body. The aim picks the side; a dodge that moves into the blow fails.
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Meitou.Data.Gameplay;
using Meitou.Data.Gameplay.Combat;
using Meitou.Simulation;
using Meitou.Simulation.Combat;

namespace ManualCombat;

public static class DodgeWays
{
    /// <summary>The way a dodge moves the character: back (also in place, or forward), to its left, to its right.</summary>
    public const int Back = 0, Left = 1, Right = 2;

    /// <summary>
    /// Which sign of the root motion's X is the character's left. Kenshi's back dodge runs to -Y (its back), so with the character facing +Y
    /// its left is +X when the frame is right-handed seen from above. Checked in game against the dodges named left and right (log line).
    /// </summary>
    const float LeftSign = 1;

    /// <summary>A sideways dodge moves at least this much more across than back (else it counts as back).</summary>
    const float SideRatio = 1.2f;

    /// <summary>Less movement than this (units) is a dodge in place: it counts as back.</summary>
    const float InPlace = 3;

    static FieldInfo? s_lengths;
    static bool s_looked, s_warned;
    static readonly ConditionalWeakTable<AnimationLengths, Dictionary<string, int>> s_cache = new();

    public static string Name(int way) => way switch { Left => "left", Right => "right", _ => "back" };

    /// <summary>The way a movement key asks for (0.9.38: A = Dir.Left, D = Dir.Right): left and right their own, anything else (S, W, none) back.</summary>
    public static int FromAim(int dir) => dir switch { Dir.Left => Left, Dir.Right => Right, _ => Back };

    /// <summary>
    /// Whether a dodge moving <paramref name="way"/> goes into a blow from <paramref name="side"/> (the blow's side as the defender faces it,
    /// CombatPatches.BlowSide: 2 from its left, 3 from its right, 4 a thrust, 7-9 behind): stepping to the side the blow comes from, or back from a
    /// thrust (it reaches). Overheads and blows from behind: every dodge gets away.
    /// </summary>
    public static bool Into(int way, int side) => way switch
    {
        Left => side == Dir.Left,
        Right => side == Dir.Right,
        _ => side == Dir.Thrust,
    };

    /// <summary>The character's animation lengths (Meitou's own table for its body), or null when this Meitou hides it (then every dodge is back).</summary>
    static AnimationLengths? Lengths(CombatSystem combat, CharacterCold cold)
    {
        if (!s_looked)
        {
            s_looked = true;
            s_lengths = AccessTools.Field(typeof(CombatSystem), "_lengths");
            if (s_lengths?.FieldType != typeof(AnimationLengths)) s_lengths = null;
        }
        if (s_lengths?.GetValue(combat) is not AnimationLengths all)
        {
            if (!s_warned) ManualCombatMod.Log("directional dodges: this Meitou hides the animation lengths (CombatSystem._lengths); every dodge counts as back");
            s_warned = true;
            return null;
        }
        return cold.Fighter is { IsAnimal: true } ? all.For(cold.Race?.StringId) : all.ForPerson(cold.Appearance);
    }

    /// <summary>The way <paramref name="tech"/>'s clip moves <paramref name="cold"/> (measured once per body and clip).</summary>
    public static int WayOf(CombatSystem combat, CharacterCold cold, CombatTechnique tech)
    {
        if (!tech.IsDodge || Lengths(combat, cold) is not { } lengths) return Back;
        var ways = s_cache.GetValue(lengths, _ => []);
        lock (ways)
        {
            if (!ways.TryGetValue(tech.AnimName, out int way)) ways[tech.AnimName] = way = Measure(lengths, tech.AnimName).Way;
            return way;
        }
    }

    /// <summary>The clip's movement up to where a dodge stops counting (HitOutcomes.DodgeTo) and the way it is sorted as.</summary>
    static (int Way, System.Numerics.Vector2 Moved) Measure(AnimationLengths lengths, string clip)
    {
        if (lengths.RootKeys(clip) == 0) return (Back, default);
        float length = lengths.Of(clip);
        var moved = lengths.Root(clip, length * HitOutcomes.DodgeTo) - lengths.Root(clip, 0);
        if (!float.IsFinite(moved.X) || !float.IsFinite(moved.Y) || moved.Length() < InPlace) return (Back, moved);
        float across = moved.X * LeftSign;
        if (MathF.Abs(across) >= SideRatio * MathF.Abs(moved.Y)) return (across > 0 ? Left : Right, moved);
        return (Back, moved);
    }

    /// <summary>
    /// The character's dodges sorted (a log line, once per body): measured when the character is taken over, so the first fight already knows
    /// them. Returns the line, or null when this body was described already.
    /// </summary>
    public static string? Describe(CombatSystem combat, CharacterCold cold, IReadOnlyList<CombatTechnique> all)
    {
        if (Lengths(combat, cold) is not { } lengths) return null;
        var ways = s_cache.GetValue(lengths, _ => []);
        lock (ways)
        {
            if (ways.ContainsKey("\0described")) return null;
            ways["\0described"] = -1;
        }
        var parts = new List<string>();
        foreach (var t in all.Where(t => t.IsDodge && !t.Disabled && !t.IsStumbleDodge && t.Chance > 0).DistinctBy(t => t.AnimName))
        {
            var (way, moved) = Measure(lengths, t.AnimName);
            lock (ways) ways[t.AnimName] = way;
            parts.Add($"{t.Name} {Name(way)} ({moved.X:0},{moved.Y:0})");
        }
        return parts.Count == 0 ? "dodges: none" : "dodges: " + string.Join("; ", parts);
    }
}
