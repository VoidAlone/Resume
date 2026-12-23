using Microsoft.EntityFrameworkCore;
using Resume.Data;
using Resume.Models.ResumeModels;

namespace Resume.Services;

internal sealed record ExperienceRenderReview(ExperienceRenderFields? Draft, ExperienceRenderFields? Approved)
{
    public static ExperienceRenderReview From(ExperienceRender? render) =>
        new(render?.ReadDraft(), render?.ReadApproved());
}

internal sealed class ExperienceRenderService(AppDbContext db)
{
    public async Task<ExperienceRenderReview?> GetAsync(int id, string userId, CancellationToken ct)
    {
        var experience = await OwnedWithRender(id, userId).AsNoTracking().SingleOrDefaultAsync(ct);
        return experience is null ? null : ExperienceRenderReview.From(experience.Renders.SingleOrDefault());
    }

    public async Task<ExperienceRenderReview?> SaveAsync(
        int id, string userId, ExperienceRenderFields draft, bool approve, CancellationToken ct)
    {
        var experience = await OwnedWithRender(id, userId).SingleOrDefaultAsync(ct);
        if (experience is null)
            return null;

        var render = experience.Renders.SingleOrDefault();
        if (render is null)
        {
            render = new ExperienceRender { ExperienceId = id, Slot = ExperienceRender.PrimarySlot };
            experience.Renders.Add(render);
        }
        render.Save(draft, approve);
        await db.SaveChangesAsync(ct);
        return ExperienceRenderReview.From(render);
    }

    private IQueryable<Experience> OwnedWithRender(int id, string userId) =>
        db.Experiences.Where(x => x.Id == id && x.UserId == userId)
            .Include(x => x.Renders.Where(r => r.Slot == ExperienceRender.PrimarySlot));
}
