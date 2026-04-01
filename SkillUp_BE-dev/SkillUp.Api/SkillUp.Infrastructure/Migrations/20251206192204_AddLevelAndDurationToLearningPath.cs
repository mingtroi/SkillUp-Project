using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SkillUp.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddLevelAndDurationToLearningPath : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Duration",
                table: "LearningPaths",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Level",
                table: "LearningPaths",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LevelId",
                table: "LearningPaths",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_LearningPaths_LevelId",
                table: "LearningPaths",
                column: "LevelId");

            migrationBuilder.AddForeignKey(
                name: "FK_LearningPaths_UserLevelLookups_LevelId",
                table: "LearningPaths",
                column: "LevelId",
                principalTable: "UserLevelLookups",
                principalColumn: "LevelId",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_LearningPaths_UserLevelLookups_LevelId",
                table: "LearningPaths");

            migrationBuilder.DropIndex(
                name: "IX_LearningPaths_LevelId",
                table: "LearningPaths");

            migrationBuilder.DropColumn(
                name: "Duration",
                table: "LearningPaths");

            migrationBuilder.DropColumn(
                name: "Level",
                table: "LearningPaths");

            migrationBuilder.DropColumn(
                name: "LevelId",
                table: "LearningPaths");
        }
    }
}
