# Files taken from Klacks.Distill

Source: `C:\SourceCode\Klacks.Distill`, commit `ae4deec6`. Every file below was copied or adapted from it. In all of them the
namespace `Klacks.Distill.*` became `Klacks.Pennino.*`, and product names in identifiers became `Pennino`: `AddDistill*`,
`UseDistill*` and `MapDistill*` are now `AddPennino*`, `UsePennino*` and `MapPennino*`, and `distill:sid` is now `pennino:sid`.
"as-is" means that rename is the only change.

The source paths of the API files are below `Klacks.Distill.Api/`, the target paths below `Klacks.Pennino.Api/`. For the tests,
the source paths are below `Klacks.Distill.Tests/` and the target paths below `Klacks.Pennino.Tests/`.

Not taken over: Distill's `UserSecretsId`, and every package except EF Core and Npgsql.

## API: as-is

| Source | Target | Change |
|---|---|---|
| Infrastructure/Mediator/IMediator.cs | same | as-is |
| Infrastructure/Mediator/IPipelineBehavior.cs | same | as-is |
| Infrastructure/Mediator/IRequest.cs | same | as-is |
| Infrastructure/Mediator/IRequestHandler.cs | same | as-is |
| Infrastructure/Mediator/IRequestHandler{TRequest,TResponse}.cs | same | as-is |
| Infrastructure/Mediator/IRequest{TResponse}.cs | same | as-is |
| Infrastructure/Mediator/Mediator.cs | same | as-is |
| Infrastructure/Mediator/ServiceCollectionExtensions.cs | same | as-is |
| Infrastructure/Mediator/Unit.cs | same | as-is |
| Infrastructure/Security/AspNetOwnerPasswordHasher.cs | same | as-is |
| Infrastructure/Security/DataProtectionSecretProtector.cs | same | as-is (purpose string is now `Klacks.Pennino.Secrets.v1`) |
| Application/Services/OwnerSessionTokens.cs | same | as-is |
| Application/Interfaces/IOwnerPasswordHasher.cs | same | as-is (closure) |
| Application/Interfaces/ISecretProtector.cs | same | as-is (closure) |
| Application/Resources/OpenedOwnerSession.cs | same | as-is (closure) |
| Application/Resources/OwnerSessionToken.cs | same | as-is (closure) |
| Application/Constants/OwnerPasswordRules.cs | same | as-is (closure; 12 to 128 characters) |
| Domain/Enums/OwnerPasswordCheck.cs | same | as-is (closure) |
| Presentation/Security/OwnerCookieEvents.cs | same | as-is |
| Presentation/Security/OwnerCookieSignIn.cs | same | as-is |
| Presentation/Security/OwnerPrincipalFactory.cs | same | as-is |
| Presentation/Security/OwnerSessionFeature.cs | same | as-is |
| Presentation/Middleware/SecurityHeadersMiddleware.cs | same | as-is |
| Presentation/Constants/ApiPaths.cs | same | as-is |
| Presentation/Constants/SecurityHeaderValues.cs | same | as-is (the CSP and the permissions policy are unchanged, `microphone=(self)` included) |
| Presentation/Constants/UiHosting.cs | same | as-is |
| Presentation/Constants/SessionRequestLimits.cs | same | as-is (closure of the controller) |
| Presentation/Hosting/UiHostingSetup.cs | same | as-is |
| Presentation/Hosting/RequestErrorHandlingSetup.cs | same | as-is |
| Presentation/Hosting/UiRootSafety.cs | same | as-is (closure of UiHostingSetup) |

## API: cut

| Source | Target | Change |
|---|---|---|
| Presentation/Middleware/RequestGuardMiddleware.cs | same | cut: the MCP exception, the vault device routes and the foreign-origin rule of the internet mode are gone; it no longer reads options |
| Presentation/Constants/RequestGuardHeaders.cs | same | cut: the header is `X-Pennino-Request: 1` |
| Presentation/Constants/SessionCookie.cs | same | cut: `pennino_session`, claim `pennino:sid`; the internet name `__Host-distill_session` is gone |
| Presentation/Security/SessionAuthenticationSetup.cs | same | cut: only the cookie scheme and the fallback policy are left; the fresh-sign-in and unrestricted-session policies and their handlers are gone |
| Presentation/Middleware/CanonicalLocalHostMiddleware.cs | same | cut: reads the binding URLs from the configuration (`urls`) instead of `DeploymentOptions` |
| Application/Services/CanonicalLocalAddress.cs | same | cut: slim replacement without `DeploymentOptions`, `DeploymentListeners`, `LinkBaseUrlRule` or `DeploymentDefaults`; takes the first loopback-IP URL with a fixed port |
| Application/Services/OwnerSessionIssuer.cs | same | cut: no sign-in method, device, IP, passkey or recovery restriction |
| Application/Services/OwnerSessionValidator.cs | same | cut: returns only the id and the sign-in time |
| Application/Resources/ValidatedOwnerSession.cs | same | cut: `Id`, `AuthenticatedUtc` only |
| Application/Interfaces/IOwnerAccountRepository.cs | same | cut: `FindAsync`, `TryAddAsync(owner)`, `SavePasswordHashAsync`; recovery codes, passkey and password change are gone |
| Application/Interfaces/IOwnerSessionRepository.cs | same | cut: `AddAsync`, `FindActiveByHashAsync`, `TouchAsync`, `RevokeAsync`; list, renew, revoke-all and delete-ended are gone |
| Domain/Models/OwnerAccount.cs | same | cut: the TOTP columns are gone |
| Domain/Models/OwnerSession.cs | same | cut: sign-in method, passkey time, recovery restriction, device, IP and `IsFresh` are gone |
| Domain/Constants/OwnerSessionDefaults.cs | same | cut: fresh minutes, retention, sweep and user-agent limit are gone |
| Domain/Constants/SingleRowIds.cs | same | cut: `OwnerAccount` only |
| Domain/Constants/FieldLimits.cs | same | cut: password hash and session token hash lengths only |
| Infrastructure/Repositories/OwnerAccountRepository.cs | same | cut: same operations as the interface |
| Infrastructure/Repositories/OwnerSessionRepository.cs | same | cut: the eviction of recovery-restricted sessions is gone; owner-row lock, replaced-session revoke and max-active eviction are kept |
| Infrastructure/Persistence/OwnerSessionCheckConstraints.cs | same | cut: the enum checks are gone; the single-owner-row check is added (in Distill it sat in the DbContext) |
| Infrastructure/Security/DataProtectionSetup.cs | same | cut: local branch only (no internet mode, no certificate); `ApplicationName` `Klacks.Pennino`, key ring `%LOCALAPPDATA%\Klacks.Pennino\keyring`, DPAPI on Windows |
| Infrastructure/Persistence/DistillDatabaseSetup.cs | Infrastructure/Persistence/PenninoDatabaseSetup.cs | cut: the same pattern (Npgsql + snake case); the database name gate `PenninoDatabaseName` runs first |

## API: written new, modelled on Distill

| Distill model | Pennino file | Note |
|---|---|---|
| Presentation/Controllers/SessionController.cs | Presentation/Controllers/SessionController.cs | slim: `GET api/session` {setupDone, signedIn}; `POST setup`, `login`, `logout` |
| Application/Handlers/{GetSessionStateQuery,SetupOwnerCommand,LoginOwnerCommand,SignOutOwnerCommand}Handler.cs | same names | no throttle, sign-in log, second factor or setup code |
| Infrastructure/Persistence/DistillDbContext.cs | Infrastructure/Persistence/PenninoDbContext.cs | the two owner tables only |
| Program.cs | Program.cs | loopback gate, database name gate, migration at start, the middleware order of Distill without MCP, health, forwarded headers or HSTS |
| (none) | Presentation/Hosting/LocalBindingCheck.cs, Infrastructure/Persistence/PenninoDatabaseName.cs | the start gates |

## API: LLM provider closure (Task 6)

Pennino needs one non-streaming chat/completions call without tools. The closure was therefore cut hard. Distill's provider files
lived below `Infrastructure/Services/Assistant/Providers/`; in Pennino they live below `Infrastructure/Llm/Providers/`, because
`OutboundHttpGuardTests` allows HTTP clients only below `Infrastructure/Llm/`.

| Source | Target | Change |
|---|---|---|
| Domain/Services/Assistant/Providers/ILLMProvider.cs | same | cut: `ProviderId`, `ProviderName`, `Configure`, `ProcessAsync`; streaming, tool choice, model test, model discovery and the token limit are gone |
| Domain/Services/Assistant/Providers/LLMProviderRequest.cs | same | cut: message, system prompt, model, temperature, max tokens; history, functions, costs, images, thinking budget, stop sequences and the volatile prompt are gone |
| Domain/Services/Assistant/Providers/LLMProviderResponse.cs | same | cut: the `Error` text is replaced by `Failure` (`LlmFailureKind`), so no provider text can reach a client; function calls and reasoning tokens are gone |
| Domain/Services/Assistant/Providers/LLMUsage.cs | same | cut: input and output tokens only (no cost, no cache counters) |
| Domain/Services/Assistant/Providers/ITransientProviderFailure.cs | same | as-is |
| Domain/Models/Assistant/LLMProvider.cs | same | cut: no EF attributes, no API version, priority or settings; `ToString` never prints the key |
| Domain/Models/ConfiguredLlm.cs | same | cut: no `LocalCandidateBaseUrl` |
| Domain/Constants/LLMModelDefaults.cs | same | cut: temperature and request max tokens only |
| Application/Interfaces/ILlmProviderFactory.cs | same | cut: `ResolveAsync` (was `ResolveDefaultAsync`); an unreadable key throws `ModelCallFailedException(KeyUnreadable)` |
| Infrastructure/Services/Assistant/Providers/Base/BaseHttpProvider.cs | Infrastructure/Llm/Providers/Base/BaseHttpProvider.cs | cut: no streaming, model probe, discovery, parameter policy, cost or cache telemetry; a local `Bearer` constant instead of `JwtBearerDefaults` (no JwtBearer package); the base URL always gets a trailing slash, so `/v1` is kept; the error body is never parsed, only its length logged, and the status is mapped to `LlmFailureKind` |
| Infrastructure/Services/Assistant/Providers/Base/LLMProviderHttpException.cs | Infrastructure/Llm/Providers/Base/LLMProviderHttpException.cs | cut: no model-incompatibility flag; the message carries the status code, never the provider text |
| Infrastructure/Services/Assistant/Providers/Generic/GenericOpenAICompatibleProvider.cs | Infrastructure/Llm/Providers/Generic/GenericOpenAICompatibleProvider.cs | cut: one non-streaming call with system prompt and one user message; tools, images, the Kimi and Qwen rules, parameter normalisation, model discovery and key validation are gone; every failure is answered as a fixed kind (unauthorized, not found, rate limited, unreachable, timeout, provider error), only a caller cancellation is thrown |
| Infrastructure/Services/Assistant/Providers/Shared/OpenAIToolsRequest.cs | Infrastructure/Llm/Providers/Shared/OpenAIChatRequest.cs | cut and renamed: model, messages, temperature, max_tokens |
| Infrastructure/Services/Assistant/Providers/Shared/OpenAIMessage.cs | Infrastructure/Llm/Providers/Shared/OpenAIMessage.cs | cut: no function or tool calls; content may be null |
| Infrastructure/Services/Assistant/Providers/Shared/OpenAIResponse.cs | Infrastructure/Llm/Providers/Shared/OpenAIResponse.cs | as-is |
| Infrastructure/Services/Assistant/Providers/Shared/OpenAIChoice.cs | Infrastructure/Llm/Providers/Shared/OpenAIChoice.cs | as-is |
| Infrastructure/Services/Assistant/Providers/Shared/OpenAIUsage.cs | Infrastructure/Llm/Providers/Shared/OpenAIUsage.cs | cut: the DeepSeek cache counters are gone |
| Infrastructure/Services/Assistant/Providers/Shared/ReasoningContentResolver.cs | Infrastructure/Llm/Providers/Shared/ReasoningContentResolver.cs | cut: no tool-call parameter |
| Infrastructure/Services/Assistant/Providers/Shared/ResolvedAnswer.cs | Infrastructure/Llm/Providers/Shared/ResolvedAnswer.cs | as-is |
| Infrastructure/Services/Assistant/Providers/Shared/ReasoningChannelLog.cs | Infrastructure/Llm/Providers/Shared/ReasoningChannelLog.cs | as-is (wording without tool calls) |
| Infrastructure/Services/Assistant/Providers/Shared/ProviderFinishReasons.cs | Infrastructure/Llm/Providers/Shared/ProviderFinishReasons.cs | cut: the OpenAI reason only |
| Infrastructure/Llm/LlmProviderFactory.cs | same | cut: one stored setting, always the generic OpenAI-compatible client, no provider type map, no readiness rule |
| Infrastructure/Llm/LlmHttpClientSetup.cs | Infrastructure/Llm/LlmServicesSetup.cs | slim replacement: one named client `pennino-llm`, no redirects, no proxy, 120 s; Distill's private-network guard, approvals and proxy handling are left out (local mode only; local and private addresses are allowed on purpose) |
| Infrastructure/Repositories/LlmSettingsRepository.cs | same | slim replacement: one row `llm_setting` (preset, base URL, model name, encrypted key) instead of Distill's provider and model tables |
| Application/Interfaces/ILlmSettingsRepository.cs | same | slim replacement: find, save, delete |

`Infrastructure/Security/DataProtectionSecretProtector.cs` (Task 1) encrypts the stored key.

Not taken from the listed closure, because the single non-streaming call does not need them: `ModelParameterSupport`,
`LLMModelParameterPolicy`, `LLMModelParameterNames`, `ThinkingBudgetConstants` (only used for the Qwen switch, which is cut),
`LLMProviderErrorMarkers`, `LLMRetryConstants`, `LLMStreamingTokens`, `LLMFunction`, `LLMFunctionCall`, `LLMMessage`,
`LLMStopSequences`, `LLMModel`, `LLMModelDiscovery`, `LLMModelTestResult`, `BaseOpenAICompatibleProvider` (the generic provider
does not derive from it), `IProviderRequest`, `IProviderResponse`, every streaming, tool and image DTO, the named providers
(Anthropic, Gemini, Mistral, OpenAI, DeepSeek: DeepSeek and OpenAI are reached through the generic client), `CappedBody`,
`LlmModelEndpointClient`, `ProviderConnectivityProbe`, the provider web search and response observer, and the `Domain/Logging`
helpers (`LengthForLog`, `RedactUriForLog`).

New in Pennino for Task 6 (not copied): `LlmSetting`, `LlmSettingLimits`, `LlmFailureKind`, `ModelNotConfiguredException`,
`ModelCallFailedException`, `LlmComposer`, `ComposePrompt` with `Knowledge/compose-letter.md`, `LlmOrderMessage`,
`LlmAnswerParser`, `ParsedLetterAnswer`, `LlmComposeDefaults`, `LlmPresets`, `LlmBaseUrl`, `LlmSettingsResponses`, the settings
commands, query, handlers and `LlmSettingsController`.

## Tests

| Source | Target | Change |
|---|---|---|
| Architecture/RepositoryPaths.cs | same | cut: API and test sources only; no UI, extension, fake helper, knowledge or playbooks |
| Architecture/CopyrightHeaderGuardTests.cs | same | cut: the fake-helper test is gone; the tests project is scanned too |
| Architecture/NoSendCodeGuardTests.cs | same | cut and rewritten: the plan's token list (`SmtpClient`, `MailKit`, `ImapClient`, `SendMessage`, `sendMessage`, `WTelegram`, `SlackNet`, `System.Net.Mail`) plus a PackageReference allow-list; the Slack, Mastodon, Misskey, Discourse and IMAP rules are gone |
| Architecture/LocalBindingGuardTests.cs | same | as-is (test data port 5080 is now 5090) |
| Integration/TestDatabase.cs | same | cut: `pennino_test`, variable `PENNINO_TEST_DB`, truncates the two tables; the column-slot recreate and the second-factor helpers are gone; `MigrateAsync` creates the database |
| Integration/TestDatabaseGuard.cs | same | as-is (required name `pennino_test`) |
| Integration/TestDatabaseGuardTests.cs | same | as-is (names adapted) |
| Api/AnonymousEndpointGuardTests.cs | same | cut: the MCP, vault and health entries are gone |
| Api/DistillApiFactory.cs | Api/PenninoApiFactory.cs | cut: no polling, helpers, fake HTTP handlers or Kestrel and socket starts; test database, temporary key ring, `urls=http://127.0.0.1:0` |

New in Pennino: `Architecture/DatabaseNameGuardTests.cs`, `ProcessStartGuardTests.cs`, `OutboundHttpGuardTests.cs`,
`OneTypePerFileGuardTests.cs`, `SourceTokenScan.cs`, `Api/SessionApiTests.cs`, `Api/StartRefusalTests.cs`.

## Repository files

`.gitignore` and `LICENSE` (AGPL-3.0 text) were copied as-is from the Distill root.
