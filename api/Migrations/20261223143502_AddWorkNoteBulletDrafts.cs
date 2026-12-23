using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Resume.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkNoteBulletDrafts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WorkNoteBulletDrafts",
                columns: table => new
                {
                    WorkNoteId = table.Column<int>(type: "INTEGER", nullable: false),
                    Draft = table.Column<string>(type: "TEXT", nullable: false),
                    Approved = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkNoteBulletDrafts", x => x.WorkNoteId);
                    table.ForeignKey(
                        name: "FK_WorkNoteBulletDrafts_WorkNotes_WorkNoteId",
                        column: x => x.WorkNoteId,
                        principalTable: "WorkNotes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WorkNoteBulletDrafts");
        }
    }
}
