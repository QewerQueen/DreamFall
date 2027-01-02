using Content.Shared.Damage.Components;

namespace Content.Shared.Weapons.Melee;

public abstract partial class SharedMeleeWeaponSystem
{
    // Resolve before MeleeHitEvent so an intercepted strike cannot apply on-hit effects.
    // Heavy swings deliberately bypass this defense.
    private bool TryDreamFallParry(EntityUid attacker, EntityUid defender)
    {
        if (attacker == defender ||
            !CombatMode.IsInCombatMode(defender) ||
            !_hands.TryGetActiveItem(defender, out var item) ||
            !TryComp<DreamFallParryComponent>(item, out var parry) ||
            !TryComp<MeleeWeaponComponent>(item, out var weapon) ||
            weapon.NextAttack > Timing.CurTime ||
            !TryComp<StaminaComponent>(defender, out var stamina) ||
            !Blocker.CanConsciouslyPerformAction(defender) ||
            !Blocker.CanUseHeldEntity(defender, item.Value) ||
            !float.IsFinite(parry.StaminaCost) || parry.StaminaCost <= 0 ||
            parry.Recovery <= TimeSpan.Zero ||
            !_stamina.TryTakeStamina(defender, parry.StaminaCost, stamina, source: attacker, with: item))
            return false;

        weapon.NextAttack = Timing.CurTime + parry.Recovery;
        DirtyField(item.Value, weapon, nameof(MeleeWeaponComponent.NextAttack));
        if (_netMan.IsServer)
        {
            _audio.PlayPvs(new Robust.Shared.Audio.SoundCollectionSpecifier("DreamFallParry"), defender);
            PopupSystem.PopupEntity(Loc.GetString("dreamfall-parry-success"), defender);
        }

        return true;
    }
}
