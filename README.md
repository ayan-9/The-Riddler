# THE RIDDLER

An open-world cybersecurity detective thriller set in Karachi, made in Unity 6 (URP). Every run has a new seed: 20 riddles, a new route through the city, and permadeath.

## Play

- **In your browser:** https://ayan-9.github.io/The-Riddler/ (desktop Chrome, Edge or Firefox with a keyboard and mouse; the first load downloads the game, so give it a minute)
- **Windows download:** the latest zip on the [Releases page](https://github.com/ayan-9/The-Riddler/releases/latest). Unzip it and run `TheRiddler.exe`.

## How it plays

Solve each riddle on the detective's laptop using the evidence (photos, logs, ciphers, hashes, archives). Every answer is a place or a person in the city: ride there, and the next riddle is waiting, in an envelope, painted on a wall, in a dead man's hand, or in a room upstairs. Riddle 20 sends you to the roof of Universal Heights in Gulistan-e-Johar, where the Riddler is waiting.

The laptop can export each riddle's evidence as real, harmless files to examine with your own tools (CyberChef, ExifTool, a hex editor). In the browser version this is a **.zip download**, and answer files are **uploaded** with the file picker.

| Action | Keyboard / mouse |
|---|---|
| Move / sprint / jump / crouch | WASD / Shift / Space / C |
| Interact, get on or off the bike | E |
| Call the bike | B |
| Laptop (once unlocked) | L or TAB |
| First / third person | V |
| Pause | Esc |
| Skip a cinematic | Hold Space or Esc |
| Settings | SETTINGS (top left) or F1 |

## Notes

- Voices are placeholder text-to-speech, characters are procedural mannequins, and music and sound effects are procedural. See [Docs/DEVELOPMENT_PROGRESS.md](Docs/DEVELOPMENT_PROGRESS.md) for the full status, tests and the list of placeholder assets.
- All "malware" in the riddles is fictional text, and the bomb is a visual effect only.

## Working on it

Open the project in Unity 6000.3.24f1, open `Assets/_Project/Scenes/MainMenu.unity` and press Play. Release builds: **The Riddler > Build > Web (WebGL)** or **Windows** (or `-executeMethod Riddler.EditorTools.BuildScript.WebGL` in batch mode).
