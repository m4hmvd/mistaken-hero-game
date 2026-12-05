# Contributor Log: Youssef Mohiey

- Full Name: Yousef Mohiey
- Student ID: 248679

---

## Completed Work by Category

### Gameplay & Mechanics
- Level 1 flow manager
  - Details: Intro dialogue, training deck objective, dummy punch, suit transformation, lab exit, checkpoint, optional grape, two street thugs, shopkeeper rescue, exit and level complete.
  - Files: `Assets/Scripts/Core/Level1Manager.cs`
  - Commits: Pending commit
- Player integration
  - Details: Level 1 player setup with movement, jump, melee punch, health, lives, respawn, hurt flicker and checkpoint return.
  - Files: `Assets/Scripts/Player/PlayerController.cs`, `PlayerAbilities.cs`, `PlayerHealth.cs`
  - Commits: Pending commit
- Street Thug combat
  - Details: Two thugs use the existing guard chase and attack logic with a Level 1 Animator controller and punch animation event.
  - Files: `Assets/Scripts/Enemies/GuardLogic.cs`, `EnemyHealth.cs`, `Assets/Characters/StreetThug/Animations/StreetThug_Level1.controller`
  - Commits: Pending commit
- Checkpoint and fall recovery
  - Details: Checkpoint beacon sets the respawn point. The street pit respawns the player without losing a life. Added a second checkpoint before the shopkeeper.
  - Files: `Assets/Scripts/Items/DeadlyDrop.cs`, `Assets/Scripts/Items/Checkpoint.cs`
  - Commits: Pending commit
- Checkpoint effect
  - Details: Gold glow pulse, spark burst and checkpoint sound when the player touches a checkpoint.
  - Files: `Assets/Scripts/Items/CheckpointEffect.cs`, `Assets/Scripts/Items/CheckpointSpark.cs`
  - Commits: Pending commit
- Optional collectibles
  - Details: Three optional grapes around the street route, with a HUD count toast and completion stats.
  - Files: `Assets/Scripts/Items/GrapePickup.cs`, `Assets/Scripts/Core/Level1Manager.cs`
  - Commits: Pending commit
- Audio
  - Details: Level 1 audio manager with jump, punch, hit, checkpoint, grape, suit, knockout and victory sounds.
  - Files: `Assets/Scripts/Core/AudioManager.cs`
  - Commits: Pending commit

### Environment & Level Design
- Level 1 scene
  - Details: Assembled the lab and street from the Level 1 backgrounds and props. Added ground colliders, training deck, suit case, lab shutter, checkpoint, crates, awning, balcony, pit, thugs, shopkeeper and exit arch.
  - Files: `Assets/Scenes/Level01.unity`, `Assets/Scripts/Editor/Level01Builder.cs`
  - Commits: Pending commit
- Level 1 ground tilemap
  - Details: Painted the lab and street floor with the Level 1 Curb and Paving tiles. Added TilemapCollider2D, CompositeCollider2D and a static Rigidbody2D on the Ground layer.
  - Files: `Assets/Scenes/Level01.unity`, `Assets/Environment/Tilesets/Level 1 Lab and Street`
  - Commits: Pending commit
- Sorting layers
  - Details: Backgrounds on Default, ground and props on Ground, characters and interactables on Player. Fixed the pit and platform overlap order.
  - Files: `Assets/Scenes/Level01.unity`
  - Commits: Pending commit

### User Interface & Menus
- Level 1 HUD
  - Details: Reused the existing Einab HUD prefab and the Level 6 dialogue canvas so Level 1 matches the other levels. Removed Air Dash and Super Punch from the Level 1 HUD, resized the ability bar and fitted the objective text inside its docket.
  - Files: `Assets/Scenes/Level01.unity`
  - Commits: Pending commit
- Dialogue popup
  - Details: Replaced the bottom-center box with a world-tracked speech bubble that follows each speaker, points at them with a pixel tail, and shows speaker portraits. Added a generated VT323 TMP font and a pixel bubble frame.
  - Files: `Assets/Scripts/UI/DialogueManager.cs`, `Assets/Scenes/Level01.unity`, `Assets/UI/Fonts/VT323-Regular.ttf`, `Assets/UI/Sprites/Level 01/Dialogue Bubble.png`, `Assets/UI/Sprites/Level 01/Dialogue Tail.png`
  - Commits: Pending commit
- Level complete and pause overlays
  - Details: Added a themed plum and gold completion card with grape and thug stats, a Play Again button, and a simple Esc pause overlay. The completion card now uses the pixel VT323 font, a scaled gold title, dark button label and pixel frame art.
  - Files: `Assets/Scenes/Level01.unity`, `Assets/Scripts/Editor/Level01FinalPolish.cs`
  - Commits: Pending commit
- Character grounding and shopkeeper facing
  - Details: Aligned the player, thugs and lab NPCs to the same floor line, moved the shopkeeper clear of the cart, and made him flip toward the player. Fixed Play Again to reload the level reliably.
  - Files: `Assets/Scripts/Core/Level1Manager.cs`, `Assets/Scripts/Items/FacePlayer.cs`, `Assets/Scenes/Level01.unity`
  - Commits: Pending commit

### Art, Animation & Audio
- Asfour and Street Thug Animator controllers
  - Details: Added code-driven controllers for the civilian player and the Level 1 street thug, including a punch impact animation event.
  - Files: `Assets/Characters/Asfour/Animations/Asfour_Level1.controller`, `Assets/Characters/StreetThug/Animations/StreetThug_Level1.controller`
  - Commits: Pending commit
- Level 1 audio integration
  - Details: Wired the existing Level 1 SFX and the grape and victory clips into the level events.
  - Files: `Assets/Scripts/Core/Level1Manager.cs`
  - Commits: Pending commit

### Level 1 Market Redesign
- Market rescue route
  - Details: Rebuilt the street section around three vendor rescues, a Brute Guard mini-boss behind a market gate, and a short chase after the shopkeeper's stolen savings. Added sequential stall activation so only one rescue fight runs at a time.
  - Files: `Assets/Scripts/Core/Level1Market.cs`, `Assets/Scripts/Items/MarketStall.cs`, `Assets/Scripts/Items/RunnerThug.cs`, `Assets/Scenes/Level01.unity`
  - Commits: Pending commit
- Market combat and presentation
  - Details: Added thrown-crate enemies that can be punched out of the air, a stationary balcony thrower, hit flash, hit stop, camera shake, pixel impact sparks, crowd NPCs, speaker barks, market music, and a rank card based on vendors, jujubes, damage and time.
  - Files: `Assets/Scripts/Items/CrateThrower.cs`, `Assets/Scripts/Items/CrateProjectile.cs`, `Assets/Scripts/Core/CombatJuice.cs`, `Assets/Scripts/Items/MarketNpc.cs`, `Assets/Scripts/UI/DialogueManager.cs`
  - Commits: Pending commit
- Sprite Fusion lab and market assets
  - Details: Created the lab suit display and open variant, the wall formula board, three market stalls, a market cat and a punch impact sprite with Sprite Fusion, then integrated the selected variants into the scene.
  - Files: `Assets/Environment/Props/Level 01/Suit Display.png`, `Suit Display Open.png`, `Lab Formula Board.png`, `Market Stall A.png`, `Market Stall B.png`, `Market Stall C.png`, `Market Cat.png`, `Assets/UI/Sprites/Level 01/Punch Impact.png`
  - Commits: Pending commit
- Level 1 builder
  - Details: Added an editor builder that creates the stall guards, vendors, boss arena, gate, runner, checkpoint, vertical route and rank-card layout, so the scene can be rebuilt without manual placement.
  - Files: `Assets/Scripts/Editor/Level1MarketBuilder.cs`
  - Commits: Pending commit

### Level 1 Mockup Rebuild (Lab + Market)
- Two-scene level flow
  - Details: Rebuilt Level 1 from the HTML mockup as a Dr. Bayram laboratory tutorial and a separate market street. The lab teaches the cable jump, dummy punch, suit-up at the display pod and exit door. The market covers Om Sabah's rescue, the Blue Thug, crate carrying, awning parkour, the crouch/basket passage, the locking pin and lever puzzle, a 4 HP Crate Crusher mini-boss, the recovered cart, the Scorpion parcel and the final gate to Level 2.
  - Files: `Assets/Scenes/Level01.unity`, `Assets/Scenes/Level01_Market.unity`, `Assets/Scripts/Core/Level1LabManager.cs`, `Assets/Scripts/Core/Level1MarketManager.cs`, `Assets/Scripts/Editor/Level1MockupBuilder.cs`
  - Commits: Pending commit
- Provided backgrounds and generated ground
  - Details: Integrated the supplied lab and market background strips with 2.5x uniform backdrop placement, generated a matching dark-metal lab floor tileset, added a second paving row and depth pits, and replaced the old code-drawn backgrounds.
  - Files: `Assets/Environment/Backgrounds/Level 01/Lab Background Provided.png`, `Market Background Provided.png`, `Lab Ceiling Fill.png`, `Market Sky Fill.png`, `Assets/Environment/Tilesets/Level 1 Provided`, `Assets/Environment/Props/Level 01/Lab Pit.png`, `Market Pit.png`
  - Commits: Pending commit
- Character scale and grounding pass
  - Details: Normalized the humanoids to a 1.59-1.77 unit visible height band, scaled the Crate Crusher to a 2.23 unit mini-boss, aligned every character and prop by its visible alpha bottom instead of its transparent frame bottom, and added a `Tools/Einab/Audit Level 1 Grounding` editor check. Ground audit: zero unintended floating objects in the lab; only the intentionally stacked arena crate and the two climbing awnings sit above the floor in the market.
  - Files: `Assets/Scripts/Editor/Level1MockupBuilder.cs`, `Assets/Characters/Asfour/Civilian`, `Assets/Characters/EinabMan/Animation/Crouch/Einab Crouch Sheet.png`, `Assets/Characters/Level 01`
  - Commits: Pending commit
- Crate, dummy and combat fixes
  - Details: Fixed the carried crate position, placed it on the marked step without overlapping the player, and corrected its ground height. The training dummy now breaks into debris and disappears instead of flying away. The first Blue Thug fight uses a readable 2 HP exchange with a longer hit recovery and a shorter player stun.
  - Files: `Assets/Scripts/Items/CarryCrate.cs`, `Assets/Scripts/Items/TrainingDummy.cs`, `Assets/Scripts/Player/PlayerHealth.cs`, `Assets/Scripts/Editor/Level1MockupBuilder.cs`
  - Commits: Pending commit
