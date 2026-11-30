# Guardian model response finish

## Investigation

Browser CPU inference exposed the provider's finish reason but reduced a
length-limited reply to an empty result before handing it to C#.

## Changes

Adopted [Harness 0.10.0](https://github.com/sufficit/sufficit-ai-harness/releases/tag/v0.10.0).
The Guardian sends available finish metadata through the typed turn stream.
A truncated or filtered generation ends without a proposal or an IndexedDB
turn. It keeps the draft available and tells the player the response was
interrupted. Existing local adapters can still return plain text.

## Validation and delivery

Release WebAssembly publishing, RulesSmoke, 44 JavaScript checks, the
repository tools gate and the isolated Chromium Guardian acceptance passed.
The browser exercised a length-limited response containing a valid edit
proposal. The confirmation was absent, history stayed empty, and the world
revision and lamp value were unchanged. The same run also verified rejection
and replay of an exact receipt after a lost response.
