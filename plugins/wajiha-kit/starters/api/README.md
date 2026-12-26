# Starter API

ASP.NET Core on .NET 10, EF Core, PostgreSQL. Needs the .NET 10 SDK and Docker.

```sh
docker compose up -d
dotnet run --project src/Starter.Api
```

The API is on <http://localhost:5080> and its OpenAPI document on <http://localhost:5080/openapi/v1.json>. Sign in with `POST /v1/auth/login` as
`admin` or `viewer`, password `local-only`.

```sh
dotnet test Starter.slnx
```

How it is built, how to add an entity and what to set before a deployment: [CLAUDE.md](CLAUDE.md).
