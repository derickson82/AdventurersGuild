# The Adventurer's Guild

A cooperative survival, exploration and town-building game. Prototype stage.

## Setup

1. Install Git, Git LFS (`git lfs install`), and Unity Hub.
2. In Unity Hub, install the Unity 6 LTS version listed in `DECISIONS.md`
   (use that exact version on every machine).
3. Clone this repo and open the folder in Unity Hub ("Add project from disk").
4. Open `Assets/Scenes/SampleScene` and press Play to confirm it runs.

## Two Ridges test map

The 16 x 16 km map for the "Two Ridges and a Tower" experiment is generated,
not committed. In the editor choose
**Tools > Adventurers Guild > Generate Two Ridges Landscape**. It writes
`Assets/Generated/TwoRidges/` (git-ignored) and opens the `TwoRidges` scene.
If the map is missing when you press Play, the editor generates it first
(turn this off under **Tools > Adventurers Guild > Auto-generate Two Ridges
on Play**). In Play mode press 1-4 to jump to the 0.5, 2, 5 and 10 km observation points
and 0 to jump to the tower site. Code: `Assets/Scripts/World/`.

## Layout

- `Assets/`, `Packages/`, `ProjectSettings/`: the Unity project (committed)
- `DECISIONS.md`: engine version, packages, and why we chose them
- `AGENTS.md`: instructions for AI coding assistants working in this repo
- `docs/design/`: vision and design documents

## Rules of thumb

- Small branches; don't edit the same scene at the same time.
- Commit `.meta` files. Never commit `Library/`, `Temp/`, `Logs/`, `Builds/`.
