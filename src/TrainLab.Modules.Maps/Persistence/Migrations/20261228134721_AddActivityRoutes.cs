using System;

using Microsoft.EntityFrameworkCore.Migrations;

using NetTopologySuite.Geometries;

#nullable disable

namespace TrainLab.Modules.Maps.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddActivityRoutes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "maps");

            migrationBuilder.CreateTable(
                name: "activity_routes",
                schema: "maps",
                columns: table => new
                {
                    activity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sport = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    path = table.Column<LineString>(type: "geometry(LineString,4326)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_activity_routes", x => x.activity_id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_activity_routes_path",
                schema: "maps",
                table: "activity_routes",
                column: "path")
                .Annotation("Npgsql:IndexMethod", "gist");

            migrationBuilder.CreateIndex(
                name: "ix_activity_routes_user_id",
                schema: "maps",
                table: "activity_routes",
                column: "user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "activity_routes",
                schema: "maps");
        }
    }
}