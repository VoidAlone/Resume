using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Resume.Models.ResumeModels;

namespace Resume.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<User>(options)
{
	public DbSet<ResumeProfile> Profiles => Set<ResumeProfile>();
	public DbSet<Contact> Contacts => Set<Contact>();
	public DbSet<Social> Socials => Set<Social>();
	public DbSet<Education> Education => Set<Education>();
	public DbSet<Course> Courses => Set<Course>();
	public DbSet<Experience> Experiences => Set<Experience>();
	public DbSet<Project> Projects => Set<Project>();
	public DbSet<Skill> Skills => Set<Skill>();
	public DbSet<Certificate> Certificates => Set<Certificate>();
	public DbSet<WorkNote> WorkNotes => Set<WorkNote>();

	protected override void OnModelCreating(ModelBuilder builder)
	{
		base.OnModelCreating(builder);

		builder.Entity<ExperienceRender>()
			.ToTable("ExperienceRenders")
			.HasIndex(render => new { render.ExperienceId, render.Slot })
			.IsUnique();

		builder.Entity<Experience>()
			.HasMany(experience => experience.Renders)
			.WithOne()
			.HasForeignKey(render => render.ExperienceId)
			.OnDelete(DeleteBehavior.Cascade);

		builder.Entity<WorkNote>()
			.HasOne<User>()
			.WithMany()
			.HasForeignKey(note => note.UserId)
			.OnDelete(DeleteBehavior.Cascade);

		builder.Entity<WorkNoteBulletDraft>()
			.ToTable("WorkNoteBulletDrafts")
			.HasKey(draft => draft.WorkNoteId);

		builder.Entity<WorkNote>()
			.HasOne(note => note.BulletDraft)
			.WithOne()
			.HasForeignKey<WorkNoteBulletDraft>(draft => draft.WorkNoteId)
			.OnDelete(DeleteBehavior.Cascade);

		builder.Entity<Education>()
			.HasMany(education => education.Courses)
			.WithOne()
			.HasForeignKey(course => new { course.EducationId, course.UserId })
			.HasPrincipalKey(education => new { education.Id, education.UserId })
			.OnDelete(DeleteBehavior.Cascade);
	}
}
