using System.ComponentModel.DataAnnotations;

namespace Resume.Models.ResumeModels;

// Source material, not a structured or resume-ready experience entry.
public sealed class WorkNote : UserOwnedEntity
{
    public const int MaxTitleLength = 200;
    public const int MaxTextLength = 20_000;

    [MaxLength(MaxTitleLength)]
    public string? Title { get; set; }

    [MaxLength(MaxTextLength)]
    public string Text { get; set; } = string.Empty;

    internal WorkNoteBulletDraft? BulletDraft { get; set; }
}
