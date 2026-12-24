# Third-Party Notices

This file lists the external material used in The Last Light, including required items that are **not included** in this repository. The game does not run completely without them; see [What is not included](README.md#what-is-not-included). It is a summary, not legal advice; the linked terms take precedence. Terms last checked: 24 December 2026.

No open-source license applies to this project, and nothing here grants permission to reuse the material below.

## Audio: ElevenLabs

All music, ambience, sound effects, wolf sounds, and voices were generated with ElevenLabs. They are treated here as **free-plan output**.

**The audio files are not included in this repository or its history**, because permission to redistribute them as standalone files has not been confirmed. The terms below apply to builds and videos that contain the audio.

**Credits**

- Voices and sound effects: **elevenlabs.io**
- Music: **Eleven Music**, created in collaboration with ElevenLabs

| Files used by the game (paths in `Assets/`) | Type |
| --- | --- |
| `Resources/Audio/ForestMusic.mp3` | Music |
| `Resources/Audio/ForestAmbience.wav` | Ambience |
| `Audio/Wolf/*.wav` | Sound effects |
| `Resources/Audio/Story/*.mp3` | Narration |
| Spirit dialogue, generated during play | Speech |

**Restrictions**

- **Non-commercial use only.** The game and its audio must not be sold or monetized, including through advertising.
- **Credit is required** when the audio is shared. ElevenLabs asks for "elevenlabs.io" or "11.ai" in the title of shared content, and for a reference to "Eleven Music" when music is distributed.
- **Sound effects may not be shared as standalone files.** They may be used only in combination with other material, such as a game or video.
- **Music has further free-plan limits.** The published plan table lists downloads as "Not permitted" and prohibits distributing music libraries.
- Do not extract, reupload, or reuse audio from this project.

Terms: [publishing generated content](https://elevenlabs.io/docs/help-center/legal/can-i-publish-the-content-i-generate-on-the-platform) · [music](https://elevenlabs.io/eleven-music-model-specific-terms) · [sound effects](https://elevenlabs.io/sound-effects-terms) · [terms of use](https://elevenlabs.io/terms-of-use)

## Models and environment: Unity Asset Store

| Package | Publisher | License |
| --- | --- | --- |
| [Low Poly Forest Mini Pack](https://assetstore.unity.com/packages/package/386152) (store title: *Willowwood - Free Low Poly Nature Pack*) | BluBlu Games | Standard Unity Asset Store EULA |
| [01_Monster: Wolf Boss](https://assetstore.unity.com/packages/package/189463) | HATOGAME | Standard Unity Asset Store EULA |

Both packages are required, but their files are not included in this repository. Under the [EULA](https://unity.com/legal/as-terms), assets may be distributed as an embedded part of a game, not as separate files. Obtain them from the Asset Store.

## Illustrations: OpenAI

The following images contain metadata identifying them as AI-generated with OpenAI tools:

- `Assets/Resources/UI/ForestMap.png`
- `Assets/Resources/UI/Parchment.png`
- `Assets/Resources/UI/Story/Page1.png`, `Page2.png`, `Page3.png`

## Fonts and Unity resources

| Material | Terms |
| --- | --- |
| Liberation Sans | SIL Open Font License; see `Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt` |
| EmojiOne sample sprites, supplied with TextMesh Pro | See `Assets/TextMesh Pro/Sprites/EmojiOne Attribution.txt` and the provider's terms |
| TextMesh Pro resources and Unity template files | Unity's applicable terms |

## Services and software

The backend uses the Groq and ElevenLabs APIs, each under its own terms. Python dependencies are listed in `TheLastLightBackend/requirements.txt`, and Unity packages in `Packages/manifest.json`. Each remains under its own license.
