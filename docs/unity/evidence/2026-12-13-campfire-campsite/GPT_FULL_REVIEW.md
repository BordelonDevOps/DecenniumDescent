# Campfire campsite presentation review

**Disposition: ACCEPTED_BOUNDED_CAMPSITE_PRESENTATION**

Reviewed candidate: `6c7dfb48216c6a5962fb20bba78b462cf4950f29`  
Comparison parent: `f030729ea8d62f39a5ad778a5c2d37bf5114bb09`  
Review date: December 13, 2026 (America/Chicago)

No confirmed blocking regression was found in this presentation increment. Acceptance covers the closer source133 camera, terrain-only Camp focus, organic outcrop/dressing presentation, currently disclosed enemy HP flags/rings, Equipment & preparation window and bounded Cleric mesh repair. It preserves **ACCEPTED_BOUNDED_SOURCE133_DEMO**. Owner visual approval remains **OPEN**.

## Inspection and identity

The review read the actual candidate/parent Git delta, materialized and hashed all 47 changed files, inspected the retained reports and representative screenshots, and independently verified all **572/572** recorded compiler-source hashes across nine Unity assemblies against candidate Git blobs. Core, Persistence and LabModel trees are unchanged from both the comparison parent and accepted source133 candidate `aa55c133219a75cede82884c5289deeb277ba7d9`.

The review also verified 42 retrievable retention/source/helper/checkpoint bindings and all 11 campsite-probe source bindings without a mismatch. Separate mesh checks verified the generated asset and its prefab binding. These are fresh source, hash, serialized-mesh and evidence inspections—not fresh compilation, gameplay or mouse execution. No supplied helper/probe was executed, no Unity/player was launched, and no repository content was edited by the reviewers.

## Accepted behavior

- **Knowledge and enemy presence:** HP flags require source133, current presentation visibility, current `CanDisplayActor` and a living enemy. Returning to concealed preparation or a legacy profile removes the flags; hidden roots cannot be picked. Replacement forces fresh position/HP/equipment reconciliation. Camp focus uses the authored hearth, not hidden actor coordinates. An empty HP track for a living zero-HP actor does not declare death.
- **Camera and terrain:** source133 framing is closer without enlarging authoritative bodies or changing positions. The connected render meshes retain the original 14 opaque box footprints, centers and height formula. Added outcrops and campsite dressing introduce no extra collision, inventory, cover or Prepared Ground facts. Legacy camera behavior remains on its existing path.
- **Preparation:** the window reads actual selected identity, HP, custody, grips, readiness, armor/shield and ammunition. Buttons bind existing admitted options and pass through the existing current-option/native submission checks. Opening Prepare clears aim/navigation; it does not submit native activity cancellation. Resume, Wait and explicit Cancel retain their existing command paths and costs.
- **Cleric mesh:** the prefab delta changes only its body-mesh reference. Original FBX, controller and metadata are unchanged. Independent serialized-mesh inspection confirms 18,674 vertices, 22 bindposes, 8,648 triangles and valid indices; the reconstructed geometry hash matches the retained result. Repair code requires exactly eight covered cloth triangles per shoulder and verifies unchanged attributes, bindposes and other submesh indices. This is the specific overlap repair, not all-animation qualification.
- **Resumed demonstration:** the external helper loads the pinned genuine accepted before-Smite checkpoint through the strict session constructor, labels its prior initiative/movement, and submits no attack or owner-save write. It is an earned resumed encounter, not fresh undetected setup. Fresh restart remains preparation outside camp.

## Retained execution evidence and limits

| Evidence | Supported scope | Limit |
|---|---|---|
| Campsite 164 checks | Camera/AABB scale, 14 opaque boxes, current flags, source133/legacy transitions, native-byte/RNG purity and restoration | API-driven; no native command or reviewer execution; bounding boxes are not segmented silhouette measurements |
| Preparation 179 checks | Four characters, arranged 1024/1260 UI widths, actual values, exact option bindings, cancellation/layout and purity | No action callbacks executed; pending-native-work preservation is source-inspected |
| Unity compilation and EditMode | Retained clean nine-assembly compilation and 3/3 host tests | No broad native requalification or reviewer rerun |
| Shoulder diagnosis | Retained 14 checks over 61 idle frames | Raw frame artifacts remain locally hash-bound; not independently replayed and not all clips |
| Editor mouse reload | Retained doff 6 s, drop 1 s, waits and reload 6 s; revision 8, clock 96/5, loaded 5/reserve 25, shield grounded, no pending activity | Coordinator observations plus committed readback/image; fresh save bytes remain local-only |
| Editor mouse Smite | Genuine accepted setup prefix and mouse suffix; revision 19, HP 68→57, six current flags; coordinator records Conviction 5→4 and Action spent | Not fresh-start or complete-battle evidence; new save bytes remain local-only |
| Final Windows player | Retained build success, 0 errors/warnings, 200,136,335 bytes; physical 1024×768 selection/Prepare/Wait/blocker/close/Camp smoke | Binary identities are report-bound local references; no independent binary execution. Windows screenshots were conversation observations, not local payloads. No Windows reload-completion claim |

The 1024 preparation PNG is an arranged logical panel in the Editor capture, not a standalone-resolution screenshot. Earlier/superseded runs retain their own identities. This review does not establish clean-checkout build reproducibility, independent physical mouse observation or owner artwork approval.

## Nonblocking observation

The retained screenshots include “Route stopped. Finish the current step before preparing.” The preparation probe deliberately queues and cancels a presentation route before any native command. The unchanged `CampfirePointAndClick.OnNavigationCancelled` uses that message whenever navigation is active, even when no native traversal has begun; subsequent probe session replacement can preserve it. This is inherited, overly specific feedback—not evidence of pending movement, a failed preparation operation or a new native defect. A later copy refinement should distinguish cancelling a queued route from an actual unfinished native step; it is not a condition of this bounded acceptance.

## Remaining boundary

Owner visual approval, remaining abilities, full-fight/history/closure qualification and production/whole-engine completion remain open. No Feint or successor module is defined or begun by this verdict. Source133 mechanics, costs, detection, initiative, supported saves and earlier acceptances remain intact. Codex may retain this exact verdict and concurrence through the established documentation/publication process; no acceptance-only runtime rerun is requested.

Source entry: https://github.com/BordelonDevOps/DecenniumDescent/blob/6c7dfb48216c6a5962fb20bba78b462cf4950f29/docs/unity/evidence/2026-12-13-campfire-campsite/README.md
