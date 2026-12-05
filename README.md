# Iron Knuckle: Debt Collector

A stylized 3D top-down corridor boxing brawler built in **Unity 6 (6000.3.24f1, Universal Render Pipeline)** for **Android Portrait (`1080×1920`)** and **Windows Desktop**. Inspired by *Walkers Attack* (Horde Survivor family), *Iron Knuckle* pairs punchy stance-based melee combat with a complete mobile meta-progression loop: earn Debt Cash across 5 escalating turfs, unlock rooms through Fog-of-War wave buildings, buy permanent Fight Shop upgrades, and evolve your boxer's gloves across three visual tiers.

---

## Key Features

- **Tactical Top-Down Boxing Combat:** Auto-boxing within range plus three switchable stances (`Jab` to interrupt enemy red wind-ups, `Hook` for wide crowd sweeps, and `Uppercut` to shatter armored bouncer shields) alongside in-run roguelite Boxing Perk drafts.
- **5 Separate Chapters (6 Dedicated Unity Scenes):** Strict 1-by-1 sequential unlocking (`MainMenu.unity` + `Level1_BackAlley.unity` through `Level5_Penthouse.unity`) loaded asynchronously via `SceneManager.LoadSceneAsync`, featuring a crisp tutorial Chapter 1 and long 5-to-7 zone gauntlets in Chapters 2–5 with wave-spawning buildings, Fog-of-War gates, mid-level Checkpoints, explosive oil barrels, and 3-star scoring.
- **Data-Driven Fight Shop & Visible 3-Tier Evolution:** Four `ScriptableObject` permanent upgrades (`Punch Power`, `Iron Chin`, `Footwork`, `Debt Magnet`) following an exponential cost curve `Cost(level) = Round(baseCost * 1.5^level)`. Upgrading Punch Power visibly transforms the articulated 3D boxer from **Tier 1: Street Tape Wraps** → **Tier 2: Iron Brass Knuckles (with shoulder pauldrons & chest emblem)** → **Tier 3: Champion Gold Knuckles**.
- **Complete Mobile UI Flow & Adaptive Scaling:** Main Menu with live 3D Boxer showcase, Chapters Select (1–5), Fight Shop, Settings (Master / Music / SFX volume sliders + Reset Save), Loading Screen, Gameplay HUD with virtual joystick, Pause Menu (`Time.timeScale = 0`, restored to `1` on exit), Win/Lose Screen, and an optional, ethical 3-second Mock Rewarded Ad for 2× Cash.
- **Dual-Redundant Save & Load:** Persists Cash, unlocked chapter, upgrade levels, star ratings, high scores, and audio settings to `Application.persistentDataPath/iron_knuckle_save.json` and `PlayerPrefs` immediately on purchases, run completion, settings changes, and `OnApplicationPause(true)`.
- **Performance & Audio Polish:** Generic `ObjectPool<T>` recycling for impact sparks (`FxSpawner`), floating combat callouts (`FloatingText`), and cash drops (`LootPickup`), paired with a 44.1 kHz procedural street-brawler soundtrack (`AudioManager`) and 23 synthesized arcade SFX (`SfxPlayer`).

---

## Controls

| Action | Mobile / Touch | Desktop / PC |
|---|---|---|
| Move Boxer | On-screen Virtual Joystick (bottom-left) | `W` `A` `S` `D` or Arrow Keys |
| Jab Stance (Fast Interrupt) | Tap **1 JAB** card | `1` |
| Hook Stance (Wide Crowd Arc) | Tap **2 HOOK** card | `2` |
| Uppercut Stance (Guard Break) | Tap **3 UPPER** card | `3` |
| In-Run Perk Draft | Tap Perk Card | `1` / `2` / `3` |
| Pause / Resume | Tap **\|\|** button (top-right) | `Esc` or `P` |
| Quick Retry (End Screen) | Tap **RETRY** button | `R` |

---

## Chapter Progression & Economy

| Chapter | Scene | Layout | Wave Doors | Enemy Scaling (HP / Dmg) | Clear Bounty | Rec. Shop Power |
|---|---|---|---|---|---|---|
| **1. Back Alley** *(Tutorial)* | `Level1_BackAlley.unity` | 2 zones + Boss (*Knuckles*) | 1 | `1.00×` / `1.00×` | $25 | Lv 0 |
| **2. Underground Gym** | `Level2_UndergroundGym.unity` | 5 zones + Boss (*Twin Blades*) | 3 | `1.55×` / `1.35×` | $45 | Lv 1+ |
| **3. Parking Garage** | `Level3_ParkingGarage.unity` | 5 zones + Boss (*Bulldozer*) | 3 | `2.15×` / `1.65×` | $75 | Lv 2+ (Tier 2) |
| **4. Nightclub VIP Hall** | `Level4_NightclubVIP.unity` | 6 zones + Boss (*Twin Enforcers*) | 4 | `2.90×` / `2.05×` | $110 | Lv 3+ |
| **5. Loan Shark Penthouse** | `Level5_Penthouse.unity` | 7 zones + Boss (*Chairman Kang*) | 4 | `3.80×` / `2.50×` | $160 | Lv 4+ (Tier 3) |

### Fight Shop Upgrades (`MetaUpgradeSO`)

| Upgrade | Base Cost | Growth | Effect per Level | Max Level |
|---|---|---|---|---|
| **Punch Power (Gloves)** | $50 | `1.5×` | +20% Damage + Glove Evolution at Lv 2 & Lv 4 | 10 |
| **Iron Chin (Max HP)** | $50 | `1.5×` | +25 Permanent Max Health | 10 |
| **Footwork (Move Speed)** | $60 | `1.5×` | +8% Movement Speed | 10 |
| **Debt Magnet (Cash +)** | $75 | `1.5×` | +20% Cash Earned & Wider Magnet Pull | 10 |

---

## Project Structure

```text
Assets/
├── Scenes/
│   ├── MainMenu.unity
│   ├── Level1_BackAlley.unity
│   ├── Level2_UndergroundGym.unity
│   ├── Level3_ParkingGarage.unity
│   ├── Level4_NightclubVIP.unity
│   └── Level5_Penthouse.unity
└── IronKnuckle/
    ├── Data/                  # ScriptableObject assets (Levels 1-5, MetaUpgrades, Enemies, Boss, Perks)
    └── Scripts/
        ├── Core/              # GameManager, SaveManager, ObjectPool, Level1Bootstrap, MobileUIBuilder, SceneLevelMarker
        ├── Data/              # ScriptableObject definitions & combat enums/structs
        ├── Enemies/           # EnemyController (Thug, Knife Thug, Armored Bouncer, Bosses)
        ├── Feedback/          # AudioManager, SfxPlayer, CameraFollow, CharacterAnimatorRig, FxSpawner, FloatingText, StylizedArtFactory
        ├── Player/            # PlayerInputReader, PlayerMovement, PlayerCombat, PlayerHealth
        ├── UI/                # MenuFlowController, HUDController, UpgradePanel, EndPanel, VirtualJoystick, UILabel, ProceduralUISprites
        └── World/             # WaveDoorSpawner, RoomZoneGate, CheckpointPad, ExplosiveBarrel, LootPickup, ExitGate, StylizedProps
```

---

## Getting Started

1. **Prerequisites:** Install **Unity 6 (`6000.3.24f1`)** via Unity Hub (with Windows Build Support and/or Android Build Support).
2. **Open Project:** Clone or download this repository and open the root folder in Unity Hub.
3. **Run in Editor:** Open `Assets/Scenes/MainMenu.unity` and press **Play**.
4. **Build:** Open `File → Build Profiles` (all 6 scenes are pre-registered in Build Settings with `MainMenu.unity` at index `0`) and click **Build**.

---

## Credits

- **Developer:** Muhammad Raffay Asif (`BSCGD-V-A / 241988`)
- **Course:** CG223 — Game Programming (Fall 2026)
- **Instructor:** Muhammad Saqib Raza
