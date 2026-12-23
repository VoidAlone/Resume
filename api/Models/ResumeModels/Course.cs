using System.ComponentModel.DataAnnotations;

namespace Resume.Models.ResumeModels;

public class Course : UserOwnedEntity, IValidatableObject
{
    [Range(1, int.MaxValue)]
    public int EducationId { get; set; }

    [StringLength(200)]
    public string? Name { get; set; }

    [StringLength(10000)]
    public string? Description { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Name))
            yield return new ValidationResult("Course name is required.", [nameof(Name)]);
    }
}
