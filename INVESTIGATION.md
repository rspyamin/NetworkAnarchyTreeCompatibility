# Investigation and source provenance

## Original source and license

The [Workshop listing](https://steamcommunity.com/sharedfiles/filedetails/?id=2862881785) advertises Network Anarchy 3.2.6 and links to [Quboid/NetworkAnarchy](https://github.com/Quboid/NetworkAnarchy).

The inspected public HEAD is `b9589abc3f695d8f85aa631ee747497c2977fd5f` (7 August 2023). Its [MIT license](https://github.com/Quboid/NetworkAnarchy/blob/b9589abc3f695d8f85aa631ee747497c2977fd5f/LICENSE) permits modification and redistribution with attribution and the license notice retained. The public csproj still declares 3.2.4, and the latest public version tag is v3.2.4. The local installed DLL/log identify 3.2.6.39655. Its two collision prefix bodies match the public source. This is a verified match for those methods, not a claim that the entire public repository is the exact 3.2.6 build source.

The upstream project also imports QCommon from an external Windows path and has automatic deployment/clean operations targeting the game's local mod directory. Rebuilding that stale project would require reconstructing dependencies and could lose unpublished 3.2.6 changes. A small separately removable companion preserves the installed 3.2.6 binary and avoids those build targets. It adds roughly 10 KiB of managed code rather than replacing the mod.

[Tree Control source](https://github.com/algernon-A/TreeControl) HEAD `130c555` declares 1.0.1 and is MIT licensed. Its relevant methods match the installed 1.0.1.0 assembly. [Prop Control](https://github.com/algernon-A/PropControl) at `0a5b933f204afc27957f3b148a079c52e0aa216d` and [Building Control](https://github.com/algernon-A/BuildingControl) at `425286158580ace277abbab1225bfddc9acdeb8a` were inspected for related patches. Their source does not install the two NA manager overlap prefixes or the TC CalculateTree replacement. Move It's integration and Tree Control's Move It flag-handling branches were inspected; Move It itself was not rebuilt or exhaustively audited.

Repository clones are in `NetworkAnarchy`, `TreeControl-source`, `PropControl-source`, and `BuildingControl-source` beside `compatibility`. The built package includes attribution/licenses; no game assemblies, original mod binaries, or decompiled game source are redistributed.

## Trace 1: broad collision suppression (confirmed code defect)

`NetworkAnarchy/NetworkAnarchy/Patches/Collision.cs`:

- `BM_OverlapQuad.Prefix` suppresses the BuildingManager overlap overload that takes a building mask whenever NA Collision is false.
- `NM_OverlapQuad.Prefix` does the same for the full NetManager overlap overload.
- Both return a false overlap result without restricting the caller to placement validation.
- Their short overloads delegate to the full overloads; a tree calling a short overload therefore reaches the same patch.
- `NN_TestNodeBuilding` and the zone patch also use the collision toggle. The companion leaves these unchanged.

`NetworkAnarchy.cs` exposes the saved collision toggle through its static Collision property. Changing the toggle does not scan and recalculate every existing tree.

The installed game's `TreeInstance.CheckOverlap` calls NetManager and BuildingManager overlap queries. It hides an overlapped tree by setting GrowState to zero and updating park tree counts; without an overlap it can restore growth. It does not release/delete the tree. Thus suppressing shared geometry queries suppresses hiding and can produce stale visibility after the collision toggle changes. The defect directly explains collision-off failures; it alone does **not** establish the reported collision-on failure.

## Trace 2: per-tree immunity with Tree Anarchy off (confirmed path, likely collision-on cause)

`TreeControl-source/Code/Patches/TreeInstancePatches.cs`:

- `CalculateTreePrefix` replaces the game's CalculateTree and only invokes its original-game CheckOverlap reverse patch if terrain is ready **and `GetAnarchyFlag(treeID)` is false**.
- The global TreeManagerPatches.AnarchyEnabled switch is not part of that gate.
- Tree creation and the global-anarchy GrowState setter can assign individual flags. They are serialized by Tree Control.
- `SetGrowState` contains code intended to clear an individual flag when global anarchy is off and the current tool is NetTool or BuildingTool. But it must first receive a request to hide the tree. The CalculateTree gate can prevent the overlap calculation from ever reaching that setter.
- The result can be a visible independent tree under a new road with both global Tree Anarchy off and NA Collision on. Bulldozing the road leaves the independent tree object, consistent with the report.

This path exists in both the fetched source and the installed Tree Control 1.0.1.0 binary. It was reproduced in the synthetic callback harness. No tree IDs/flags were extracted from the user's saves, so it remains the likely cause of the user's particular collision-on occurrence, not a save-level diagnosis. Custom asset collision geometry or other installed patches could also contribute.

The companion checks only affected flagged trees when NetTool is active, global tree anarchy is off, and TC terrain initialization is complete. It delegates the network-only overlap test and flag change to TC. A confirmed road overlap removes the stale exemption before TC's existing CalculateTree prefix runs. Nearby trees and building-only overlaps retain their flags. There is no custom geometry calculation or direct grow-state assignment in the companion.

## Compatibility and preservation

- Tree Control retains ownership of visibility, grow state, park counters, scaling, snapping, individual flags, and serialization.
- Global tree anarchy and Move It updates retain their existing routes. The helper does not force tree hiding while Move It is active.
- Prop/Building Control methods and placement collision checks outside tree callbacks are untouched. Inside a tree check, building overlap queries are real as required for correct tree visibility.
- Load-time TC overlap actions are scoped too. The inspected user's XML has NetworkOverlap=Delete and BuildingOverlap=None. Those are loading actions, not the global Tree Anarchy switch. **Delete must be changed to Hide before preservation testing.** No settings were edited automatically.
- Finalizers restore nested thread-local query scope on success and failure. The helper does not toggle NA's global collision setting even temporarily.
- Patches use their own Harmony owner ID. Disable removes only that owner's patches. Unsupported NA/TC versions, missing enabled dependencies, or unexpected method contracts cause setup to fail and roll back the helper patches.

## Evidence and limits

Input hashes and release output hash are in `build-report.json`. Automated harness and metadata results are recorded in `VALIDATION.txt`. The actual Workshop files were used only as read-only references; the game was not launched, and existing saves/settings were not written. The full Unity reproduction, appearance/disappearance after road bulldozing, native Harmony/Mono behavior, and compatibility matrix remain pending in-game testing.
