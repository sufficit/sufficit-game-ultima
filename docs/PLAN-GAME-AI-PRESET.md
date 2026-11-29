# Ultima backend AI preset

1. Done. Identify an authenticated preset and inference route and the game integration point.
2. Done. Compare eligible models using the same structured game tools and measure valid tool latency.
3. Done. Configure an Ultima preset and validate tool use through the selected backend.
4. In progress. Connect the game backend and verify and record the delivery.

Next action: publish the typed tool contract and verify the private preset from the game backend.

The live preset composition endpoint requires authentication. The Ultima Run
deployment has no hosted NPC model configuration. The existing game backend
already accepts a server-side endpoint, credential, and model identifier and
requires the requested structured tool call in the response.

The first grant authenticated at Identity but returned HTTP 401 from Sufficit AI. A new grant requests the documented AI Bridge, directives, and roles scopes.
Resume by verifying access to the preset catalog and choosing candidates from
the backends the account can use. Use equivalent read-only probes with the
game's actual tool schemas. Measure complete valid tool calls and qualify
correctness before sorting candidates by latency.

The second device grant authenticated the administration and inference APIs.
The first live probe isolated a missing action-item schema. The typed schema
qualified GPT-OSS 20B on Groq (5/5, 481 ms median) and Haiku 4.5 (5/5,
1,617 ms median). The Development baseline reached 5/5 at 2,145 ms median.
The new private Ultima preset uses Groq first and Haiku as fallback. The
dedicated key verified five tool calls at 559 ms median. Game API integration
tests passed. The credential is scoped to chat on the new preset.
