using Microsoft.EntityFrameworkCore;
using Resume.Data;
using Resume.DTOs;
using Resume.Models.ResumeModels;

namespace Resume.Services;

public sealed class ExperienceService(AppDbContext db)
{
    public async Task<IReadOnlyCollection<ExperienceResponse>> GetAllAsync(string userId, CancellationToken ct)
    {
        var entries = await db.Experiences.AsNoTracking()
            .Where(x => x.UserId == userId).OrderBy(x => x.Id).ToListAsync(ct);
        return entries.Select(ToResponse).ToArray();
    }

    public async Task<ExperienceResponse?> GetByIdAsync(int id, string userId, CancellationToken ct)
    {
        var entry = await db.Experiences.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId, ct);
        return entry is null ? null : ToResponse(entry);
    }

    public async Task<ExperienceResponse> CreateAsync(ExperienceRequest request, string userId, CancellationToken ct)
    {
        var entry = new Experience { UserId = userId };
        Apply(request, entry);
        db.Experiences.Add(entry);
        await db.SaveChangesAsync(ct);
        return ToResponse(entry);
    }

    public async Task<ExperienceResponse?> UpdateAsync(int id, ExperienceRequest request, string userId, CancellationToken ct)
    {
        var entry = await db.Experiences.SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId, ct);
        if (entry is null) return null;
        Apply(request, entry);
        await db.SaveChangesAsync(ct);
        return ToResponse(entry);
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

    private static ExperienceResponse ToResponse(Experience entry) =>
        new(entry.Id, entry.Title, entry.Organization, entry.Description, entry.Start, entry.End);
}
