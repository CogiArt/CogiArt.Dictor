# Files taken from CogiArt.Auditus

Source: `C:\SourceCode\CogiArt.Auditus`, commit `ae4deec6`. Every file below was copied or adapted from it. In all of them the
namespace `CogiArt.Auditus.*` became `CogiArt.Dictor.*`, and product names in identifiers became `Dictor`: `AddAuditus*`,
`UseAuditus*` and `MapAuditus*` are now `AddDictor*`, `UseDictor*` and `MapDictor*`, and `auditus:sid` is now `dictor:sid`.
"as-is" means that rename is the only change.

The source paths of the API files are below `CogiArt.Auditus.Api/`, the target paths below `CogiArt.Dictor.Api/`. For the tests,
the source paths are below `CogiArt.Auditus.Tests/` and the target paths below `CogiArt.Dictor.Tests/`.

Not taken over: Auditus' `UserSecretsId`, and every package except EF Core and Npgsql.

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
| Infrastructure/Security/DataProtectionSecretProtector.cs | same | as-is (purpose string is now `CogiArt.Dictor.Secrets.v1`) |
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
| Presentation/Constants/RequestGuardHeaders.cs | same | cut: the header is `X-Dictor-Request: 1` |
| Presentation/Constants/SessionCookie.cs | same | cut: `dictor_session`, claim `dictor:sid`; the internet name `__Host-auditus_session` is gone |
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
| Infrastructure/Persistence/OwnerSessionCheckConstraints.cs | same | cut: the enum checks are gone; the single-owner-row check is added (in Auditus it sat in the DbContext) |
| Infrastructure/Security/DataProtectionSetup.cs | same | cut: local branch only (no internet mode, no certificate); `ApplicationName` `CogiArt.Dictor`, key ring `%LOCALAPPDATA%\CogiArt.Dictor\keyring`, DPAPI on Windows |
| Infrastructure/Persistence/AuditusDatabaseSetup.cs | Infrastructure/Persistence/DictorDatabaseSetup.cs | cut: the same pattern (Npgsql + snake case); the database name gate `DictorDatabaseName` runs first |

## API: written new, modelled on Auditus

| Auditus model | Dictor file | Note |
|---|---|---|
| Presentation/Controllers/SessionController.cs | Presentation/Controllers/SessionController.cs | slim: `GET api/session` {setupDone, signedIn}; `POST setup`, `login`, `logout` |
| Application/Handlers/{GetSessionStateQuery,SetupOwnerCommand,LoginOwnerCommand,SignOutOwnerCommand}Handler.cs | same names | no throttle, sign-in log, second factor or setup code |
| Infrastructure/Persistence/AuditusDbContext.cs | Infrastructure/Persistence/DictorDbContext.cs | the two owner tables only |
| Program.cs | Program.cs | loopback gate, database name gate, migration at start, the middleware order of Auditus without MCP, health, forwarded headers or HSTS |
| (none) | Presentation/Hosting/LocalBindingCheck.cs, Infrastructure/Persistence/DictorDatabaseName.cs | the start gates |

## API: LLM provider closure (Task 6)

**Replaced on 2026-12-17 by the LLM area of CogiArt.Common** (submodule `4100ea4`, migration `LlmArea`). Every file of this section
below `Domain/`, `Application/` and `Infrastructure/Llm/Providers/` is deleted, so are `LlmProviderFactory`, `LlmSettingsRepository`,
`ILlmSettingsRepository`, `ISecretProtector`/`DataProtectionSecretProtector`, `LlmSetting`, `LlmSettingLimits`, `LlmPresets`,
`LlmBaseUrl`, `LlmSettingsResponses`, the settings commands, query, handlers, `LlmSettingsController` and the UI model settings
form. Kept from Task 6: `LlmFailureKind` (without `KeyUnreadable`), `ModelNotConfiguredException`, `ModelCallFailedException`. New:
`DictorLlmTasks`, `DictorLlmSettings`, `LlmFailureKinds` (library error text → kind) and `LlmEndpointSetup`. The table below is
history.


Dictor needs one non-streaming chat/completions call without tools. The closure was therefore cut hard. Auditus' provider files
lived below `Infrastructure/Services/Assistant/Providers/`; in Dictor they live below `Infrastructure/Llm/Providers/`, because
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
| Infrastructure/Llm/LlmHttpClientSetup.cs | Infrastructure/Llm/LlmServicesSetup.cs | slim replacement: one named client `dictor-llm`, no redirects, no proxy, 120 s; Auditus' private-network guard, approvals and proxy handling are left out (local mode only; local and private addresses are allowed on purpose) |
| Infrastructure/Repositories/LlmSettingsRepository.cs | same | slim replacement: one row `llm_setting` (preset, base URL, model name, encrypted key) instead of Auditus' provider and model tables |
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

New in Dictor for Task 6 (not copied): `LlmSetting`, `LlmSettingLimits`, `LlmFailureKind`, `ModelNotConfiguredException`,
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
| Integration/TestDatabase.cs | same | cut: `dictor_test`, variable `DICTOR_TEST_DB`, truncates the two tables; the column-slot recreate is back (2026-12-24: the test database reached the 1600-column limit, because PostgreSQL never frees the slot of a column the migration tests drop); the second-factor helpers are gone; `MigrateAsync` creates the database |
| Integration/TestDatabaseGuard.cs | same | as-is (required name `dictor_test`) |
| Integration/TestDatabaseGuardTests.cs | same | as-is (names adapted) |
| Api/AnonymousEndpointGuardTests.cs | same | cut: the MCP, vault and health entries are gone |
| Api/AuditusApiFactory.cs | Api/DictorApiFactory.cs | cut: no polling, helpers, fake HTTP handlers or Kestrel and socket starts; test database, temporary key ring, `urls=http://127.0.0.1:0` |

New in Dictor: `Architecture/DatabaseNameGuardTests.cs`, `ProcessStartGuardTests.cs`, `OutboundHttpGuardTests.cs`,
`OneTypePerFileGuardTests.cs`, `SourceTokenScan.cs`, `Api/SessionApiTests.cs`, `Api/StartRefusalTests.cs`.

## Repository files

`.gitignore` and `LICENSE` (AGPL-3.0 text) were copied as-is from the Auditus root.

## UI (Task 7)

Source paths below `CogiArt.Auditus.Ui/`, target paths below `CogiArt.Dictor.Ui/`, all from commit `ae4deec6` (read with
`git archive`, the Auditus working tree was not touched). Angular 22, the same build, test (Vitest via `@angular/build:unit-test`,
jsdom) and lint setup.

### Configuration and assets

| Source | Target | Change |
|---|---|---|
| package.json | same | cut: name `cogiart-dictor-ui`; without `uqr`, the staging build and `ng serve`; the build script without the favicon generator; new `pdfjs-dist` 6.5.438 (Apache-2.0, pinned) |
| package-lock.json | same | copied as the base, then `npm install` (adds pdfjs-dist, drops uqr) |
| angular.json | same | cut: project `dictor-ui`, output `../CogiArt.Dictor.Api/wwwroot`, no licence assets, no `verify`/`staging` configurations, no `serve` target; new `webWorkerTsConfig` |
| tsconfig.json, tsconfig.spec.json | same | as-is |
| tsconfig.app.json | same | the pdf.js worker file is excluded (it has its own config) |
| — | tsconfig.worker.json | new: the pdf.js worker (lib `webworker`) |
| eslint.config.js | same | as-is |
| scripts/check-index-csp.mjs | same | default path points to the Dictor wwwroot |
| src/styles.scss | same | without `guide-highlight.scss` (needs a runtime property of an Auditus page); new `standard-page.scss` |
| src/assets/standard-styles/*.scss | same | as-is, except: `guide-highlight.scss` not copied; `standard-page.scss` is new (page title, page card, command row, field grid, table) |
| src/assets/images/login-background.jpg | same | as-is (background of the sign-in pages). Auditus README: the owner's darkened JPEG of the sister product's sign-in photo; **source and licence of the photo not recorded: clarify before the repository goes public, otherwise replace it** |
| src/index.html | same | cut: title Dictor, `lang="de"`, one SVG favicon (new, not Auditus' logo) |
| src/main.ts, src/build-info.ts | same | as-is apart from the product name |

### Code

| Source | Target | Change |
|---|---|---|
| src/app/app.component.ts | same | as-is |
| src/app/app.config.ts | same | cut: two interceptors (request header, 401); no setup link, step-up, recovery way or playbook interceptors |
| src/app/app.routes.ts | same | rewritten for the Dictor pages (setup, login, new, drafts, orders/:id, filed, settings, help) |
| infrastructure/http/auditus-request.interceptor.ts | infrastructure/http/dictor-request.interceptor.ts | renamed; header `X-Dictor-Request: 1` |
| infrastructure/i18n/auditus-translate-loader.ts | infrastructure/i18n/dictor-translate-loader.ts | renamed; fallback German |
| infrastructure/storage/preference-storage.service.ts | same | as-is apart from the comment (three keys) |
| application/preferences/language.service.ts | same | languages de and en, default German; no server sync |
| application/preferences/theme.service.ts | same | as-is apart from the comment; `THEME_OPTIONS` offers light and dark |
| application/session/session.service.ts | same | cut: Dictor's `GET api/session` answers `{setupDone, signedIn}`; password rules from constants (12 to 128); no setup code, second factor, passkey or profile picture |
| application/session/session-expiry.service.ts | same | cut: no dialogs to close (no NgbModal) |
| application/session/session-expired.interceptor.ts | same | as-is apart from the comment; `ANONYMOUS_SESSION_ROUTES` has the four Dictor session routes |
| application/session/signed-in.guard.ts, signed-out.guard.ts, setup-required.guard.ts | same | as-is apart from the comments |
| domain/constants/http-status.constants.ts | same | as-is |
| domain/constants/api-routes.constants.ts, app-paths.constants.ts, request-header.constants.ts, storage-keys.constants.ts, ui-languages.constants.ts, theme-options.constants.ts, build-info.constants.ts | same | rewritten for Dictor's routes, paths, header, three storage keys (`dictor.language`, `dictor.theme`, `dictor.sender`), de/en and light/dark |
| domain/helpers/api-url.helper.ts, return-url.helper.ts, primary-language-subtag.helper.ts | same | as-is apart from comments |
| domain/models/preferences/storage-key.type.ts, theme-option.interface.ts | same | as-is |
| domain/models/preferences/preference-values.interface.ts, theme-mode.type.ts, ui-language.type.ts, domain/models/session/session-state.type.ts, session-info.interface.ts, domain/models/build/build-info.interface.ts | same | cut to Dictor's values |
| presentation/surface/shell/* | same | cut: header, rail and page only; no footer, assistant bar, briefing, banners or preference sync |
| presentation/surface/nav/* | same | cut: FontAwesome icons instead of Auditus' two-tone icon components; Dictor's five pages |
| presentation/surface/header/* | same | cut: the name Dictor and the sign-out (without the confirm dialog, it ends only this browser's session); no search, slot or bell |
| presentation/surface/_layout.scss | same | cut: no footer and assistant sizes |
| presentation/shared/icon-command/icon-command.directive.ts, icon-command-tone.type.ts, icon-command.directive.spec.ts | same | as-is |
| presentation/shared/icon-command/command-icons.constants.ts | same | rewritten: Dictor's command vocabulary (release, revise, discard, download, confirm, cancel, test, save) |
| presentation/toast/** | same | as-is (comment: a toast can carry a letter subject) |
| presentation/auth/_auth-card.scss | same | as-is apart from the comment |
| presentation/auth/login/* | same | cut: one password field; no second factor, passkey, username hint or legal links |
| presentation/shared/no-autofill/no-autofill.directive.ts | same | as-is apart from the product name (on the model API key field) |

New in Dictor (not copied): setup page, the pages new order, drafts, draft card with the pdf.js preview, filed, settings and
help, the page services in `application/` (orders, drafts, draft preview, filings, model settings, sender memory, file download,
API error keys), the `infrastructure/api/data-*.service.ts` for Dictor's routes, `infrastructure/pdf/*` and the domain models of
orders, drafts, filings and model settings.

### Specs and test support

| Source | Target | Change |
|---|---|---|
| copyright-header.guard.spec.ts, layer-dependencies.guard.spec.ts, one-class-interface-per-file.guard.spec.ts, icon-command-global-only.guard.spec.ts | same | as-is apart from the product name in texts |
| style-tokens-only.guard.spec.ts | same | as-is apart from texts |
| i18n-catalogue.guard.spec.ts | same | cut: de and en; no French rule; Dictor's key prefixes; new test for the keys the API sends (template and preset names) |
| cookie-only-session.guard.spec.ts | same | cut: three storage keys; no Mastodon exception |
| no-autofill-secret-fields.guard.spec.ts | same | cut: sign-in and setup are the only exempt forms; no password-input component |
| testing/source-files.testing.ts, one-class-interface-per-file.testing.ts, layer-dependencies.testing.ts, foreign-custom-property.interface.ts, translation.testing.ts | same | as-is |
| testing/style-tokens.testing.ts | same | cut: no foreign custom properties and no permitted style bindings; named exceptions only `.sr-only` and the sign-in photo |
| testing/bundled-translate-loader.testing.ts | same | de and en |
| application/session/session-guards.spec.ts | same | cut: Dictor paths; no setup-link test |
| application/preferences/language.service.spec.ts, theme.service.spec.ts | same | cut to de/en and light/dark |
| presentation/toast/toast.service.spec.ts, toast-host/toast-host.component.spec.ts | same | as-is |

New specs: `session.service.spec.ts`, `session-expired.interceptor.spec.ts` (rewritten for Dictor's session answer, including
the request header), `api-error.helper.spec.ts`, `draft-card.component.spec.ts`.

## Replaced by CogiArt.Common (2026-12-17)

These copies are gone; the code comes from the submodule `common/CogiArt.Common` (pinned `b3e42c9`), the shared library made from the same Auditus code: `src/assets/standard-styles/*.scss` except `standard-page.scss` (now `core/styles` of the library, loaded through `kc-global.scss`), `preference-storage.service.ts`, `language.service.ts`, `theme.service.ts` and their specs, `storage-keys.constants.ts`, `theme-options.constants.ts`, `primary-language-subtag.helper.ts` and the models in `domain/models/preferences`. `ui-languages.constants.ts` stays with the de/en list only. Unlike the old copies, theme and UI language are stored on the server (`api/preferences`) and all eight themes are offered.

## MCP interface (2026-12-17, owner decision D1)

**Superseded 2026-12-18:** the copies below are gone. Tokens, sign-in, the Origin refusal, brakes, call limits, jobs and the token UI
are now the MCP area of CogiArt.Common (submodule `2384c72`, README section 8). Dictor keeps its five tools (`Application/Mcp/*Tool.cs`,
`McpToolCallHandler`, `McpToolCatalog`, `McpDraftGateway`, `McpViews`, `McpTextCut`, `McpJobAnswer`; `McpRunningJobs` went at `87c8209`, whose registry names the running job of a busy token itself), its scopes
`own-orders`/`all-orders` (`McpScopes`, the former visibility) and the migration `LibraryMcpTokens`. The table below is history.

Own implementation, adapted from CogiArt.Auditus at commit `d2dc3b69` (`CogiArt.Auditus.Api/`). CogiArt.Common, Auditus and Klacks
were not changed. Package: `ModelContextProtocol.AspNetCore` 2.4.0, the same version as Auditus.

| Source | Target | Change |
|---|---|---|
| Application/Mcp/McpTokenGenerator.cs, McpGeneratedToken.cs | same | prefix `dictor_mcp_`; one token kind |
| Infrastructure/Security/McpUnauthorizedThrottle.cs, Application/Interfaces/IMcpUnauthorizedThrottle.cs | same | as-is |
| Presentation/Hosting/BoundedBodyReader.cs | same | as-is |
| Presentation/Mcp/McpRoutes.cs | same | as-is |
| Presentation/Mcp/AuditusMcpEndpointMetadata.cs, AuditusMcpTokenSchemeOptions.cs | DictorMcp… | renamed |
| Presentation/Mcp/AuditusMcpTokenAuthenticationHandler.cs | DictorMcpTokenAuthenticationHandler.cs | cut: no token kinds, no masking, no account binding; claims token id, visibility, label, suffix |
| Presentation/Mcp/McpGateMiddleware.cs, McpOriginRule.cs | same | cut: any `Origin` is refused (no allow-list setting); no master switch (D5) |
| Presentation/Mcp/McpClaimTypes.cs, McpPolicies.cs, McpPrincipalReader.cs, McpRateLimitSetup.cs | same | cut to Dictor's claims; 60 calls a minute per token |
| Presentation/Mcp/McpEndpointSetup.cs, McpEndpointHandlers.cs | same | tools only (no resources, no prompts); stateless; SDK log category off |
| Domain/Models/McpAccessToken.cs, Domain/Enums/McpTokenState.cs, Infrastructure/Repositories/McpTokenRepository.cs, IMcpTokenRepository.cs | same | cut: one kind, `Visibility` added (D2); table lock as SQL text in `McpTokenTables` |
| Commands, handlers and query of the token list, McpTokensController.cs, McpTokenInput.cs, McpTokenSummary.cs, McpTokenCreated.cs | same | label + visibility only; no settings routes |
| Application/Mcp/McpUntrustedFrame.cs, McpServerTexts.cs, McpErrorCodes.cs, McpToolDescriptor.cs, McpToolCatalog.cs | same | Dictor's five tools and texts |

Not taken over: the MCP settings (master switch, exposure, masking; D5), the call log and its sweeper (D6), resources and
knowledge texts, pseudonym maps, protocol-era reader, skill dispatch. New in Dictor: `McpDraftGateway` (the only MCP type with the
mediator, five requests), `McpWritingJobs` and `McpWriteBudget` (bounded wait, `working` + `get_writing_result`), `McpViews`
(an MCP-only view of turns and drafts without hash, size, filing or preview), `McpResultCap` (body cut on a paragraph boundary).

Deviations from the plan `docs/plans/2026-12-17-mcp.md`:
- The origin marker stores the token's last four characters too (`order_message.via_token_suffix`), not only id and label, so the
  marker reads "via <label> (…abcd)" even after the token row is gone from view.
- Rows of expired and revoked tokens are kept, not deleted after 30 days (simplest; the privacy text says so).
- Tool results are JSON text only, no `structuredContent`.
- The MCP views give only the label of the origin (`viaTool: "<label>"`), never the token suffix; the owner's API gives label and suffix.
## Windows service and installation (2026-12-18, Atrium)

Source: CogiArt.Auditus `3cec6cd1`. Plan: `docs/plans/2026-12-18-windows-installer.md`.

| Source | Target | Change |
|---|---|---|
| Presentation/Hosting/WindowsServiceHosting.cs | same | as-is |
| Presentation/Hosting/SecretFilesConfiguration.cs | same | variable `DICTOR_SECRETS_DIRECTORY`, method `AddDictorSecretFiles` |
| Presentation/Hosting/TrimmedKeyPerFileConfigurationSource.cs, TrimmedKeyPerFileConfigurationProvider.cs | same | as-is |
| Presentation/Hosting/HealthEndpointSetup.cs, Presentation/Constants/HealthEndpoint.cs | same | as-is |
| Infrastructure/Persistence/DatabaseHealthCheck.cs, DatabaseHealthCache.cs | same | as-is (Dictor's context) |
| Infrastructure/Security/KeyRingProtectionCheck.cs (`Load` only) | Infrastructure/Security/KeyRingCertificate.cs | only the loader; no internet mode, no check of earlier DPAPI keys |
| Infrastructure/Security/DataProtectionSetup.cs (certificate part) | same | certificate optional; a configured but unusable one stops the start |
| Presentation/Hosting/WindowsServicePathCheck.cs | Presentation/Hosting/WindowsServiceStartCheck.cs | also requires `Dictor:DataRoot` and the certificate as a service |
| deploy/windows/Open-Auditus.ps1 (port owner = service PID) | Shell `src/service_identity.rs` | native Rust (`GetExtendedTcpTable`, `QueryServiceStatusEx`), service `CogiArtDictor` |

New in Dictor: `Infrastructure/Files/DictorDataRoot.cs` (one data root for six places; Auditus configures each place separately).
