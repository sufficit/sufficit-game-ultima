# Blazor startup recovery

Recover from a stale Pages document whose fingerprinted runtime no longer
exists. Preserve the requested route, game options and fragment. Limit
automatic recovery to one attempt and expose a manual retry for persistent
errors.

1. Done. Compare the reported runtime URL with the live import map.
2. Done. Implement recovery before the app starts.
3. Done. Reproduce the runtime 404 and persistent failure on a Release build.
4. In progress. Verify the Pages deployment and record delivery.

Next action: verify startup recovery against the published build.

Release publish, RulesSmoke, and all 20 JavaScript tests passed. Chromium
reproduced the reported runtime 404, recovered to the WebGL preview, and
offered a manual retry when the runtime was missing from both documents.
