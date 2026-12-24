# The Last Light

A first-person fantasy exploration and puzzle game built with Unity 6, featuring a companion NPC driven by a large language model.

The forest's ancient lantern has gone dark, and its light has been split into five sealed essences. Talk your way into the forest, solve five trials, survive the guardian wolf, and return the light to the Ancient Tree.

> **This repository does not run as a complete game on its own.** It needs two Unity Asset Store packages, a local backend, and your own API keys. Eight audio files are also left out, and no ready-to-play build is included. See [What is not included](#what-is-not-included).
>
> The game's interface and dialogue are in Turkish.
> Voices and sound effects: elevenlabs.io. Music: Eleven Music, created in collaboration with ElevenLabs.

**Contents:** [Türkçe özet](#türkçe-özet) · [Features](#features) · [AI integration](#ai-integration) · [Architecture](#architecture) · [What is not included](#what-is-not-included) · [Setup](#setup) · [Controls](#controls) · [Third-party assets](#third-party-assets) · [Team](#team) · [Usage rights](#usage-rights)

<!--
MEDIA: uncomment when the files exist.
Suggested files in docs/media/:
  gameplay.gif (under 10 MB), video-cover.png
  screenshots/01-title.png, 02-spirit-dialogue.png, 03-puzzle.png, 04-wolf.png, 05-golden-forest.png

## Gameplay

[![Watch the gameplay video](docs/media/video-cover.png)](https://www.youtube.com/watch?v=VIDEO_ID)

| Meeting the Spirit | A trial | The restored forest |
| --- | --- | --- |
| ![Dialogue with the Forest Spirit](docs/media/screenshots/02-spirit-dialogue.png) | ![A puzzle screen](docs/media/screenshots/03-puzzle.png) | ![The forest in golden light](docs/media/screenshots/05-golden-forest.png) |
-->

## Türkçe özet

The Last Light, Unity 6 ile geliştirilmiş, birinci şahıs bir keşif ve bulmaca oyunudur. Oyuncu, yapay zekâ destekli Ormanın Ruhu'nu iyi niyetine ikna ederek ormana girer, beş sınavı tamamlayıp ışık özlerini toplar ve Kadim Ağaç'ı yeniden aydınlatır. Ruhun konuşmaları Groq üzerinden çalışan bir dil modeliyle, sesi ElevenLabs ile üretilir. Çalıştırmak için yerel Python servisi ve kendi API anahtarlarınız gerekir. **Bu depo tek başına eksiksiz çalışmaz:** iki Unity Asset Store paketi ve sekiz ses dosyası lisans koşulları nedeniyle depoda yer almaz; hazır oyun sürümü de bulunmaz.

## Features

- **An NPC that decides whether you may enter.** You explain in your own words why you came. The Forest Spirit accepts you, asks for clarification, or turns you away, which restarts the game.
- **Five trials**, one per light essence:

  | Trial | Challenge |
  | --- | --- |
  | Light Labyrinth | Use mirrors on a 6 × 6 grid to guide a beam through the crystal to its target |
  | Ancient Prophecy | Arrange six symbols in the order the prophecy describes |
  | Sealed Passage | Push three stones onto their targets on a 7 × 7 board |
  | Path of Echoes | Memorize and repeat a path of light over three rounds |
  | Alchemy Trial | Answer three questions about the forest's lore; requires the other four essences |

- **Guardian wolf encounters.** While you carry an essence, a wolf may attack up to three times per run. Fail its chemistry question and one carried essence returns to the forest, where you can recover it without repeating the trial.
- **A world that responds to progress.** Sunlight, fog, sky, and color grading move through six stages, from night to a golden morning.
- **Exploration tools.** Minimap, full map, themed regions, illustrated story intro, pause menu, position reset, and five volume channels.

## AI integration

The language model powers **the Spirit's introduction and free conversation**. The five trials and the wolf's question run on local game logic, so their results do not depend on a model.

1. Unity sends the player's text, a session ID, and the conversation mode to `POST /chat`.
2. The backend combines a character prompt, the lore in `forest_lore.txt`, and up to 20 recent messages, then calls `openai/gpt-oss-20b` through Groq.
3. The model replies in JSON, which Pydantic validates:

   ```json
   {
     "message": "What the Spirit says",
     "emotion": "neutral | curious | happy | sad | suspicious | angry",
     "decision": "accept | question | reject"
   }
   ```

4. Unity shows the message, changes the Spirit's color to match the emotion, and uses the decision to control the game flow.
5. `POST /tts` turns the reply into speech with ElevenLabs. Music and ambience are lowered while the Spirit speaks.

The backend also defines `challenge_start` and `challenge_answer` modes. They are experimental, and the current game does not call them.

## Architecture

```mermaid
flowchart LR
    P[Player] --> U[Unity 6 client]
    U -->|POST /chat| B[Local FastAPI service]
    U -->|POST /tts| B
    B --> G[Groq: language model]
    B --> E[ElevenLabs: speech]
```

API keys stay in the backend and are never included in the Unity client.

| Area | Main components |
| --- | --- |
| Dialogue and AI | `DialogueManager`, `LLMClient`, `VoiceClient`, `ForestSpirit` |
| Progress | `LightOrb`, `PlayerEnergy`, `ForestHeart`, `VictoryScreen` |
| Trials | `PuzzleBase` and its five puzzle types |
| Encounters and recovery | `WolfEncounter`, `ForestSafety` |
| Session and interface | `ForestSession`, `ForestMap`, `ForestStory`, `ForestUI` |
| Atmosphere and audio | `ForestAtmosphere`, `ForestAudioManager`, `ForestSound` |
| Editor tools | `ForestRegionBuilder`, `ForestValidation`, `ForestMapTools` |

```text
The Last Light/The Last Light/   Unity project
TheLastLightBackend/             FastAPI service, lore, and dependencies
FINAL_SUNUM.md                   Detailed presentation and design notes (Turkish)
THIRD_PARTY_NOTICES.md           Asset sources, credits, and restrictions
```

**Stack:** Unity 6000.0.84f1, URP 17.0.4, C#, Python 3.11, FastAPI, Pydantic, Groq, ElevenLabs.

## What is not included

| Missing item | Needed? | Without it |
| --- | --- | --- |
| Two Unity Asset Store packages | **Required** | Missing trees, props, wolf model, and materials |
| Eight ElevenLabs audio files | Optional | No music, ambience, wolf sounds, or story narration |
| API keys | **Groq is required**; ElevenLabs is optional | No Groq: the introduction cannot be completed. No ElevenLabs: the Spirit has no voice |
| Playable Windows build | Optional | Run the game in the Unity Editor or build it yourself |

The audio files are not available for download. Permission to redistribute them as standalone files has not been confirmed. To use your own, place them in `Assets/` with these exact names:

```text
Audio/Wolf/WolfAttack.wav
Audio/Wolf/WolfBattleIdle.wav
Audio/Wolf/WolfGrowl.wav
Resources/Audio/ForestAmbience.wav
Resources/Audio/ForestMusic.mp3
Resources/Audio/Story/Page1.mp3
Resources/Audio/Story/Page2.mp3
Resources/Audio/Story/Page3.mp3
```

Add them **before opening the project in Unity**. Their `.meta` files are included and keep the scene references intact, but Unity may delete a `.meta` file when its audio file is missing. If that happens, restore it with Git.

## Setup

### Requirements

- Windows and Unity **6000.0.84f1**
- Python 3.11
- A [Groq](https://console.groq.com/) API key
- An [ElevenLabs](https://elevenlabs.io/) API key and voice ID, for live speech
- An internet connection

The introduction needs a working `/chat` service. Without ElevenLabs, the Spirit's lines appear as text only.

### 1. Start the backend

From the repository root, in PowerShell:

```powershell
cd TheLastLightBackend
python -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r requirements.txt
Copy-Item .env.example .env
```

Fill in `.env`, then run:

```powershell
.\.venv\Scripts\python.exe -m uvicorn main:app --host 127.0.0.1 --port 8000
```

Keep this window open while playing. The service has no authentication or rate limiting, so do not expose it to the internet.

### 2. Import the Unity Asset Store packages

These free packages are required. Get them from the Asset Store with your own Unity account:

| Package | Expected folder in `Assets/` |
| --- | --- |
| [Low Poly Forest Mini Pack](https://assetstore.unity.com/packages/package/386152) by BluBlu Games (store title: *Willowwood - Free Low Poly Nature Pack*) | `BluBlu Games/` |
| [01_Monster: Wolf Boss](https://assetstore.unity.com/packages/package/189463) by HATOGAME | `Hatogame_new/` |

Open `The Last Light/The Last Light` in Unity and import both through the Package Manager. Without them, the forest and the wolf will have missing models and materials.

### 3. Play

Open `Assets/Scenes/ForestGame.unity` and press **Play**.

The **The Last Light → Validate ForestGame** menu command checks the scene setup. It also looks for the music, ambience, and three wolf sounds, so **it reports an error and stops early when those files are missing**.

The game is designed to continue without the missing audio files. Unity may show warnings about them.

## Controls

| Input | Action |
| --- | --- |
| WASD + mouse | Move and look |
| T | Talk to the Spirit |
| E | Give one essence to the Ancient Tree when nearby |
| M | Open or close the map |
| Esc | Pause, go back, or leave a puzzle |
| WASD or arrow keys, R | Move and reset in the stone puzzle |

## Third-party assets

The project uses Unity Asset Store models, AI-generated audio (ElevenLabs), AI-generated illustrations (OpenAI), and TextMesh Pro resources. Each has its own terms. See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

## Team

Based on the repository history:

- **Rüya Kamışcı** ([@ruyakamisci](https://github.com/ruyakamisci)): game concept, gameplay systems, AI and backend integration, interface, audio integration, wolf encounter, and final integration
- **[@muhosemih](https://github.com/muhosemih)**: forest prototype, terrain, environment design for the main scene, and the first version of the progress-based atmosphere system

## Usage rights

This repository is published as a portfolio project. **No open-source license is granted.** The code and original content remain the property of their respective authors; please ask before reusing them. Third-party material is subject to its own terms.
