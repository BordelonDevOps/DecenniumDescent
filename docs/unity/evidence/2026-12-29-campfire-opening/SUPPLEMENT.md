# Final05 supplemental review

Review05.zip SHA-256 b9dcd65ca2fcb537259dbf31413943a3df60d370c5071a0f0c5ff3df80b11632

Every original Review05 entry is retained byte-for-byte. Its index.json applies to that subset. supplement-index.json records all other entries except itself, including the original subset.

## Target picking

Only engine/com.decennium.foundation/Laboratory/Unity/CampfireTacticalWorld.cs changed between the 04 and 05 source manifests.
- Build 04 SHA-256 42ec7fcb6dfaa6345c8da5b750da70ca9c5e1c124e2593b476bff7f5644ba667
- Build 05 SHA-256 fd89336df5e13c024dbc678782f049ac3b59e5053844b14fc3932ec1e3d4a484

nearest.patch isolates the change. changes.patch retains the full review diff. The 17 candidate source hashes were checked against the Sight05 instrumented run's package manifest. roles/SightPick.cs.txt matches its ColdPlayTrial.cs hash. RETPASS.txt extracts the 17 passing reticle cases from play.txt.

## Scope

The fresh TEST_ONLY Unity Editor run for d1 seed 816 ended in victory on round 15, revision 575. The reticle cases are scripted checks. This run covers a single seed. The original multi-seed summaries retain their earlier scope.

The two screenshots, transcript and run records are under roles/FreshCombat/Sight05/d1-816/. Local paths in play.txt and genesis.json are redacted. sealed.json records original local hashes before redaction, including files retained locally. The included raw records and screenshots were verified against that seal before sanitizing.

The local save bytes were compared against Sight01 d1 seed 816.
- seed816.genesis.ddsave identical
- seed816.opening.ddsave identical
- seed816.terminal.ddsave identical
