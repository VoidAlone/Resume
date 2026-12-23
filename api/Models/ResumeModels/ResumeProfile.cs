using System.ComponentModel.DataAnnotations;

namespace Resume.Models.ResumeModels;

// Reusable targeting context, not a generated resume or a separate inventory.
public class ResumeProfile : UserOwnedEntity
{
    [Required, StringLength(200)]
    public string Name { get; set; } = null!;

    [Required(AllowEmptyStrings = true), StringLength(10000)]
    public string Summary { get; set; } = string.Empty;

    [StringLength(10000)]
    public string? TargetCriteria { get; set; }
}
