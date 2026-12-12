# Folder Structure — Hill Climb Race

All original game files are isolated under `Assets/_Game/` to stay cleanly separated from pre-existing Unity Get Started template assets (`Assets/Audio`, `Assets/Materials`, `Assets/Prefabs`, `Assets/Scenes`, `Assets/Skyboxes`, `Assets/SourceFiles`, `Assets/TextMesh Pro`, `Assets/Tutorials`, `Assets/UI`, `Assets/VFX`). Pre-existing assets were **not** moved or deleted to preserve all Unity GUIDs and scene references.

---

## 1. Directory Tree

```text
c:\Users\panja\Hill Climb Race\
├── .gitignore
├── README.md
├── AGENTS.md
├── Documentation/                 # All technical, design, QA, and phase reports
├── Packages/                      # Unity Package Manager manifest & lock file
├── ProjectSettings/               # Unity project settings (layers, physics, build scenes)
└── Assets/
    ├── [Pre-existing Unity Template Folders — Preserved Untouched]
    └── _Game/
        ├── Art/
        │   ├── Backgrounds/
        │   │   ├── Sky/
        │   │   ├── Clouds/
        │   │   ├── Mountains/
        │   │   ├── Hills/
        │   │   └── Foreground/
        │   ├── Vehicles/
        │   │   ├── Bodies/
        │   │   ├── Wheels/
        │   │   └── Suspension/
        │   ├── Characters/
        │   ├── Terrain/
        │   ├── Collectibles/
        │   ├── Environment/
        │   ├── Icons/
        │   ├── UI/
        │   └── Particles/
        ├── Animations/
        ├── Audio/
        │   ├── Music/
        │   ├── Engine/
        │   ├── Environment/
        │   ├── UI/
        │   └── SFX/
        ├── Materials/
        ├── PhysicsMaterials/
        ├── Prefabs/
        │   ├── Core/
        │   ├── Vehicles/
        │   ├── Characters/
        │   ├── Terrain/
        │   ├── Collectibles/
        │   ├── Environment/
        │   └── UI/
        ├── Scenes/                # Bootstrap.unity, MainMenu.unity, Gameplay.unity
        ├── Scripts/
        │   ├── HillRacing.Runtime.asmdef
        │   ├── Core/              # AppBootstrapper, AppServices, GameState, SceneLoader, GameLogger
        │   ├── Configuration/     # GameConfig.cs
        │   ├── Events/            # Planned (Phase 3–8)
        │   ├── Vehicles/          # Planned (Phase 3)
        │   ├── Input/             # Planned (Phase 3)
        │   ├── Physics/           # Planned (Phase 3)
        │   ├── Camera/            # Planned (Phase 5)
        │   ├── Terrain/           # Planned (Phase 4)
        │   ├── Environment/       # Planned (Phase 5)
        │   ├── Collectibles/      # Planned (Phase 6)
        │   ├── Gameplay/          # Planned (Phase 6–8)
        │   ├── Economy/           # Planned (Phase 11)
        │   ├── Upgrades/          # Planned (Phase 11)
        │   ├── UI/                # Planned (Phase 2, 8–11)
        │   ├── Audio/             # Planned (Phase 14)
        │   ├── SaveSystem/        # Planned (Phase 12)
        │   └── Utilities/         # Planned (Phase 4+)
        ├── ScriptableObjects/
        │   ├── Configuration/     # GameConfig.asset
        │   ├── Vehicles/          # Planned (Phase 3 & 13)
        │   ├── Stages/            # Planned (Phase 4 & 10)
        │   ├── Upgrades/          # Planned (Phase 11)
        │   └── Economy/           # Planned (Phase 11)
        ├── Settings/              # Future game-specific URP / Input / AudioMixer assets
        ├── Editor/                # HillRacing.Editor.asmdef, Phase1FoundationValidator.cs
        └── Tests/
            ├── EditMode/          # HillRacing.Tests.EditMode.asmdef & unit tests
            └── PlayMode/          # HillRacing.Tests.PlayMode.asmdef & smoke tests
```

---

## 2. Empty Directory Preservation

Leaf directories under `Assets/_Game/` that do not yet contain Phase 1 assets include a `.gitkeep` dotfile. Unity ignores dotfiles during asset import, while Git tracks them so the complete folder hierarchy is preserved across clones.

---

## 3. Naming Conventions

| Asset Type | Convention | Example |
|---|---|---|
| C# Scripts & Classes | `PascalCase`, matching filename | `AppBootstrapper.cs`, `GameConfig.cs` |
| Interfaces | `IPascalCase` | `ISceneLoader.cs`, `IGameStateService.cs` |
| Scenes | `PascalCase` | `Bootstrap.unity`, `MainMenu.unity`, `Gameplay.unity` |
| ScriptableObject Assets | `PascalCase` or `<Domain>_<Name>` | `GameConfig.asset`, `Vehicle_Jeep.asset` |
| Prefabs | `PF_<Category>_<Name>` or `PascalCase` | `PF_Vehicle_Buggy.prefab`, `PF_Collectible_Coin.prefab` |
| Sprites | `SPR_<Category>_<Name>` | `SPR_Vehicle_Buggy_Body.png` |
| Audio Clips | `SFX_`, `MUS_`, `ENG_`, `UI_` prefixes | `ENG_Buggy_Loop.wav`, `SFX_Coin_Pickup.wav` |
| Materials / Physics2D Materials | `MAT_` / `PM2D_` prefixes | `PM2D_Tire_Rubber.physicsMaterial2D` |
