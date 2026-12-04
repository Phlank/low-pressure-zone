using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LowPressureZone.Data.Migrations;

/// <inheritdoc />
public partial class _20261125195300_DropHardForeignKeyToUploadMediaFromPrerecordedMix : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_PrerecordedMix_UploadedMedia_UploadedMediaId",
            table: "PrerecordedMix");

        migrationBuilder.DropIndex(
            name: "IX_PrerecordedMix_UploadedMediaId",
            table: "PrerecordedMix");

        migrationBuilder.CreateIndex(
            name: "IX_PrerecordedMix_UploadedMediaId",
            table: "PrerecordedMix",
            column: "UploadedMediaId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_PrerecordedMix_UploadedMediaId",
            table: "PrerecordedMix");

        migrationBuilder.CreateIndex(
            name: "IX_PrerecordedMix_UploadedMediaId",
            table: "PrerecordedMix",
            column: "UploadedMediaId");

        migrationBuilder.AddForeignKey(
            name: "FK_PrerecordedMix_UploadedMedia_UploadedMediaId",
            table: "PrerecordedMix",
            column: "UploadedMediaId",
            principalTable: "UploadedMedia",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }
}
