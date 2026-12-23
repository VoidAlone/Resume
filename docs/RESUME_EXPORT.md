# Generate a resume from the terminal

Start the API with `dotnet run --project api --launch-profile https` (see the
[local setup](../README.md)). In a second terminal, the examples below use
Bash, `curl`, and `jq`.

## 1. Sign in

Use a new login for sample data, or skip registration if you already have an account.
The login email isn't printed on the resume unless you also store it on the contact.

```bash
base=https://localhost:7087
read -rp 'Login email: ' login_email
read -rsp 'Password: ' password; printf '\n'
credentials=$(jq -n --arg email "$login_email" --arg password "$password" \
  '{email: $email, password: $password}')
unset password

# First time only:
printf '%s' "$credentials" | curl --fail-with-body -sS --json @- "$base/api/auth/register"

token=$(printf '%s' "$credentials" | \
  curl --fail-with-body -sS --json @- "$base/api/auth/login?useCookies=false" | \
  jq -er '.accessToken')
unset credentials

api() {
  curl --fail-with-body -sS -H "Authorization: Bearer $token" "$@"
}
```

## 2. Save some content

Replace the examples with your information. Run each `POST` once per entry;
re-running it creates another record. Use `GET` on a collection to see what
you've already added, or `PUT /api/{collection}/{id}` to replace an entry.

```bash
contact_id=$(api "$base/api/contacts" --json '{
  "fullName": "Ada Example",
  "email": "ada@example.com"
}' | jq -er '.id')

api "$base/api/experiences" --json '{
  "title": "Computer Science Instructor",
  "organization": "Example University",
  "start": "2020-08-01",
  "description": "Designed programming assignments and assessment rubrics.\nTaught data structures and software design."
}'

api "$base/api/skills" --json '{"name":"C#"}'

# Optional: save a professional summary.
profile_id=$(api "$base/api/profiles" --json '{
  "name":"Teaching resume",
  "desc":"Computer science instructor focused on software design and programming education."
}' | jq -er '.id')
```

Other optional collections: `/api/education` (`organization`, `start`, `end`,
`gpa`), `/api/projects` (`name`, `description`, `start`, `end`), and
`/api/certificates` (`name`, `organization`, `date`, `description`). Send dates
as `YYYY-MM-DD`. Experience dates are optional; a start with no end prints
as ongoing.

## 3. Export and print

```bash
output=$(mktemp "${TMPDIR:-/tmp}/resume.XXXXXX.html")
api "$base/api/resumes/render?contactId=$contact_id${profile_id:+&profileId=$profile_id}" --output "$output" &&
  printf 'Open this file in a browser and print to PDF: %s\n' "$output"
```

The export uses the selected contact (which needs a full name), the selected
profile's description if supplied, and **all** your renderable experience,
education, projects, skills, and certifications. Empty sections are omitted.
The output is standalone HTML: no network assets, AI calls, stored snapshots,
or direct PDF generation. Social links, coursework, and per-entry selection
aren't included yet. Open the file and use **Print → Save as PDF**; turn off
browser headers/footers if you don't want the file path printed.

`GET /api/resumes/render` returns `200 text/html` on success, `400` for invalid
input, `401` without authentication, and `404` if the selected contact or
profile is missing or belongs to another account. Rendering doesn't change
any saved data.
