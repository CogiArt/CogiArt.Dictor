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
