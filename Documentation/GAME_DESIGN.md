# Game Design Document — Hill Climb Race

**Status:** High-Level Design Blueprint (Planned — Gameplay systems will be implemented across Phases 2–16)

---

## 1. Vision & Core Pillars

An original, offline-first 2D physics-based side-scrolling hill racing game built for Android, iOS, and Windows testing:

1. **Tactile Two-Pedal Physics:** Easy to learn with only **Gas** and **Brake**, yet deeply skill-based — balancing wheel traction on steep hills and pitch control mid-air.
2. **Endless Progression Loop:** Drive as far as possible before running out of fuel or flipping onto the driver's head, collect coins and stunt bonuses, upgrade vehicle stats, and unlock new vehicles and terrain biomes.
3. **Readable 2D Cartoon Presentation:** Bright, distinct environments with smooth rolling procedural hills, multilayer parallax depth, and snappy 60 FPS mobile performance.
4. **Offline-First Reliability:** Full single-player progression saved locally with zero mandatory internet dependency.

---

## 2. Core Gameplay Loop (Planned)

```text
[Main Menu / Garage]
   ├── Select Vehicle & Stage
   ├── Spend Coins on Upgrades (Engine, Suspension, Tires, 4WD/Fuel)
   └── Press Start -> [Gameplay Scene]
                          ├── Drive across endless procedural terrain
                          ├── Collect Coins & Fuel Cans; earn Air Time / Flip Stunts
                          ├── Run ends on: Out of Fuel OR Driver Head Crash
                          └── [Game Over Summary] -> Coins banked + Best Distance saved -> Retry or Garage
```

---

## 3. Planned Feature Set

- **Vehicles (Phases 3 & 13):** Starter Hill Jeep/Buggy plus unlockable vehicles with unique mass, wheelbase, suspension geometry, grip, and fuel capacity (e.g., Motocross Bike, Monster Truck, Dune Buggy, Rally Car).
- **Environments / Stages (Phases 4, 5, 10, 13):** Distinct biomes with varied terrain roughness, friction, gravity feel, and parallax art (e.g., Countryside, Desert Canyon, Arctic Glacier, Highway, Lunar Surface).
- **Collectibles & Stunts (Phases 6 & 7):** Terrain-hugging coin arcs, escalating-distance fuel cans, Air Time rewards, Frontflip/Backflip bonuses, and Distance Milestone rewards.
- **Upgrades & Customization (Phases 11 & 13):** Tiered upgrades (Engine, Suspension, Tires, Fuel/Drivetrain) plus original visual paint/rim/decal customization.
- **Audio & Polish (Phase 14):** Dynamic RPM-pitched engine audio, terrain surface cues, stunt chimes, suspension thuds, and original music tracks.

---

## 4. Non-Goals for Phase 1

No gameplay mechanics, vehicles, terrain, UI screens, audio, monetization, or online services are implemented in Phase 1. Phase 1 strictly delivers the audited, validated project foundation.
