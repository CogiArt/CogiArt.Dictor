# Security review of the MCP interface (2026-12-18) and its fixes

**Note (later on 2026-12-18):** the code named below (`McpWritingJobs`, `RevokeMcpTokenCommandHandler`, `McpGateMiddleware`,
the own token handler and throttle) was replaced by the MCP area of Klacks.Common. The properties stay and are tested again on the
composed host (`McpRevocationApiTests`, `McpGateTests`, `McpSchemeIsolationTests`, `McpTokenMigrationTests`); see `docs/api.md`,
section "External AI tools (MCP)", for the current behaviour and the differences (`405` vs. `401` without a session, `413` only
after sign-in).

An independent review of the MCP interface for external AI tools (`/mcp`, tokens, writing jobs) found no critical or high issue.
All findings below are fixed. The commits are on `main`; the whole test suite is green (535 tests), and the live check is listed at
the end.

## Medium

- **M1 Revocation did not stop a running job.** `McpWritingJobs` linked a job only to `ApplicationStopping`, and
  `RevokeMcpTokenCommandHandler` only wrote the revocation. A model round that was already running was still saved, and a call waiting
  up to 25 s still returned the draft text.
  **Fixed (c6028ba):** each job has its own `CancellationTokenSource` linked to the shutdown, and the revocation calls
  `McpWritingJobs.CancelFor(tokenId)` after it is stored. Create and revise check the token again right before the save
  (`ToolOriginCheck`, code `tokenRevoked`). On refusal the new files are deleted, while the draft awaiting release and its files stay.
  The waiting call checks again before it answers and returns `tokenRevoked` instead of the round. A preview step that is cancelled
  deletes the files it already stored, so revocation leaves no orphan files. The revoke dialog now says that a draft the tool is writing
  is not saved. Tests in `McpRevocationApiTests`: the cancel path; a database-only revocation that checks the save for both create and
  revise; and a revocation during a hanging preview, which leaves 0 files. `McpToolCallHandlerTests` covers the answer check, and
  `McpWritingJobsTests` covers `CancelFor`. A mutation run proved the create test and the preview test: with the save check or the
  preview cleanup removed, both failed, and both passed again once the code was restored.
  **Left open:** a save that is already committing when the revocation lands. That race lasts milliseconds and counts as "saved
  before the revocation".
- **M2 The bad-token brake ran after hash and lookup.** The throttle only turned 401 into 429 after `FindActiveByHashAsync`.
  **Fixed (f717d9b):** while a client's failure window is full, `McpGateMiddleware` answers 429 before the sign-in, so no hash and no
  database lookup run (`IMcpUnauthorizedThrottle.IsBlocked`). The client key comes from `IMcpBrakeKeySource`. Today it is the remote
  address; a server mode behind a proxy would plug in a trusted forwarded address there. The gate and the challenge use the same
  source. **Design limit, documented:** every local tool connects from `127.0.0.1`, so a full window (20 failures in 60 s) blocks
  valid tokens until the window ends. Locally, nothing tells the tools apart before the lookup. Tests: `McpGateTests` (a counting
  token store shows no lookup after the block) and `McpUnauthorizedThrottleTests`.
- **M3 `DestructiveHint=false` for every tool.** **Fixed (c6028ba):** `McpToolDescriptor.Destructive`. `revise_draft` is
  destructive (it replaces the pending draft and deletes that draft's files). `create_draft` is neither read-only nor destructive.
  `list_drafts`, `get_draft` and `get_writing_result` are read-only. Pinned per tool by `McpToolsApiTests.Each_tool_carries_its_annotations`.

## Minor

- **m1 Bare `RequireAuthorization()` on the Klacks.Common owner endpoints** (LLM, preferences, speech). **Fixed (c0415c1):** the
  named policy `PenninoOwnerSession` (`OwnerSessionPolicy`: cookie scheme plus an authenticated user, the same policy as the
  fallback). `AuthorizationSchemePinGuardTests` fails on any endpoint authorization without a scheme and proves itself with a bad
  sample.
- **m2 Sign-in noise in the log.** The framework base `AuthenticationHandler` logs every failed sign-in and every challenge at
  Information, under the derived handler's full type name, which the `Microsoft.AspNetCore` filter does not cover.
  **Fixed (f717d9b):** that category is filtered to Warning in `AddPenninoMcpServer`. The proof is a test, not a reading of the
  source: `McpSignInLogTests` with a capturing logger provider finds no entry after 5 bad tokens. A control run with the category
  opened to Trace finds at least 5 Information entries. Live: 25 bad tokens added no log line.
- **m3 Model-chosen strings in a log line** (`LlmOrderPlanner`, refused planning answer). **Fixed (cc1968f):** the line logs only the
  kind (`truncated`, `empty`, `invalid`) and the lengths.
- **m4 `list_drafts` loaded every order, then filtered and limited.** **Fixed (c6028ba):** token visibility, the state filter and the
  limit run in the database query (`OrderListFilter`, `OrderRepository.ListAsync`). Test:
  `McpToolsApiTests.The_list_filters_by_token_and_state_before_the_limit`.
- **m6 A blank instruction was charged to the write budget.** **Fixed (c6028ba):** `emptyText` before the job starts. Tests:
  `McpToolCallHandlerTests`, and `McpToolsApiTests.Empty_instructions_cost_no_writing_budget` with a budget of 1 and 6 blank calls.

Not in this round: m5. It was not part of the brief for this fix round, and its finding is not recorded here.

## Decisions kept

- **Origin rule:** every request with an `Origin` header is 403 (Pennino local), unchanged.
- **D-a Batching:** `ModelContextProtocol.AspNetCore` 2.4.0 refuses a JSON-RPC array on `POST /mcp` with `400` and `-32600`
  ("Expected StartObject token"), checked with a test host. One POST is one message, so the call limit already counts per message.
  `McpGateTests.A_json_rpc_batch_is_400_so_the_call_limit_counts_every_message` pins this behaviour for SDK updates.
- **D-b Own orders:** a token with "own orders" sees the whole conversation of an order it started, including the owner's later
  rounds. This is documented in `docs/mcp-setup.md`, `docs/api.md` and the key dialog hint (`settings.mcp.visibility-own-long`, plus
  `help.mcp-2`) (3a99b87).

## Live check (2026-12-17 23:44 UTC, running Pennino, DeepSeek configured)

- The owner created a test token. A `create_draft` (short note) was started, and the token was revoked 1.5 s later (204). DeepSeek had
  answered after 0.4 s, and the job was cancelled in the draft step (`TaskCanceledException`, logged by type only). The waiting call
  answered `{"code":"tokenRevoked"}` after 1.64 s. No new order: the newest order is still from 21:50 UTC. No file was written to the
  file store after 23:40 UTC. The next call got 401, and the token shows `Revoked`. No test draft was created, so none had to be
  discarded.
- 25 calls with an unknown, well-formed token: 19 × 401, then 6 × 429. The revoked token's call before them was failure 1 of the
  window. The log gained no line from these calls. The only warning of the run is the one line of the cancelled job.
- The proof that no order was created rests on the owner API (14 orders before and after; the newest is from 21:50 UTC) and on the
  file store. The script's own order count of "1 / 1 new" was wrong: PowerShell 7 wraps the JSON array, so it counted the wrapper.
