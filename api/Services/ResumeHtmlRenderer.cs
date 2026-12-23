using System.Globalization;
using System.Net;
using System.Text;
using Resume.Models.ResumeModels;

namespace Resume.Services;

internal static class ResumeHtmlRenderer
{
    public static string Render(ResumeDocument document)
    {
        var contact = document.Contact;
        var name = HasText(contact.FullName) ? contact.FullName! : "Resume";
        var html = new StringBuilder();

        html.Append($"""
            <!doctype html>
            <html lang="en">
            <head>
              <meta charset="utf-8">
              <meta name="viewport" content="width=device-width, initial-scale=1">
              <title>{Encode(name)}</title>
            """);
        html.Append("""

              <style>
                body {
                  color: #222;
                  font: 1rem/1.45 system-ui, sans-serif;
                  margin: 2.5rem auto;
                  max-width: 47rem;
                  padding: 0 1.25rem;
                  overflow-wrap: anywhere;
                }
                header { border-bottom: 2px solid #333; padding-bottom: .75rem; }
                h1, h2, h3, p { margin: 0; }
                h1 { font-size: 2rem; line-height: 1.15; }
                h2 {
                  border-bottom: 1px solid #888;
                  font-size: 1.15rem;
                  margin-bottom: .5rem;
                  padding-bottom: .2rem;
                }
                h3 { font-size: 1rem; }
                h2, h3 { break-after: avoid; }
                section { margin-top: 1rem; }
                article + article, .skills li + li { margin-top: .65rem; }
                .contact { display: flex; flex-wrap: wrap; gap: .2rem 1rem; }
                .contact, .skills { list-style: none; padding: 0; }
                .contact, .description { margin: .25rem 0 0; }
                .skills { margin: 0; }
                .courses, .accomplishments, .experience-bullets { margin: .25rem 0 0; padding-left: 1.25rem; }
                .details { color: #444; font-size: .9em; }
                .description { white-space: pre-line; }
                @page { margin: .6in; }
                @media print {
                  body { color: #000; font-size: 10.5pt; margin: 0; max-width: none; padding: 0; }
                  .details { color: #222; }
                  p { orphans: 2; widows: 2; }
                }
              </style>
            </head>
            <body>
            <main>
            <header>

            """);
        html.AppendLine($"<h1>{Encode(name)}</h1>");
        AppendList(html, "contact",
            new[] { contact.Address, contact.Phone, contact.Email }
                .Where(HasText).Select(value => $"<li>{Encode(value!)}</li>"));
        html.AppendLine("</header>");

        AppendSection(html, "Summary", new[] { Description(document.Summary) });
        AppendSection(html, "Selected Accomplishments", document.ApprovedBullets
            .Select(bullet => $"<li>{Encode(bullet)}</li>"), "accomplishments");
        AppendSection(html, "Experience", document.Experiences.Select(ExperienceEntry));
        AppendSection(html, "Education", document.Education
            .Where(item => HasText(item.Institution) || HasText(item.Credential) ||
                HasText(item.FieldOfStudy) || HasText(item.Description))
            .Select(EducationEntry));
        AppendSection(html, "Projects", document.Projects
            .Where(item => HasText(item.Name) || HasText(item.Description))
            .Select(item => Entry(item.Name, DateRange(item.Start, item.End), item.Description)));
        AppendSection(html, "Skills", document.Skills
            .Where(item => HasText(item.Name) || HasText(item.Description))
            .Select(SkillEntry), "skills");
        AppendSection(html, "Certifications", document.Certificates
            .Where(item => HasText(item.Name) || HasText(item.Organization) || HasText(item.Description))
            .Select(item => Entry(HasText(item.Name) ? item.Name : item.Organization,
                Join(HasText(item.Name) ? item.Organization : null,
                    item.Date == default ? null : Month(item.Date)), item.Description)));

        return html.AppendLine("</main>").AppendLine("</body>").AppendLine("</html>").ToString();
    }

    private static string ExperienceEntry(ExperienceRenderFields item)
    {
        var bullets = new StringBuilder();
        AppendList(bullets, "experience-bullets", item.Bullets.Select(bullet => $"<li>{Encode(bullet)}</li>"));
        return $"<article>{TextElement("h3", item.Title)}" +
            $"{TextElement("p", Join(item.Organization, DateRange(item.Start, item.End)), "details")}{bullets}</article>";
    }

    private static string EducationEntry(Education item)
    {
        var credential = HasText(item.Credential) && HasText(item.FieldOfStudy)
            ? $"{item.Credential} in {item.FieldOfStudy}"
            : HasText(item.Credential) ? item.Credential : item.FieldOfStudy;
        var gpa = item.Gpa?.ToString("0.##", CultureInfo.InvariantCulture);
        var courses = new StringBuilder();
        AppendList(courses, "courses", item.Courses
            .Where(course => HasText(course.Name))
            .OrderBy(course => course.Id)
            .Select(course => $"<li>{Encode(course.Name!)}{Description(course.Description)}</li>"));

        var heading = HasText(item.Institution) ? item.Institution : credential;
        var details = Join(HasText(item.Institution) ? credential : null, DateRange(item.Start, item.End),
            gpa is null ? null : $"GPA: {gpa}");
        return $"<article>{TextElement("h3", heading)}{TextElement("p", details, "details")}" +
            $"{Description(item.Description)}{courses}</article>";
    }

    private static string SkillEntry(Skill item)
    {
        var years = item.Years is int count && count > 0
            ? $"{count.ToString(CultureInfo.InvariantCulture)} {(count == 1 ? "year" : "years")}"
            : null;
        return $"<li>{TextElement("h3", item.Name)}" +
            $"{TextElement("p", Join(item.Category?.ToString(), item.Proficiency, years), "details")}" +
            $"{Description(item.Description)}</li>";
    }

    private static string Entry(string? title, string? details, string? description = null) =>
        $"<article>{TextElement("h3", title)}{TextElement("p", details, "details")}{Description(description)}</article>";

    private static string Description(string? value) => TextElement("p", value, "description");

    private static string TextElement(string tag, string? value, string? cssClass = null) =>
        HasText(value) ? $"<{tag}{(cssClass is null ? "" : $" class=\"{cssClass}\"")}>{Encode(value!)}</{tag}>" : "";

    private static void AppendSection(StringBuilder html, string heading, IEnumerable<string> entries, string? listClass = null)
    {
        var items = entries.Where(HasText).ToArray();
        if (items.Length == 0)
        {
            return;
        }

        html.AppendLine("<section>").AppendLine($"<h2>{heading}</h2>");
        if (listClass is null)
        {
            foreach (var item in items)
            {
                html.AppendLine(item);
            }
        }
        else
        {
            AppendList(html, listClass, items);
        }
        html.AppendLine("</section>");
    }

    private static void AppendList(StringBuilder html, string cssClass, IEnumerable<string> entries)
    {
        using var items = entries.GetEnumerator();
        if (!items.MoveNext())
        {
            return;
        }

        html.AppendLine($"<ul class=\"{cssClass}\" role=\"list\">");
        do
        {
            html.AppendLine(items.Current);
        } while (items.MoveNext());
        html.AppendLine("</ul>");
    }

    private static string? DateRange(DateOnly? start, DateOnly? end) =>
        start is { } from ? $"{Month(from)} – {(end is { } to ? Month(to) : "Present")}"
            : end is { } until ? Month(until) : null;

    private static string Month(DateOnly date) => date.ToString("MMM yyyy", CultureInfo.InvariantCulture);
    private static string Join(params string?[] values) => string.Join(" · ", values.Where(HasText));
    private static bool HasText(string? value) => !string.IsNullOrWhiteSpace(value);
    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}
