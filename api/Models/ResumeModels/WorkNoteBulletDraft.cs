namespace Resume.Models.ResumeModels;

internal sealed class WorkNoteBulletDraft
{
    public int WorkNoteId { get; set; }
    public string[] Draft { get; set; } = [];

    // Editing the draft must not change an export until the user approves it.
    public string[] Approved { get; set; } = [];
}
