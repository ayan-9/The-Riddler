# THE RIDDLER: Development Progress

Unity 6000.3.24f1 · URP 17.3 · Input System · Windows PC
Last updated: 2026-12-10

This is an honest status document. **Done** means it is implemented and tested. **Placeholder** means it works in game but must be replaced before release. **Not started** means it does not exist yet.

---

## How to play this build

1. Open the project in Unity 6000.3.24f1. On first open, the editor script `ProjectSetup` creates the base materials, the four scenes and the Build Settings. You can rerun it from **The Riddler > Setup Project**.
2. Open `Assets/_Project/Scenes/MainMenu.unity` (or use **The Riddler > Open Main Menu Scene**) and press **Play**.
3. Choose **NEW GAME** to play the whole story in one run: the opening, then the **city investigation** (below), then the rooftop confrontation, the countdown finale and, if you win, Director Malik's epilogue. Each new run has a new seed, so every answer and the whole route change, but each answer always comes from that riddle's own evidence.

**The investigation (riddles 1-20)**
- Every answer is a **place or a person**. Riddle 1 (photo GPS) points at a real landmark. Riddle 20, on every seed, decrypts to "I AM WAITING FOR YOU ON THE ROOFTOP OF UNIVERSAL HEIGHTS IN GULISTAN-E-JOHAR" (answer: Universal Heights; only the Vigenère key and ciphertext change per seed). For riddles 2-19 the cyber work produces a value (an IP, a domain, a hash, a password, a codeword...), and a register file in the evidence ties that value to a venue or a person: that name is the answer. Typing the bare value gives "RIGHT TRAIL" (no penalty) and tells you which register to check.
- The answer is where you go next. Ride the motorbike (parked outside Mehran Heights; **E** to get on or off, **B** to call it to the kerb). A green column of light marks the destination, and the objective shows the distance.
- At a **place**, talk to the worker (a cook, a tea maker, a pharmacist...). The next riddle is found in one of four ways, chosen per seed: an **envelope** handed over with the riddle written across it; the riddle **painted on the shop's wall** (glowing green over the facade; he photographs it); a **dead man outside the shop** with a letter in his hand (at most twice a run, never twice in a row; he lies still, eyes shut, no gore); or the **storeroom upstairs**, where the riddle is on the wall and in a letter on the table. Riddle 19's lead is always the room Rehan Siddiqui rented upstairs. At a **person**, the witness hands over the envelope and their interview notes, which are the register the next riddle needs. In every case a close-up shows the riddle's words, the same text the laptop shows. Nobody calls the detective "policeman": the workers say "Detective sahib".
- **Riddle 20:** when it is solved the detective phones Sub-Inspector Bilal ("Universal Heights, Gulistan-e-Johar. He's waiting on the roof."). Bilal's police car races down University Road with its siren and lights to the fourteen-storey Universal Heights tower at the end of the side street in Gulistan-e-Johar, his team runs in, and the rooftop confrontation starts on the roof of Universal Heights (the building's name is over the roof door).
- Five districts: **Saddar** (the flat, Empress Market, Bolton Market, Frere Hall, Burns Road, 9 shops) plus **Gulistan-e-Johar, Gulshan-e-Iqbal, Nazimabad and Defence** (3 venues each, a chowrangi monument, a park or the seafront, a masjid). Ride east to the Shahrah-e-Faisal gantry at the end of any road to choose a district; the trail's district is marked.
- The detective wears a backpack. Until riddle 1 is solved the laptop sits on his desk at home (E or **L** uses it there). Solving riddle 1 plays a short scene: he closes the lid and slides the laptop into the backpack. From then on **L** takes it out anywhere off the bike: he reaches over his shoulder, sets it on the nearest table, counter, desk or car bonnet within reach (at home, its own spot on the desk), or holds it open on his forearm when nothing is near, and the laptop screen opens. **L** or **TAB** closes it and he puts it away. TAB closes the laptop even from the answer box; L does not while you are typing.
- Each riddle's envelope also carries a one-line word riddle about where it leads.
   - To watch the other two cinematics, go to **INVESTIGATION ARCHIVE** and choose **CINEMATIC: THE RIDDLER** or **CINEMATIC: THE CARD**.
   - To play all 20 riddles, go to **INVESTIGATION ARCHIVE > RIDDLE LAB**.
4. You can press Play in any scene directly. `SceneBootstrap` creates whatever is missing.
5. **SETTINGS** (top-left corner of every screen, or F1) has three tabs:
   - **AUDIO**: master, music, voices, effects, and rain/traffic/city volume, plus subtitles.
   - **LIGHTING**: brightness, room fill light, lamps, dark screen edges, film grain, and a reset button. Changes apply live.
   - **GAME**: quality, difficulty, mouse, FOV and invert Y.

**Hierarchy while playing**
- Each scene files what it builds into folders: `--- SYSTEMS ---`, `--- UI & MENUS ---`, `--- CAMERAS ---`, `--- LIGHTING ---` (with `[Lighting Controller]`), `--- CHARACTERS ---`, `--- ENVIRONMENT ---` and `--- AUDIO ---`.
- `DontDestroyOnLoad > [GameManager] > [Game Settings]` shows every option the game is using. Editing a value in the Inspector applies it live and saves it.

**Replacing audio**
- **The Riddler > Audio Library** selects `Resources/AudioLibrary.asset`, which has a slot for every music track, effect, ambience loop and voice line. Each voice slot shows its line text.
- Drag a clip into a slot to replace that sound. Empty slots fall back to the built-in placeholder.

**Controls**

| Action | Keyboard / mouse | Gamepad |
|---|---|---|
| Move | WASD | Left stick |
| Sprint / walk toggle | Shift / CapsLock | |
| Crouch | C or Ctrl | |
| Jump | Space | |
| First/third person | V | Right-stick press |
| Aim | Right mouse button | |
| Interact | E | X / West |
| Laptop | L (TAB also opens and closes it), once the laptop has been unlocked | |
| Pause | Esc | |
| Skip a cinematic | Hold Space or Esc | Hold A / South |
| Settings | SETTINGS button (top-left) or F1 | |
| Clean screen for recording (hide HUD, button, menu) | F10 | |

---

## Systems

| System | Status | Notes |
|---|---|---|
| Project and scenes | Done | 4 scenes, each containing one `SceneBootstrap`. All content is built at runtime from code. Build Settings are filled in automatically. |
| Game manager, saves, settings | Done | `persistentDataPath/run.json` and `settings.json`, written atomically. Low/Medium/High presets change render scale, shadow distance, MSAA, frame cap, DOF, rain density, crowd and traffic size. |
| Permadeath | Done | Death deletes the run, shows a summary, and the next run gets a new seed. F9 in the editor or a dev build triggers a test death. |
| Player (TPS/FPS) | Done | CharacterController with walk/run/sprint/crouch/jump, a collision-aware third-person camera, first-person head bob, and aim zoom. |
| Interaction | Done | Sphere-cast prompts, doors, one-shot pickups. |
| 20 cybersecurity riddles | Done | Seeded per run and generated deterministically. Each riddle has an independent solver that reads only the evidence. 150 seeds × 20 riddles are verified by tests. |
| In-game computer | Done | Desktop OS with draggable windows and 11 forensic apps: case files, evidence, EXIF, cipher, decoder, stego, hash, RSA, time, map, archive. |
| External PC investigation | Done | **Export** writes real files to `Documents\The Riddler\Run_<seed>\`: JPEG with real EXIF GPS, stego PNG, ZIP, PNG text chunks and more. **Import** reads JSON answer files from `_ANSWERS_INBOX`, size-capped and validated against the riddle and run seed. Investigating outside the game is optional. |
| Dialogue database | Done | `Resources/Dialogue/dialogue_database.json` holds 39 lines with character, expression, gesture and timing. |
| Dialogue playback and lip sync | Done | Voice plays from the speaker's head. Jaw movement is driven by amplitude (`LipSync`), with expressions, gestures, eye contact and blinking. Subtitles are optional and only for accessibility. |
| Cinematic system | Done | Code-directed shots: cuts, dolly and crane moves, push-ins, over-the-shoulder, rack focus, handheld drift, shake, letterbox, title cards, hold-to-skip. |
| Opening cinematic (Detective + Bilal) | Done | `PrologueDirector.Opening()` |
| Confrontation (Detective + Riddler) | Done | `ConfrontationDirector`: mask removed, motive, the Batman line, "WHY? WHY? WHYYYY?", the laugh, the explosion and the final riddle. |
| Mission 25 finale: countdown, ride, last task, both endings | Done (played through by `FullPlaythrough`) | `FinaleDirector` (scene `Finale`, loaded right after the rooftop confrontation). Bombs go off every 3 s across the city. A 10:00 countdown appears big in the centre, then slides to the top right. The player rides a procedural motorbike (W/S throttle, A/D steer, Space brake; gamepad triggers and stick) down the main road to the Traffic Control Centre. Inside, the detonator console has three locks: a process ID, a Caesar shift-3 phrase, and the master password "ALI". A wrong answer costs 30 s and a hint costs 15 s. **Lose:** buildings collapse across the city, the detective dies at the console, Bilal watches from the rooftop, and the Riddler remembers Ali and dies laughing in the last blast. Then the YOU LOST panel with a MAIN MENU button appears; the run ends (permadeath, new seed). **Win:** the detective's joy and a memory of Hania. The Riddler breaks down ("No... no, no, no. It can't be.") and Bilal locks him in a cell. Then a standing ovation at Empress Market, the Riddler's warning in his cell ("I've freed a maniac."), and Director Malik's epilogue. 15 new voiced lines (FN_*). New sounds: applause, alarm, engine, cell_door. The win memory shows the detective at home with Hania, who says "I love you, Dad." (FN_H01, voiced with Zira). The rain sound stops on the win, traffic is cleared for the ovation, and the siren loop is no longer played in the confrontation or the finale. The bike engine stops when the ride ends. Every traffic vehicle has one solid box collider on a kinematic rigidbody; the bike stops and bounces off vehicles, and traffic brakes for it (`VehicleCollisionTests`). Capture test: `FinaleCapture` (Win/Lose). |
| Card epilogue (Detective + Director) | Done (played through by `FullPlaythrough`) | `JokerEndingDirector`: Director Malik is seated at her desk; the detective walks in and sits. They talk (12 new lines JK_W03-JK_W09 and JK_D03-JK_D07, opening with "We've heard a lot about your antics, Detective."), then the four required lines. She slides her bag across the desk, he takes the card out while `joker_card_theme` plays (the user's audio, at 0.45 on the Music bus), and he lays the card at the desk edge, clear of the bag and files. Card shots use soft light and a matte card face. The old laugh line JK_X01 is no longer used. |
| Missions 1–4 in the world | Done | Photo, laptop voice message, riddle 1 (EXIF), walk through Saddar to the real landmark, the envelope, then riddle 2. Progress is saved per objective step. |
| Saddar street (living city) | Done (procedural) | Shops, signboards, balconies, water tanks, tangled wires, Empress Market, Bolton Market, Frere Hall and Burns Road. Includes pedestrians, shopkeepers, signal-controlled traffic (rickshaws, cars, a W-11 minibus), rain, and distance-based simulation. |
| City investigation (trail, venues, districts, bike) | Done (needs a play-through check by a person) | `CaseRoute` (seeded trail: 25 venues, 10 witnesses, 18 registers), `Investigation` (workers, witnesses, beacon, handoff scenes, bike mount/dismount and call, travel menu and district blocks), `CityBuilder.Build(district)`. VN_* and PH_* voiced lines (scratch TTS placeholders: two shop-worker voices and two witness voices). Lines written at run time (a worker's chatter, "X? Right there, sahib", a witness repeating what the masked man told them) are voiced too: `SeededVoice.All()` lists every possible one (86), and `Tools/GenerateSeededVoices.ps1` renders them to `Resources/Dialogue/Seeded/<Character>/<hash>.wav` (re-run after changing those lines: The Riddler > Export seeded voice lines, then the script). Riddle drops: `RiddleDrops` (letter/envelope with the riddle, wall paint, the body, the storeroom set). The R20 call and police rush: `PrologueDirector.PoliceCall`; the tower: `CityBuilder.UniversalHeights`. The travel between districts is a title card under a fade, not a ridden highway. Venues are open shopfronts with a worker at the counter, not full interiors. |
| Story flow, missions 5–21 and 23 (old note) | Replaced by the investigation above | After riddle 2 the next unsolved riddle unlocks on the laptop, one at a time; the objective names the mission and the count (n/20). Solving all 20 goes to the rooftop confrontation (mission 24), then the finale (mission 25). A win marks the case closed (step 7). Continuing a run whose riddles are all solved goes straight to the rooftop. These missions have no dedicated locations in the city yet. |
| Mission 22 "A Father's Puzzle" | **Not started** | No riddle and no gameplay; still marked IN DEVELOPMENT in the Archive. |
| Combat and enemy AI | **Not started** | |
| Timeline / Cinemachine | Not used | Cinematics are coroutines in code. Moving them to Timeline would let a director edit shots by hand. |
| NavMesh | Not used | NPCs follow waypoint routes. |
| Live settings + lighting | Done | `QuickSettings` (top-left button) and the shared `SettingsPanel`. `LightingController` scales exposure, ambient light and every scene light, and picks up lights that flicker or are animated. Older saves are upgraded once to the brighter defaults. |
| Audio Library | Done | `AudioLibrary` ScriptableObject, created and kept in sync by `AudioLibrarySetup`. |
| Prop grounding audit | Done | PlayMode category `Audit` (`FloatingPropAudit`) reports any mesh not connected to the ground or a structure. All four scenes currently report 0. |
| AudioMixer | **Missing** | Buses are volume multipliers in `AudioManager`. A mixer asset cannot be authored from code and must be created in the editor. |

## Tests

- **Latest full run, 2026-12-20/21 (on a copy of the project):** EditMode 89/89 passed; `SeedSweepTests` (category SeedSweep, explicit) passed: the route rules on 30,000 seeds and every riddle fully solved from its evidence on 1,000 seeds spread over the whole player range 100000-999999; `FullPlaythrough` passed on four seeds (926737, 931611, 482913, 777031); `EvidenceZipTests` (the web build's case-file zip opens in .NET's ZipArchive with byte-identical files) passed. Checking all 900,000 seeds fully is not practical (about 1.4 s per seed, roughly two weeks).
- **EditMode, 89 tests (run of 2026-12-15 on a copy of the project: 88 passed straight through; the one other, `EveryRiddleIsSolvableFromEvidenceAlone(6)`, timed out only because the PC went into standby mid-test; rerun with the PC kept awake, all 20 of its cases passed).** New: `SeededLinesAreVoiced` (every run-time line has its voice file, every database line has its WAV, no line says "policeman"); `TheTrailLeadsThroughTheCity` also checks the riddle drops (R1 and witnesses: envelope; R19: the room upstairs; at most two bodies, never in a row; all four kinds used) over 300 seeds.
  - The trail over 300 seeds: riddle 1 leads to its landmark, every lead is at a venue no other riddle uses (19 of the 25 venues per run), 7 witnesses plus Rehan Siddiqui, the raw cyber value is never accepted as the answer, and after a witness the next register is their interview (`TheTrailLeadsThroughTheCity`).
  - The player's real seeds (926737, 931611, 195742): every riddle has the right title, question, 3 hints and evidence, and the answer derived from its evidence is the one the game accepts (`PlayerSeedsAreSolvableAndLinkedToTheirQuestions`). The answer sheets given for runs 20 and 21 match the game exactly.
  - Every riddle can be solved from its evidence alone, over 150 seeds.
  - Generation is deterministic and puzzles vary between seeds.
  - Wrong answers are rejected and the password riddle requires the exact case.
  - The EXIF round-trip works.
  - Answer files with the wrong seed are rejected.
- **PlayMode, 4 smoke tests, VehicleCollisionTests, CharacterLineup and CinematicCaptureTests.Stairs: all pass.** Note: the tests start new runs and overwrite your save in `persistentDataPath`.
  - Every scene loads, and its cinematic plays and skips without errors.
  - The full missions 1–4 chain runs without input.
- **PlayMode `EvidenceToolsTests`, 5 tests: all pass.** In the real laptop windows: highlights a value in the Evidence Viewer (the highlight survives clicking a button), COPY puts it on the clipboard, and TO DECODER / TO RSA / TO TIME / TO CIPHER LAB hand it to the tool, which then gives the riddle's value (R05 Base64, R13 RSA, R17 XOR, R07 time stamp, R02 whole file).
- **PlayMode `LaptopCarryTests`: passes.** With simulated key presses through the Input System: TAB closes the laptop from a focused answer box, L opens and closes it, TAB reopens it; solving riddle 1 packs the desk laptop into the backpack; L at home puts it back on its desk spot, L in the middle of the street has him hold it; controls are free again after every close. Screenshots checked: backpack, packing, laptop on the desk, holding it in the street. Not yet checked by a person: how the arm poses look in motion.
- **PlayMode `FullPlaythrough` (category Playthrough, explicit).** Plays the whole game from the main menu for seeds 926737 and 931611 (about 8 minutes each): NEW GAME, the opening, photo, laptop, walking down the stairs, getting on the motorbike and riding, then riddles 1-20 (each answer derived from its evidence, the raw value rejected), travelling to each lead's district (once through the bike and the highway), talking to the worker or witness and receiving every riddle drop (envelopes, walls, dead man's letters, rooms upstairs), the R20 call to Bilal and the police rush to Universal Heights, the confrontation, the ride, the three console locks typed into the terminal, the win, the epilogue, the main menu, and CONTINUE on the closed case. Both pass (2026-12-15 run, about 8 minutes each). A report and screenshots go to `RIDDLER_CAPTURE_DIR`.
- **PlayMode `RiddleDropTests`.** On seed 926737 plays each kind of riddle drop for real (envelope from a worker, envelope from a witness, painted wall, dead man's letter, storeroom, Rehan's room), checks the riddle is handed over and the detective is back in the street with his controls free, then solves riddle 20 and plays the call to Bilal and the police rush through to the rooftop scene. Frames go to `RIDDLER_CAPTURE_DIR`. Passed on 2026-12-15 (run on its own, and again after a standby interrupted the full-suite run). The other PlayMode tests in the full run: 11 passed, 19 skipped (explicit capture tests).
- **PlayMode "Audit" category.** Run on demand. It reports floating props in every scene.
- **PlayMode "Capture" category.** Run on demand. It renders frames from each cinematic so the shots can be reviewed.

---

## Web build (GitHub Pages)

- Built with **The Riddler > Build > Web (WebGL)** (`BuildScript.WebGL`): gzip with the decompression fallback so it runs on any static host, and a patched page (fills the window, saves sync to IndexedDB automatically, a refused pointer lock no longer pops up Unity's error alert).
- Browser differences: **EXPORT EVIDENCE TO PC** becomes **DOWNLOAD EVIDENCE (.ZIP)** and **IMPORT ANSWER FILES** becomes **UPLOAD ANSWER FILES** (browser file picker); COPY also writes to the browser clipboard; EXIT is hidden; Windows fonts are not available, so Unity's built-in font is used; quality defaults to Low; pasting text from outside the browser into the game's text fields may not work in every browser.
- `link.xml` keeps the colliders that `GameObject.CreatePrimitive` adds natively, which the web build's code stripping would otherwise remove.

## Missing assets: these must be replaced before release

These are placeholders. The game runs with them, but they are not final quality.

| Asset | Current placeholder | What is needed | Where it goes |
|---|---|---|---|
| **Voice acting (all 67 lines)** | Directed text-to-speech using the Windows OneCore voices George, Mark, David and Susan (`Tools/GenerateScratchVoices.ps1` → `voice_tool.py` + `synth_ssml.ps1`). Each line's emotion tag sets pace, pitch, loudness, pauses, intonation, stressed words, drawn-out shouts, and laughs built syllable by syllable. Voices get light room reverb per location. It still sounds synthetic. | Recorded actors: the Detective (Arsalan), Sub-Inspector Bilal, the Riddler, Director Zara Malik, and the unseen Joker laugh | `Assets/_Project/Resources/Dialogue/<Character>/<LineId>.wav`. Either use **The Riddler > Audio Library** (voice slots), or keep the same file names. No code changes are needed. |
| **Character models** | Procedural mannequins built from primitives, with simple face rigs | Realistic rigged humanoids (Detective, Officer, Riddler with mask, Director, pedestrians), facial blendshapes or visemes for lip sync, and mocap animation | Replace `HumanoidRig.Build`. Keep the joint names or map them in `HumanoidAnimator`. |
| **Facial animation / lip sync** | Jaw opening driven by voice volume | Viseme-based lip sync (for example from phoneme timing) once real voices and blendshape heads exist | `LipSync.cs` |
| **Music** | Procedural synth pads (`AudioSynth`). The trailer theme you supplied is at `Resources/Audio/trailer_theme.mp3`. | A composed score: grief, suspense, ending | `Assets/_Project/Resources/Audio/music_grief.wav`, `music_suspense.wav` and `music_ending.wav` automatically override the synth |
| **Sound effects** | Procedural (rain, knock, explosion, horn, siren, door, footsteps…) | Recorded or licensed SFX | Same `Resources/Audio/<name>.wav` override, using names from `AudioSynth` |
| **Environment art** | Primitives with procedural textures | Modelled Saddar buildings, landmark meshes, props, PBR materials | `CityBuilder`, `ApartmentBuilder`, `SetPieces` |
| **Urdu signage** | Signs are in English only (UGUI cannot shape Urdu script) | TextMeshPro with an Urdu font and RTL shaping, or baked sign textures | `CityBuilder` signboards |
| **AudioMixer asset** | Volume multipliers | Mixer with Music/SFX/Dialogue/Ambience groups, plus ducking under dialogue | `AudioManager` |
| **Joker card** | Supplied artwork (done) | Nothing | `Resources/Textures/JokerCard.png` |

No paid assets were used. The PLATEAU SDK and "Adventure Character" asset mentioned in the brief were not evaluated or imported, because both need your Asset Store account and approval.

## Safety notes

- All "malware" in the riddles is fictional text: logs, strings, toy XOR or RSA. Nothing is executed.
- External answer files are treated as untrusted: they are size-capped, limited in count, parsed as JSON only, and must match the riddle number and run seed.
- The bomb and explosion are visual effects only.

## Suggested next steps

1. Record the voice cast and drop the WAVs in, using the same names.
2. Replace the mannequins with rigged characters. Most of the visual quality gap is here.
3. Move cinematics to Timeline + Cinemachine so shots can be tuned by hand.
4. Build missions 5–23 in the world (Governor House annex, the sniper's room, a warehouse raid with combat), then mission 25 at the traffic control room.
5. Add combat and enemy AI for missions 17 and 25.
6. Create an AudioMixer and add dialogue ducking.
