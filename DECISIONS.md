# Decision Log

## 2026-12-16: Prototype engine

- Engine: Unity 6 (LTS), C#, Universal Render Pipeline (URP).
- Exact editor version: 6000.7.1f1 (upgraded from 6000.7.0f1 on 2026-12-17)
- Alternative kept open: Unreal Engine 5.9, until the "Two Ridges and a Tower"
  test is complete.
- Packages: none beyond the URP 3D template for now. Add Netcode for
  GameObjects, Unity Transport and Multiplayer Play Mode only when we start
  the two-client test.

## 2026-12-17: Remove extra packages

- Removed `com.unity.ai.assistant`, `com.unity.ai.inference` and
  `com.unity.collab-proxy` (and the AI Assistant settings under
  `ProjectSettings/Packages/`). They came in with the editor setup, not by
  choice, and the 2026-12-16 entry allows nothing beyond the URP template.
  The repo uses Git, so Unity Version Control (Collab Proxy) isn't needed.

## Open questions

- Target machine and frame rate for performance tests
- Fantasy setting, visual target, first-evening discussion topics
