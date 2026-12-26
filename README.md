# Team Docs

A small collaborative document editor: write, share with roles, and follow each other's changes live.

**Live app:** https://docshare-production-359f3ac9.up.railway.app. The sign-in page lists three demo accounts.

- [Backend](Backend/README.md): ASP.NET Core 9, EF Core, PostgreSQL and SignalR.
- [Frontend](Frontend/README.md): Vue 3, TypeScript, Tailwind and TipTap.

Each README has the steps to run and test that part on your own machine.

## Deploy it

The `Dockerfile` builds one image in which the API also serves the front end. It listens on port 10000 and answers health
checks on `/health`. The live app runs it on Railway, but any host that runs Docker images and allows WebSockets will do.

1. Create an empty PostgreSQL database, for example on Neon.
2. Create a service from this repository, and point its public address at port 10000.
3. Set these variables:

| Variable | Value |
|---|---|
| `ConnectionStrings__DefaultConnection` | `Host=...;Database=...;Username=...;Password=...;SSL Mode=Require`. With Neon, use the direct host, without `-pooler` |
| `Jwt__Key` | A random secret of at least 32 characters |
| `RateLimiting__SignInPerMinute` | `100`. Behind the host's proxy all visitors share this limit |
| `SeedUsers__0__FullName`, `SeedUsers__0__Email`, `SeedUsers__0__Password` | A demo account. Go on with `SeedUsers__1__` and so on. The sign-in page lists the three in `Frontend/src/lib/demoAccounts.ts` |
| `PORT` | `10000`, only on Railway, for its health check |

The first start creates the tables and the demo accounts.
