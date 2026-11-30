# Changelog

## [2.0.0] - 2026-11-30

### Added

- Paid plan registration, subscription access, and Stripe sandbox checkout and webhook lifecycle.
- Mill-scoped Identity, Production, Quality, Asset, Operational Intelligence, and Reporting integration.
- Operational readings, alerts, recommendations, and administrator reporting endpoints.
- Automated verification for permissions, purchases, Stripe sandbox rules, webhook ordering, and tenant guards.

### Changed

- Persistent REST identifiers are exposed as JSON integers with OpenAPI `int64` schemas.
- Cross-context access uses facades and query services while persistence is isolated by mill.
- Production transitions, localized Problem Details, and Azure proxy-aware OpenAPI contracts are enforced.

### Security

- JWT sessions are revoked after role changes or sign-out.
- Protected reads and writes enforce both the authenticated mill and role permissions.
- Stripe accepts test-mode credentials only and validates signed webhook timestamps.

### Deployment

- Container image: `molinex-backend-appweb:2.0.0`.
- Existing Azure database, JWT, Stripe, frontend URL, and CORS settings remain external to the image.

## [1.0.0] - 2026-11-15

### Added

- .NET 10 REST API organized with Domain-Driven Design bounded contexts.
- MySQL persistence with Entity Framework Core migrations.
- JWT authentication and administrator authorization.
- OpenAPI documentation and Scalar interactive API reference.
- Multi-stage Docker image and local Compose workflows.
- Azure production Compose configuration with secret-free environment variables.

### Deployment

- Container image: `molinex-backend-appweb:1.0.0`.
- Azure App Service deployment verified with 22 OpenAPI paths.
