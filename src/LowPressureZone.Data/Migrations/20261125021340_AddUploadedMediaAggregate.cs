using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LowPressureZone.Data.Migrations;

/// <inheritdoc />
public partial class _20261125021340_AddUploadedMediaAggregate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Prerecord_AzuraCastMediaId",
            table: "HourlySlots");

        migrationBuilder.DropColumn(
            name: "Prerecord_IsPrerecorded",
            table: "HourlySlots");

        migrationBuilder.DropColumn(
            name: "Prerecord_UploadedFileName",
            table: "HourlySlots");

        migrationBuilder.DropColumn(
            name: "ArchivedFilePath",
            table: "Broadcasts");

        migrationBuilder.AddColumn<Guid>(
            name: "PrerecordedMixId",
            table: "HourlySlots",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "UploadedMediaId",
            table: "Broadcasts",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "UploadedMedia",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UploadedFileName = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                FileName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                FilePath = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                AzuraCastMediaId = table.Column<int>(type: "integer", nullable: true),
                AzuraCastPlaylistId = table.Column<int>(type: "integer", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UploadedMedia", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "PrerecordedMix",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UploadedMediaId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PrerecordedMix", x => x.Id);
                table.ForeignKey(
                    name: "FK_PrerecordedMix_UploadedMedia_UploadedMediaId",
                    column: x => x.UploadedMediaId,
                    principalTable: "UploadedMedia",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_HourlySlots_PrerecordedMixId",
            table: "HourlySlots",
            column: "PrerecordedMixId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Broadcasts_UploadedMediaId",
            table: "Broadcasts",
            column: "UploadedMediaId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_PrerecordedMix_UploadedMediaId",
            table: "PrerecordedMix",
            column: "UploadedMediaId");

        migrationBuilder.AddForeignKey(
            name: "FK_HourlySlots_PrerecordedMix_PrerecordedMixId",
            table: "HourlySlots",
            column: "PrerecordedMixId",
            principalTable: "PrerecordedMix",
            principalColumn: "Id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_HourlySlots_PrerecordedMix_PrerecordedMixId",
            table: "HourlySlots");

        migrationBuilder.DropTable(
            name: "PrerecordedMix");

        migrationBuilder.DropTable(
            name: "UploadedMedia");

        migrationBuilder.DropIndex(
            name: "IX_HourlySlots_PrerecordedMixId",
            table: "HourlySlots");

        migrationBuilder.DropIndex(
            name: "IX_Broadcasts_UploadedMediaId",
            table: "Broadcasts");

        migrationBuilder.DropColumn(
            name: "PrerecordedMixId",
            table: "HourlySlots");

        migrationBuilder.DropColumn(
            name: "UploadedMediaId",
            table: "Broadcasts");

        migrationBuilder.AddColumn<int>(
            name: "Prerecord_AzuraCastMediaId",
            table: "HourlySlots",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "Prerecord_IsPrerecorded",
            table: "HourlySlots",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<string>(
            name: "Prerecord_UploadedFileName",
            table: "HourlySlots",
            type: "character varying(2048)",
            maxLength: 2048,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ArchivedFilePath",
            table: "Broadcasts",
            type: "text",
            nullable: false,
            defaultValue: "");
    }
}
