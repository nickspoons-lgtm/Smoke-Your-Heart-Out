# Porchlight

Original instrumental for Smoke Your Heart Out. 72 BPM, F-sharp minor, 48 bars, 160 seconds. The score, performances and instrument synthesis are specified in Porchlight.py. No external recordings, soundfonts, samples, commercial loops or stock music were used.

The generated track is provided for unrestricted use, including commercial game distribution, trailers, streams, and edits. No credit or royalties are requested. This statement concerns only the supplied score and recording. It does not cover other material in the game or guarantee that an automated copyright match will never occur.

Run python Tools/Score/Porchlight.py with NumPy and SciPy installed to regenerate Assets/Resources/Audio/Porchlight.wav. Keep its Unity .meta file for stereo streaming settings. The delay and reverb tails wrap across the boundary intentionally.

The same script renders PorchlightStrings.wav and PorchlightDuet.wav from the same chord chart. The three stereo recordings start together and loop every 7,056,000 frames. The individual player's smoke count gradually brings in bowed harmonies and a second guitar. These performances use the same original synthesis and permissions as Porchlight.

## Valley thunder

Run `python Tools/Score/ValleyThunder.py` with NumPy and SciPy to rebuild all 25 stereo thunder rolls. The generator synthesizes the bass, overtones and reflections from seeded noise and descending oscillators. It uses no external recordings. Keep the Unity .meta files alongside the WAVs to preserve the audio import settings.
