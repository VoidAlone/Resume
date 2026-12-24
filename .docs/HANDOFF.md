# Resume handoff

## Where to work

- Use the current up-to-date checkout on **`master`**, tracking `origin/master`.
  The worktrees have separate local data, so confirm the active checkout and
  branch before starting the API and client.
- If the browser doesn't show a new feature, check **both** the ASP.NET and
  Vite terminals are running from the same current checkout. Each checkout has its own
  default SQLite database. Use a SQLite backup to move local data, not Git or a
  raw copy of a live database.
- Prefer small end-to-end slices and focused checks. Manual drafting must work
  even when the local model is unavailable or gives poor suggestions.

## Current flow

**Sign in → add raw experience → draft a résumé render → approve → export
printable HTML.** The manual experience flow was tried successfully in the
browser. Quick Notes still have their own raw-note → bullet draft → approval
flow. A note-specific export can include that note's approved bullets; the
workspace can also export without selecting a note.

- **Source vs. render:** `Experience` stores private raw details. It can own
  multiple `ExperienceRender` rows, but the UI and API currently edit just
  the primary render. A render has a draft and a separate approved snapshot
  of title, organization, dates, and bullets. Only the approved snapshot
  prints. Editing the source or saving a draft doesn't affect it. Legacy
  experience starts as **Needs review**; nothing was auto-approved.
- **Suggestions:** Experience and Quick Notes use the same bullet task and
  candidate UI. The API sends only the selected saved description or note
  text to loopback Ollama. It filters out candidates without an exact source
  excerpt; a matching quote is still not proof of the full claim.
  **Add to draft** changes the unsaved form only. It does not save or approve.
- **Extension points:** `api/Services/OllamaChatClient.cs` handles the
  transport and structured JSON. `OllamaBulletSuggester.cs` owns the bullet
  prompt and grounding rules. `client/src/SuggestionPanel.tsx` and
  `suggestionsApi.ts` are shared; `BulletSuggestionsPanel.tsx` owns the
   append/duplicate/limit behavior.
- **Title suggestions:** The Experience editor has a separate title task. It
  sends only the saved raw description to loopback Ollama, requires an exact
  source excerpt, and instructs the model not to invent seniority or
  specialization. **Replace draft title** changes only the unsaved draft
  title; it does not save or approve.
- **Auth:** The browser uses a persistent HttpOnly cookie. Keeping the
  SQLite database and Data Protection key ring preserves sessions across API
  restarts. Keep keys, databases, and real credentials out of Git. Direct
  API clients can still use bearer auth.

## Run and verify

From the current checkout, with Ollama running if you want suggestions:

```sh
Ollama__Model=qwen3:8b Ollama__Think=false \
  dotnet run --project api --launch-profile http
```

In a second terminal, run `cd client && npm ci && npm run dev` and open
`http://localhost:5173`. Vite proxies `/api` to port `5212`; use the API's
**HTTP** launch profile. Development startup applies migrations. Omit the
Ollama settings for manual editing, or substitute an installed model tag
(`ollama list`; `atomicchat:latest` is another local option).

At this checkpoint, all **34 API tests** and the frontend build passed. The
experience bullet suggestions were manually smoke-tested. The suggestion tests
use fake Ollama responses; title suggestions have not yet been smoked in a
browser against a live model.

## Next

1. **Smoke-test title suggestions** with a detailed and a vague saved
   description. Replace a candidate, save without approving, and confirm that
   the previous export still prints unchanged. Add browser-level coverage for
   that approval boundary if the current UI test setup supports it.
2. **Plan saved render versions and profile selection together.** Keep renders
   reusable rather than adding `ProfileId` directly to every item render;
   introduce an explicit profile-to-render inclusion/ordering join so an
   approved render can serve multiple profiles. Expose **Save as another
   version** and let export choose one approved render per source. Approval,
   profile inclusion, and export selection are separate decisions.
3. Extend the suggestion pattern to other model elements once their draft/
   approval boundary is equally clear.

See [README](../README.md) for deployment setup, [model boundaries](RESUME_MODELS.md),
the [Experience API](EXPERIENCE_API.md), and the [terminal export walkthrough](RESUME_EXPORT.md).
