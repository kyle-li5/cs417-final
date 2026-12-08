# BossProjectile (`Kyle.BossProjectile`)

Controls boss-thrown projectiles (Phase 1 rocks and Phase 2 magic orbs). Projectiles can be intercepted and destroyed by player spells before reaching the player.

**Interfaces:** `ISpellTarget`

## Core Stats & Passive Dynamics
* `projectileIntegrity` (initialized to `maxIntegrity = 25f`): Decreases when hit by player spells via `TakeSpellDamage()`; destroys the projectile with VFX/SFX at `0`.
* `remainingLifetime` (initialized to `maxLifetime = 6f`): Counts down each frame in `Update()`; despawns silently at `0`.
* `scaleGrowthRate` (`0.15f`): Passively scales the projectile upward over its flight time.

## Collision Rules (`OnTriggerEnter`)
1. **Ignores** the boss (`BossController`) and other `BossProjectile` instances.
2. **Player (`playerTag = "Player"`):** Calls `SendMessageUpwards("TakeDamage", damageToPlayer)` and destroys itself with feedback.
3. **Player Spells (`Mason.Fireball`, `Mason.Shockwave`):** Deals full `maxIntegrity` damage to itself and destroys the incoming spell.
4. **Environment (non-trigger colliders):** Destroys itself on impact with `destroyVfxPrefab` and `destroyClip`.

## Prefab Setup Checklist
1. Add a `Rigidbody` (kinematic disabled on launch) and a trigger `Collider`.
2. Assign `destroyVfxPrefab` and `destroyClip` for impact feedback.
3. *(Phase 2 Orb)* Attach a `TrailRenderer` using `M_SolarCoaster` and assign `M_UVDistortion_Orb` to the `MeshRenderer`.