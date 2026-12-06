using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace SchoolGether.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ChatAndCoursework : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "conversation",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    institution_id = table.Column<int>(type: "int", nullable: false),
                    first_user_id = table.Column<int>(type: "int", nullable: false),
                    second_user_id = table.Column<int>(type: "int", nullable: false),
                    created_by = table.Column<int>(type: "int", nullable: false),
                    client_id = table.Column<Guid>(type: "char(36)", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_conversation", x => x.id);
                    table.UniqueConstraint("AK_conversation_institution_id_id", x => new { x.institution_id, x.id });
                    table.ForeignKey(
                        name: "FK_conversation_institution_institution_id",
                        column: x => x.institution_id,
                        principalTable: "institution",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "coursework_task",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    client_id = table.Column<Guid>(type: "char(36)", nullable: false),
                    institution_id = table.Column<int>(type: "int", nullable: false),
                    teacher_id = table.Column<int>(type: "int", nullable: false),
                    course_id = table.Column<int>(type: "int", nullable: false),
                    class_id = table.Column<int>(type: "int", nullable: false),
                    unit_id = table.Column<int>(type: "int", nullable: false),
                    academic_year = table.Column<string>(type: "varchar(9)", maxLength: 9, nullable: false),
                    title = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    instructions = table.Column<string>(type: "text", maxLength: 8000, nullable: false),
                    due_at_utc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    create_hash = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                    is_published = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    is_archived = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    row_version = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    updated_at = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_coursework_task", x => x.id);
                    table.UniqueConstraint("AK_coursework_task_institution_id_id", x => new { x.institution_id, x.id });
                    table.ForeignKey(
                        name: "FK_coursework_task_institution_institution_id",
                        column: x => x.institution_id,
                        principalTable: "institution",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "conversation_message",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    institution_id = table.Column<int>(type: "int", nullable: false),
                    conversation_id = table.Column<int>(type: "int", nullable: false),
                    author_id = table.Column<int>(type: "int", nullable: false),
                    client_id = table.Column<Guid>(type: "char(36)", nullable: false),
                    text = table.Column<string>(type: "text", maxLength: 8000, nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_conversation_message", x => x.id);
                    table.ForeignKey(
                        name: "FK_conversation_message_conversation_institution_id_conversatio~",
                        columns: x => new { x.institution_id, x.conversation_id },
                        principalTable: "conversation",
                        principalColumns: new[] { "institution_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_conversation_message_institution_institution_id",
                        column: x => x.institution_id,
                        principalTable: "institution",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "conversation_open_receipt",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    institution_id = table.Column<int>(type: "int", nullable: false),
                    actor_id = table.Column<int>(type: "int", nullable: false),
                    recipient_id = table.Column<int>(type: "int", nullable: false),
                    client_id = table.Column<Guid>(type: "char(36)", nullable: false),
                    conversation_id = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_conversation_open_receipt", x => x.id);
                    table.ForeignKey(
                        name: "FK_conversation_open_receipt_conversation_institution_id_conver~",
                        columns: x => new { x.institution_id, x.conversation_id },
                        principalTable: "conversation",
                        principalColumns: new[] { "institution_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "coursework_submission",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    institution_id = table.Column<int>(type: "int", nullable: false),
                    task_id = table.Column<int>(type: "int", nullable: false),
                    student_id = table.Column<int>(type: "int", nullable: false),
                    text = table.Column<string>(type: "text", maxLength: 8000, nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    updated_at = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    submitted_at = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    submit_client_id = table.Column<Guid>(type: "char(36)", nullable: true),
                    is_late = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    feedback = table.Column<string>(type: "text", maxLength: 8000, nullable: true),
                    row_version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_coursework_submission", x => x.id);
                    table.ForeignKey(
                        name: "FK_coursework_submission_coursework_task_institution_id_task_id",
                        columns: x => new { x.institution_id, x.task_id },
                        principalTable: "coursework_task",
                        principalColumns: new[] { "institution_id", "id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_coursework_submission_institution_institution_id",
                        column: x => x.institution_id,
                        principalTable: "institution",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_conversation_institution_id_created_by_client_id",
                table: "conversation",
                columns: new[] { "institution_id", "created_by", "client_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_conversation_institution_id_first_user_id_second_user_id",
                table: "conversation",
                columns: new[] { "institution_id", "first_user_id", "second_user_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_conversation_message_institution_id_author_id_client_id",
                table: "conversation_message",
                columns: new[] { "institution_id", "author_id", "client_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_conversation_message_institution_id_conversation_id_id",
                table: "conversation_message",
                columns: new[] { "institution_id", "conversation_id", "id" });

            migrationBuilder.CreateIndex(
                name: "IX_conversation_open_receipt_institution_id_actor_id_client_id",
                table: "conversation_open_receipt",
                columns: new[] { "institution_id", "actor_id", "client_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_conversation_open_receipt_institution_id_conversation_id",
                table: "conversation_open_receipt",
                columns: new[] { "institution_id", "conversation_id" });

            migrationBuilder.CreateIndex(
                name: "IX_coursework_submission_institution_id_task_id_student_id",
                table: "coursework_submission",
                columns: new[] { "institution_id", "task_id", "student_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_coursework_task_institution_id_academic_year_course_id_class~",
                table: "coursework_task",
                columns: new[] { "institution_id", "academic_year", "course_id", "class_id", "unit_id" });

            migrationBuilder.CreateIndex(
                name: "IX_coursework_task_institution_id_teacher_id_client_id",
                table: "coursework_task",
                columns: new[] { "institution_id", "teacher_id", "client_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "conversation_message");

            migrationBuilder.DropTable(
                name: "conversation_open_receipt");

            migrationBuilder.DropTable(
                name: "coursework_submission");

            migrationBuilder.DropTable(
                name: "conversation");

            migrationBuilder.DropTable(
                name: "coursework_task");
        }
    }
}
