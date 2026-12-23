# Experience API

All routes under `/api/experiences` require authentication. To use bearer
authentication, register at `POST /api/auth/register`, log in at
`POST /api/auth/login`, and send the returned access token as
`Authorization: Bearer <token>`. Each operation is scoped to the authenticated
user's ID.

| Method | Route | Success |
| --- | --- | --- |
| GET | `/api/experiences` | 200 with an array, ordered by ID |
| GET | `/api/experiences/{id}` | 200 with an entry |
| POST | `/api/experiences` | 201 with an entry and Location header |
| PUT | `/api/experiences/{id}` | 200 with the replaced entry |
| DELETE | `/api/experiences/{id}` | 204 |
| GET | `/api/experiences/{id}/render` | 200 with the current draft and approved snapshot |
| PUT | `/api/experiences/{id}/render` | 200 with the updated draft and approved snapshot |
| POST | `/api/experiences/{id}/render/suggest-bullets` | 200 with suggested bullets and follow-up questions |

Missing entries and entries owned by someone else both return 404. Anonymous
requests return 401. Field validation failures return 400 with an `errors` map.

POST and PUT accept the same fields:

```json
{
  "title": "Instructor",
  "organization": "UVU",
  "description": "Teach computer science courses.",
  "start": "2020-08-01",
  "end": null
}
```

Title and organization are required, limited to 200 characters, and trimmed when
saved. Description is optional and limited to 10,000 characters. Dates are
optional; when both are present, end cannot precede start. PUT replaces every
editable field, so omitted optional fields become null. Responses include the
same fields plus `id` and `hasApprovedRender`; ownership never comes from or
appears in the payload.

The render response is `{ "draft": ..., "approved": ... }`; each value can
be `null`. PUT accepts the full draft: `title`, `organization`, `start`, `end`,
and `bullets` (up to 20 strings of at most 500 characters). With `approve: true`,
it also replaces the approved snapshot and requires title and organization.
Omitting `approve` or sending `false` only changes the draft. The export reads
the approved snapshot, never the source or draft.

The suggestion endpoint takes no body. It sends only the owned, saved source
description to loopback Ollama and returns `{ suggestions: [{ text, sourceExcerpt }], questions: [...] }`.
A blank description returns 400 before any Ollama call. A matching excerpt
helps with review but does not prove the full claim. This operation does not
write to the source, draft, or approved snapshot.

Integration tests exercise the actual HTTP routes and Identity bearer login
using a separate in-memory SQLite database per test; they do not touch the local
resume database.

Run `dotnet test` from the repository root to run the Experience, startup, and
generic CRUD tests.
