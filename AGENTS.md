# AGENTS.md

Instructions for AI coding assistants working in this repository.

## Project

Unity 6 LTS (version in `DECISIONS.md`), C#, URP. A cooperative survival and
town-building game. See `README.md` for layout.

## Rules

- Put gameplay scripts under `Assets/Scripts/`, in folders by system.
- Never edit `Library/`, `Temp/`, or generated `.csproj`/`.sln` files.
- Always keep `.meta` files with their assets; never delete one alone.
- Don't edit `.unity` scene files by hand unless asked. Prefer editor scripts.
- Don't add packages or change `ProjectSettings/` without noting it in
  `DECISIONS.md`.
- Prefer small, reviewable changes.

## Build / test

- Open the project in the pinned editor version and press Play.
- Command-line build and test instructions: **TODO** once we have a first build.
