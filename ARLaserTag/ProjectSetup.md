# Kisan's Light Arena - Project Setup

## Project Configuration

**Project Name:** Kisan's Light Arena  
**Engine:** Unity 2022 LTS  
**Target Platforms:** Android, iOS  
**Max Players:** 6  
**Arena Size:** 10m x 10m max (local WiFi area)  
**Game Type:** Free-for-all AR Laser Tag  

## Core Requirements

1. **AR Tracking:** Plane detection + image target fallback
2. **Local Networking:** WiFi LAN only, peer-to-peer or lightweight relay
3. **Player Range:** 10m radius from arena center
4. **Medical Items:** Health packs, inhalers
5. **Weapon Progression:** XP system unlocking 4 guns

## Unity Settings

- **Target Rendering Resolution:** 1080p (downscale on low-end)
- **Frame Rate Cap:** 30 FPS
- **Graphics Quality:** Auto-detect + manual slider
- **GPU Optimization:** Dynamic batching enabled, single-pass stereo

## Network Topology

```
[WiFi Router/Access Point]
       │
       ├─ Phone 1 ── Player 1
       ├─ Phone 2 ── Player 2
       ├─ Phone 3 ── Player 3
       └─ ... up to 6 phones
```

- Each phone acts as both client AND AR server (host phone selected by whoever creates room)
- No central server needed — local mesh sync
- Photon Fusion Free tier OR custom Relay (keep it lightweight)

## Room System

**Room Creation:**
- Host taps "Create Room" → Becomes Room Host (authoritative for shot validation)
- Room name auto-generates: "KisanArena_[timestamp]"
- Max players: 6
- Range check: All players within 10m of arena center

**Joining a Room:**
- Scan for nearby rooms via Bluetooth LE or mDNS (no central lobby)
- Player taps room → Phone vibrates if outside 10m radius
- All players spawn in same AR space centered on host's position

## Item System

**Health Packs:**
- Spawn at arena corners + random points
- 25 HP restore per pickup
- Cooldown: 45 seconds per location

**Inhalers:**
- 2 per player max
- 25 HP instant restore
- Usage: Tap icon → 3-second cooldown
- Visual indicator: Green cross icon with timer

## Weapon Unlock System

**XP Formula:** `xp = 100 * level²` (logarithmic curve)

| Level | XP To Next | Unlock |
|-------|-----------|--------|
| 1 → 2 | 100 | Pistol (starts unlocked) |
| 3 → 4 | 300 | AK47 |
| 5 → 6 | 500 | Shotgun |
| 10 → 11 | 1000 | Sniper |

**Starting Loadout:**
- All players start with Pistol
- AK47 unlocks @ Level 3
- Shotgun unlocks @ Level 5
- Sniper unlocks @ Level 10

## AR Combat Settings

- **Max Engagement Range:** 30m virtual (sniper can shoot far)
- **Close-Range Damage:** Shotgun 45 HP, AK47 24 HP, Pistol 18 HP
- **Headshot Multiplier:** 2.5x damage
- **Hit Validation:** Server-authoritative (host phone validates)
- **Death Respawn:** 5 seconds, random arena spawn

## Development Phases

### Phase 1: Foundation (Week 1)
- Unity project + AR Foundation
- Basic plane detection
- Player placement in AR
- Room create/join UI

### Phase 2: Core Combat (Week 2)
- Weapon switching (4 guns)
- Raycast hit detection
- Health system
- Death/respawn

### Phase 3: Network & Items (Week 3)
- Room system (create/join, 10m range check)
- Health packs + inhalers spawn
- UI for items/health

### Phase 4: Polish & Optimize (Week 4)
- Low-end device testing
- Graphics quality slider
- Battery/pause handling
- Build & release

---