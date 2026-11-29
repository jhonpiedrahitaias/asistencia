using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Asistencia.Infrastructure.Persistencia.Migraciones
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "vuelos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Codigo = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    Aerolinea = table.Column<string>(type: "TEXT", maxLength: 2, nullable: false),
                    Destino = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false),
                    SalidaProgramada = table.Column<long>(type: "INTEGER", nullable: false),
                    SalidaEstimada = table.Column<long>(type: "INTEGER", nullable: true),
                    Estado = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_vuelos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "solicitudes_asistencia",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    VueloId = table.Column<int>(type: "INTEGER", nullable: false),
                    Nombres = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false),
                    Apellidos = table.Column<string>(type: "TEXT", maxLength: 60, nullable: false),
                    TipoDocumento = table.Column<string>(type: "TEXT", maxLength: 2, nullable: false),
                    NumeroDocumento = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                    Servicio = table.Column<string>(type: "TEXT", maxLength: 4, nullable: false),
                    Acompanante = table.Column<bool>(type: "INTEGER", nullable: false),
                    Observaciones = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Estado = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    RegistradaEn = table.Column<long>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_solicitudes_asistencia", x => x.Id);
                    table.ForeignKey(
                        name: "FK_solicitudes_asistencia_vuelos_VueloId",
                        column: x => x.VueloId,
                        principalTable: "vuelos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_solicitudes_asistencia_VueloId_TipoDocumento_NumeroDocumento_Servicio",
                table: "solicitudes_asistencia",
                columns: new[] { "VueloId", "TipoDocumento", "NumeroDocumento", "Servicio" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_vuelos_Codigo",
                table: "vuelos",
                column: "Codigo",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "solicitudes_asistencia");

            migrationBuilder.DropTable(
                name: "vuelos");
        }
    }
}
