<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole note
related-designs:
  - docs/designs/naval/DESIGN_Water_And_Boats.md — §3c B-3 (the stream banks)
-->
# NOTE — backend → terrain: `TerrainImporter.Revision` 14 → 15 (yours, edited by backend)

CE-5108 changed what the importer writes but not its revision, so an existing import of `coast` kept its 1 : 3 brooks (the imported folder is gitignored; it refreshes only on a new manifest or revision). Bumped to 15.
