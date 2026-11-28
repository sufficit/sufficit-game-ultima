# Adopt the Harness turn lifecycle

Use the shared Harness lifecycle for model and scripted NPC turns. Preserve
browser history, draft, confirmation, GPU to CPU fallback and the journal.

1. **Complete** — Wait for the validated Harness package and trace existing
   model, scripted, failed and conflicting turns.
2. **Complete** — Pin the package and thread one turn ID from submission through
   local inference, fallback and history. Validate the Release build and
   browser regression.
3. **In progress** — Push to main, verify the live build and archive the plan.
