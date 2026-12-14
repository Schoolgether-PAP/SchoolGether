using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolGether.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LearningMaterialFiles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "file_client_id",
                table: "learning_material",
                type: "char(36)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "file_content_type",
                table: "learning_material",
                type: "varchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "file_hash",
                table: "learning_material",
                type: "varchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "file_key",
                table: "learning_material",
                type: "varchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "file_name",
                table: "learning_material",
                type: "varchar(180)",
                maxLength: 180,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "file_size",
                table: "learning_material",
                type: "bigint",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "file_client_id",
                table: "learning_material");

            migrationBuilder.DropColumn(
                name: "file_content_type",
                table: "learning_material");

            migrationBuilder.DropColumn(
                name: "file_hash",
                table: "learning_material");

            migrationBuilder.DropColumn(
                name: "file_key",
                table: "learning_material");

            migrationBuilder.DropColumn(
                name: "file_name",
                table: "learning_material");

            migrationBuilder.DropColumn(
                name: "file_size",
                table: "learning_material");
        }
    }
}
