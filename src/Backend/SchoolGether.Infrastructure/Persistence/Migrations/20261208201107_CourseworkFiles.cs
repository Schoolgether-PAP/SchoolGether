using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolGether.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CourseworkFiles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "file_client_id",
                table: "coursework_task",
                type: "char(36)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "file_content_type",
                table: "coursework_task",
                type: "varchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "file_hash",
                table: "coursework_task",
                type: "varchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "file_key",
                table: "coursework_task",
                type: "varchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "file_name",
                table: "coursework_task",
                type: "varchar(180)",
                maxLength: 180,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "file_size",
                table: "coursework_task",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "file_client_id",
                table: "coursework_submission",
                type: "char(36)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "file_content_type",
                table: "coursework_submission",
                type: "varchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "file_hash",
                table: "coursework_submission",
                type: "varchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "file_key",
                table: "coursework_submission",
                type: "varchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "file_name",
                table: "coursework_submission",
                type: "varchar(180)",
                maxLength: 180,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "file_size",
                table: "coursework_submission",
                type: "bigint",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "file_client_id",
                table: "coursework_task");

            migrationBuilder.DropColumn(
                name: "file_content_type",
                table: "coursework_task");

            migrationBuilder.DropColumn(
                name: "file_hash",
                table: "coursework_task");

            migrationBuilder.DropColumn(
                name: "file_key",
                table: "coursework_task");

            migrationBuilder.DropColumn(
                name: "file_name",
                table: "coursework_task");

            migrationBuilder.DropColumn(
                name: "file_size",
                table: "coursework_task");

            migrationBuilder.DropColumn(
                name: "file_client_id",
                table: "coursework_submission");

            migrationBuilder.DropColumn(
                name: "file_content_type",
                table: "coursework_submission");

            migrationBuilder.DropColumn(
                name: "file_hash",
                table: "coursework_submission");

            migrationBuilder.DropColumn(
                name: "file_key",
                table: "coursework_submission");

            migrationBuilder.DropColumn(
                name: "file_name",
                table: "coursework_submission");

            migrationBuilder.DropColumn(
                name: "file_size",
                table: "coursework_submission");
        }
    }
}
