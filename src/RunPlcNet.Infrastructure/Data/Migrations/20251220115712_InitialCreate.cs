using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RunPlcNet.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "plc_info",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ip_addr = table.Column<string>(type: "TEXT", nullable: false),
                    port_no = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_plc_info", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "plc_run",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    name = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_plc_run", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "plc_addr",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    plc_info_id = table.Column<int>(type: "INTEGER", nullable: false),
                    plc_no = table.Column<int>(type: "INTEGER", nullable: false),
                    name = table.Column<string>(type: "TEXT", nullable: false),
                    type = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_plc_addr", x => x.id);
                    table.ForeignKey(
                        name: "FK_plc_addr_plc_info_plc_info_id",
                        column: x => x.plc_info_id,
                        principalTable: "plc_info",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "plc_run_detail",
                columns: table => new
                {
                    id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    plc_run_id = table.Column<int>(type: "INTEGER", nullable: false),
                    plc_addr_id = table.Column<int>(type: "INTEGER", nullable: false),
                    sort_no = table.Column<int>(type: "INTEGER", nullable: false),
                    plc_value = table.Column<short>(type: "INTEGER", nullable: false),
                    time_out_second = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_plc_run_detail", x => x.id);
                    table.ForeignKey(
                        name: "FK_plc_run_detail_plc_addr_plc_addr_id",
                        column: x => x.plc_addr_id,
                        principalTable: "plc_addr",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_plc_run_detail_plc_run_plc_run_id",
                        column: x => x.plc_run_id,
                        principalTable: "plc_run",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_plc_addr_plc_info_id_plc_no",
                table: "plc_addr",
                columns: new[] { "plc_info_id", "plc_no" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_plc_info_ip_addr_port_no",
                table: "plc_info",
                columns: new[] { "ip_addr", "port_no" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_plc_run_name",
                table: "plc_run",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_plc_run_detail_plc_addr_id",
                table: "plc_run_detail",
                column: "plc_addr_id");

            migrationBuilder.CreateIndex(
                name: "IX_plc_run_detail_plc_run_id",
                table: "plc_run_detail",
                column: "plc_run_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "plc_run_detail");

            migrationBuilder.DropTable(
                name: "plc_addr");

            migrationBuilder.DropTable(
                name: "plc_run");

            migrationBuilder.DropTable(
                name: "plc_info");
        }
    }
}
