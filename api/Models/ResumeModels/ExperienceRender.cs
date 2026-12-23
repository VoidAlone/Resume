using System.Text.Json;

namespace Resume.Models.ResumeModels;

internal sealed class ExperienceRender
{
    // This pass edits only the primary render; other slots can hold variants later.
    public const int PrimarySlot = 0;

    public int Id { get; set; }
    public int ExperienceId { get; set; }
    public int Slot { get; set; }
    public string DraftJson { get; private set; } = null!;
    public string? ApprovedJson { get; private set; }

    public ExperienceRenderFields ReadDraft() => Read(DraftJson);
    public ExperienceRenderFields? ReadApproved() => ApprovedJson is { } json ? Read(json) : null;

    public void Save(ExperienceRenderFields draft, bool approve)
    {
        DraftJson = JsonSerializer.Serialize(draft);
        if (approve)
            ApprovedJson = DraftJson;
    }

    private static ExperienceRenderFields Read(string json) => JsonSerializer.Deserialize<ExperienceRenderFields>(json)!;
}

internal sealed record ExperienceRenderFields(
    string Title, string Organization, DateOnly? Start, DateOnly? End, string[] Bullets);
