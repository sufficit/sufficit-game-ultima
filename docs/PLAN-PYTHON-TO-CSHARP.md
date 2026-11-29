# Migrate Ultima's Python code to C#

Move the remaining repository-owned Python workflows to .NET and retire the
superseded server after checking its ASP.NET Core replacement.

1. Complete — inventory the server, agents, test runner and asset pipeline.
2. Complete — migrate the tools and remove the legacy Python sources.
3. In progress — validate regenerated assets, command-line workflows, suites,
   Release publish and live build. Record the delivery.

Acceptance requires equivalent workflows for model export, asset fitting,
agent clients and browser benchmarks, with no tracked Python sources.

Local results — the C# and JavaScript suites and seven server integration
scenarios passed. The replacement GLB processing reproduced the existing
binary buffers. The .NET benchmark reports real model outcomes and its
orchestration passed with an isolated driver. Next action — verify the
deployed Pages commit and record the migration.

Initial garment authoring uses an editable GLB or Blender master. Retired
experimental scripts remain available through their historical Git revision.
