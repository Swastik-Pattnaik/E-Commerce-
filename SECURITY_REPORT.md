# Security Report

## Controls Implemented

- JWT bearer authentication with issuer, audience, signing key, and lifetime validation.
- Role-based admin policy.
- Configuration-driven CORS.
- Common response security headers.
- Rate limiting through shared service defaults.
- Tokenized payment references only; raw card data is not accepted.
- Local secrets are loaded from `.env`.
- SQL access uses EF Core parameterized queries.
- PostgreSQL persistence replaces in-memory critical-path data.

## Validated Areas

| Area | Status |
| --- | --- |
| SQL injection posture | EF Core query APIs are used for core persistence paths. |
| JWT expiration validation | Enabled in shared JWT validation. |
| Admin authorization | Admin endpoints require policy authorization. |
| CORS | Configurable instead of permissive wildcard credentials. |
| XSS posture | Angular template binding is used; no direct DOM injection was added. |
| Payment scope | Uses tokenized payment references, not raw card numbers. |

## Findings

| Severity | Finding | Status |
| --- | --- | --- |
| High | Auth Service demo login issues tokens without verifying a stored password hash. | Open |
| Medium | Refresh-token rotation is not implemented yet. | Open |
| Medium | DLQ failure metadata exists, but poison messages are not yet published to dedicated DLQ topics. | Open |
| Medium | Production secret store is documented but not provisioned locally. | Expected for Compose |
| Low | OpenTelemetry exporter dependency has a known advisory warning. | Open |

## Recommended Production Controls

- Add password hashing with ASP.NET Core Identity or a dedicated credential table.
- Add refresh-token rotation, revocation, and device/session tracking.
- Move secrets to Azure Key Vault or the chosen cloud secret manager.
- Add request body size limits and stronger DTO validation.
- Add dependency scanning in CI: `dotnet list package --vulnerable` and `npm audit --omit=dev`.
- Add audit logging for admin, auth, payment, and shipment state changes.
- Add log redaction tests for authorization headers, payment tokens, email, and address data.

## Verdict

The project is now secure enough for a local production-style assignment demonstration: JWT, RBAC, restricted CORS, EF Core persistence, and tokenized payments are in place. Real production use still requires credential verification, refresh tokens, cloud secret management, dependency remediation, and audit trails.
