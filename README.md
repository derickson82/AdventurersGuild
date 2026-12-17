# The Adventurer's Guild

A cooperative survival, exploration and town-building game. Prototype stage.

## Setup

1. Install Git, Git LFS (`git lfs install`), and Unity Hub.
2. In Unity Hub, install the Unity 6 LTS version listed in `DECISIONS.md`
   (use that exact version on every machine).
3. Clone this repo and open the folder in Unity Hub ("Add project from disk").
4. Open `Assets/Scenes/SampleScene` and press Play to confirm it runs.

## Layout

- `Assets/`, `Packages/`, `ProjectSettings/`: the Unity project (committed)
- `DECISIONS.md`: engine version, packages, and why we chose them
- `AGENTS.md`: instructions for AI coding assistants working in this repo
- `docs/design/`: vision and design documents

## Rules of thumb

- Small branches; don't edit the same scene at the same time.
- Commit `.meta` files. Never commit `Library/`, `Temp/`, `Logs/`, `Builds/`.
