using Microsoft.EntityFrameworkCore;
using Resume.Data;
using Resume.DTOs;
using Resume.Models.ResumeModels;

namespace Resume.Services;

public sealed class ExperienceService(AppDbContext db)
{
    public async Task<IReadOnlyCollection<ExperienceResponse>> GetAllAsync(string userId, CancellationToken ct) =>
        await Responses(Owned(userId).OrderBy(x => x.Id)).ToListAsync(ct);

    public Task<ExperienceResponse?> GetByIdAsync(int id, string userId, CancellationToken ct) =>
        Responses(Owned(userId).Where(x => x.Id == id)).SingleOrDefaultAsync(ct);

    public async Task<ExperienceResponse> CreateAsync(ExperienceRequest request, string userId, CancellationToken ct)
    {
        var entry = new Experience { UserId = userId };
        Apply(request, entry);
        db.Experiences.Add(entry);
        await db.SaveChangesAsync(ct);
        return new(entry.Id, entry.Title, entry.Organization, entry.Description, entry.Start, entry.End, false);
    }

    public async Task<ExperienceResponse?> UpdateAsync(int id, ExperienceRequest request, string userId, CancellationToken ct)
    {
        var entry = await db.Experiences.SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId, ct);
        if (entry is null) return null;
        Apply(request, entry);
        await db.SaveChangesAsync(ct);
        return await GetByIdAsync(id, userId, ct);
    }

    public async Task<bool> DeleteAsync(int id, string userId, CancellationToken ct)
    {
        var entry = await db.Experiences.SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId, ct);
        if (entry is null) return false;
        db.Experiences.Remove(entry);
        await db.SaveChangesAsync(ct);
        return true;
    }

    private static void Apply(ExperienceRequest request, Experience entry)
    {
        entry.Title = request.Title.Trim();
        entry.Organization = request.Organization.Trim();
        entry.Description = request.Description;
        entry.Start = request.Start;
        entry.End = request.End;
    }

    private IQueryable<Experience> Owned(string userId) =>
        db.Experiences.AsNoTracking().Where(x => x.UserId == userId);

    private static IQueryable<ExperienceResponse> Responses(IQueryable<Experience> experiences) =>
        experiences
            .Select(x => new ExperienceResponse(x.Id, x.Title, x.Organization, x.Description, x.Start, x.End,
                x.Renders.Any(r => r.Slot == ExperienceRender.PrimarySlot && r.ApprovedJson != null)));
}
