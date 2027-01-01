// Manual Combat for Meitou. GPLv3 or later.
// The weapon in hand (0.9.48, players' reports: "I have my weapon on my character but they are only using fists", "I can only block").
// - Draw: Meitou draws at a fight's start and again each time a fighter is about to swing (CombatSystem.StartAttack). The mod lets StartAttack run
//   only for the player's own attack, so a weapon put on in the fight, or put away by a fall, stayed away until then: the character stood and
//   blocked with bare hands. The same draw is done here every tick of the fight.
// - WhyFists / BlockOrder: what outside the mod keeps the weapon or the attack from the player, said on screen at the first attack.
using Meitou.Simulation;
using Meitou.Simulation.Combat;
using Meitou.Simulation.Player;

namespace ManualCombat;

public static class Arms
{
    /// <summary>
    /// Draws the melee weapon of a fighting character that has it away (or another kind out than it holds now); true when it did. Not while it
    /// is down or staggered (the game puts a falling character's weapon away), nor with the crossbow out or during a swing.
    /// </summary>
    public static bool Draw(CharacterCold cold, in CombatSlot s, int now)
    {
        if (!cold.InCombat || s.Ranged || s.Down || s.AttackTech >= 0 || now < s.StunUntil || cold.Fighter is not { } fighter) return false;
        var kind = CombatPatches.MeleeDrawn(fighter);
        if (kind == Meitou.Data.Gameplay.WeaponKinds.None || cold.DrawnWeapon == kind) return false;
        cold.DrawnWeapon = kind;
        return true;
    }

    /// <summary>Why a character that carries a weapon fights with its fists, as a line for the player; null when it carries none or has one in hand.</summary>
    public static string? WhyFists(CharacterCold cold, in CombatSlot s)
    {
        if (s.Ranged || cold.Fighter is not { Weapon: null, IsAnimal: false } fighter || cold.Medical is not { } medical) return null;
        if (fighter.BackWeapon is { Data.IsUnarmed: false } || fighter.HipWeapon is { Data.IsUnarmed: false })
        {
            if (!medical.ArmWorks(left: false)) return "Fists: your right arm is out";
            if (!medical.ArmWorks(left: true)) return "Fists: that weapon needs both arms";
            // Nothing in Kenshi's own rules: PZA's WASD mod has a weapon pick (AUTO / HIP WEAPON / FISTS) that takes the weapon out of the hand.
            return "Fists are picked in PZA's WASD mod: right-click yourself, Weapon: AUTO";
        }
        return fighter.Crossbow is not null ? "Fists: use the crossbow swap key (Shift+X) for your crossbow" : null;
    }

    /// <summary>Kenshi's BLOCK order is on: the game lets such a character start no attack (lying down it does not count since Meitou 0.60).</summary>
    public static bool BlockOrder(CharacterCold cold) => Orders.Has(cold, CharacterOrders.Block) && cold.Medical is not { Prone: true };
}
