# AGENTS.md

Instructions for AI coding assistants working in this repository.

## Design documents

- Start with `docs/design/summary.md`. Consult the full proposal only when
  you need detail or reasoning.
- `docs/design/Adventurers-Guild.txt` is the original vision and technical
  proposal (dated 2026-12-16). Read it for intent, terminology and
  the "Two Ridges and a Tower" test plan (section 5).
- It is a discussion draft. Section 1 lists the requested features. Most of
  the rest are proposals to test, not requirements.
- If it conflicts with `DECISIONS.md`, `DECISIONS.md` wins.
- Don't implement features from later milestones (sections 6-12) unless asked.

## Project

Unity 6 LTS (version in `DECISIONS.md`), C#, URP. A cooperative survival and
town-building game. See `README.md` for layout.

## Rules

- Put gameplay scripts under `Assets/Scripts/`, in folders by system.
- Never edit `Library/`, `Temp/`, or generated `.csproj`/`.sln`/`.slnx`
  files. They are git-ignored; your IDE regenerates them.
- Always keep `.meta` files with their assets; never delete one alone.
- Don't edit `.unity` scene files by hand unless asked. Prefer editor scripts.
- Don't add packages or change `ProjectSettings/` without noting it in
  `DECISIONS.md`.
- Prefer small, reviewable changes.

## Build / test

- Interactive: open the project in the pinned editor version, open
  `Assets/Scenes/SampleScene` and press Play.
- Command line: use the pinned editor binary (version in `DECISIONS.md`).
  Close any open editor on the same project first; batch mode can't share it.
  - Windows: `"C:\Program Files\Unity\Hub\Editor\<version>\Editor\Unity.exe"`
  - macOS: `/Applications/Unity/Hub/Editor/<version>/Unity.app/Contents/MacOS/Unity`
  - Linux: `~/Unity/Hub/Editor/<version>/Editor/Unity`

  Below, `Unity` stands for that path. Logs go to the console with
  `-logFile -`; drop it to write to the default editor log instead.

  ```sh
  # Compile-check only (imports the project, compiles scripts, exits)
  Unity -batchmode -nographics -quit -projectPath . -logFile -

  # Edit Mode tests (use -testPlatform PlayMode for Play Mode tests)
  # Don't add -quit: -runTests exits on its own. Exit code 0 = all passed.
  Unity -batchmode -nographics -projectPath . -runTests \
    -testPlatform EditMode -testResults Logs/editmode-results.xml -logFile -

  # Windows standalone player build (scenes come from Build Settings)
  Unity -batchmode -nographics -quit -projectPath . \
    -buildTarget Win64 -buildWindows64Player Builds/Win64/AdventurersGuild.exe \
    -logFile -
  ```
- There are no tests yet. Put them under `Assets/Tests/EditMode/` and
  `Assets/Tests/PlayMode/`, each with its own assembly definition. Test
  assemblies can't reference `Assembly-CSharp`, so code under test needs
  its own assembly definition under `Assets/Scripts/`.
- `Builds/` and `Logs/` are git-ignored; never commit their contents.
