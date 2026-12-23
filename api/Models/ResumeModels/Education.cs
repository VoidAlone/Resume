using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Resume.Models.ResumeModels;

public class Education : UserOwnedEntity, IValidatableObject
{
    [StringLength(200)]
    public string? Institution { get; set; }

    [StringLength(200)]
    public string? Credential { get; set; }

    [StringLength(200)]
    public string? FieldOfStudy { get; set; }

    [StringLength(10000)]
    public string? Description { get; set; }

    public float? Gpa { get; set; }
    public DateOnly? Start { get; set; }
    public DateOnly? End { get; set; }

    // Use the Courses API to edit the relationship, not a nested Education payload.
    [JsonIgnore]
    public ICollection<Course> Courses { get; } = new List<Course>();

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        // Existing rows may be incomplete; new writes must identify the institution.
        if (string.IsNullOrWhiteSpace(Institution))
            yield return new ValidationResult("Institution is required.", [nameof(Institution)]);
        if (Gpa is float gpa && (!float.IsFinite(gpa) || gpa < 0))
            yield return new ValidationResult("GPA must be a finite, non-negative number.", [nameof(Gpa)]);
        if (Start.HasValue && End.HasValue && End < Start)
            yield return new ValidationResult("End must be on or after Start.", [nameof(End)]);
    }
}

