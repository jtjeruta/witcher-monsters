# Witcher Monster Quests — Developer Notes

Internal documentation for contributors. **Spoils gameplay mechanics** — keep this out of the player-facing README.

## Scope (v1)

- **Black blood / revenant counter** — Harmony patches (requires Witcher Potions + Anomaly): block `CompRevenant.Hypnotize` when victim has `WitcherPotion_BlackBloodHediff`; revenant backlash applies vanilla `StunHandler.StunFor` (900 ticks / ~15s, same mechanism as Aard) plus forced reveal; light melee contact `ToxicBuildup` via `Pawn.PostApplyDamage` postfix (`totalDamageDealt` param)
- **Leshen** contract beast (`WitcherMonsters_Leshen`) with vine spine launch, wolf summons, and forest skip retreat
- **Contract beast hediff** — dormant → activated manhunter + pacification blocks (Harmony)
- **Monster contracts** — random world quests + settlement caravan gizmo; villager-flavor text hides the real beast
- **Contract sites** — massacre scenes (cart / camp / corpse field) + encounter-specific hostiles
- **Rewards** — silver drop pods, faction goodwill, or Law of Surprise (7-day delayed gift)
- **12 core encounter pools** + optional **7 Dark Ages** pools when `Van.Beasts` is active + optional **3 VRE-Sanguophage** pools when `vanillaracesexpanded.sanguophage` is active

## Dependencies

Requires **Biotech**, **Anomaly**, and **Witcher Base**. Targets **RimWorld 1.6 and 1.7**. The project builds as `net10.0` against the `Krafs.Rimworld.Ref` 1.7 reference assemblies (the installed game no longer ships separate Unity module DLLs; `UnityStubs.dll` does not match `Assembly-CSharp`'s `Vector2`). Leshen AI uses `JobGiver_AIAbilityFight`, `Ability.GetJob` for forest skip retreat, and `JobGiver_ShamblerWander`. Threat detection via `LeshenThreatUtility` (player colonists, humanlikes, hostiles).

Optional Dark Ages encounter defs live in `ContractData/WitcherMonsters_ContractEncounters_DarkAges.xml` with `MayRequire="Van.Beasts"`.

Optional VRE-Sanguophage encounter defs live in `ContractData/WitcherMonsters_ContractEncounters_SanguophageExpanded.xml` with `MayRequire="vanillaracesexpanded.sanguophage"`.

## Monster contracts

### Sources

| Source | How |
|--------|-----|
| Random quest | Root quest `WitcherMonsters_ContractHunt` (`rootSelectionWeight` 0.85, `rootMinWealth` 3000) |
| Settlement board | Caravan gizmo **Hear monster contracts** on friendly non-player settlements |

Any colonist caravan can accept; no witcher pawn required. Requires **`Witcher_Traditions`** research (Witcher Base) — random world offers and settlement gizmos stay hidden until it is finished.

### Data defs

Contract encounter and flavor data live in **`ContractData/`** (not `Defs/`) and load via `ContractDataLoader` at startup. They are plain data classes, not RimWorld `Def` subclasses — this avoids Def-parser registration issues.

- **`ContractEncounterDef`** — spawn pool (`spawnEntries`, `selectionWeight`, `requiredModPackageId`, rewards)
- **`ContractFlavorDef`** — villager voice (`questTitle`, `questDescription`, optional `preferredScene`); never names the real monster

Core pools: wolves, leshen, bear, sightstealers, shamblers, ghouls, drowners, gorehulk+shamblers, chimeras, devourers, revenant, metalhorror, sanguophage coven.

Spawn entry flags: `manhunter` (animals), `useEntityHostility` (Anomaly entities), `hostileHumanlike` (Biotech sanguophages via `Sanguophages` faction). Optional `xenotype` forces a specific `XenotypeDef` at spawn (e.g. `Sanguophage`, `VRE_Strigoi`). After spawn, `hostileHumanlike` pawns are assigned `LordJob_AssaultColony` with `canTimeoutOrFlee: false` so they attack colonists instead of leaving the map.

### Site generation

`SitePartDef` `WitcherMonsters_ContractSite` tag `WitcherMonsters_Contract`:

- `GenStep_ContractScene` — abandoned cart / camp / corpse field + human corpses
- `GenStep_ContractThreats` — `ContractThreatSpawner` (manhunter, entity faction, hostile humanlike sanguophages, leshen dormant via contract hediff)

`WorldObjectComp_ContractSiteData` on `Site` stores encounter/flavor/reward from quest slate.

### Quest flow

1. `QuestNode_EnsureContractOffer` rolls encounter + flavor + reward (or uses pre-filled slate from settlement board)
2. `Util_GenerateSite` → contract site tile
3. `QuestNode_SetContractSiteData` copies offer onto site comp
4. `QuestPart_ContractKillWatcher` registers with `MapComponent_ContractSite` on `site.MapGenerated`
5. Map tick watches registered contract threats; on all dead → reward + `WitcherMonsters_ContractComplete` signal
6. Timeout 12–28 days; fail on site destroyed

### Rewards

| Type | Delivery |
|------|----------|
| Silver | Drop pods to player home map |
| Goodwill | +goodwill with origin settlement faction (or nearest friendly) |
| Law of Surprise | `GameComponent_ContractSurprise` — 7 days later: silver/gold, farm animal, or child pawn (8–12) |

Settlement board shows reward type before accept (Law of Surprise labeled mysteriously).

### Settlement board

Mirrors Witcher Base orphan-stock pattern: `WorldObjectComp_ContractBoard` on `Settlement`, 2–4 offers, restock every ~12 days.

## Contract beast (leshen)

`WitcherMonsters_ContractBeast` hediff (hidden label) is **auto-applied** to every leshen on map spawn (dev spawn-pawn, debug action, quests).

- **`HediffComp_LeshenDormant`** — scans every 30 ticks for player/hostile pawns within **12** cells; on first detection sets `activated`, applies `ManhunterPermanent`, shows “The leshen stirs.” Also syncs `activated` if vanilla manhunter triggers from damage.
- **`HediffComp_ForceManhunter`** — once activated, re-applies `ManhunterPermanent` every **120 ticks** (covers Axii/calm edge cases)
- `ContractBeastUtility.IsContractBeast(Pawn)` / `LeshenUtility.IsActivated(Pawn)` for contract code

Contract beast pacification blocks (Axii tame/calm) live in **Witcher Base** via `WitcherMonstersInterop` + `CompAbilityEffect_StopManhunterContractAware` — no Harmony in this mod.

Leshen contract hediff auto-apply uses `GameComponent_ContractBeastSweep` (periodic scan) plus spawn paths in `MonsterSpawnUtility` / `ContractThreatSpawner`.

## Leshen AI

Custom think trees in `Defs/ThinkTreeDefs/WitcherMonsters_Leshen.xml`:

| State | Behavior |
|-------|----------|
| **Dormant** | `JobGiver_ShamblerWander` (radius 3) + `JobGiver_Idle` — tree-like, non-aggressive |
| **Activated** | `ThinkNode_ConditionalLeshenRetreat` (foe within 8 → `WitcherMonsters_LeshenSkip` away only), else `JobGiver_AIAbilityFight` for wolves + `WitcherMonsters_LeshenSpineLaunch` |

No `JobGiver_Manhunter` or `JobGiver_AIFightEnemies` — leshen never melee-charges.

Spawn via `MonsterSpawnUtility` adds contract hediff only (no immediate manhunter).

## Leshen tuning

| Knob | Location | Default |
|------|----------|---------|
| Activation radius | `HediffCompProperties_LeshenDormant` | 12 cells |
| Combat power | `PawnKindDef` | 350 |
| Move speed | `ThingDef` | 1.0 |
| Body size / health | `ThingDef.race` | 1.6 / 3.0 scale |
| Spine launch | `WitcherMonsters_LeshenSpineLaunch` (Gorehulk projectile) | range 17.9, cooldown 130 |
| Forest skip | `WitcherMonsters_LeshenSkip` (EntitySkip child, aiCanUse false) | cooldown 1200–2400 ticks (20–40 s), max hop 19.9 |
| Skip retreat trigger | `JobGiver_LeshenSkipRetreat` | 4 cells |
| Retreat branch radius | `ThinkNode_ConditionalLeshenRetreat` | 8 cells |
| Skip min/max hop | `LeshenSkipRetreatUtility` | 4–19.9 cells, +3 min distance from threat |
| Wolf count | `CompProperties_AbilitySummonWolves` | 2–3 |
| Wolf summon acquire radius | `JobGiver_AIAbilityFight` | 12 |
| Spine acquire radius | `JobGiver_AIAbilityFight` | 17 |
| Dormant wander radius | `JobGiver_ShamblerWander` | 3 |

Summoned wolves get `ManhunterPermanent` only (not the contract hediff). AI skips summon when **≥2** manhunting timber wolves are already within 12 cells and no hostiles are nearby.

Leshen drops **40 wood** and **30 twisted meat** on butcher (`MeatAmount` + `specificMeatDef`, plus `butcherProducts` wood). Corpses use `EntityFlesh` / `CorpsesEntity` (entity butcher tab, not animal meat). No leather (`LeatherAmount` 0). `foodType` is `None` and `baseHungerRate` is 0. Melee tools have `chanceFactor` 0.

## Art

**Folders:** `Textures/Things/Pawn/Animal/Leshen/`, `Textures/Things/Pawn/Animal/Drowner/`

| Convention | Detail |
|------------|--------|
| Resolution | 512×512 RGBA for pawn body sprites |
| East | Side profile facing **right** |
| West | Omit `_west.png` — `Graphic_Multi` mirrors `_east` at runtime |
| North | Back-facing art |
| South | Front-facing art |
| Background | Black keyed to alpha before export |

Optional ability icons: 256×256 when ready.

## Steam publish

`_PublisherPlus.xml` excludes dev-only paths (`.git`, `Source`, `.texture-venv`, `DEVELOPMENT.md`, etc.). A correct Workshop upload is **under 1 MB** — if you see tens of MB, check Publisher Plus preview for leaked `.texture-venv` or `Source/Probe/bin`.

Do not commit `.texture-venv/` or `Source/Probe/bin/` (see `.gitignore`).

## Anomaly extension

`Optional/Anomaly/README.md` — reserved for future additional Anomaly pool defs. Core leshen now requires Anomaly for AI job givers.

## Build

```bash
cd Source && ./build.sh
```

Output: `Assemblies/WitcherMonsters.dll` only (no bundled Harmony). Black blood patches compile against `Lib.Harmony` NuGet; runtime Harmony comes from the mod manager / HugsLib like other RimWorld mods.

Symlink to RimWorld `Mods/WitcherMonsters`. Enable Biotech, Anomaly, Witcher Base, Witcher Monster Quests.

## Test plan

### Leshen

1. Dev spawn leshen → dormant willow tree; colonists safe at long range
2. Walk within ~12 cells → “The leshen stirs.”, combat begins
3. At range → Gorehulk spine launch + wolf summon; no charge into melee
4. Rush within ~4 cells → forest skip teleports away; no spine/wolves until foe is >8 cells
5. After activation → stays hostile; Axii and Animal Calm fail
6. Butcher yields 40 wood + 30 twisted meat; leshen does not eat

### Monster contracts

1. Random contract quest appears; flavor text does not name the beast
2. Settlement gizmo shows board, restocks, accepts without witcher pawn
3. Contract site has massacre scene + correct hostiles per pool
4. Leshen contract: dormant until approach, then kill completes quest
5. Silver / goodwill / Law of Surprise each fire once on completion
6. With Van.Beasts: Dark Ages pools appear; without, skipped
7. Mod loads with Biotech + Anomaly + Witcher Base
