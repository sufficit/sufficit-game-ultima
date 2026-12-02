# Relocate command on the hosted backend

## Investigation

The browser client has sent `relocate` since `b365981`, but the hosted API on Sufficit Run still ran the
release of 30 November, which answers `unknown_action`; carried objects stayed local in production.

No commit touched `app/` after `b365981`, so the source at `a62a866` is the code the server integration
scenario covers. The deployment mounts the `world-data` claim at `/data` with a custom mount the standard
publisher would reconcile away, as recorded in the
[first publication](202611232303-publicacao-do-backend-no-run.md).

## Changes

- Packed `app/` at `a62a866` as a deterministic tar (86 files, SHA-256
  `76e9f1d58fd1c247acd95d2fe0a9a15428d606f1324fe6a6c9265cf7ed6560ba`), accepted by the Run validator.
- The workspace was at its ConfigMap quota (8 of 8). The oldest build payload, from 23 November, was backed up
  and removed; no running pod used it.
- Built release `196bbb303bbfa506e34eacffe73f225016add968aad269432b2b403d96d5eabf` with a release job cloned
  from the previous one (41 s). The build payload was removed after publication.
- Promoted it by changing only the release mount path and the release annotations, with the Recreate strategy
  so a single process writes the journal, then restored RollingUpdate. Release
  `7605ed8c0b5615e74f07e2ed8b76830e20387be25044119f9ee69359264234f9` remains on the volume for rollback.

## Validation and delivery

- Deployment available with one ready replica; `/health` reports `ok`. The same `world-data` and
  `site-content` claims are mounted.
- The world map was identical before and after the switch, byte for byte: revision 99, 34 edits, 23
  placements, 2 tiles.
- A disposable session received `id_asset_required` for a relocation with an invalid id and saw `relocate`
  in the list of actions, then left. The world stayed at revision 99 with no relocation recorded.
- [Game](https://sufficit.github.io/sufficit-game-ultima/) ·
  [API health](https://w-5bee2eba74174628a92a487c6a938f9b.run.sufficit.com.br/health)

## Limitations

- No object was relocated in production during the check: a relocation cannot be undone and would change the
  shared world. Two browsers sharing a relocation were validated against a local server in
  [shared carried objects](202612011530-shared-carried-objects.md).
