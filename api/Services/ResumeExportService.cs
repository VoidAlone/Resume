using Microsoft.EntityFrameworkCore;
using Resume.Data;
using Resume.Models.ResumeModels;

namespace Resume.Services;

internal sealed record ResumeDocument(
    Contact Contact,
    string? Summary,
    IReadOnlyList<string> ApprovedBullets,
    IReadOnlyList<ExperienceRenderFields> Experiences,
    IReadOnlyList<Education> Education,
    IReadOnlyList<Project> Projects,
    IReadOnlyList<Skill> Skills,
    IReadOnlyList<Certificate> Certificates);

internal sealed class ResumeExportService(AppDbContext db, WorkNoteBulletService bullets)
{
    public async Task<ResumeDocument?> LoadAsync(
        string userId, int contactId, int? profileId, int? workNoteId, CancellationToken ct)
    {
        var contact = await Owned<Contact>(userId).SingleOrDefaultAsync(x => x.Id == contactId, ct);
        if (contact is null)
            return null;

        string? summary = null;
        if (profileId is int id)
        {
            var profile = await Owned<ResumeProfile>(userId).SingleOrDefaultAsync(x => x.Id == id, ct);
            if (profile is null)
                return null;

            summary = profile.Summary;
        }

        string[] approved = [];
        if (workNoteId is int noteId)
        {
            var review = await bullets.GetAsync(noteId, userId, ct);
            if (review is null)
                return null;

            approved = review.Approved;
        }

        var approvedRenders = await Owned<Experience>(userId)
            .SelectMany(x => x.Renders)
            .Where(r => r.Slot == ExperienceRender.PrimarySlot && r.ApprovedJson != null)
            .OrderBy(r => r.ExperienceId).ToListAsync(ct);
        var experiences = approvedRenders.Select(r => r.ReadApproved()!)
            .OrderByDescending(r => r.Start).ToArray();
        var education = await Owned<Education>(userId)
            .Include(x => x.Courses)
            .OrderByDescending(x => x.Start).ThenBy(x => x.Id).ToListAsync(ct);
        var projects = await Owned<Project>(userId)
            .OrderByDescending(x => x.Start).ThenBy(x => x.Id).ToListAsync(ct);
        var skills = await Owned<Skill>(userId)
            .OrderBy(x => x.Name).ThenBy(x => x.Id).ToListAsync(ct);
        var certificates = await Owned<Certificate>(userId)
            .OrderByDescending(x => x.Date).ThenBy(x => x.Id).ToListAsync(ct);

        return new ResumeDocument(contact, summary, approved, experiences, education, projects, skills, certificates);
    }

    private IQueryable<T> Owned<T>(string userId) where T : UserOwnedEntity =>
        db.Set<T>().AsNoTracking().Where(x => x.UserId == userId);
}
