using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SkillUp.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAssignmentFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Chỉ thêm các field mới, không xóa Duration (đã bị xóa bởi migration trước)
            
            migrationBuilder.AddColumn<bool>(
                name: "HasActiveAssignment",
                table: "Users",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "EnrollmentType",
                table: "LearningPathEnrollments",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                defaultValue: "self-enrolled");
            
            // Update existing records to have default value
            migrationBuilder.Sql("UPDATE LearningPathEnrollments SET EnrollmentType = 'self-enrolled' WHERE EnrollmentType IS NULL");
            
            // Make column NOT NULL after setting default values
            migrationBuilder.AlterColumn<string>(
                name: "EnrollmentType",
                table: "LearningPathEnrollments",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "self-enrolled");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HasActiveAssignment",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "EnrollmentType",
                table: "LearningPathEnrollments");

            // Không thêm lại Duration vì nó đã bị xóa bởi migration trước
        }
    }
}
