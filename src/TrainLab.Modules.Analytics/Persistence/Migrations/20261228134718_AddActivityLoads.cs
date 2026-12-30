using System;

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TrainLab.Modules.Analytics.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddActivityLoads : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "analytics");

            migrationBuilder.CreateTable(
                name: "activity_loads",
                schema: "analytics",
                columns: table => new
                {
                    activity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sport = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    date = table.Column<DateOnly>(type: "date", nullable: false),
                    moving_seconds = table.Column<double>(type: "double precision", nullable: false),
                    load = table.Column<double>(type: "double precision", nullable: true),
                    load_method = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    intensity_factor = table.Column<double>(type: "double precision", nullable: true),
                    decoupling_percent = table.Column<double>(type: "double precision", nullable: true),
                    zone_names = table.Column<string[]>(type: "text[]", nullable: false),
                    zone_seconds = table.Column<int[]>(type: "integer[]", nullable: false),
                    calculated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_activity_loads", x => x.activity_id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_activity_loads_user_id_date",
                schema: "analytics",
                table: "activity_loads",
                columns: new[] { "user_id", "date" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "activity_loads",
                schema: "analytics");
        }
    }
}