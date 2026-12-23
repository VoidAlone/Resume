# Resume source models

- **Resume profile:** A reusable job-search focus, such as Teaching or Software
  Engineering. It has a name, a public-facing summary, and optional targeting
  criteria. A user can generate different resumes in the context of the same
  profile. A profile is not itself an export or a snapshot.
- **Shared inventory:** Account-owned experience, education, projects, skills,
  and certificates are reusable across profiles. Today's export uses the
  chosen profile's summary and the account's inventory, including only approved
  experience renders. The user can also
  include approved bullets from one explicitly selected work note. Saved
  resume variants, inventory-wide selections, and job-specific ranking are
  not modeled yet.
- **Experience:** Private source details about a role: title, organization,
  dates, and freeform description. One source can own many renders, but the
  workspace currently edits only the primary render. Source details never
  go directly to the export.
- **Experience render:** An editable draft and a separately saved approved
  snapshot of the title, organization, dates, and bullets. Only the approved
  primary render prints. Saving a draft or changing the source does not
  replace it. Deleting a source also deletes its renders.
- **Work note:** Private raw material with an optional title, kept separately
  from the structured inventory. Neither the title nor the raw text is exported.
  Its bullet draft and last approved bullets are stored separately, so editing
  a draft doesn't change what appears in the next export.
- **Education:** An institution with an optional credential, field of study,
  GPA, date range, and description. Not every education entry needs to be a
  completed degree.
- **Course:** Optional supporting material with a name and description.
  Each course belongs to exactly one education entry for the same account.
  Create and edit courses through `/api/courses`; deleting an education entry
  also deletes its attached courses.

## Existing SQLite data

Adding the `ExperienceRenders` table does not change existing source rows or
approve any of them. Open the source in the workspace to review and approve a
render before including it in an export.

The model migration renames `Profiles.Desc` to `Summary` and
`Education.Organization` to `Institution`, preserving existing values.
The corresponding JSON keys are now `summary` and `institution`. The migration
stops if a legacy course has a missing or differently owned education parent;
repair that link in the source database before retrying rather than dropping
course records during migration.
