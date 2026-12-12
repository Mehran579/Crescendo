# 🪩 CRESCENDO

> A neon dance floor that tries to knock you out in time with the music. Stand on the blue, run from the red, and survive the overdrive.

**Crescendo** is a 3D **rhythm-flavoured arena survival game** built in **Unity 6**, made for **two dancers on one screen**: one on the **keyboard**, one on the **mouse**. A 5×5 disco floor lights up in patterns, and you have to dodge the dangerous tiles while a different track plays every run. Midway through each song, the beat drops, the club goes wild, and the game goes into **HYPED UP** mode: everything runs twice as fast and your movement turns into snappy tile-to-tile dashes.

<img width="292.6" height="161.6" alt="9deb013f-13c0-49fd-82d4-637d9952f59b" src="https://github.com/user-attachments/assets/869930aa-8d9a-46d3-bd9b-7f4ed525b1c3" />
<img width="291.0" height="156.4" alt="d566cd03-c19a-4e6e-837b-ee9607566623" src="https://github.com/user-attachments/assets/071698e0-3cbc-47de-bc1f-3c65bfddbb64" />

## ✨ Features

- **Two-player local play**: Player 1 on **keyboard**, Player 2 on **mouse**, sharing the same health and score
- **Endless pattern survival**: the floor flashes **yellow, then red**, and gets harder every 10 seconds
- **HYPED UP mode**: triggered by the **music itself**, with double-speed patterns, a dash-based control scheme, and an **OVERDRIVE!!** popup
- **Healing tiles** that appear in purple and turn green
- **10 tracks**, each with its own "drop" timed to bar 11
- **Music-reactive visuals**: an FFT equalizer, a spinning **disco ball**, moving-head lights, lasers, strobes, and floor washes that sync to the beat
- **Expressive dancers** with 10 face states (damage, healed, psycho, angry, overjoyed, sad, and more)
- **Dash afterimages**, particle effects on red and green tiles, and camera shake on every hit
- **Switchable camera**: side view or top-down with one key
- **Pause menu with a saved volume setting**, and a **game over screen** with a personal best and session history

---

## 🎮 Controls

| Player | Action | Input |
| --- | --- | --- |
| **Player 1** *(keyboard)* | Walk | `W` `A` `S` `D` / Arrow keys |
| **Player 1** *(HYPED UP)* | Dash one tile | Tap a direction (diagonals work) |
| **Player 2** *(mouse)* | Walk | **Left click** the floor |
| **Player 2** *(HYPED UP)* | Dash to a tile | **Left click** the tile |
| Both | Change camera | `Q` |
| Both | Pause / settings | `Esc` |
| Game over | Restart / Quit | `R` or `Enter` / `Esc` |

> Controls use Unity's Input System. Bindings live in `Assets/InputSystem_Actions.inputactions`.

---

## 🟦 How to Play

**Dodge the red tiles. Stand on the green ones.**

| Tile colour | Meaning |
| --- | --- |
| 🟦 **Blue** | Safe |
| 🟨 **Yellow** | Warning: this tile is about to turn red |
| 🟥 **Red** | **Danger**: standing here costs **1 health** |
| 🟪 **Purple** | A healing tile is about to appear |
| 🟩 **Green** | **Heal**: standing here gives **+1 health** |

- You share one pool of **chances** (10 in the shipped scene). When it hits 0, the run ends.
- Each pattern can hurt each dancer **once**, and heal each dancer once.
- Your **score** rises every second you survive. It rises faster as levels go up, and faster still during HYPED UP.

---

## 🔥 HYPED UP

Every track has a **hype-up point** at bar 11 of the song.

1. A couple of seconds before the drop, the dancers pull their **psycho** faces, the early effects start, and the lights build up.
2. The beat hits: **OVERDRIVE!!** flashes on screen and HYPED UP begins for **10 seconds**.
3. Tile patterns run at **2× speed**, and your **score comes in 2× faster**.
4. Walking is replaced with **tile dashes**:
   - **Keyboard:** tap a direction to dash one tile (0.1 s per dash, with a short grace window so diagonals are easy)
   - **Mouse:** click any tile to dash straight to it (0.12 s)
   - Dashing dancers are **immune** to tile damage and healing while they move
5. After 10 seconds, the game cools down until the next track starts.

---

## 📈 Difficulty

The level goes up by **1 every 10 seconds**, forever.

| What scales | Formula | Cap |
| --- | --- | --- |
| Dangerous tiles per pattern | 3 + 0.5 per level | 15 |
| Warning (yellow) time | 1.5 s minus 0.07 s per level | min 0.6 s |
| Player move speed | +3% per level | ×1.6 |
| Score rate | +15% per level | none |

A pattern runs as: **warning** → **danger** (1.5 s) → **reset** → **0.5 s gap** → next pattern. A healing tile appears in about **1 pattern in 7**, 1 to 3 tiles at a time, never more often than every 3 patterns.

---

## 🧠 How It Works

### The floor (`DanceFloor`, `Tile`)
The floor is a **5×5 grid** of tile objects. `DanceFloor` converts world positions to grid cells, and runs one coroutine, `PatternLoop`, that picks random blue tiles, fades them through the phases, and waits. Every duration is divided by `SpeedFactor`, which is 2 during HYPED UP, so the whole loop speeds up at once. Each `Tile` fades its colour with a `MaterialPropertyBlock` and adds an emission glow so red, green, and yellow stay readable under dark club lighting.

### Dancers (`DancePlayer`, `PlayerControllerKeyboard`, `PlayerControllerMouse`)
`DancePlayer` finds the tile under the player every frame. If it is a settled red tile and the player has not yet been hit this pattern, they lose 1 health, a damage effect plays, and the camera shakes. Green tiles work the same way for healing. The two controllers switch between normal movement and HYPED UP dashing, which uses a short `Lerp` between tile centres and a `DashTrail` afterimage.

### Stats and game over (`DanceStats`)
A single shared stats object holds health and score, and calculates points per second from the level, speed factor, and multiplier. At 0 health it plays the die animation on every dancer, disables their controls, and shows the game over panel after a short delay.

### Music and HYPED UP (`MusicManager`, `HypedUpManager`)
`MusicManager` plays a random track (never the same twice in a row) and works out the **bar length** from each track's hype-up point (point ÷ 11 bars). `HypedUpManager` is a small state machine: **Normal** until the hype point, **Hyped** for 10 seconds, then **Cooldown** until the next track. Everything that reacts to the drop subscribes to its `OnHypedChanged` event.

### Visuals (`SongEqualizer`, `DiscoBall`, `ClubLighting`, `AudioReactiveController`)
- **Equalizer:** reads FFT spectrum data and drives rows of glowing bars with peak caps. Sensitivity jumps during HYPED UP.
- **Disco ball:** procedural mirror tiles and spotlight beams that pulse on every bar and spin 3× faster when hyped.
- **Club lighting:** moving heads, lasers, strobes, and floor washes running a new "light program" every 2 bars, building up for 2 bars before the drop.
- **Audio-reactive material:** bass, mids, and treble drive shader parameters.

### Faces and polish (`PlayerExpressions`, `CameraShake`, `CameraViewToggle`)
Ten facial expressions (idle, damage, after-damage, healed, enjoyed, psycho, angry, dash, overjoyed, sad) swap in response to events. `Q` smoothly moves the camera between the side view and a top-down view over half a second.

### UI (`DanceHUD`, `BarsDisplay`, `OverdrivePopup`, `SettingsMenu`, `GameOverPanel`)
The HUD shows chances, score, and the current bar. The pause and game over screens are built in code. Volume and your personal best (score and time) are saved with `PlayerPrefs`, and the game over screen lists your last five runs of the session.

---

## 🚀 Getting Started

### Requirements

- **Unity 6000.3.9f1** (Unity 6.3). Using the exact version avoids upgrade prompts.
- Universal Render Pipeline 17.3
- Input System 1.18, AI Navigation, Timeline, uGUI, TextMeshPro

### Run it

```bash
git clone https://github.com/Mehran579/Crescendo.git
```

1. Open **Unity Hub** → **Add** → select the cloned folder.
2. Let Unity import the project (there are lots of VFX assets, so the first import takes a while).
3. Open `Assets/Scenes/Main UI.unity` and press **Play**.

Build Settings scene order:

| Index | Scene |
| --- | --- |
| 0 | `Main UI` (menu and tutorial) |
| 1 | `Game` |

---

## 📁 Project Structure

```
Assets/
├── Scripts/                 # All gameplay, audio, lighting and UI code
├── Scenes/                  # Main UI and Game
├── Prefabs/                 # Tile, Player_KeyBoard, Player_Mouse
├── Models/                  # Character animations and props
├── Animations/              # Animator controllers
├── Music/                   # The 10 tracks
├── Materials/ Shaders/      # Tile, club, and glow materials and shaders
├── Effects/                 # Custom effects
├── Fonts/                   # Kablammo, Rubik Burned, Michroma
├── Sprites/                 # UI icons and images
├── JMO Assets/ Hovl Studio/ Lana Studio/ Vefects/ VFXPACK_.../   # VFX packs
└── InputSystem_Actions.inputactions
```

### Script cheat sheet

| Script | What it does |
| --- | --- |
| `DanceFloor` | The 5×5 grid, pattern loop, level scaling, heal tiles |
| `Tile` | Tile colours, fades, and glow |
| `DancePlayer` | Reads the tile under the dancer, applies damage and healing |
| `PlayerControllerKeyboard` / `PlayerControllerMouse` | Walking and HYPED UP dashing for each player |
| `DanceStats` | Shared health and score, game over |
| `MusicManager` | Track list, random playback, bar length |
| `HypedUpManager` | HYPED UP state machine |
| `HypedUpEffects` / `OverdrivePopup` | Effects and the OVERDRIVE!! text |
| `SongEqualizer` / `AudioReactiveController` | Music visualisers |
| `DiscoBall` / `ClubLighting` | Beat-synced club lighting |
| `TileAoEEffects` / `DashTrail` | Tile particles and dash afterimages |
| `PlayerExpressions` | Face textures |
| `CameraShake` / `CameraViewToggle` | Camera effects and the `Q` view switch |
| `DanceHUD` / `BarsDisplay` | In-game HUD |
| `SettingsMenu` / `GameOverPanel` | Pause menu and results screen |
| `SceneLoader` | Start button, tutorial panel, async load |

---

## 🙏 Credits

- **Character animations:** [KayKit Character Animations](https://kaylousberg.itch.io/) by Kay Lousberg (CC0)
- **VFX:** Cartoon FX Remaster (JMO), Magic Effects Pack (Hovl Studio), Hyper Casual FX (Lana Studio), Trails VFX URP (Vefects), VFX Pack Impact (Wallcoeur, free version)
- **Bloom:** Kino Bloom
- **Fonts:** Kablammo, Rubik Burned, and Michroma (Google Fonts, Open Font License)
- Everything else by **Mehran**

---

## 📌 Status

Playable from the menu through endless survival to the game over screen, with 10 tracks. Ideas for more tracks, more floor patterns, and online high scores are welcome. Open an issue or a pull request!
