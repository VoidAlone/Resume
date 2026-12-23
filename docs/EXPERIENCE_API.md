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
same fields plus `id`; ownership never comes from or appears in the payload.

The dedicated Experience routes replace only the generic Experience routes.
The Experience service explicitly maps editable fields rather than using the
generic entity update. Generic CRUD remains registered for certificates,
contacts, courses, education, profiles, projects, skills, and socials.
No database migration is needed for this API change. When changing Experience
fields, keep its request and response DTOs, mapping, validation, and behavior
tests in sync.

Integration tests exercise the actual HTTP routes and Identity bearer login
using a separate in-memory SQLite database per test; they do not touch the local
resume database.

Run `dotnet test` from the repository root to run the Experience, startup, and
generic CRUD tests.
