# Economy & Progression System — Hill Climb Race

**Status:** Implemented (Phase 12)  
**Primary Scripts:** `EconomyConfig.cs`, `RewardCalculator.cs`, `EconomyManager.cs`, `VehicleUnlockService.cs`, `StageUnlockService.cs`  
**Config Asset:** `Assets/_Game/ScriptableObjects/Configuration/EconomyConfig_Default.asset`

---

## 1. Currency & Transaction Safety

- Offline-first single virtual currency (**Coins**, non-negative `long`, clamped `0..999,999,999`). Zero real-money IAP, loot boxes, or gambling mechanics.
- `EconomyManager` strictly enforces:
  - **No Negative Balances:** `TrySpendCoins(cost)` rejects any cost exceeding `CoinBalance` or `< 0`.
  - **Overflow Protection:** Clamps additions cleanly to `MaxCoinBalance`.
  - **Single-Commit Run Idempotency:** `TryCommitRunReward(runTransactionId, totalRewardCoins)` records every committed `runTransactionId` so repeated Game Over UI clicks or callbacks can never double-credit a run.

---

## 2. Reward Earning Sources (`RewardCalculator`)

| Source | Default Value (`EconomyConfig_Default.asset`) |
|---|---|
| Collected Coins | Tiers `5`, `25`, `100`, `500` by run distance |
| Front Flip / Back Flip | `+1,000` coins per landed flip |
| Airtime (`>= 1.0s`) | `+250` base + `+250` per additional whole second |
| Distance Milestone | `+100` coins per full `100 m` traveled |
| New Stage Best Distance | `+500` coins bonus |

---

## 3. Content Pricing & Sinks

- **Vehicles (`10`):** Starter `Hill Jeep` (`Free`), progressing from `Trail Dirt Bike` (`2,500`) to `Volt Electric Buggy` (`30,000`).
- **Stages (`6`):** Starter `Countryside` (`Free`), `Desert` (`3,000`), `Arctic` (`6,000`), `Highway` (`9,000`), `Moon` (`12,000`), `Crystal Cave` (`15,000`).
- **Upgrades (`4` categories × `10` levels per vehicle):** Base `500` coins scaling by `1.48×` per level rounded to `50`-coin increments.
