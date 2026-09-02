# System A - Verifiable Identity Platform

System A is the business and identity platform in the Verifiable Identity Credential architecture. It owns customer registration, authentication, CBN identity verification, credential orchestration, credential metadata, audit events, and optional document uploads. System B remains the SSI/cryptographic system and Talao remains the holder wallet.

## Projects

```text
src/
  Api/            ASP.NET Core REST API and middleware
  Application/    DTOs, interfaces, validation, and use-case services
  Domain/         Entities, enums, and value objects
  Infrastructure/ EF Core, PostgreSQL, CBN adapter, walt.id adapter, auth, storage
tests/
  Unit/           Focused business-logic tests
```

## Run locally

1. Copy `.env.example` to your environment and set the real CBN and System B values.
2. Leave `ConnectionStrings:DefaultConnection` empty for the in-memory development database, or point it at PostgreSQL.
3. Start the API with `dotnet run --project src/Api/DID.Api.csproj`.
4. Check `GET /health` and use the REST endpoints under `/api`.

The CBN and System B adapters intentionally use configurable paths and tolerant response mapping. Their exact request/response contracts must be filled from the provider specifications selected for deployment; controllers do not call either provider directly.

Development startup creates the configured database schema automatically. 

## Docker

`docker compose up --build` starts System A and PostgreSQL. The official walt.id Community Stack Issuer2/Verifier2 compose configuration should be run alongside this compose file and connected through the `Ssi` environment variables.

## Security notes

- PINs are hashed with PBKDF2-SHA256 and are never logged or persisted in plaintext.
- BVN/NIN values are masked in API responses and should be encrypted or tokenized at rest in production.
- Access tokens are short-lived JWTs. Replace the development signing key before deployment.
- Uploaded objects use server-generated keys; configure DigitalOcean Spaces for production and keep the bucket private.
- Audit events intentionally contain references and safe metadata only.
