# Security Validation Checklist

- JWT issuer, audience, lifetime, and signing key are validated.
- JWT signing key is required through configuration.
- Admin APIs require the `Admin` role.
- CORS is restricted through `Cors:AllowedOrigins`.
- Security headers are emitted by shared middleware.
- Raw card data is never accepted; payment APIs use tokenized references.
- SQL schema uses typed columns, foreign keys, and check constraints.
- Secrets are not committed; local defaults are development-only.
- Logs must redact authorization headers, tokens, payment tokens, addresses, and personal data.
- Production must source secrets from Azure Key Vault or equivalent.

