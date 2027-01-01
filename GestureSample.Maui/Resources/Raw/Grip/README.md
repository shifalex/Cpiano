Grip feedback uses the C major pentatonic scale (C, D, E, G, A).
Rows count upward from the bottom. Each group of five starts one octave higher.

| Column | Rows 1–5 | Rows 6–10 | Rows 11–12 |
| --- | --- | --- | --- |
| Left | C3 D3 E3 G3 A3 | C4 D4 E4 G4 A4 | C5 D5 |
| Right | C5 D5 E5 G5 A5 | C6 D6 E6 G6 A6 | C7 D7 |

Grip sounds default to Rhodes and enabled. User settings, Gripping settings
and the stage gear edit the same device-local preferences for the active user.
Tap an instrument to hear the same two notes on either instrument. Muting
Grip notes leaves narration unchanged.

Rhodes/ and Acoustic/ each contain 22 synthesized, single-note samples.
Run Tools/GripSoundTests/render_samples.py with Python and NumPy to regenerate
them. The electric piano models a tine with a brief bell-like overtone. The
acoustic piano models a hammer strike and slightly detuned string partials.
The original WAV files in this directory are retained for compatibility.

Each note is seven seconds of mono PCM16 at 24 kHz. Held notes decay without
restarting. Finger release and the end of correct feedback fade the sound
over about 70 ms. Questions and hints play independently for about one second.
