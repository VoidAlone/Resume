using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Resume.Migrations
{
    /// <inheritdoc />
    public partial class RefineResumeProfilesAndEducation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // SQLite rebuilds these tables with FK checks disabled. Refuse to
            // carry a legacy invalid link across rather than deleting any rows.
            migrationBuilder.Sql("""
                CREATE TEMP TABLE "_CourseOwnershipCheck" (
                    "InvalidCount" INTEGER NOT NULL
                    CONSTRAINT "Existing courses must reference education owned by the same user"
                    CHECK ("InvalidCount" = 0)
                );
                INSERT INTO "_CourseOwnershipCheck"
                SELECT COUNT(*) FROM "Courses" AS c
                WHERE NOT EXISTS (
                    SELECT 1 FROM "Education" AS e
                    WHERE e."Id" = c."EducationId" AND e."UserId" = c."UserId"
                );
                DROP TABLE "_CourseOwnershipCheck";
                """);

            // EF copies Courses before swapping in the rebuilt Education table.
            // The old parent table must already satisfy the new FK during the
            // copy; SQLite drops this index along with that old table.
            migrationBuilder.CreateIndex(
                name: "IX_Education_Migration_CourseOwnership",
                table: "Education",
                columns: new[] { "Id", "UserId" },
                unique: true);

            migrationBuilder.DropForeignKey(
                name: "FK_Courses_Education_EducationId",
                table: "Courses");

            migrationBuilder.DropIndex(
                name: "IX_Courses_EducationId",
                table: "Courses");

            migrationBuilder.RenameColumn(
                name: "Desc",
                table: "Profiles",
                newName: "Summary");

            migrationBuilder.RenameColumn(
                name: "Organization",
                table: "Education",
                newName: "Institution");

            migrationBuilder.AddColumn<string>(
                name: "TargetCriteria",
                table: "Profiles",
                type: "TEXT",
                maxLength: 10000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Credential",
                table: "Education",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Education",
                type: "TEXT",
                maxLength: 10000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FieldOfStudy",
                table: "Education",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Education_Id_UserId",
                table: "Education",
                columns: new[] { "Id", "UserId" });

            migrationBuilder.CreateIndex(
                name: "IX_Courses_EducationId_UserId",
                table: "Courses",
                columns: new[] { "EducationId", "UserId" });

            migrationBuilder.AddForeignKey(
                name: "FK_Courses_Education_EducationId_UserId",
                table: "Courses",
                columns: new[] { "EducationId", "UserId" },
                principalTable: "Education",
                principalColumns: new[] { "Id", "UserId" },
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Courses_Education_EducationId_UserId",
                table: "Courses");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Education_Id_UserId",
                table: "Education");

            migrationBuilder.DropIndex(
                name: "IX_Courses_EducationId_UserId",
                table: "Courses");

            migrationBuilder.RenameColumn(
                name: "Summary",
                table: "Profiles",
                newName: "Desc");

            migrationBuilder.DropColumn(
                name: "TargetCriteria",
                table: "Profiles");

            migrationBuilder.DropColumn(
                name: "Credential",
                table: "Education");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "Education");

            migrationBuilder.DropColumn(
                name: "FieldOfStudy",
                table: "Education");

            migrationBuilder.RenameColumn(
                name: "Institution",
                table: "Education",
                newName: "Organization");

            migrationBuilder.CreateIndex(
                name: "IX_Courses_EducationId",
                table: "Courses",
                column: "EducationId");

            migrationBuilder.AddForeignKey(
                name: "FK_Courses_Education_EducationId",
                table: "Courses",
                column: "EducationId",
                principalTable: "Education",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
