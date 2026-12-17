# The Adventurer's Guild: Design Summary

Condensed from `Adventurers-Guild.txt` (discussion draft, 2026-12-16).
The full document has the detail and reasoning. If anything here conflicts with
`DECISIONS.md`, `DECISIONS.md` wins. Most of the proposal is untested.

## One-line pitch

A cooperative survival, exploration and town-building game. Players found an
adventurers' guild in the wilderness and grow it into a regional institution.
Exploration changes the settlement, and the settlement changes what can be
explored. Player-built structures stay visible across the landscape.

## Requested features (the firm part)

- Large, varied wilderness: distinct biomes, memorable places, mysteries,
  several paths through progression.
- Single-player, host-and-play co-op, and a separate server friends can run.
  PC release is the working plan.
- Survival and crafting that grow into frontier-town management.
- Freedom to build almost anywhere: level pads, grade slopes, lay roads,
  found distant settlements. NPCs can use building templates or settlement plans.
- Buildings stay visible across open country; a landmark never vanishes because
  of a streaming boundary.
- Distinctive, richly detailed stylized world (not necessarily realistic).
- Built by 2-3 friends with substantial AI assistance.

Open assumptions: 3D first- or third-person camera (first person chosen for the
prototype), 1-4 players to start, testing with 8 later. Not yet decided: fantasy
setting, survival difficulty, map seed, business model.

## Technical direction

- **Engine:** Unity 6 LTS, C#, URP, pinned versions on every machine.
  Unreal Engine 5.9 stays the alternative until the section-5 tests are done.
  Reason: players must edit terrain and create the distant skyline at runtime,
  which we expect to iterate on faster in C#. Treat this as a judgment, not proof.
- **Do not build a general-purpose engine.** Other engines need a working
  terrain, hosting and skyline example before being considered.
- **Terrain:** tiles with a heightmap grid (one height per location). Footprint
  preview with cut/fill. Roads are curves with width and grade. Caves and
  overhangs need separate representation. Protect other players' foundations.
- **Buildings:** each is a plan with stable ID, location, orientation, parts,
  materials and revision number. Same format for player houses, NPC cottages
  and templates.
- **Wizard-tower rule:** a distant client must see a changed silhouette without
  loading interiors. Detail tiers: editable pieces up close, combined exterior
  sections farther out, a cheap shell across the valley, grouped town silhouettes
  at extreme distance. Generate a coarse shape immediately, build a better shell
  in the background, cache by revision, keep the old view until the new one is
  ready, use hysteresis on switch thresholds. Keep a lightweight regional index
  of distant structures. Late joiners get an up-to-date overview.
- **Physical limit:** a 50 m tower at 1080p, 60 degree FOV is roughly 4.7 px
  tall at 10 km, 2.3 px at 20 km, 0.7 px at 64 km. Promise continuous scenery
  with no abrupt cutoff, not infinite sight.
- **Large worlds:** region coordinates plus local offsets; camera-relative
  rendering or a moving origin where precision needs it. A client's origin
  shift must never alter another player's authoritative position.
- **Multiplayer:** one rule set, three modes (solo, host-and-play, headless
  server on Windows/Linux). The server validates inventories, terrain,
  buildings, contracts and guild resources. Stable IDs prevent duplicate rewards.
  Distant NPC simulation runs at lower frequency, agreeing with a ledger.
- **Saves:** store world seed, exact generator version, curated changes, terrain
  edits, buildings, resources, NPCs, contracts, discovery records. Back up
  before migrations; test old saves automatically.
- **Offline first:** core NPC behavior and dialogue work without paid services.

## Map scale plan

- Polished 2 x 2 km valley (Founder's Valley).
- 16 x 16 km technical test map (4x the 64 km² reference).
- 32 x 32 km once tests pass; 64 x 64 km is a stretch goal.
- A bigger map must earn its place with new choices, not just distance.

## The first experiment: Two Ridges and a Tower (section 5)

1. Generate a simple 16 x 16 km landscape: two ridgelines, a valley, a river,
   a tile seam, several observation points.
2. Host a game. One player levels a pad across the seam, grades a road, builds
   a 50 m tower with an unmistakable asymmetric roof.
3. Observe from 500 m, 2 km, 5 km, 10 km: approaching, retreating, turning
   fast, with a spyglass. The roof stays recognizable; the tower never blinks
   out during a handoff.
4. Builder adds a wing, replaces the roof, removes a section while the observer
   is far away. Check a fresh join and a restart.
5. Repeat with a village, hundreds of buildings, a dense town; split players;
   simulate slow networking.
6. Record frame times, worst stalls, memory, network traffic, server tick time,
   save size, delay before distant edits appear. Use the weakest expected
   machine. Pick the target machine and frame rate first.

**Pass:** building stays anchored, ownership and saves agree, edits reach other
players, no visible gap or disruptive pause at streaming boundaries.
**If it fails:** find whether terrain, rendering, networking or asset cost is
responsible before changing engines.

## Gameplay pillars (later milestones)

- **Founders to regional institution:** secure water, food, shelter; place the
  guild board; survey; build storage; recruit specialists; complete a first
  expedition. Grow into camps, branch halls, harbors, trade routes, libraries.
- **Professions:** forester, carpenter, cook, farmer, mason, herbalist, animal
  handler, trader, musician, scholar, innkeeper, cartographer, guide.
  Players choose hands-on crafting or setting priorities; both help the guild.
- **Contracts:** players post and accept work (survey, specimens, escort,
  rescue, delivery, camps). Adventurers weigh skill, time, risk, reward and can
  decline, negotiate or return with a lead. Track a few meaningful facts per
  adventurer: background, skills, goals, relationships, job history.
- **Living atlas:** starts mostly empty. Filled by sketches, surveys, purchased
  maps, accounts and reports. Record when and how the guild learned something;
  discrepancies (an old map showing a vanished bridge) become adventures.
- **Progression:** Chartered Expedition, Frontier Lodge, Recognized Guild,
  Regional Guild, Grand Guild, Continental Guild. Several routes to each rank
  (reputation, scholarship, craftsmanship, relationships, geography, public
  works). Rank grants usable privileges. Design obstacles with multiple
  solutions (e.g. mountain range: cold clothing, a guide, an old passage, camps
  and waiting, sailing around, or a permanent road).
- **World generation:** one curated seed first. Layers: terrain, drainage and
  climate, ecosystems, regional character, history, handmade discoveries.
  Leave quiet country between discoveries.

## Art direction

Believable proportions, strong silhouettes, textured materials, deliberate
palettes, warm lived-in interiors, a recognizable shape language and sound per
biome. Keep clear-weather views for navigation; don't hide missing scenery with
permanent haze. Build one beautiful street before a continent of houses.
Modular building kit (around 171 pieces is an illustration, not a first
milestone), each piece with units, origin, snap points, collision, materials,
UVs and a distant shape. One shared humanoid skeleton. Original concept art;
keep an asset register (creator, source, license, restrictions, changes).

## Milestones (part-time, 2-3 people, estimates only)

- **Weeks 1-4:** agree on fantasy and visual target; sketch the valley; version
  control; walkable scene; two connected clients; begin the ridge test.
- **Months 1-3:** prove tower, terrain, saving, multiplayer. Small loop:
  collect, store, craft, shelter, guild board. Temporary art. Reconsider the
  engine if evidence says so.
- **Months 5-10:** playable Founder's Valley (2 x 2 km, 3 biomes, 20-30
  resources, 40-60 recipes, 30-50 building components, 5 professions, 5-10
  recruits, 5 major and 20 smaller discoveries, 3 ranks, 1-4 players).
- **Months 10-18:** polished representative slice; outside playtesters.
- **Years 2-4:** possible Early Access. **Years 4-7+:** the larger vision.

## Suggested first playable story

A flood cuts the old path to a survey station. One founder looks for a ford
while another builds a footbridge and grades a wagon route. At the station they
find a damaged map showing a pass into another valley. They recruit a
cartographer, build a lookout and post their first contract. On the way home the
new tower is visible over the trees.

## Open questions

Inspirations and what they get wrong; guildmaster-explorer vs. explorer-guildmaster
vs. equal partners; who already lives in the region and what gives the charter
authority; how common magic is; expedition length (20 minutes, an evening,
several sessions); when cooking is fun; whether tunneling is in scope; what
happens to a shared town when founders are offline; the one experience each
team member most wants to build.

## Working agreements to settle in writing

Ownership, costs, revenue, credit, decision-making, and what happens if
someone leaves early.

## Guidance for agents

- Work on the smallest slice that moves the current milestone forward.
- Prefer testable, measurable results (frame times, save round-trips) over
  speculation.
- Don't add systems from later milestones without being asked.
- Record decisions in `DECISIONS.md`.