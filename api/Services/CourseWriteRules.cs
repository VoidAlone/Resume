using Microsoft.EntityFrameworkCore;
using Resume.Data;
using Resume.Models.ResumeModels;

namespace Resume.Services;

internal sealed class CourseWriteRules(AppDbContext db) : IEntityWriteRules<Course>
{
    public async Task<IDictionary<string, string[]>> ValidateAsync(
        Course entity, string userId, CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();
        var ownsEducation = await db.Education.AnyAsync(
            education => education.Id == entity.EducationId && education.UserId == userId,
            cancellationToken);
        if (!ownsEducation)
            errors[nameof(Course.EducationId)] = ["Select one of your education entries."];
        return errors;
    }
}
