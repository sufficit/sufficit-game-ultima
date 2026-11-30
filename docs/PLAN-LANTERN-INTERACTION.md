# Lantern interaction

Let the existing action button switch the nearest reachable lantern. The world
server validates reach and atomically flips the saved switch, preserving the
sensor distance and other settings. Reuse the existing interaction hint.

1. Completed. Wire the action and hint to the lantern and persist the switch.
2. Completed. Validate target selection, reach, persisted state and regressions.
3. In progress. Publish the game and API and verify both public releases.

Next action: publish the client and API and verify the action from the public page.
