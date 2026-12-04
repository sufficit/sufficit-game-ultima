# Reproducible desktop benchmark and parallel Pages validation

Measure startup and steady-state presentation with a fixed browser environment.
Build the Pages site once, then validate the main-thread, worker and Guardian
scenarios in parallel before deployment.

1. **Complete** — Implement and document the desktop benchmark. The E2E project builds.
2. **Complete** — Share the release artifact across three browser checks with
   a common deployment gate. Validate the workflow, local release replays and headed benchmark.
3. **In progress** — Push the validated change, verify all jobs and the live build,
   record the critical path and archive this plan.

Next action: push the validated commit and verify its Pages workflow and the live revision.
