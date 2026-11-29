# Ultima backend AI preset

## Investigation

The hosted NPC call required a structured tool result. Its garden action
items accepted arbitrary objects in the published schema. A live probe
found that models returned alternatives such as a `place` key where the
server expected `action` and `asset`. The typed action contract and a
quantity instruction address these cases. The garden validator remains
responsible for coordinates, permissions and application.

## Changes

The private Sufficit AI preset `59e749fe-13d0-43c2-a47b-26e18f19d8bf`
uses priority routing in the owning tenant. Groq `openai/gpt-oss-20b`
is first and Anthropic `claude-haiku-4-5-20251001` is second.
A dedicated enforced access key grants chat on that preset only and asks
the provider to retain metadata only. The Run deployment loads the key
from a namespace secret and addresses the preset by its exact ID through
`/openai/v1/chat/completions`.

## Validation and delivery

The live comparison sent the hosted tool schema, a synthetic garden scene,
and five messages for conversation, placement, spatial selection,
removal and deferred placement. Latency measures the complete valid tool
response from Sufficit AI, including gateway and network time.

| Route | Passed | Median on passing calls |
| --- | ---: | ---: |
| GPT-OSS 20B / Groq | 5/5 | 481 ms |
| Claude Haiku 4.5 | 5/5 | 1,617 ms |
| Sufficit AI Development | 5/5 | 2,145 ms |
| GLM-5.3-Flash | 5/5 | 2,790 ms |
| Ultima preset with its dedicated key | 5/5 | 559 ms |

Gemini 3.5 Flash Lite and GPT-6 Luna each passed four cases. Direct Qwen,
Nemotron, GPT-4.1 Mini and GPT-4.1 Nano routes returned HTTP errors during
the qualification and were excluded. The sample measures those routes
and cases at the time of the test.

The client Release publish, backend build and seven server integration
scenarios passed. Three consecutive local game sessions verified the
real preset using the full garden context after the quantity clarification.
Run release `9078b97dd7a100a13647daec94e8ea49f7554ed4243a519b2b6243ff19e16d47`
uses game commit `e55ba5a`. It passed the production health check and
returned a guarded conversation in 1,617 ms and a valid, unapplied garden
proposal in 627 ms. The world stayed at revision 61 during the smoke test,
the deployment kept its existing data volume, and the probe session was
closed.
