using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SkillUp.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RemoveDurationFromLearningPath : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Xóa cột Duration - Duration giờ tính động từ courses
            migrationBuilder.DropColumn(
                name: "Duration",
                table: "LearningPaths");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Rollback: Thêm lại cột Duration nếu cần
            migrationBuilder.AddColumn<int>(
                name: "Duration",
                table: "LearningPaths",
                type: "int",
                nullable: true);
        }
    }
}
