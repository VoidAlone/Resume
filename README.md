# Resume

ASP.NET Core API for storing your resume material and generating printable HTML, with a Vite/React frontend. The workspace lets you capture raw notes, draft and approve bullets, and download a first resume. A local Ollama model can optionally suggest bullets.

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
Run `npm run build` from `client/` to build the frontend.

### Browser sessions

Sign-in uses a 14-day HttpOnly, SameSite=Strict cookie. Reloading the browser
or restarting the API won't sign you out as long as the SQLite database and
ASP.NET Core Data Protection key ring are kept. There are no auth tokens in
browser local storage. **Sign out** clears the browser cookie.

For local development, ASP.NET Core normally stores keys in your user profile
(`~/.aspnet/DataProtection-Keys` on Linux). For a service or container, set
`DataProtection__KeyDirectory` to an absolute, persistent directory **outside
the checkout**, accessible only to the app's account. Protect the keys at rest;
they and the database are sensitive and should never be committed. Keep real
secrets in environment variables or a deployment secret store, not in tracked
settings. Serve the deployed frontend and `/api` on the same HTTPS origin; the
HTTP exception is for local development only. Cookie-authenticated writes
require `X-Resume-Request: 1`; don't enable cross-origin access to those routes.

### Collecting résumé material

Use **+ Add → Quick note** for rough accomplishments, project details, or
anything else you want to remember. Notes are private to your account and can
have an optional title. Open **Draft bullets** on a saved note to write and
approve resume bullets. With a contact selected, you can download an HTML
resume that includes the approved bullets from that note. The title, raw text,
and unapproved drafts never appear in the export.

Use **+ Add → Experience** to save the raw details of a role. Give it a title
and organization; dates and description are optional. Open **Draft resume
item** to write a separate render alongside those details. Approve a render
to include it in HTML exports; saving a draft or editing the raw details
won't change the last approved version. Existing experience starts as
**Needs review** and stays out of exports until approved.

### Optional: local Ollama suggestions

Start Ollama (`ollama serve` if it isn't already running), then use `ollama list`
to get the installed model tag. Start or restart ASP.NET with that tag configured.
For example, with Qwen3:

```sh
Ollama__Model=qwen3:8b Ollama__Think=false dotnet run --project api --launch-profile http
```

`Ollama__Think=false` skips the reasoning pass on compatible models like Qwen3;
omit it if your model doesn't support that setting. The API defaults to
`http://127.0.0.1:11434`. Set `Ollama__BaseUrl` if Ollama uses another loopback
port. Without a model configured, manual drafting and export still work.

**Suggest bullets** is available in both the Quick Note and Experience
editors. On click it sends only the saved note text or raw experience
description to local Ollama, not the draft. Each suggestion shows an excerpt
so you can check the claim against the source. Adding a suggestion only edits
the on-screen draft; saving and approving are separate actions.

The Experience editor also offers **Suggest titles**. It sends only the saved
raw description to local Ollama and shows supporting excerpts. Replacing a
title changes only the unsaved render draft; it never saves or approves it.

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

Register and log in under `/api/auth`. For bearer tokens, send `POST /api/auth/login?useCookies=false`, then send the returned `accessToken` in the `Authorization: Bearer …` header. See the [Experience API contract](.docs/EXPERIENCE_API.md) for the first user-facing slice.

To create entries and export a resume without a frontend, follow the [terminal walkthrough](.docs/RESUME_EXPORT.md).
See the [resume model notes](.docs/RESUME_MODELS.md) for the distinction between
profiles, shared source entries, and exports.

Run the test suite from the repository root with `dotnet test`.

### Implementation note: Experience title suggestions

The title-suggestion action uses the saved experience description and requires
verbatim supporting excerpts; accepting a candidate replaces only the open
draft title. It relies on the local model to follow the explicit no-invented-
seniority-or-specialization instruction. API tests and the frontend production
build were run for this slice.
