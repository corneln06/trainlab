using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TrainLab.Modules.Activities.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddActivitySource : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<Guid>(
                name: "raw_file_id",
                schema: "activities",
                table: "activities",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<string>(
                name: "external_id",
                schema: "activities",
                table: "activities",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "source",
                schema: "activities",
                table: "activities",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "FitFile");

            migrationBuilder.CreateIndex(
                name: "ux_activities_user_source_external_id",
                schema: "activities",
                table: "activities",
                columns: new[] { "user_id", "source", "external_id" },
                unique: true,
                filter: "external_id IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_activities_user_source_external_id",
                schema: "activities",
                table: "activities");

            migrationBuilder.DropColumn(
                name: "external_id",
                schema: "activities",
                table: "activities");

            migrationBuilder.DropColumn(
                name: "source",
                schema: "activities",
                table: "activities");

            migrationBuilder.AlterColumn<Guid>(
                name: "raw_file_id",
                schema: "activities",
                table: "activities",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);
        }
    }
}
