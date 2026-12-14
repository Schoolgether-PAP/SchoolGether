using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolGether.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CourseworkAssessment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "assessment_scale_json",
                table: "coursework_task",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "assessment_label",
                table: "coursework_submission",
                type: "varchar(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "assessment_number",
                table: "coursework_submission",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "assessment_scale_json",
                table: "coursework_task");

            migrationBuilder.DropColumn(
                name: "assessment_label",
                table: "coursework_submission");

            migrationBuilder.DropColumn(
                name: "assessment_number",
                table: "coursework_submission");
        }
    }
}
