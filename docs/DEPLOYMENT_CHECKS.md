# Deployment checks, December 14, 2026

Hold release and paid enrollment. This section supersedes the historical notes below.

## Local evidence

The checkout already uses .NET 10. CI and the SDK image pin 10.0.405, the runtime image pins 10.0.16 and EF packages and the local tool use 10.0.16. The backend directory rejected installed SDK 10.0.401. Preserve the release pin and repeat on 10.0.405 before release. From repository root with SDK 10.0.401, run `dotnet build backend/Statera.sln -c Release` then `dotnet test backend/Statera.sln -c Release --no-build`. Zero build warnings. Four passes and one opt-in skip initially, five passes with isolated SQL after test changes. In frontend/statera-web, `npm.cmd run build` passed with a 523.93 kB minified entry chunk above the 500 kB threshold.

Created a private SQL Server 2025 LocalDB instance after checking for a name collision and confirmed only system databases before use. For a repeat use a fresh StateraAudit name followed by ten lowercase hexadecimal digits and set STATERA_DISPOSABLE_SQL_SERVER only in the test process. Production startup left the generated database absent. Liveness returned 200 and readiness returned 503 before migration and 503 after InitialCreate alone. All seven applied IDs matched EF discovery in order and readiness returned 200. Assigned reads and update persisted, foreign reads and update returned 403 and the foreign record remained unchanged. Production has no startup migration switch or seeding. Development runs the seeder.

Separately used EF 10.0.16 database update to InitialCreate on AuditUpgrade, inserted a synthetic Austin facility and its North unit, then applied the six remaining migrations. The join survived with capacity 42 and defaults Trial and Growth. A native full COPY_ONLY backup with CHECKSUM passed RESTORE VERIFYONLY. RESTORE DATABASE WITH MOVE and CHECKSUM to AuditRestore on the same instance used separate data and log files. Both IDs, joined values and all seven history entries matched by SQL query. DBCC CHECKDB reported no errors. This covers a full backup at one recovery point. No sanitized customer backup, log replay, managed restore, prior runtime or authenticated HTTP against the restored copy was exercised.

A second empty database, AuditClean, passed a one-pass update through AddPlanTierToFacility after restarting LocalDB and extending the login timeout. All seven SQL history IDs matched migrations list --no-connect in order. Offline discovery cannot report pending status. The instance was stopped with synthetic databases retained.

## Production configuration and release order

- Set ASPNETCORE_ENVIRONMENT and DOTNET_ENVIRONMENT to Production. Align ASPNETCORE_URLS with port 8080 and terminate TLS at ingress. Keep Development__ResetDatabase unset. Inject a dedicated Jwt__Key of at least 32 UTF-8 bytes without the dev- prefix securely and explicitly set Jwt__Issuer and Jwt__Audience. Swagger is development-only.
- Inject ConnectionStrings__DefaultConnection separately for migration and runtime, with distinct identities targeting the same private SQL database. Require encrypted transport and certificate validation. For a self-hosted SQL container configure ACCEPT_EULA and MSSQL_SA_PASSWORD, persistent storage and monitored backups. Compose uses legacy SA_PASSWORD and ConnectionStrings__Default. Managed SQL does not need container bootstrap settings.
- Build with VITE_API_BASE_URL set to the public origin without /api/v1, or explicitly empty for same-origin. The tracked .env.local currently leaves the origin empty. Compose uses VITE_API_URL instead. Route /api/v1 to the API before the nginx SPA fallback. Separate origins require an API CORS allowlist, currently absent. Never put secrets in Vite variables.
- For sandbox billing configure Stripe__SecretKey, Stripe__WebhookSecret, Stripe__PriceId, Stripe__SuccessUrl and Stripe__CancelUrl. App Runner lacks this wiring. Use HTTPS return routes /billing/success and /trial-expired. Optional AI requires Anthropic__ApiKey and external integrations need their provider settings.

1. Verify target identity, history, backup retention and restore rehearsal. Quiesce writes and take and verify a fresh recoverable backup.
2. Run the reviewed migration once with the migration identity. Compare ordered history with EF discovery and verify representative joins. Resolve legacy Trial records without end dates before cutover because production denies them while frontend hasGrowthAccess accepts them. The upgrade fixture receives this null end date.
3. Start the Production API with runtime credentials. Require 200 from /api/v1/ping, /api/v1/health/live and /api/v1/health/ready. Readiness checks connectivity and ordered history.
4. Check frontend routing, login, /api/v1/auth/me, assigned facility list and detail, foreign denial, subscription restrictions and logs before enabling traffic. On failure keep writes paused, preserve evidence and restore separately with a compatible application before switching traffic.

## Stripe audit

TrialExpired sends Growth and the first facility ID to POST /api/v1/billing/checkout-session. FacilityAdmin or Owner must have the matching claim. Foreign facility and unsupported plan tests passed. Checkout requires a test key, webhook secret and configured price. It creates or reuses a customer and requests one subscription item with facility and price metadata on the session and subscription. Existing active or linked subscriptions return conflict, including cancelled accounts with retained IDs.

POST /api/v1/billing/webhook verifies the raw signed payload. Tampering returned 400. Signed synthetic SQL tests covered unpaid completion ignored, matching paid completion activating Growth, invoice failure expiring access, paid invoice recovery, deletion cancelling access and replayed Checkout leaving expired or cancelled status unchanged. Cancelled facility detail and units and elapsed trial detail returned 402. Subscription updates also handle canceled, past_due and unpaid. Scheduled cancellation depends on subsequent events.

No usable sandbox configuration was found in environment or API settings. No Stripe-hosted transaction ran. Live Checkout keys are rejected and live events return 503. Before enabling payment, validate actual recurring price and event schema, add durable event deduplication and ordering or reconciliation (an older failed invoice can override recovery), prevent concurrent duplicate sessions and provide a cancellation and resubscription path. Verify multi-facility selection, return-page refresh, failed payment, retries, recovery and cancellation with a real sandbox customer and HTTPS webhook. Require explicit reviewed live-mode support before supplying live credentials.

## Historical notes from December 12, 2026

Hold deployment and paid activation. This update supersedes the older report for runtime, discovery and test results. No shared database was queried or changed. No backup or recovery path was exercised.

## Initial local baseline

From backend, run dotnet build Statera.sln -c Release followed by dotnet test Statera.sln -c Release --no-build. Baseline restore failed on NU1902 for OpenTelemetry.Exporter.OpenTelemetryProtocol 1.9.0. Existing net8 binaries produced one unit pass and an integration host abort on missing Newtonsoft.Json 13.0.3. Those binaries do not establish a fresh baseline. From frontend/statera-web, npm.cmd run build succeeded with mixed static and dynamic timeclock imports and a 2,006 kB JS chunk over Vite's 500 kB threshold.

Initial SDK 10.0.401, net10.0, local EF tool and EF packages 10.0.16. Run dotnet tool restore in backend. The global EF 9 tool is unchanged. The first upgrade restore also flagged Identity, AutoMapper, cryptography and SSH.NET packages. Removed unused AutoMapper registration package, updated dependencies and pinned cryptography packages. Final Release build passed without reported warnings. One unit and one Production HTTP test passed. Anonymous requests returned 401 and foreign facility GET and PUT returned 403. SQL coverage skipped locally. CI enables STATERA_TEST_SQL=1 for the release test step. CI and Docker builds remain unverified.

Offline EF commands from backend with ConnectionStrings__DefaultConnection pointing to an unreachable loopback endpoint

    dotnet ef migrations list --no-connect --project src/Statera.Infrastructure --startup-project src/Statera.Api --configuration Release --no-build
    dotnet ef migrations has-pending-model-changes --project src/Statera.Infrastructure --startup-project src/Statera.Api --configuration Release --no-build
    dotnet ef migrations script --idempotent --project src/Statera.Infrastructure --startup-project src/Statera.Api --configuration Release --no-build --output src/Statera.Infrastructure/obj/readiness.sql

Seven discovered migrations from InitialCreate through AddPlanTierToFacility, seven history inserts and no pending model changes. SQL execution remains unverified on both runtimes. Docker Desktop Linux engine was unreachable twice. The running default SQL service has no confirmed disposable designation.

## Configuration contract

- Set ASPNETCORE_ENVIRONMENT to Production and keep DOTNET_ENVIRONMENT consistent. Development runs the seeder. Reset is opt-in via Development__ResetDatabase=true for disposable databases only. Set ASPNETCORE_URLS to match the host listener and terminate TLS at the ingress.
- Inject ConnectionStrings__DefaultConnection for runtime and ConnectionStrings__DefaultConnection for the design factory in the separate migration job. Verify the same server and database using distinct least-privilege runtime and migration identities. Both prefer DefaultConnection and accept Default as a legacy fallback. Tooling can fall back to development settings or LocalDB. Require an explicit target before migration. Use encrypted SQL transport with certificate validation, private connectivity, persistent storage and monitored backups. Managed SQL needs no container bootstrap variables. For a self-hosted SQL Server container provide ACCEPT_EULA and MSSQL_SA_PASSWORD at initialization. Compose references SA_PASSWORD. Keep administrator credentials out of the API.
- Inject Jwt__Key from secret storage and explicitly align Jwt__Issuer and Jwt__Audience. Rotate any development credentials before use. Restrict Swagger at ingress. Production startup currently exposes Swagger.
- Build VITE_API_BASE_URL as the public API origin without /api/v1, or leave empty and route /api/v1 through the same origin. Compose names VITE_API_URL instead. The workflows and image default to same-origin builds. Program.cs has no cross-origin policy. Verify proxy routing or configure allowed origins before separate-origin hosting. Never put secrets in Vite variables.
- For billing inject Stripe__SecretKey, Stripe__WebhookSecret and Stripe__PriceId. Set Stripe__SuccessUrl and Stripe__CancelUrl for the intended HTTPS frontend. The App Runner script lacks Stripe wiring. Keep test and live environments separate.

## Release gates in order

1. On a confirmed disposable Docker host run the tests with STATERA_TEST_SQL=1. Testcontainers starts a fresh SQL Server 2022 with a unique database name. Check for absent database after startup, apply migrations explicitly, compare ordered EF history and exercise assigned, filtered and denied facility reads.
2. Separately create a disposable database through 20260227171207_AddStaffLicenseFields. Insert synthetic facility and related unit records. Capture keys, counts and joined values. Apply remaining migrations and compare the join, plan defaults and exact seven history rows. Repeat with a sanitized copy if available. Stop on unexpected history, schema drift or missing relationships.
3. Rehearse a SQL Server full COPY_ONLY backup with CHECKSUM and restore under a separate name with unique files using MOVE. Verify integrity, history, joined records and authenticated reads on the restored copy. Record duration and recovery point. A managed service needs a separate provider-specific restore rehearsal.
4. Before an authorized release quiesce writes, capture and verify a recoverable backup, then apply the reviewed script once with the migration identity. Compare history and data before starting the Production API. Stop on mismatch. Preserve failed state and restore to a separate target with the matching previous application version before controlled cutover if recovery is needed.
5. Check /api/v1/ping and /api/v1/health/live. The /api/v1/health/ready response is static. Verify login, /api/v1/auth/me, authenticated GET /api/v1/facilities and assigned detail against SQL, foreign detail denial, frontend routing and logs before reopening traffic.

## Paid facility audit

Initial source review. No test credentials found in process configuration or API settings and no isolated billing fixture. No remote Stripe requests exercised.

- AuthEndpoints signup starts a seven-day trial. TrialExpired displays Growth and posts to /api/v1/billing/checkout-session without a tier. BillingEndpoints uses the first facility claim and one configured recurring price. Any authenticated account with a facility claim can initiate checkout. It reuses or creates a customer and attaches facility metadata to the subscription and session.
- POST /api/v1/billing/webhook verifies the raw body and Stripe-Signature with the endpoint secret. Invalid signatures return 400. Checkout completion sets Active and saves customer and subscription IDs without confirming payment status or mapping price to tier. Subscription updates mark active or trialing Active and canceled or deleted Cancelled. Scheduled cancellation can remain active until deletion. Failed invoices mark the matched subscription Expired. Other states such as past_due and unpaid have no explicit policy. There is no invoice-paid recovery handler.
- Repeated assignments may converge, but no durable event-ID deduplication, ordering guard or current-subscription check protects against stale deliveries. Unmatched events can receive success. Repeated checkout creation lacks an idempotency guard.
- Auth/me exposes the first facility's plan. BillingSuccess attempts a refresh. AuthContext, RequireAuth and usePlanFeatures gate UI paths and features. FacilityAccess checks membership and owner claims without enforcing paid status. A redirect can race the webhook.
- Before accepting payment authorize billing administrators for an explicitly selected facility, validate price and entitlement mapping, prevent duplicate subscriptions, reconcile authoritative payment state, persist event IDs atomically and enforce facility entitlements on the server while retaining billing recovery access. Configure a test recurring price, signed endpoint and test facility. Exercise successful and delayed payment, invalid signature, retries, duplicate and reversed deliveries, failed invoice then recovery, scheduled and immediate cancellation. Verify database state, refreshed UI and direct API access for two facilities after each transition.

## Local checkout follow-up

Final verification used a checksum-verified temporary SDK under %TEMP%\statera-sdk-10.0.405. The normal shell still selects 10.0.401 unless the new SDK is installed or placed first on PATH with DOTNET_ROOT set. Audited restore, Release build (zero warnings or errors) and local publish passed. One unit and three integration cases passed including the signed customer.created event and altered body. One SQL case skipped. Offline discovery and idempotent backend/statera-migrations.sql each contain seven migrations. No pending model changes.

The same-origin build passed with mixed timeclock imports and a 2,006 kB JavaScript chunk. No tracked loopback URL was found in dist. npm ci reported 25 findings including two critical. npm audit --omit=dev reported nine high and three moderate. Review dependency upgrades and regression tests before release. No npm audit fixes applied.

The current targets are SDK 10.0.405, ASP.NET runtime 10.0.16, EF Core and local dotnet-ef 10.0.16, and OpenTelemetry 1.21.0. Restore tools and run dotnet restore Statera.sln -p:NuGetAuditMode=all before the Release build. Keep NuGet auditing enabled.

Set both ASPNETCORE_ENVIRONMENT and DOTNET_ENVIRONMENT to Production. Route to container port 8080. Keep Development strictly isolated because startup seeds its configured database and can reset it when explicitly enabled. Use hosting secrets for all credentials. If enabled, supply Anthropic__ApiKey and provider-specific Integrations__ settings for Gusto and QuickBooks. Replace legacy callback addresses with final HTTPS URLs.

Build with npm ci and npm run build. Explicitly export an empty VITE_API_BASE_URL for same-origin hosting, including on Windows where setting an empty PowerShell variable can remove it. The tracked .env.local otherwise supplies a loopback address. Route /api/* to ASP.NET Core before the React index.html fallback. Nginx currently supplies only the SPA fallback. Separate origins require the public HTTPS API origin at build time and a matching explicit CORS allowlist in the API.

### SQL evidence and boundaries

The separate checkout rehearsal reported by the operator used private SQL Server 2022 Developer. EF 8 and EF 10 each applied seven migrations from empty and matched application discovery to __EFMigrationsHistory. Both upgraded from 20260227171207_AddStaffLicenseFields with synthetic facility, unit, user and membership relationships intact. The native recovery path used a checksum COPY_ONLY full backup, RESTORE VERIFYONLY, then a different database name and separate data and log files on the same private instance. DBCC CHECKDB and restored EF data checks passed there. Production recovery and managed point-in-time recovery remain unverified.

For a separately confirmed disposable loopback instance only, supply STATERA_DISPOSABLE_SQL_SERVER as a private SQL connection string. The test selects a unique database and removes it on success. Loopback alone does not prove isolation. Leave this variable unset for the Testcontainers route. Never run against a shared workstation service. Use separate migration and runtime identities at cutover and follow the ordered gates above.

### Paid subscriptions remain blocked

Register /api/v1/billing/webhook at the final HTTPS API address only for the intended Stripe environment. The prior private rehearsal reported four failures with signed synthetic events. Unpaid Checkout activated access, a paid invoice failed to recover an expired facility, replayed Checkout reactivated a cancelled facility, and cancellation left ordinary facility API access available. The local signature tests cover an ignored event and a modified body. They do not validate payment outcomes. Keep paid enrollment disabled at ingress and withhold live keys until the controls and sandbox tests above pass.
