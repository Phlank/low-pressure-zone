using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LowPressureZone.Data.Migrations;

/// <inheritdoc />
public partial class _20261230024421_AddStreamerBackgrounds : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "StreamerBackgrounds",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                StreamerId = table.Column<int>(type: "integer", nullable: false),
                ApprovedS3Key = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                ApprovedContentType = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                PendingS3Key = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                PendingContentType = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_StreamerBackgrounds", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_StreamerBackgrounds_StreamerId",
            table: "StreamerBackgrounds",
            column: "StreamerId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "StreamerBackgrounds");
    }
}
