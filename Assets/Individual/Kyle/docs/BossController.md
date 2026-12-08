# BossController (`Kyle.BossController`)

Manages the boss's NavMesh movement, combat state flags, multi-phase transitions, poise/stagger mechanics, VR haptics, and attack routines.

**Interfaces:** `ISpellTarget`, `IStunnable`  
**Required Components:** `NavMeshAgent`, `AudioSource` (configured with `spatialBlend = 1f` at runtime)

## State Flags (Priority Order)
| Flag | Trigger Condition | Behavior |
| :--- | :--- | :--- |
| `isTransitioning` | HP drops to ≤ 50% | Locks movement, plays Agony → Roar → Stomp sequence |
| `isStunned` | `Stun(duration)` called by Shockwave spell | Halts attacks/movement until `stunTimer <= 0` |
| `isStaggered` | `currentPoise >= maxPoise` | Cancels active attack, plays `Stagger` trigger |
| `isAttacking` | Ranged, Melee, or Jump Slam coroutine active | Stops NavMeshAgent and faces player |
| `isPatrolling` | `dist > aggroRange` | Cycles through `patrolWaypoints[]` |
| `isGuarding` | `playerGestureDrawer.IsDrawing` (not enraged) | Slows speed (40%) and strafes around player |
| `isRetreating` | `dist < retreatThreshold` | Samples NavMesh point away from player |
| `isChasing` | `isEnraged` or `dist > optimalMaxRange` | Moves to `meleeStandOffDistance` from player |
| `isStrafing` | Optimal combat range | Alternates left/right strafing every 2–4s |

## Combat Phases & Events
Subscribe to these C# events from environment or UI scripts:
* `OnHealthChanged(float current, float max)` — Fires on every hit.
* `OnPhaseTwoStarted` — Fires at ≤ 50% HP after the agony windup. Enables melee attacks, 3-orb ranged spreads, emission glow, outline thickness, and `phaseTwoEffect` aura.
* `OnEnragedStarted` — Fires at ≤ 20% HP. Boosts movement/animator speed, pulses emission/outline, and triggers an immediate Jump Slam.
* `OnBossDefeated` — Fires at 0 HP; disables colliders/agent and destroys the boss after `deathDestroyDelay`.

## Required Animation Events
Attach these method calls to the corresponding Animator clips:
* `OnGrabRock()` — Spawns and parents `phaseOneProjectile` to `handHoldPoint`.
* `OnReleaseRock()` — Unparents and launches the held rock toward `player.position`.
* `OnCastOrbs()` — Destroys `chargeOrb` and fires a 3-projectile spread (`-15°`, `0°`, `+15°`).
* `OnJumpSlamImpact()` — Signals the exact landing frame to spawn `slamParticlePrefab` and `ShockwaveRing`.

## Prefab Setup Checklist
1. Assign `animator`, `bossRenderer` (Material 0 = body, Material 1 = outline), `handHoldPoint`, and `castPoint`.
2. Assign `phaseOneProjectile`, `phaseTwoProjectile`, `slamParticlePrefab`, and `phaseTwoShockwavePrefab`.
3. Assign `playerGestureDrawer` in the scene so `isGuarding` reacts when the player draws spells.