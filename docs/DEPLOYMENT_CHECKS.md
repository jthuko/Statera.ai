# Deployment checks, December 12, 2026

Hold deployment and paid activation. This update supersedes the older report for runtime, discovery and test results. No shared database was queried or changed. No backup or recovery path was exercised.

## Initial local baseline

From backend, run dotnet build Statera.sln -c Release followed by dotnet test Statera.sln -c Release --no-build. Baseline restore failed on NU1902 for OpenTelemetry.Exporter.OpenTelemetryProtocol 1.9.0. Existing net8 binaries produced one unit pass and an integration host abort on missing Newtonsoft.Json 13.0.3. Those binaries do not establish a fresh baseline. From frontend/statera-web, npm.cmd run build succeeded with mixed static and dynamic timeclock imports and a 2,006 kB JS chunk over Vite's 500 kB threshold.

Initial SDK 10.0.401, net10.0, local EF tool and EF packages 10.0.16. Run dotnet tool restore in backend. The global EF 9 tool is unchanged. The first upgrade restore also flagged Identity, AutoMapper, cryptography and SSH.NET packages. Removed unused AutoMapper registration package, updated dependencies and pinned cryptography packages. Final Release build passed without reported warnings. One unit and one Production HTTP test passed. Anonymous requests returned 401 and foreign facility GET and PUT returned 403. SQL coverage skipped locally. CI enables STATERA_TEST_SQL=1 for the release test step. CI and Docker builds remain unverified.

Offline EF commands from backend with ConnectionStrings__DefaultConnection pointing to an unreachable loopback endpoint

    dotnet ef migrations list --no-connect --project src/Statera.Infrastructure --startup-project src/Statera.Api -c Release --no-build
    dotnet ef migrations has-pending-model-changes --project src/Statera.Infrastructure --startup-project src/Statera.Api -c Release --no-build
    dotnet ef migrations script --idempotent --project src/Statera.Infrastructure --startup-project src/Statera.Api -c Release --no-build --output src/Statera.Infrastructure/obj/readiness.sql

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