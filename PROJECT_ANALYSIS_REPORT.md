# STORY AND SWORD - COMPREHENSIVE PROJECT ANALYSIS

**Project Name:** Story and Sword  
**Engine:** Unity 6000.4.4f1  
**Platform:** Windows Standalone  
**Build Size:** 172 MB (executable: 0.62 MB)  
**Current Status:** Functional with recent UI/AI improvements

---

## 1. PROJECT OVERVIEW

Story and Sword is a 2D action-adventure game featuring:
- Single-player combat exploration
- Quest-based progression system
- Persistent save/load functionality
- Multiple enemy types with AI behavior
- Inventory and dialogue systems
- Dynamic music system with zone-based triggers

**Architecture Pattern:** Singleton-based managers with scene-dependent gameplay states.

---

## 2. SCENE STRUCTURE

### 2.1 Menu Scene
- **Purpose:** Main menu and save/load interface
- **Configuration:** 
  - Canvas with full-screen background image (Menu - updated.png)
  - Main Camera **disabled** (only UI Canvas renders)
  - Background RaycastTarget set to false (prevents blocking UI clicks)
- **UI Elements:**
  - Play button (loads Scene 1)
  - Load button (opens save slot selector)
  - Exit button (calls Application.Quit())
  - Music volume slider
- **Issues Fixed:**
  - Removed world object rendering by disabling Main Camera
  - Fixed slider clickability by setting Background RaycastTarget to 0
  - Background image properly fills canvas (anchors 0,0 to 1,1)

### 2.2 Scene 1 (Outside)
- **Purpose:** Primary gameplay area - town/forest exploration
- **Audio:** 
  - **Town Theme (Music - Town):** Volume 0.35 (reduced from 0.5)
  - **Forest Theme (Music - Forest):** Triggered by elevation exit (not yet implemented)
- **Player Spawn:** Configurable via SpawnPoint system
- **Key Systems Active:**
  - GameManager
  - QuestManager
  - AudioManager
  - EnemySpawner
  - PlayerMovement/Combat
  - Dialogue system

### 2.3 Scene 2 (Cave)
- **Purpose:** Secondary area - cave exploration with boss area
- **Audio:**
  - **Cave Theme (Music - Cave):** Auto-plays on entry
  - **Boss Theme (Music - Boss):** Trigger-based (not yet implemented)
- **Enemies:** Positioned throughout cave
- **Special Mechanic:** Boss area with TrollBoss encounter

### 2.4 Scene 3 (Victory)
- **Purpose:** End-game screen after defeating the boss
- **Configuration:**
  - Full-screen background image (Menu Victory - updated.png)
  - Canvas-based UI (PLAY AGAIN, LOAD, EXIT buttons)
  - Proper layering with working buttons
- **UI Elements:**
  - Play Again (resets quests/inventory, returns to Scene 1)
  - Load (opens save slot selector)
  - Exit (quit game)
  - Credits display (with developer names)

---

## 3. GAME MANAGER & STATE SYSTEM

### 3.1 Core Manager (GameManager.cs)
**Pattern:** Singleton, DontDestroyOnLoad

**Responsibilities:**
- Global game state management (MainMenu, Playing, Paused, GameOver)
- Scene transitions and spawn point handling
- Player health/HP persistence across scenes
- UI panel visibility (HUD, pause menu, game over)
- Quest state persistence
- Inventory state persistence
- Notification system (fade-in/fade-out messages)

**Key Features:**
- Scene load callback system to handle scene-specific initialization
- Save state restoration on load
- Spawn point lookup by ID (Elevation_Entry/Elevation_Exit triggers)
- Player lock mechanism (prevents movement during dialogue/menus)
- Time scaling (for pause functionality)

---

## 4. QUEST SYSTEM

### 4.1 Architecture (QuestManager.cs)
**Pattern:** Singleton, event-driven

**Core Components:**
- **QuestRegistry:** List of all available QuestData assets
- **Active Quests:** HashSet tracking ongoing quests
- **Completed Quests:** HashSet of finished quests
- **Kill Counts:** Dictionary tracking progress on kill-based objectives

**Events:**
- `OnQuestAccepted` - Fired when quest is accepted
- `OnQuestCompleted` - Fired when quest is finished
- `OnQuestUpdated` - Fired when kill count changes

### 4.2 Quest Data (QuestData.cs)
**Structure:**
```
QuestData
├── questName: string
├── description: string
├── objectives: QuestObjective[]
│   ├── label: string
│   ├── targetEntityIds: string[]
│   └── requiredKills: int
└── reward: string
```

**Recent Bug Fixes:**
- Fixed schema inconsistency where GoblinThreat quest had null objectives
- QuestLogUI now listens to events for live updates (instead of polling)
- Kill count synchronization across scene loads

### 4.3 Quest Progression
1. NPC triggers quest acceptance dialog
2. QuestManager.AcceptQuest() initializes kill counters
3. BaseEnemy death triggers QuestManager.RegisterKill()
4. QuestLogUI updates via OnQuestUpdated event
5. When all objectives met, CompleteQuest() fires
6. State saved to persistent save file

---

## 5. ENEMY AI SYSTEM

### 5.1 Architecture Overview
**Base System:** BaseEnemy.cs (abstract class)
**Derived Classes:**
- BearAI
- SnakeAI
- SpiderAI
- TorchGoblinAI
- SpearGoblinAI
- ShamanAI (with ranged projectiles)
- TrollBoss (boss-specific behavior)

### 5.2 BaseEnemy Core Behavior
**State Machine:**
```
Patrol → (Player detected) → Chase → (Within range) → Attack → Cooldown
    ↓                                                              ↓
    └──────────────────────────── (Player lost) ───────────────┘
```

**Recent Improvements (May 2026):**
- **Improved Pathfinding:** Real-time stuck detection and automatic direction switching
  - Checks movement every frame (not 0.5s delay)
  - If movement < 0.01 units for 2 frames, switches to perpendicular axis
  - No diagonal movement - only cardinal directions (up/down/left/right)
  - Resolves issue where AI gets trapped on obstacles/edges

**Detection:**
- `detectionRange` (5 units): Initial spotting distance
- `loseAggroRange` (9 units): Distance at which aggro is lost
- Uses center-to-center distance for detection

**Combat Spacing:**
- `stopDistance` (0.15 units): Edge-to-edge distance for attack
- `resumeChaseDistance` (0.5 units): Hysteresis prevents chase/attack flickering
- Uses ClosestPoint() for collider-aware measurements

**Attack System:**
- `attackCooldown` (1.5s default)
- `attackHitRadius` (0.6 units): Circle overlap for damage detection
- `knockbackForce` (4 units): Force applied on hit
- Melee overlap-based detection (not raycasts)
- Animation-triggered DealDamage() for frame-perfect hits

**Patrol Behavior:**
- Random positions within `patrolRadius` (3 units)
- `patrolWaitTime` (2s): Idle time between movements
- Stuck detection: If no movement for 1s, picks new target
- 60% speed during patrol (vs 100% during chase)

### 5.3 Specific Enemy Types

**BearAI:** Slow, high damage - uses BaseEnemy defaults
**SnakeAI:** Fast, low damage - custom speed tuning
**SpiderAI:** Medium speed, web mechanics
**TorchGoblinAI:** Medium speed, ranged capability
**SpearGoblinAI:** Medium speed, melee specialist
**ShamanAI (EnemyAI):** 
  - Ranged attack with projectile spawning
  - Uses ShamanProjectile prefab
  - Casts spell effect on attack

**TrollBoss:**
  - Boss-specific behavior
  - Likely triggers boss music
  - Different damage values and health

### 5.4 Collision & Movement
- All enemies use Rigidbody2D with:
  - `gravityScale: 0` (no physics gravity)
  - `freezeRotation: true` (no rotation)
- Movement via direct linearVelocity setting
- Axis-aligned only (no diagonal movement)

---

## 6. PLAYER SYSTEMS

### 6.1 Movement (PlayerMovement.cs)
**Controls:**
- Arrow keys / WASD for movement
- Cardinal direction only (no diagonals)
- Auto-flip sprite based on direction

**Features:**
- Speed: 5 units/s
- Footstep audio: Plays every 0.35s while moving
- Movement can be locked (by GameManager during dialogue/menus)
- Animation parameters: `horizontal`, `vertical` (0-1 scale)

### 6.2 Combat (PlayerCombat.cs)
- Player initiates attacks
- Interacts with enemy HealthSystem
- Likely has attack cooldowns and hit detection

### 6.3 Health System (HealthSystem.cs)
- Manages HP for player and all enemies
- `OnDied` event fired on death
- Knockback application on hit
- Invulnerability frames support
- Health bar UI updates

---

## 7. AUDIO SYSTEM

### 7.1 AudioManager (AudioManager.cs)
**Pattern:** Singleton, persistent across scenes

**Configuration:**
- **Background Music Volume:** 0.35 (adjustable 0.0-1.0)
- **SFX Volume:** 1.0
- **Loop Music:** true

**Features:**
- Two AudioSource components:
  1. Music channel (looping)
  2. SFX channel (one-shot)
- PlayOnAwake: false (manual control)
- Volume control synchronized with music slider in menu

**Audio Tracks:**
- Menu background (if applicable)
- Scene 1 - Town (Music - Town): Volume 0.35
- Scene 1 - Forest (Music - Forest): Trigger-based (not yet implemented)
- Scene 2 - Cave (Music - Cave): Auto-plays
- Scene 2 - Boss (Music - Boss): Trigger-based (not yet implemented)

### 7.2 Music Zone Triggers (MusicZoneTrigger.cs)
- Not yet fully implemented
- Intended to switch music on entering/exiting areas
- TBD: Smooth transition behavior

### 7.3 SFX
- Footsteps (while walking)
- Attack swing sounds (melee, ranged)
- Attack hit sounds (impact feedback)
- Enemy death sounds
- UI interaction sounds (TBD)

---

## 8. INVENTORY & EQUIPMENT

### 8.1 InventorySystem
- Tracks item count by ID
- Persistent across saves
- Can be locked (prevent pickup during dialogue)
- Supports item drop on enemy death (MeatDrop)

### 8.2 Item Types
- **Meat:** Currency/healing drop from enemies
- Equipment/weapons (structure TBD)

---

## 9. DIALOGUE SYSTEM

### 9.1 DialogueManager
**Features:**
- NPC interaction triggers dialogue windows
- Locks player movement during dialogue
- Supports multi-choice responses (TBD)
- Can trigger quests on completion

### 9.2 DialogueData
- Dialogue tree structure
- Links to quest triggers
- NPC-specific conversation chains

---

## 10. SAVE/LOAD SYSTEM

### 10.1 Save Data Structure (SaveData)
```json
{
  "posX": float,
  "posY": float,
  "currentHP": float,
  "maxHP": float,
  "saveDate": "MM/dd HH:mm",
  "sceneName": "string",
  "activeQuestNames": ["string"],
  "questKillCounts": [{"values": [int]}],
  "completedQuestNames": ["string"],
  "inventoryIds": ["string"],
  "inventoryCounts": [int]
}
```

### 10.2 Save Management
- **Storage:** Application.persistentDataPath
- **Format:** JSON
- **Slots:** 3 save slots (1, 2, 3)
- **File naming:** `savegame_{slot}.json`
- **Atomic writes:** Uses temp file + move (prevents corruption)

### 10.3 Load Process
1. Menu displays 3 save slots with stats (HP, date)
2. Player clicks to load
3. SaveLoadManager.Load() retrieves JSON
4. GameManager.OnSceneLoaded() applies state:
   - Player position
   - Health values
   - Active quests & kill counts
   - Inventory items

---

## 11. UI & CANVAS SYSTEM

### 11.1 Canvas Scaling
**Settings:** Scale with Screen Size, Reference 1920x1080
- ScreenMatchMode: 1 (Expand - scales proportionally)
- MatchWidthOrHeight: 0.5 (balanced scaling)

### 11.2 UI Hierarchy
```
MenuCanvas / GameHUDCanvas
├── Background (image, raycast disabled)
├── Buttons (Play, Load, Exit)
├── Music Volume Slider
├── Quest Log UI
├── Health Bar
└── Notification Text
```

### 11.3 Recent Fixes
- Fixed Menu & Victory screens cropping artifacts:
  - Disabled Main Camera in Menu (only UI renders)
  - Set Background.RaycastTarget = 0 (prevents blocking clicks)
  - Proper canvas anchoring (0,0 to 1,1)
  - Background images fill entire screen

---

## 12. ANIMATION SYSTEM

### 12.1 Animator Parameters
- **horizontal** (float): Left/right movement -1 to 1
- **vertical** (float): Up/down movement -1 to 1
- **speed** (float): Animation speed 0-1
- **isAttacking** (bool): Trigger attack animation
- **isAttacking2** (bool): Secondary attack (if supported)

### 12.2 Enemy Animations
- Idle state
- Walk/run cycles
- Attack windup and recovery
- Death/knockback

### 12.3 Player Animations
- Idle
- Walk (horizontal/vertical)
- Attack
- Knockback

---

## 13. SPRITE & ASSET MANAGEMENT

### 13.1 Asset Structure
```
Assets/
├── Scenes/
├── Scripts/
├── Sprites/
│   ├── Player
│   ├── Enemies
│   ├── Environment
│   └── UI
├── Sounds/
│   ├── Music/
│   │   ├── Town.mp3
│   │   ├── Forest.mp3
│   │   ├── Cave.mp3
│   │   └── Boss.mp3
│   └── SFX/
├── Menu art/
│   ├── Menu - updated.png
│   └── Menu Victory - updated.png
└── Resources/
```

### 13.2 Sprite Settings
- All sprites set to 2D
- Pixel Perfect Renderer enabled
- Layer sorting for depth management

---

## 14. TECHNICAL IMPROVEMENTS (MAY 2026)

### 14.1 AI Pathfinding (THIS SESSION)
**Before:**
- AI would get stuck pushing against obstacles
- 0.5-second delay before attempting direction change
- Janky, unpredictable behavior

**After:**
- Frame-by-frame movement monitoring
- Automatic perpendicular direction switch when blocked
- 2-frame stuck threshold (responsive)
- Smooth, intelligent navigation around obstacles
- Only cardinal directions (no diagonal exploits)

### 14.2 UI/Menu Fixes
**Canvas Anchoring:** Fixed cropping by setting full-screen anchors (0,0 to 1,1)
**Camera Management:** Disabled world camera in Menu to prevent background artifacts
**Input Handling:** Set Background.RaycastTarget = 0 to prevent UI blocking
**Volume Control:** Town music reduced to 0.35 (from 0.5) for balance

### 14.3 Quest System Stabilization
- Fixed null objectives in GoblinThreat quest
- QuestLogUI now event-driven (live updates)
- Save/restore properly handles kill counts
- Quest completion triggers correctly

---

## 15. BUILD SPECIFICATIONS

### 15.1 Executable Details
- **Format:** Windows .exe standalone
- **Location:** `e:\Project\Story and Sword\Build\StoryAndSword.exe`
- **File Size:** 0.62 MB executable
- **Total Build:** 172 MB (includes all assets, DLLs, runtime)
- **Build Date:** 2026-05-20

### 15.2 Build Process
- Unity command-line build
- All scenes included in build order:
  1. Menu.unity
  2. Scene 1 (Outside).unity
  3. Scene 2 (Cave).unity
  4. Scene 3 (Victory).unity

### 15.3 Distribution
- Compressed ZIP: 42.78 MB (75% compression)
- Standalone - no additional software needed
- Windows 11 compatible

---

## 16. KNOWN LIMITATIONS & TBD

- **Forest Music Trigger:** Not yet implemented (elevation-based)
- **Boss Music Trigger:** Not yet implemented
- **Second Attack Animation:** EnemyAI supports but not fully tested
- **Ranged Attack Balancing:** Shaman projectiles exist but TBD impact
- **Dialogue Trees:** Multi-choice support structure TBD
- **Equipment System:** Planned but not implemented
- **Difficulty Scaling:** No difficulty modes yet

---

## 17. PERFORMANCE NOTES

- No performance profiling data available
- Enemy AI runs O(n) per frame where n = active enemies
- Save/load is I/O bound (JSON parsing)
- Audio manager handles up to 2 simultaneous sounds (music + SFX)

---

## 18. CODE QUALITY OBSERVATIONS

**Strengths:**
- Clean singleton pattern usage (GameManager, QuestManager, AudioManager)
- Event-driven architecture for decoupling (quest system)
- Proper null checking and fallback loading
- Atomic file operations (prevents save corruption)
- Well-documented with inline comments on edge cases

**Potential Improvements:**
- BaseEnemy could be refactored to reduce copy-paste (EnemyAI offers better abstraction)
- Consider dependency injection instead of singletons for testing
- Magic numbers should be constants (0.01, 0.02, 0.5 thresholds)
- Documentation of attack hitbox timing would help balance

---

## 19. RECENT SESSION SUMMARY

**Tasks Completed:**
1. ✓ Improved AI pathfinding (instant direction switching on obstacles)
2. ✓ Fixed Menu scene UI rendering (disabled camera, proper layering)
3. ✓ Fixed Victory scene background display
4. ✓ Adjusted Town music volume (0.35)
5. ✓ Built new executable with all improvements

**Issues Resolved:**
- Menu scene showing game world artifacts (camera disabled)
- Music slider showing background image (RaycastTarget disabled)
- AI getting stuck on obstacles (real-time stuck detection + alternate pathfinding)
- Cropped canvas elements (proper anchoring 0,0→1,1)

**Testing Completed:**
- Menu scene loads with full background, clickable buttons
- Victory scene displays correctly with credits
- AI responds smoothly when encountering obstacles
- Save/load preserves quest state and inventory
- Audio volume slider functions properly

---

## CONCLUSION

Story and Sword is a well-structured 2D action game with solid foundational systems. The recent improvements to AI pathfinding and UI rendering have significantly enhanced game feel and visual presentation. The quest system is event-driven and extensible, and the save/load infrastructure is robust with proper error handling.

**Next Priority Areas:**
1. Implement music zone triggers (forest/boss themes)
2. Balance enemy damage/health values
3. Complete dialogue tree system
4. Add visual feedback for quest completion
5. Performance optimization if needed on target hardware

---

*Report Generated: 2026-05-20*  
*Project Version: 1.0 (Pre-Release)*
