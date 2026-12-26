# Team Docs

A small collaborative document editor: write, share with roles, and follow each other's changes live.

- [Backend](Backend/README.md): ASP.NET Core 9, EF Core, PostgreSQL and SignalR.
- [Frontend](Frontend/README.md): Vue 3, TypeScript, Tailwind and TipTap.

Each README has the steps to run and test that part on your own machine.

## Deploy it

The `Dockerfile` builds one image in which the API also serves the front end. `render.yaml` describes it for Render:

1. Create an empty PostgreSQL database, for example on Neon.
2. In Render, choose New, then Blueprint, and pick this repository.
3. Enter `ConnectionStrings__DefaultConnection` when asked, as
   `Host=...;Database=...;Username=...;Password=...;SSL Mode=Require`. With Neon, use the direct host, without `-pooler`.

The first start creates the tables and the demo accounts. On Render's free plan the app sleeps after 15 minutes
without visitors, and the next visit takes about a minute.
