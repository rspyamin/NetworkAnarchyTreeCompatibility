# Network Anarchy Tree Compatibility 1.0

Local, experimental companion for **Cities: Skylines 1 on macOS**, **Network Anarchy 3.2.6**, and **Tree Control 1.0.1**. Keep both original mods enabled. This is an additional DLL, not a replacement `NetworkAnarchy.dll`.

The DLL has been compiled against the installed macOS game and CitiesHarmony assemblies. Automated checks pass. The original tester reports successful in-game road placement, tree hiding/restoration, Tree Anarchy behavior, bridges, tunnels, Move It building/road/individual-tree operations, repeated toggles, and continued gameplay with the patch. These are user-reported results from one macOS setup, not independent certification of every mod combination. Save/reload preservation and complete Prop Control/Building Control coverage remain unconfirmed. Test on a disposable map before using an important city.

## What it changes

1. During tree overlap checks only, let Network Anarchy run the real network and building overlap queries, even when its collision toggle is off. Outside those checks, its collision behavior is unchanged, including placement through building footprints.
2. With the road tool active and global Tree Anarchy off, ask Tree Control whether a tree with a saved individual anarchy flag actually overlaps a network. If so, clear that flag through Tree Control's own method. Tree Control's existing calculation then handles hiding, growth state, and park tree counts.
3. Include terrain updates and Tree Control's load-time overlap queries in the same temporary scope. Finalizers restore the scope after exceptions. It is thread-local, so another thread's placement checks are unaffected.

There is no tree deletion call, custom save data, geometry approximation, or direct renderer override. Trees can reappear when roads are removed through the existing game/Tree Control update path. Global Tree Anarchy on retains its existing behavior. Individual flags are retained during Move It and building-tool updates, and for trees without a network overlap. Only the two Network Anarchy prefix methods and the three tree query/update entry points receive patches; Prop Control, Building Control, and Move It methods are not patched.

## Installation

Install only one copy of the companion. If migrating from a local installation to a Workshop subscription, quit the game and move the local companion folder outside Addons/Mods first. Keep a backup outside that folder for rollback.

1. Fully quit Cities: Skylines.
2. Extract `NetworkAnarchyTreeCompatibility-1.0.zip`. Copy **only its `NetworkAnarchyTreeCompatibility` folder** into:

   `~/Library/Application Support/Colossal Order/Cities_Skylines/Addons/Mods/`

   The resulting DLL path should be:

   `~/Library/Application Support/Colossal Order/Cities_Skylines/Addons/Mods/NetworkAnarchyTreeCompatibility/NetworkAnarchyTreeCompatibility.dll`

3. Start the game. In Content Manager → Mods, enable **Network Anarchy Tree Compatibility 1.0**, keeping Network Anarchy, Tree Control, and the Workshop Harmony dependency enabled. Restart the game.
4. Before loading any test map, open Tree Control's options → Trees → loading options. Set the action for trees overlapping networks to **Hide** if preservation is wanted. **Delete** is a load-time deletion instruction to Tree Control; this companion deliberately does not override it. Corrected overlap detection can make that deletion action effective again. Do this step before loading. Leave other settings as desired; record their previous values for rollback.
5. Verify `~/Library/Logs/Unity/Player.log` includes:

   `[NA Tree Compatibility] Applied for Network Anarchy 3.2.6 / Tree Control 1.0.1.`

   A `Not applied:` message means the required mods were not enabled/loaded, versions differ, or a patch failed. Do not treat a failed application as a successful fix. The companion removes its patches if setup fails.

Do not overwrite, unsubscribe from, or copy the Workshop Network Anarchy DLL. Do not install anything from `tests/out`; those DLLs are synthetic test fixtures. No .NET SDK installation is required to use the release DLL. The companion uses the CitiesHarmony API already supplied with the original mod.

## In-game acceptance checklist

Use a new disposable map and independent trees. Keep Tree Control's network-overlap load action set to Hide. Repeat with the listed Prop Control 1.0.1, Building Control 1.1.3, and Move It enabled.

| Case | Action | Expected result |
| --- | --- | --- |
| Collision on | Tree Anarchy off; build a ground road through trees | Overlapping trees disappear; nearby trees remain |
| Saved individual flags | Place a tree with Tree Anarchy on, turn it off, then build across it | It hides despite its earlier individual flag |
| Collision off | Disable NA collision, enable NA Anarchy if placement requires it; build through trees and a test building footprint | Placement allowed; overlapping trees still hide |
| Preservation | Bulldoze the test road and allow simulation updates | Independent trees return in their original locations |
| Tree Anarchy on | Build through visible trees while Tree Anarchy is on | Existing Tree Control anarchy behavior remains |
| Shape and height | Repeat on bends, junctions, slopes, a bridge, and a tunnel | Ground overlap hides trees; non-overlapping vertical geometry retains them according to the game's collision geometry |
| Move It | Move a tree/road with Move It, including Tree Control's Move It anarchy option | Existing Move It rules remain; road-tool flag clearing does not run during Move It |
| Props/buildings | Place and move props/buildings with their Control mods | Their behavior remains; building placement collision still follows NA's toggle |
| Persistence | Save only the disposable test map under a new name, restart, reload with Hide selected | Trees remain preserved/hidden under roads and return after road removal |
| Toggle recovery | Toggle collision off/on and repeat construction/removal | No stale collision override, errors, or missing trees |

Trees already covered by old roads do not receive a new whole-map scan from this companion. Tree Control's load-time **Hide** option can re-evaluate them on a test reload. Deleted trees cannot be recovered by this DLL. Tree hiding follows game collision geometry, which may differ from an asset's visible asphalt.

## Rollback

Quit the game, remove the local `NetworkAnarchyTreeCompatibility` folder from `Addons/Mods`, and restart. The original Workshop mods remain intact. Restore any settings you changed for testing if wanted; restoring Delete will again permit Tree Control to delete overlapping trees on load.

No companion-specific data is written to saves. Clearing Tree Control's individual anarchy flag is an ordinary in-memory Tree Control state change; if you save while testing, Tree Control can persist it. Removing the companion does not reverse those saved flag changes. Use the pre-test save or a separate test map to reverse all test-state changes.

## Build and validation

Source: `src/`. Run `python3 compatibility/build.py` from the workspace root. It uses the workspace-local SDK at `.tools/dotnet`, compiles C# 5 against the installed game's legacy references, and writes only to `compatibility/dist`. Override `STEAM_APPS` or `DOTNET` to use other locations. The upstream Windows project and its auto-deploy/clean targets are never invoked.

`build-report.json` records input/output SHA-256 hashes. The release is an AnyCPU managed DLL using CLR v2 metadata and the game's .NET 3.5-era libraries, with no .NET 8 runtime dependency. The compiler runs on modern .NET; its output targets the game.

Validation performed:

- Release compilation against installed game/CitiesHarmony assemblies.
- Metadata checks of installed NA/TC versions, callback signatures, TC terrain-readiness field, unique game targets, legacy references, AnyCPU, and absence of `ReleaseTree` calls.
- The actual companion source executed with real Harmony 2.3.3 in a synthetic game/NA/TC harness on Intel .NET 8 under Rosetta: 48 scenario combinations in each of two registration orders, plus road removal, building-only flagged trees, load queries, terrain updates, exceptions, and disabling/rollback.
- Original input assembly hashes remained unchanged during the build.

The harness uses simplified game/mod fixtures. It validates the patch mechanism and control flow, not Unity rendering, game-thread scheduling, the installed CitiesHarmony 2.0.4 runtime, park counters, native geometry, asset-specific behavior, or a full real-mod combination. These require the acceptance tests above.

Harness rerun (test dependencies are already downloaded in this workspace):

```sh
DOTNET_CLI_HOME="$PWD/.tools/home" DOTNET_CLI_USE_MSBUILD_SERVER=0 \
  .tools/dotnet/dotnet build compatibility/tests/Harness --configfile compatibility/tests/NuGet.Config --disable-build-servers -m:1 -o compatibility/tests/out
.tools/dotnet-x64/dotnet compatibility/tests/out/Harness.dll early
.tools/dotnet-x64/dotnet compatibility/tests/out/Harness.dll late
```

See `INVESTIGATION.md` for the source trace, licensing, evidence, and limitations.
