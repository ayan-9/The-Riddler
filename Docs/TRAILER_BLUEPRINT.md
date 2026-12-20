# THE RIDDLER: Teaser Trailer Blueprint

**Music:** your theme track, `Assets/_Project/Resources/Audio/trailer_theme.mp3` (copied from `WhatsApp Audio 2026-12-10 at 7.49.43 PM.mpeg`).
**Length:** 43.5 s. The trailer uses all of it.
**Language:** English only.
**Spoiler rules:** The Riddler is seen only as a masked silhouette and a voice from a speaker. Nothing here shows:
- his face, his name, or why he does it;
- the rooftop events or how the case ends;
- anything from the epilogue.

---

## 1. The music, measured

I measured the track's loudness and hit points in Unity (**The Riddler > Analyze Trailer Music**). Every cut below sits on these measured hits.

| Time | What the music does | Use it for |
|---|---|---|
| 0:00.0 – 0:13.7 | Low, dark pulse. One hit every **2 s** at 0.7, 2.7, 4.7, 6.7, 8.7, 10.7 and 12.7 | Slow, moody shots: one shot per pulse |
| 0:13.7 – 0:18.7 | **Swell.** It rises at 14.7 and is loudest at 16–17 s | The hook: the voice and the first clue |
| 0:18.7 – 0:34.7 | **Drive.** A hit every **1 s** (18.7, 19.7 … 33.7). The hits on the even .7 seconds are stronger. It keeps building to a **peak at 33 s** | Fast cuts on every hit, with text cards on the strong hits |
| 0:35.0 | **The drop.** It goes almost silent | Hard cut to black |
| 0:36.7 | **One big hit** | Title slam: **THE RIDDLER** |
| 0:37 – 0:40 | Tail, fading | **Coming Soon...** |
| 0:40 – 0:43.5 | Silence | Hold, then black |

---

## 2. Teaser lines (English)

These are the lines used in the cut:

1. *Karachi never sleeps.*
2. *It keeps secrets.*
3. *One message.*
4. *One name.*
5. **"Good evening, Detective."** (the Riddler's own in-game voice, heard through the laptop speaker; line GM_R01, first three words only)
6. *Every clue...*
7. *...is a question.*
8. *This isn't a case.*
9. *It's a game.*
10. *And the city is the board.*
11. *Twenty questions.*
12. *No second chances.*
13. *He knows your name.*
14. *Are you ready, Detective?* (typed on black, in the drop)

Alternates, if you want a different tone (all spoiler-free):
- *Some cases end. Some are waiting for you.*
- *The answers are hidden in plain sight.*
- *Follow the questions.*
- *Every street has a password.*
- *You stopped looking. He didn't.*
- *The city is talking. Learn its language.*

---

## 3. Shot-by-shot script

**How to read the "Capture" column:**
- **OPEN** = NEW GAME opening cinematic.
- **PLAY** = missions 1–4 gameplay.
- **LAB** = Investigation Archive > Riddle Lab (the laptop apps).
- **MENU** = main menu backdrop (press F10 to hide the menu panel).
- **ROOF** = Investigation Archive > *Cinematic: The Riddler*. Use **only its first 10 seconds**, while he is still masked and seen from a distance.

| # | Time | Phase | Visual (game asset) | Camera / look | On-screen line | Audio / SFX | Capture |
|---|---|---|---|---|---|---|---|
| 1 | 0:00.0–0:00.7 | Intro | Black | — | — | Game rain ambience fades in under the music | — |
| 2 | 0:00.7–0:02.7 | Intro | Karachi skyline at night in heavy rain, lit windows in fog | Slow drift from the menu camera. Cool blue grade | — | Rain | MENU |
| 3 | 0:02.7–0:04.7 | Intro | Rain-streaked apartment window, city lights behind | Slow push toward the glass | *Karachi never sleeps.* | Distant traffic | OPEN, first shot |
| 4 | 0:04.7–0:06.7 | Intro | One warm desk-lamp pool, the detective's silhouette from behind | Locked-off wide, deep shadows | *It keeps secrets.* | Lamp hum | OPEN |
| 5 | 0:06.7–0:08.7 | Intro | His fingers near a framed photograph, **out of focus** | Macro, shallow depth of field. Keep the photo soft | — | A soft breath | OPEN |
| 6 | 0:08.7–0:10.7 | Intro | Laptop screen glowing green in the dark, cursor blinking | Slow tilt down onto the screen | *One message.* | Notification ping (game `notify`) | PLAY, mission 2 |
| 7 | 0:10.7–0:12.7 | Intro | Close on his face, lit only by the screen | Push in to the eyes | *One name.* | Low heartbeat (game `heartbeat`) | OPEN / PLAY |
| 8 | 0:12.7–0:13.7 | Intro | Dark apartment door, a strip of light under it | Static | — | **Three knocks** on the pulse (game `knock`) | OPEN |
| 9 | 0:13.7–0:14.7 | Swell | Laptop speaker grille / waveform | Extreme close-up | — | VO through the laptop speaker: **"Good evening, Detective."** | PLAY, mission 2 |
| 10 | 0:14.7–0:16.0 | Swell | Detective walking away down a rain-soaked Saddar street, shop signs glowing | Third-person follow, low angle | — | Footsteps, rickshaw horn far off | PLAY, street |
| 11 | 0:16.0–0:17.4 | Swell | Empress Market clock tower at night | Upward tilt (look up in first person) | *Every clue...* | Swell peak | PLAY, street |
| 12 | 0:17.4–0:18.7 | Swell | The envelope on wet ground, green **?** glowing above it | Slow push in, green reflection in the puddle | *...is a question.* | A whoosh into the drive (game `whoosh`) | PLAY, mission 3 |
| 13 | 0:18.7 | Drive | EXIF map: a GPS pin drops | Screen insert, quick zoom | — | Hit + click | LAB, R1 |
| 14 | 0:19.7 | Drive | Hash app: characters scrolling | Screen insert, glitch frame | — | Typing burst | LAB |
| 15 | 0:20.7 | Drive, strong hit | Black card | Hard cut | *This isn't a case.* | Hit | — |
| 16 | 0:21.7 | Drive | Burns Road string lights, a rickshaw crossing frame | Motion blur, whip pan | — | Traffic swish | PLAY, Burns Road |
| 17 | 0:22.7 | Drive, strong hit | Black card | Hard cut | *It's a game.* | Hit | — |
| 18 | 0:23.7 | Drive | W-11 minibus headlights flaring through rain | Low, wide lens | — | Horn | PLAY, street |
| 19 | 0:24.7 | Drive, strong hit | Cipher app: scrambled letters snapping into words | Screen insert | *And the city is the board.* | Hit | LAB, R2 |
| 20 | 0:25.7 | Drive | Frere Hall at night, columns lit | Slow dolly (strafe) | — | Rain | PLAY, street |
| 21 | 0:26.7 | Drive, strong hit | Sub-Inspector Bilal in the doorway, backlit, face in shadow | Silhouette | — | Hit | OPEN |
| 22 | 0:27.7 | Drive | The detective turns sharply toward camera | Close-up, snap focus | — | Hit | OPEN |
| 23 | 0:28.7 | Drive, strong hit | The HUD case line "RIDDLES SOLVED 1/20" (top-right, F10 off for this shot) | Tight crop on the text | *Twenty questions.* | Hit | PLAY, after riddle 1 |
| 24 | 0:29.7 | Drive | Evidence files exporting into a real Windows folder | Screen recording of `Documents\The Riddler\Run_...` filling | — | Typing | PLAY / LAB, Export |
| 25 | 0:30.7 | Drive, strong hit | Red flash: "THE INVESTIGATION ENDS HERE" (permadeath screen) | 6-frame flash | *No second chances.* | Heartbeat | PLAY, F9 test death in the editor |
| 26 | 0:31.7 | Drive | Rooftop in the rain, work lights, a **masked figure** far away with his back turned | Wide, long lens, silhouette only | — | Thunder-like hit | ROOF, first seconds |
| 27 | 0:32.7 | Drive | Detective at the rooftop parapet, city behind him | Fast push in | — | Hit | MENU backdrop |
| 28 | 0:33.7–0:34.9 | **Peak** | Extreme close-up of his eyes, rain on his face | Slight handheld shake | *He knows your name.* | Peak | OPEN close-up |
| 29 | 0:35.0–0:36.7 | **Drop** | Black. Small green monospace text types out | Center screen | *Are you ready, Detective?* | Silence, then typing clicks | — |
| 30 | 0:36.7 | **Big hit** | **THE RIDDLER** slams in. A green **?** flickers once in the O | Title card, slight chromatic split for 2 frames | **THE RIDDLER** | Big hit | — |
| 31 | 0:38.7–0:41.0 | Tail | Title holds; **Coming Soon...** fades in below | Slow fade | **Coming Soon...** | Music tail, rain | — |
| 32 | 0:41.0–0:43.5 | Silence | Fade to black | — | — | Rain fades out | — |

---

## 4. How to make it

### A. Record the footage from the game
1. Press Play on `MainMenu.unity`. Use **Maximize On Play** in the Game view, or a standalone build at 1920×1080.
2. **SETTINGS (top-left) > LIGHTING**: raise **Brightness** a little for footage. Keep **Dark screen edges** on for the cinematic look.
3. **SETTINGS > AUDIO**: set **Music** to 0, so the game's placeholder music isn't in your clips (the trailer has its own music). Keep rain and effects up.
4. **SETTINGS > GAME > Graphics quality: HIGH.** Turn **Subtitles** off on the AUDIO tab.
5. Press **F10** for a clean screen. This hides the SETTINGS button, the HUD and the menu panel. Press F10 again to bring them back.
6. Record with **Win + Alt + R** (Xbox Game Bar), or OBS at 1080p60. Record more than you need: each shot above only uses 1–2 seconds.
7. Shots 13, 14 and 19 are screen inserts from the laptop. Record them full-screen in the **Riddle Lab**.

### B. Cut it in a video editor
These steps are for DaVinci Resolve (free); CapCut or Premiere work the same way.
1. New 1920×1080, 24 fps timeline. Drop in the original music file at 0:00.
2. Add markers at **0.7, 2.7, 4.7, 6.7, 8.7, 10.7, 12.7, 13.7, 14.7, 16.0, 17.4**, then every second from **18.7 to 33.7**, then **35.0** and **36.7**. Snap every cut to a marker.
3. Lay the clips in table order. In the intro (shots 2–8), trim each clip to exactly 2 seconds. In the drive (shots 13–28), use 1-second clips. On the strong hits, add 2–4 frames of glitch, white flash or a zoom punch.
4. **Text:** use a tall, thin serif or condensed font in off-white, 70% size, centered, no effects. For shot 29 use a monospace font in green (#3FAE5A, the game's terminal green). For the title use a bold condensed font, add a short chromatic split on the hit, and put a green **?** glint inside the "O".
5. **Grade:** teal shadows, warm highlights and slightly lifted blacks (the game already grades like this). Add light film grain and a 2.39:1 letterbox.
6. **Sound:** take the knock, typing, notify, heartbeat and whoosh effects from your recordings, or from your replacements in **The Riddler > Audio Library**. Put the **"Good evening, Detective."** VO (`Resources/Dialogue/Riddler/GM_R01.wav`, the first ~1.5 s) at 13.8 s. Add a band-pass "speaker" EQ so it sounds like it comes from a laptop.
7. Export H.264, 1080p, 20–40 Mbps, AAC 320 kbps.

### C. What can be generated and what must be assembled
| Can be generated directly | Must be assembled in an editor |
|---|---|
| All game footage: recorded live from the game with F10 clean screen | Cutting on the music markers |
| Screen inserts: the Riddle Lab apps | Text cards, title and "Coming Soon..." |
| The VO line and SFX: already in the project | Glitch hits, flashes, letterbox, grade |
| The music analysis: **The Riddler > Analyze Trailer Music** | Final mix and export |

**Honest note on quality:** the characters are still the procedural placeholder figures and the voices are synthetic. A trailer cut today will show them. Shots that work around this:
- silhouettes and backs;
- out-of-focus hands;
- screens and city wides.

Most of the script above was chosen for that reason. Once real character models are in, re-record shots 7, 22 and 28 as proper close-ups.
