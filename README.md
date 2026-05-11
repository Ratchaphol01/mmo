# Dark Souls-Style 3D MMO RPG — Unity Project

## Requirements
- **Unity 2022.3 LTS** (download from unity.com)
- All packages install automatically via `Packages/manifest.json`

## Project Structure

```
Assets/Scripts/
├── Player/
│   ├── PlayerController.cs   — Movement, rolling, sprinting (stamina)
│   ├── PlayerStats.cs        — HP, Stamina, Souls, leveling
│   └── PlayerCombat.cs       — Light/heavy attack, block, parry
├── Camera/
│   └── CameraController.cs   — Third-person camera + lock-on (Q)
├── Enemy/
│   ├── EnemyAI.cs            — State machine: Patrol → Chase → Attack
│   └── EnemyStats.cs         — Enemy HP, damage, souls reward
├── World/
│   ├── TerrainGenerator.cs   — Procedural open-world terrain
│   ├── BonfireCheckpoint.cs  — Rest, save checkpoint, respawn
│   └── WorldManager.cs       — Enemy spawning & respawn (60s timer)
├── Network/
│   ├── NetworkGameManager.cs — Host/join up to 32 players (NGO + UTP)
│   └── PlayerNetworkSync.cs  — Position interpolation + name tags
├── UI/
│   ├── HUDManager.cs         — HP/stamina bars, souls counter, zone text
│   └── MainMenu.cs           — Host / Join IP:Port / Player name
└── Systems/
    ├── SoulsSystem.cs         — Drop soul orb on death, recover on return
    ├── SaveSystem.cs          — JSON save: last bonfire + player stats
    └── ItemPickup.cs          — Loot pickups (weapons, consumables)
```

## Controls

| Action          | Key/Button         |
|-----------------|--------------------|
| Move            | WASD               |
| Sprint          | Left Shift         |
| Roll / Dodge    | Space              |
| Light Attack    | Left Mouse Button  |
| Heavy Attack    | E                  |
| Block           | Right Mouse Button |
| Parry           | Right Mouse (tap)  |
| Lock-On Target  | Q                  |
| Camera          | Mouse              |

## Scene Setup

### 1. Create Main Menu Scene
- Add `Canvas` with MainMenu.cs
- Add `NetworkGameManager` GameObject with `NetworkGameManager.cs`

### 2. Create Game World Scene
- Add `Terrain` GameObject with `TerrainGenerator.cs`
- Add `WorldManager` GameObject with `WorldManager.cs`
- Add `SoulsSystem` GameObject with `SoulsSystem.cs`
- Add `SaveSystem` GameObject with `SaveSystem.cs`
- Add `Canvas` with `HUDManager.cs`
- Add `Camera` with `CameraController.cs`
- Add `NetworkManager` GameObject:
  - Add `NetworkManager` component
  - Add `UnityTransport` component
  - Assign Player Prefab (see below)

### 3. Create Player Prefab
- `CharacterController` + `PlayerController` + `PlayerStats` + `PlayerCombat` + `PlayerNetworkSync`
- Child `Armature` with `Animator`
- Child `GroundCheck` empty at foot level
- `NetworkObject` component (required for NGO)

### 4. Create Enemy Prefab
- `NavMeshAgent` + `EnemyAI` + `EnemyStats`
- Child `Armature` with `Animator`
- `NetworkObject` component
- Layer: set to Enemy layer (configure `enemyMask` fields)

### 5. Create Bonfire Prefab
- `BonfireCheckpoint.cs`
- `Trigger Collider` (Is Trigger = true)
- Particle System for flame
- `NetworkObject` component

## Networking
- **Host**: starts a server + local client. Share your IP with friends.
- **Client**: enter host's IP + port 7777 to join.
- Up to 32 players share the same open world in real time.
- Enemy kills, soul drops, and bonfire rests are server-authoritative.

## Dark Souls Mechanics Implemented
- **Stamina gate** — rolling and sprinting cost stamina; attacks do too
- **Roll invincibility** — handled by `IsRolling` flag (add i-frames in Animator)
- **Souls currency** — drop on death as a glowing orb, recover on revisit
- **Bonfire checkpoints** — rest to heal, save progress, respawn enemies
- **Lock-on** — press Q to snap camera to nearest enemy in FOV
- **Parry window** — tap RMB for a 0.3s parry frame before holding to block
- **Combo system** — up to 3-hit light attack chains

## Tips
- Bake a **NavMesh** on your terrain (Window → AI → Navigation → Bake)
- Add an **Animator Controller** to enemy/player prefabs with triggers:
  `Speed`, `Roll`, `LightAttack`, `HeavyAttack`, `Block`, `Parry`, `Die`
- Use **URP** for better visual quality (already in packages)
