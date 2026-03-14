using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FileService.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class init : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "file_metadata",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    project_id = table.Column<Guid>(type: "uuid", nullable: false),
                    file_name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    file_path = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    minio_object_name = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    file_type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    file_size = table.Column<long>(type: "bigint", nullable: false),
                    uploaded_by = table.Column<Guid>(type: "uuid", nullable: false),
                    uploaded_at = table.Column<DateTime>(type: "timestamptz", nullable: false),
                    last_modified_at = table.Column<DateTime>(type: "timestamptz", nullable: false),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    deleted_at = table.Column<DateTime>(type: "timestamptz", nullable: true),
                    parent_directory_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_file_metadata", x => x.id);
                    table.ForeignKey(
                        name: "FK_file_metadata_file_metadata_parent_directory_id",
                        column: x => x.parent_directory_id,
                        principalTable: "file_metadata",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "processed_events",
                columns: table => new
                {
                    event_id = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    consumer_service = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    handled_at = table.Column<DateTime>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_processed_events", x => new { x.event_id, x.consumer_service });
                });

            migrationBuilder.CreateIndex(
                name: "ix_file_metadata_minio_object_name",
                table: "file_metadata",
                column: "minio_object_name");

            migrationBuilder.CreateIndex(
                name: "ix_file_metadata_parent_directory_id",
                table: "file_metadata",
                column: "parent_directory_id");

            migrationBuilder.CreateIndex(
                name: "ix_file_metadata_project_id",
                table: "file_metadata",
                column: "project_id");

            migrationBuilder.CreateIndex(
                name: "ix_file_metadata_project_id_is_deleted",
                table: "file_metadata",
                columns: new[] { "project_id", "is_deleted" });

            migrationBuilder.CreateIndex(
                name: "ix_processed_events_consumer_handled_at",
                table: "processed_events",
                columns: new[] { "consumer_service", "handled_at" });

            migrationBuilder.CreateIndex(
                name: "ix_processed_events_handled_at",
                table: "processed_events",
                column: "handled_at");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "file_metadata");

            migrationBuilder.DropTable(
                name: "processed_events");
        }
    }
}
