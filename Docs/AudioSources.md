# Audio sources

## Snow footsteps

- Files: `Assets/Game/Sounds/Footsteps/SnowStep01.wav` through `SnowStep04.wav`.
- Author: felix.blume.
- Recording: *Footsteps walking with sneakers on dirt gravel pathway, slow separated steps*.
- Source: https://freesound.org/people/felix.blume/sounds/705738/
- License: CC0 1.0 (https://creativecommons.org/publicdomain/zero/1.0/).
- Adaptation: excerpts from the public OGG preview at 7.16, 8.70, 12.01 and 14.41 seconds; mono, gentle 65 Hz high-pass / 3.8 kHz low-pass, edge fades, gain adjustment, 48 kHz PCM WAV. Chosen by the developer for the snow biome.

## Forest footsteps

- Files: `Assets/Game/Sounds/Footsteps/ForestStep01.wav` through `ForestStep03.wav`.
- Author: OwlStorm (Ashe Kirk / Owlish Media).
- Recordings: *Grassy Footstep 1*, *Grassy Footstep 3*, *Grassy Footstep 4*.
- Sources: https://freesound.org/people/OwlStorm/sounds/151230/, https://freesound.org/people/OwlStorm/sounds/151228/, https://freesound.org/people/OwlStorm/sounds/151235/.
- License: CC0 1.0 (https://creativecommons.org/publicdomain/zero/1.0/).
- Adaptation: public OGG previews; mono, 75 Hz high-pass / 3.5 kHz low-pass, shared gain and edge fades; additional 75% wet 2.2 kHz low-pass and gain 0.78. Approved soft/quiet variant, without the added grass-rustle layer.

## Desert and tropical footsteps

- Both profiles share `Assets/Game/Sounds/Footsteps/DesertStep01.wav` through `DesertStep04.wav`.
- Author: 200221-WeanBekker.
- Recording: *Soft sand steps.wav*.
- Source: https://freesound.org/people/200221-WeanBekker/sounds/543714/
- License: CC0 1.0 (https://creativecommons.org/publicdomain/zero/1.0/).
- Adaptation: public OGG preview; 0.5-second excerpts around 3.23, 4.52, 8.73 and 12.77 seconds, mono, 80 Hz high-pass / 2.4 kHz low-pass, soft transient limiting and fades; additional gain 0.65 and 80% wet 1.5 kHz low-pass with 18 ms rounded onset. Approved quieter/softer variant. Both profiles use volume 0.20.

## Amber cove footsteps

- Files: `Assets/Game/Sounds/Footsteps/AmberCoveStep01.wav` and `AmberCoveStep02.wav`.
- Author: qubodup.
- Recording: *Dry Grass Steps*, https://freesound.org/people/qubodup/sounds/442826/.
- License: CC0 1.0 (https://creativecommons.org/publicdomain/zero/1.0/).
- Source mix: CC0 recordings by jordir (https://freesound.org/people/jordir/sounds/360561/) and Mystikuum (https://freesound.org/people/Mystikuum/sounds/377323/).
- Adaptation: public OGG preview slices 0–0.65 and 1.125–1.775 seconds, mono; 90 Hz high-pass, 85% wet 1.8 kHz low-pass, soft transient limiting and fades. Peak gain 0.16 followed by gain 0.65, with profile volume 0.20. Approved quieter autumn-ground variant.

## Gameplay music

Woodland Fantasy by Matthew Pablo (https://www.matthewpablo.com/).
Source: https://opengameart.org/content/woodland-fantasy
Licensed under Creative Commons Attribution 3.0: https://creativecommons.org/licenses/by/3.0/

Asset: `Assets/Game/Musics/WoodlandFantasy.wav`. The original MP3 was decoded to a stereo PCM WAV for Unity import. Composition unchanged; source volume 0.20 matches the approved quiet version. Existing MusicPlayer crossfades on menu/game transitions and loops the full composition.
