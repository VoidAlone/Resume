using System.ComponentModel.DataAnnotations;

namespace Resume.DTOs;

// POST and PUT share the same editable fields. PUT replaces all of them.
public sealed class ExperienceRequest : IValidatableObject
{
    [Required, StringLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string Organization { get; set; } = string.Empty;

    [StringLength(10000)]
    public string? Description { get; set; }
    public DateOnly? Start { get; set; }
    public DateOnly? End { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Start.HasValue && End.HasValue && End < Start)
            yield return new ValidationResult("End must be on or after Start.", [nameof(End)]);
    }
}

public sealed record ExperienceResponse(
    int Id, string? Title, string? Organization, string? Description,
    DateOnly? Start, DateOnly? End, bool HasApprovedRender);
