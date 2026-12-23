# Resume

ASP.NET Core API for storing your resume material and generating printable HTML. The frontend and job-tailoring flow are not implemented yet.

## Local development

With the .NET 10 SDK installed, run from the repository root:

```sh
dotnet dev-certs https --trust
dotnet run --project api --launch-profile https
```

The HTTPS profile serves the API at `https://localhost:7087`. In Development, startup applies the EF Core migrations to the configured SQLite database before adding sample users, so a clean checkout needs no manual schema setup. Outside Development, the API neither migrates nor seeds on startup: configure `ConnectionStrings__DefaultConnection` and apply migrations as a deployment step before starting the app.

Register and log in under `/api/auth`. For bearer tokens, send `POST /api/auth/login?useCookies=false`, then send the returned `accessToken` in the `Authorization: Bearer …` header. See the [Experience API contract](docs/EXPERIENCE_API.md) for the first user-facing slice.

To create entries and export a resume without a frontend, follow the [terminal walkthrough](docs/RESUME_EXPORT.md).
See the [resume model notes](docs/RESUME_MODELS.md) for the distinction between
profiles, shared source entries, and exports.

Run the test suite from the repository root with `dotnet test`.
