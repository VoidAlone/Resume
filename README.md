# Resume

ASP.NET Core API for storing your resume material and generating printable HTML, with a Vite/React frontend. The workspace lets you capture raw notes, draft and approve bullets, and download a first resume. AI-assisted tailoring is still to come.

## Local development

With the .NET 10 SDK and Node.js 22.12+ installed, start the API from the repository root:

```sh
dotnet run --project api --launch-profile http
```

In a second terminal:

```sh
cd client
npm ci
npm run dev
```

Open the URL Vite prints (usually `http://localhost:5173`). Vite forwards `/api`
to the loopback API on port `5212`. Use the **`http`** launch profile for this
workflow: the `https` profile redirects the API's HTTP requests to a different port.
Sign-in tokens are kept in React state only, so a reload signs you out.
Run `npm run build` from `client/` to build the frontend.

Work notes are private to your account and stored in SQLite. They can be
rough accomplishments, project details, or anything else you want to remember.
Open **Draft bullets** on a saved note to write and approve resume bullets.
With a contact selected, you can download an HTML resume that includes the
approved bullets from that note. The raw note and unapproved drafts never
appear in the export and aren't sent to an AI service.

### Using the API directly

For direct HTTPS access, stop the HTTP-only API and run:

```sh
dotnet dev-certs https --trust
dotnet run --project api --launch-profile https
```

The HTTPS profile serves the API at `https://localhost:7087`. In either
Development profile, startup applies the EF Core migrations to the configured
SQLite database before adding sample users. Outside Development, the API neither
migrates nor seeds on startup: configure `ConnectionStrings__DefaultConnection`
and apply migrations before starting the app. If you deploy the built client,
serve it with `/api` routed to ASP.NET on the same origin; the Vite proxy is
development-only.

Register and log in under `/api/auth`. For bearer tokens, send `POST /api/auth/login?useCookies=false`, then send the returned `accessToken` in the `Authorization: Bearer …` header. See the [Experience API contract](docs/EXPERIENCE_API.md) for the first user-facing slice.

To create entries and export a resume without a frontend, follow the [terminal walkthrough](docs/RESUME_EXPORT.md).
See the [resume model notes](docs/RESUME_MODELS.md) for the distinction between
profiles, shared source entries, and exports.

Run the test suite from the repository root with `dotnet test`.
