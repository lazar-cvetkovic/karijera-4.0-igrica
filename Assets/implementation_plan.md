# Skill Tree System Design — Principal Game Designer Proposal

## Game Identity Summary

You're building a **rocket-mining idle game** where the player shoots rockets at a procedurally generated mountain island to harvest resources, runs out of ammo → game over → enters skill tree → spends resources → re-runs stronger. Classic idle/roguelite prestige loop.

---

## 1. Economy Analysis — Block Spawn Rates

| Block | Resource | HP | Spawn Weight | Relative % | Dmg needed to break |
|-------|----------|----|-------------|-----------|---------------------|
| Stone | None | 1 | 0.60 | 56.1% | 1 |
| Silver | Silver | 1 | 0.20 | 18.7% | 1 |
| Gold | Gold | 2 | 0.10 | 9.3% | 2 |
| Amethyst | Amethyst | 3 | 0.08 | 7.5% | 3 |
| Ruby | Ruby | 4 | 0.05 | 4.7% | 4 |
| Emerald | Emerald | 5 | 0.03 | 2.8% | 5 |
| Diamond | Diamond | 10 | 0.01 | 0.9% | 10 |

**Total weight: 1.07** (probabilities are weights, not normalized to 1.0)

### Expected Resources Per Run (with proposed starting stats)

With **5 ammo, 0.5 damage, 1.5 radius** — each rocket hits ~3-5 surface blocks, mostly stone/silver. The player will barely scratch the surface.

**Very rough first-run estimate (5 rockets × ~4 blocks hit avg):**
- ~20 blocks hit total, but most need multiple hits at 0.5 dmg
- Stone (1 HP): killed in 2 hits → maybe 5-6 stone broken (no resource)
- Silver (1 HP): killed in 2 hits → ~2-3 Silver
- Everything else: too tanky to break → 0

**First run yield: ~2-3 Silver, maybe 1 Gold if lucky**

This is intentionally miserable — exactly what idle games need.

---

## 2. Proposed Starting Stats (Nerfed)

> [!IMPORTANT]
> The core philosophy: **Run 1 should feel pathetic**. The player should barely collect anything and immediately understand they need to invest in the skill tree.

| Stat | Current Value | Proposed Value | Rationale |
|------|--------------|----------------|-----------|
| `_baseMaxAmmo` | 20 | **5** | Tiny magazine — runs end fast, pushes player to skill tree |
| `_baseRocketDamage` | 1.0 | **0.5** | Can't one-shot even Stone (1 HP). Forces multiple rockets per block |
| `_baseExplosionRadius` | 2.5 | **1.5** | Tiny blast — hits fewer blocks per rocket |
| `_baseCritChance` | 0.0 | **0.0** | Keep at zero — crit is a skill tree unlock |
| `_baseCritMultiplier` | 2.0 | **1.5** | Weaker crits until upgraded |

### Progression Feel

| Run # | Expected Power Level | What Player Can Do |
|--------|---------------------|-------------------|
| 1-2 | Pathetic | Break a few Stone/Silver, earn 2-5 Silver |
| 3-5 | Weak | Break Silver/Gold reliably, start earning Amethyst |
| 6-10 | Growing | Break everything up to Ruby, earn rare resources |
| 11-15 | Strong | Crits, multi-rockets, special rockets active |
| 16-20 | Powerful | Approaching full tree, demolishing mountains |
| 20+ | Maxed | Nuclear bombs, huge radius, ammo refund loops |

---

## 3. Skill Tree Structure — 5 Branches, 35 Nodes

The tree is a **single root** that branches into 5 thematic paths. Each branch has a linear core path (6-8 nodes) with occasional side nodes that require converging from other branches.

```
                            ┌─── FIREPOWER (damage & crits) ───┐
                            │                                    │
              ┌─── DEMOLITION (radius & block health) ──────────┤
              │                                                  │
ROOT ─────────┼─── FORTUNE (resources & economy) ───────────────┤
              │                                                  │
              ├─── ARSENAL (ammo & rockets) ────────────────────┤
              │                                                  │
              └─── MASTERY (late-game / cross-branch) ──────────┘
```

### Color Coding (AccentColorOverride)
- **Root**: White `(1, 1, 1, 1)`
- **Firepower**: Red-Orange `(0.9, 0.3, 0.1, 1)`
- **Demolition**: Amber `(0.95, 0.7, 0.1, 1)`
- **Fortune**: Green `(0.2, 0.85, 0.3, 1)`
- **Arsenal**: Blue `(0.2, 0.5, 0.95, 1)`
- **Mastery**: Purple `(0.7, 0.2, 0.9, 1)`

---

## 4. Full Node Specifications

### Currency Tier System for Costs

| Tier | Currency | Used For | 
|------|----------|----------|
| T1 | Silver | Early nodes (Rank 1-2 of each branch) |
| T2 | Gold | Mid-early nodes |
| T3 | Amethyst | Mid nodes |
| T4 | Ruby | Mid-late nodes |
| T5 | Emerald | Late nodes |
| T6 | Diamond | Capstone / Mastery nodes |

---

### 🔴 ROOT (1 node)

#### R-0: "First Spark"
- **Description**: *"Every journey begins with a single spark."*
- **Effect**: Ammo +2 (from 5 → 7)
- **Cost**: 2 Silver
- **Max Rank**: 1
- **Children**: FP-1, DM-1, FO-1, AR-1

> [!NOTE]
> Root is intentionally cheap — the player should always be able to buy it after run 1. It gives just enough ammo to make run 2 noticeably better.

---

### 🔴 FIREPOWER BRANCH (7 nodes)

#### FP-1: "Sharper Warheads"
- **Effect**: Damage +0.25 per rank
- **Cost**: 3 Silver (×1.4 growth)
- **Max Rank**: 5 → total +1.25 dmg (0.5 → 1.75)
- **Children**: FP-2
- **Effect SO**: `IncreaseDamageEffectSO` (_damagePerRank = 0.25)

#### FP-2: "Keen Eye"
- **Effect**: Crit Chance +3% per rank
- **Cost**: 5 Gold (×1.3 growth)
- **Max Rank**: 5 → total +15% crit
- **Children**: FP-3, FP-4
- **Effect SO**: `IncreaseCritChanceEffectSO` (_critChancePerRank = 0.03)

#### FP-3: "Brutal Impact"
- **Effect**: Crit Multiplier +0.25× per rank
- **Cost**: 8 Amethyst (×1.5 growth)
- **Max Rank**: 4 → total +1.0× (1.5× → 2.5×)
- **Children**: FP-5
- **Effect SO**: `IncreaseCritMultiplierEffectSO` (_multiplierPerRank = 0.25)

#### FP-4: "Armor Piercing"
- **Effect**: Damage +0.5 per rank
- **Cost**: 6 Ruby (×1.5 growth)
- **Max Rank**: 5 → total +2.5 dmg
- **Children**: FP-5
- **Effect SO**: `IncreaseDamageEffectSO` (_damagePerRank = 0.5)

#### FP-5: "Deadeye" *(requires FP-3 AND FP-4)*
- **Effect**: Crit Chance +5% per rank
- **Cost**: 4 Emerald (×1.4 growth)
- **Max Rank**: 3 → total +15% (stacks with FP-2 = 30% total)
- **Children**: FP-6
- **Additional Required**: [FP-3, FP-4]
- **Effect SO**: `IncreaseCritChanceEffectSO` (_critChancePerRank = 0.05)

#### FP-6: "Supercharged Payload"
- **Effect**: Damage +1.0 per rank
- **Cost**: 3 Emerald + 1 Diamond (×1.6 growth)
- **Max Rank**: 3 → total +3.0 dmg
- **Children**: MS-1 (Mastery)
- **Effect SO**: `IncreaseDamageEffectSO` (_damagePerRank = 1.0)

**Branch total if fully upgraded: +6.75 damage, +30% crit, +1.0× crit multiplier**

---

### 🟡 DEMOLITION BRANCH (7 nodes)

#### DM-1: "Wider Blast"
- **Effect**: Explosion Radius +0.3 per rank
- **Cost**: 3 Silver (×1.4 growth)
- **Max Rank**: 5 → total +1.5 radius (1.5 → 3.0)
- **Children**: DM-2
- **Effect SO**: `IncreaseHitRadiusEffectSO` (_radiusPerRank = 0.3)

#### DM-2: "Structural Weakness"
- **Effect**: Block HP -5% per rank
- **Cost**: 5 Gold (×1.3 growth)
- **Max Rank**: 5 → total -25% block HP
- **Children**: DM-3, DM-4
- **Effect SO**: `BlockHealthMultiplierEffectSO` (_healthFractionPerRank = -0.05)

#### DM-3: "Expanding Shockwave"
- **Effect**: Explosion Radius +0.5 per rank
- **Cost**: 8 Amethyst (×1.5 growth)
- **Max Rank**: 4 → total +2.0 radius
- **Children**: DM-5
- **Effect SO**: `IncreaseHitRadiusEffectSO` (_radiusPerRank = 0.5)

#### DM-4: "Crumbling Core"
- **Effect**: Block HP -8% per rank
- **Cost**: 6 Ruby (×1.5 growth)
- **Max Rank**: 4 → total -32% block HP
- **Children**: DM-5
- **Effect SO**: `BlockHealthMultiplierEffectSO` (_healthFractionPerRank = -0.08)

#### DM-5: "Seismic Charge" *(requires DM-3 AND DM-4)*
- **Effect**: Explosion Radius +0.75 per rank
- **Cost**: 5 Emerald (×1.4 growth)
- **Max Rank**: 3 → total +2.25 radius
- **Children**: DM-6
- **Additional Required**: [DM-3, DM-4]
- **Effect SO**: `IncreaseHitRadiusEffectSO` (_radiusPerRank = 0.75)

#### DM-6: "Paper Thin"
- **Effect**: Block HP -10% per rank
- **Cost**: 3 Emerald + 1 Diamond (×1.6 growth)
- **Max Rank**: 2 → total -20% block HP
- **Children**: MS-2 (Mastery)
- **Effect SO**: `BlockHealthMultiplierEffectSO` (_healthFractionPerRank = -0.10)

**Branch total: +5.75 radius (1.5 → 7.25), -77% block HP (capped at -95%)**

---

### 🟢 FORTUNE BRANCH (7 nodes)

#### FO-1: "Silver Lining"
- **Effect**: Double Silver chance +5% per rank
- **Cost**: 4 Silver (×1.3 growth)
- **Max Rank**: 5 → total +25% double Silver
- **Children**: FO-2
- **Effect SO**: `DoubleResourceEffectSO` (_resourceType = Silver, _chancePerRank = 0.05)

#### FO-2: "Golden Touch"
- **Effect**: Double Gold chance +5% per rank
- **Cost**: 4 Gold (×1.4 growth)
- **Max Rank**: 4 → total +20% double Gold
- **Children**: FO-3, FO-4
- **Effect SO**: `DoubleResourceEffectSO` (_resourceType = Gold, _chancePerRank = 0.05)

#### FO-3: "Gem Collector"
- **Effect**: Double Amethyst chance +5% per rank
- **Cost**: 6 Amethyst (×1.5 growth)
- **Max Rank**: 4 → total +20%
- **Children**: FO-5
- **Effect SO**: `DoubleResourceEffectSO` (_resourceType = Amethyst, _chancePerRank = 0.05)

#### FO-4: "Head Start"
- **Effect**: Start each run with +3 Silver per rank
- **Cost**: 8 Gold (×1.3 growth)
- **Max Rank**: 5 → total +15 Silver at run start
- **Children**: FO-5
- **Effect SO**: `StartingBonusResourceEffectSO` (_resourceType = Silver, _amountPerRank = 3)

#### FO-5: "Rare Extraction" *(requires FO-3 AND FO-4)*
- **Effect**: Double Ruby + Emerald chance +4% per rank
- **Cost**: 5 Ruby (×1.5 growth)
- **Max Rank**: 3 → total +12% for both
- **Children**: FO-6
- **Additional Required**: [FO-3, FO-4]
- **NEW Effect SO**: Needs two `DoubleResourceEffectSO` instances — or create a new `DoubleMultiResourceEffectSO`. Simpler: give node TWO effects (Ruby + Emerald).

#### FO-6: "Diamond Hands"
- **Effect**: Double Diamond chance +5% per rank
- **Cost**: 2 Diamond (×1.6 growth)
- **Max Rank**: 3 → total +15% double Diamond
- **Children**: MS-3 (Mastery)
- **Effect SO**: `DoubleResourceEffectSO` (_resourceType = Diamond, _chancePerRank = 0.05)

**Branch total: All resources have 12-25% double chance, +15 starting Silver**

---

### 🔵 ARSENAL BRANCH (7 nodes)

#### AR-1: "Extra Rounds"
- **Effect**: Ammo +2 per rank
- **Cost**: 3 Silver (×1.3 growth)
- **Max Rank**: 5 → total +10 ammo (5+2 root → 17)
- **Children**: AR-2
- **Effect SO**: `IncreaseAmmoEffectSO` (_ammoPerRank = 2)

#### AR-2: "Lucky Chamber"
- **Effect**: Ammo Refund Chance +2% per rank
- **Cost**: 5 Gold (×1.3 growth)
- **Max Rank**: 5 → total +10% refund
- **Children**: AR-3, AR-4
- **Effect SO**: `AmmoRefundChanceEffectSO` (_chancePerRank = 0.02)

#### AR-3: "Double Tap"
- **Effect**: Multi-Rocket Chance +3% per rank
- **Cost**: 8 Amethyst (×1.5 growth)
- **Max Rank**: 5 → total +15% multi-rocket
- **Children**: AR-5
- **Effect SO**: `MultiRocketEffectSO` (_chancePerRank = 0.03)

#### AR-4: "Deep Magazine"
- **Effect**: Ammo +3 per rank
- **Cost**: 6 Ruby (×1.4 growth)
- **Max Rank**: 5 → total +15 ammo
- **Children**: AR-5
- **Effect SO**: `IncreaseAmmoEffectSO` (_ammoPerRank = 3)

#### AR-5: "Endless Barrage" *(requires AR-3 AND AR-4)*
- **Effect**: Ammo Refund +3% per rank
- **Cost**: 5 Emerald (×1.5 growth)
- **Max Rank**: 4 → total +12% refund (stacks = 22% total)
- **Children**: AR-6
- **Additional Required**: [AR-3, AR-4]
- **Effect SO**: `AmmoRefundChanceEffectSO` (_chancePerRank = 0.03)

#### AR-6: "Unlock: Nuclear Rocket"
- **Effect**: Unlocks a special rocket type
- **Cost**: 3 Diamond (×1.0 — single purchase)
- **Max Rank**: 1
- **Children**: AR-7, MS-4 (Mastery)
- **Effect SO**: `UnlockSpecialRocketEffectSO`

#### AR-7: "Nuclear Upgrade"
- **Effect**: Nuclear rocket spawn +5% & damage ×+0.5 per rank
- **Cost**: 5 Diamond (×1.8 growth)
- **Max Rank**: 3
- **Children**: (none — terminal)
- **Effect SO**: `UpgradeSpecialRocketEffectSO`

**Branch total: +27 ammo, +22% refund, +15% multi-rocket, Nuclear rocket unlocked & upgraded**

---

### 🟣 MASTERY BRANCH (7 nodes) — Late-game cross-branch capstones

> [!IMPORTANT]
> Mastery nodes require completion of nodes from multiple branches. They are the "prestige" tier.

#### MS-1: "Inferno" *(child of FP-6, requires DM-2)*
- **Effect**: Damage +1.5 per rank, Crit Chance +3% per rank (dual effect)
- **Cost**: 5 Diamond (×1.8 growth)
- **Max Rank**: 3
- **Additional Required**: [DM-2]

#### MS-2: "Earthquake" *(child of DM-6, requires AR-2)*
- **Effect**: Radius +1.0, Block HP -5% per rank (dual effect)
- **Cost**: 5 Diamond (×1.8 growth)
- **Max Rank**: 3
- **Additional Required**: [AR-2]

#### MS-3: "Midas Touch" *(child of FO-6, requires FP-2)*
- **Effect**: Double ALL resources +3% per rank
- **Cost**: 6 Diamond (×1.8 growth)
- **Max Rank**: 3
- **Additional Required**: [FP-2]
- **NEW Effect**: Needs a new `DoubleAllResourcesEffectSO`

#### MS-4: "Bullet Storm" *(child of AR-6, requires FO-2)*
- **Effect**: Multi-Rocket +5%, Ammo +5 per rank
- **Cost**: 5 Diamond (×1.8 growth)
- **Max Rank**: 3
- **Additional Required**: [FO-2]

#### MS-5: "Singularity" *(requires MS-1 AND MS-2)*
- **Effect**: ALL stats +5% per rank (new multiplier effect)
- **Cost**: 10 Diamond (×2.0 growth)
- **Max Rank**: 3
- **Additional Required**: [MS-1, MS-2]
- **NEW Effect**: Needs `GlobalStatMultiplierEffectSO`

#### MS-6: "Infinite Potential" *(requires MS-3 AND MS-4)*
- **Effect**: Ammo Refund +5%, Starting resources +5 ALL per rank
- **Cost**: 10 Diamond (×2.0 growth)
- **Max Rank**: 3
- **Additional Required**: [MS-3, MS-4]

#### MS-7: "Omega" *(requires MS-5 AND MS-6)* — **FINAL CAPSTONE**
- **Effect**: ALL stats +10% (one-time), Ammo +20
- **Cost**: 50 Diamond
- **Max Rank**: 1
- **Additional Required**: [MS-5, MS-6]

---

## 5. Node Count Summary

| Branch | Nodes | Focus |
|--------|-------|-------|
| Root | 1 | Entry point |
| Firepower 🔴 | 6 | Damage & crits |
| Demolition 🟡 | 6 | Radius & block HP |
| Fortune 🟢 | 6 | Resource doubling & starting bonuses |
| Arsenal 🔵 | 7 | Ammo, refund, multi-rocket, special rockets |
| Mastery 🟣 | 7 | Cross-branch capstones |
| **Total** | **33** | |

---

## 6. New Effect SOs Needed

| Effect | Description | Implementation |
|--------|-------------|---------------|
| `DoubleAllResourcesEffectSO` | +X% double chance for ALL resource types | Loop over all `ResourceType` values, call `SetDoubleResourceChance` for each |
| `GlobalStatMultiplierEffectSO` | +X% to all base stats | Add multiplier fields to `PlayerStatsManager` or call multiple Add methods |
| `CompositeEffectSO` (optional) | Wraps multiple effects into one | Simplifies dual-effect nodes — just holds an array of `SkillEffectSO` |

> [!NOTE]
> Most nodes use **existing** effect SOs. Only 2-3 new effects are needed for the Mastery branch. The dual-effect nodes (MS-1, MS-2, MS-4, MS-6) can simply have multiple entries in the node's `_effects` array — no new code needed.

---

## 7. Cost Scaling Deep Dive

The `SkillTreeCost.Scale` formula: `baseCost × growth^(rank-1)`

Example for AR-1 "Extra Rounds" (base 3 Silver, growth 1.3, 5 ranks):

| Rank | Cost | Total Spent |
|------|------|-------------|
| 1 | 3 | 3 |
| 2 | 4 | 7 |
| 3 | 6 | 13 |
| 4 | 7 | 20 |
| 5 | 10 | 30 |

Example for MS-5 "Singularity" (base 10 Diamond, growth 2.0, 3 ranks):

| Rank | Cost | Total Spent |
|------|------|-------------|
| 1 | 10 | 10 |
| 2 | 20 | 30 |
| 3 | 40 | 70 |

This creates a natural **exponential currency sink** that forces the player to run many times for late-game upgrades.

---

## 8. Progression Curve Estimate

| Run | Silver Earned | Gold | Amethyst | Ruby | Emerald | Diamond | What They Can Buy |
|-----|--------------|------|----------|------|---------|---------|-------------------|
| 1 | ~3 | 0-1 | 0 | 0 | 0 | 0 | Root node |
| 2-3 | ~5-8 | 1-2 | 0-1 | 0 | 0 | 0 | First tier of 2 branches |
| 4-6 | ~10-15 | 3-5 | 1-3 | 0-1 | 0 | 0 | Tier 2 nodes, starting to specialize |
| 7-10 | ~15-25 | 5-10 | 3-6 | 1-3 | 0-1 | 0 | Mid-tree, noticeably stronger |
| 11-15 | ~25-40 | 10-20 | 5-12 | 3-8 | 1-4 | 0-1 | Late branch nodes, first Diamonds |
| 16-20 | ~40+ | 20+ | 12+ | 8+ | 4+ | 1-3 | Mastery nodes, approaching endgame |
| 20+ | Plenty | Plenty | Plenty | Plenty | Plenty | 3-10 | Final capstones, Omega |

---

## 9. Visual Layout Suggestion

Inspired by your reference images, the tree should flow **top-to-bottom** with the root at center-top:

```
                        [ROOT]
               ╱    ╱     │     ╲    ╲
            FP-1  DM-1  FO-1  AR-1  (hidden mastery)
             │     │     │     │
            FP-2  DM-2  FO-2  AR-2
            ╱ ╲   ╱ ╲   ╱ ╲   ╱ ╲
         FP-3 FP-4 ... (branching pattern)
            ╲ ╱        
            FP-5  (convergence nodes)
             │
            FP-6
             │
            MS-1 ←── (cross-branch requirement from DM-2)
```

---

## Open Questions

> [!IMPORTANT]
> **Q1: Do resources persist across runs?** The current `ResourceManager` doesn't seem to save/load. If resources reset each run, the skill tree can only be purchased during the game-over screen before the next run starts. Is that the intended flow?

> [!IMPORTANT]
> **Q2: Do you have any existing special rocket prefabs/SOs?** I saw `SpecialRocketSO` in the code but didn't find any configured assets. Should I design the Nuclear Rocket SO, or do you already have one?

> [!WARNING]
> **Q3: Node count — 33 nodes vs your reference images.** Your reference image 2 shows ~25 nodes. 33 is a bit more. Do you want me to trim to ~25 by reducing Mastery to 4 nodes, or is 33 fine?

> [!NOTE]
> **Q4: Is there anything else the player spends resources on?** If there are shops, upgrades outside the skill tree, etc., the economy numbers would need adjustment.

---

## Verification Plan

### After Implementation
1. Create all 33 `SkillTreeNodeSO` assets in Unity Editor
2. Wire up parent-child relationships and `_additionalRequiredNodes`
3. Create all necessary `SkillEffectSO` assets with the specified values
4. Update `PlayerStatsManager` base values to the nerfed amounts
5. Play-test 5+ runs to verify progression curve feels right
6. Verify cost scaling produces the expected values at each rank

### Balance Tuning
- If first run feels *too* punishing: bump `_baseMaxAmmo` from 5 → 6
- If mid-game feels too slow: reduce `_costGrowth` on T2/T3 nodes by 0.1
- If Diamond nodes are unreachable: reduce Diamond costs by 30%
