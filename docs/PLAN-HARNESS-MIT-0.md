# Adopt AI Harness 0.1.1

Update the Guardiã's vendored harness to the public MIT-0 release. The runtime source is identical to 0.1.0.

1. **Complete** — Verify the release package, pin 0.1.1 and repair the out-of-date startup hint selector in the browser regression.
2. **Complete** — Publish a local Release build, run the C# and JavaScript checks and verify the harness in the WebAssembly output.
3. **In progress** — Push to main, verify the deployed build and run the Guardian conversation regression against it. Record delivery as an activity.

Acceptance requires the official MIT-0 package, a successful Release build and a live conversation and history replay using simulated local inference.
