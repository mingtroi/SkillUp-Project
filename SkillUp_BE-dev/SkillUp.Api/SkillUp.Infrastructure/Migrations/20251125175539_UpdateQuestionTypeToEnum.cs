using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SkillUp.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateQuestionTypeToEnum : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Clean up existing quiz data before changing column type
            migrationBuilder.Sql("DELETE FROM QuizAttemptAnswers");
            migrationBuilder.Sql("DELETE FROM AnswerOptions");
            migrationBuilder.Sql("DELETE FROM Questions");

            // Now safe to alter column from nvarchar(50) to int
            migrationBuilder.AlterColumn<int>(
                name: "QuestionType",
                table: "Questions",
                type: "int",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "QuestionType",
                table: "Questions",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");
        }
    }
}
