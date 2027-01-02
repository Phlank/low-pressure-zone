using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LowPressureZone.Data.Migrations;

/// <inheritdoc />
public partial class _20261230212843_AddApprovals : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Approvals",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Type = table.Column<int>(type: "integer", nullable: false),
                SubjectId = table.Column<Guid>(type: "uuid", nullable: false),
                Status = table.Column<int>(type: "integer", nullable: false),
                SubmittedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                SubmittedById = table.Column<Guid>(type: "uuid", nullable: true),
                SubjectName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                ResolvedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                ResolvedById = table.Column<Guid>(type: "uuid", nullable: true),
                ResolvedByName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Approvals", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Approvals_Type_SubjectId",
            table: "Approvals",
            columns: new[] { "Type", "SubjectId" },
            unique: true,
            filter: "\"Status\" = 0");

        migrationBuilder.Sql("""
            INSERT INTO "Approvals" ("Id", "Type", "SubjectId", "Status")
            SELECT "Id", 0, "Id", 0
            FROM "StreamerBackgrounds"
            WHERE "PendingS3Key" IS NOT NULL;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Approvals");
    }
}
