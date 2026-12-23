using Microsoft.EntityFrameworkCore;
using Resume.Data;
using Resume.Models.ResumeModels;

namespace Resume.Services;

internal sealed record WorkNoteBullets(string[] Draft, string[] Approved)
{
    public static WorkNoteBullets From(WorkNoteBulletDraft? draft) =>
        draft is null ? new([], []) : new(draft.Draft, draft.Approved);
}

internal sealed class WorkNoteBulletService(AppDbContext db)
{
    public async Task<WorkNoteBullets?> GetAsync(int id, string userId, CancellationToken ct)
    {
        var note = await Owned(id, userId).AsNoTracking()
            .Select(x => new { x.BulletDraft }).SingleOrDefaultAsync(ct);
        return note is null ? null : WorkNoteBullets.From(note.BulletDraft);
    }

    public async Task<WorkNoteBullets?> SaveAsync(
        int id, string userId, string[] bullets, bool approve, CancellationToken ct)
    {
        var note = await Owned(id, userId).Include(x => x.BulletDraft).SingleOrDefaultAsync(ct);
        if (note is null)
            return null;

        var draft = note.BulletDraft ??= new WorkNoteBulletDraft { WorkNoteId = id };
        draft.Draft = bullets;
        if (approve)
            draft.Approved = [.. bullets];

        await db.SaveChangesAsync(ct);
        return WorkNoteBullets.From(draft);
    }

    public async Task<WorkNoteBullets?> RemoveApprovalAsync(int id, string userId, CancellationToken ct)
    {
        var note = await Owned(id, userId).Include(x => x.BulletDraft).SingleOrDefaultAsync(ct);
        if (note is null)
            return null;

        if (note.BulletDraft is { Approved.Length: > 0 } draft)
        {
            draft.Approved = [];
            await db.SaveChangesAsync(ct);
        }

        return WorkNoteBullets.From(note.BulletDraft);
    }

    private IQueryable<WorkNote> Owned(int id, string userId) =>
        db.WorkNotes.Where(note => note.Id == id && note.UserId == userId);
}
