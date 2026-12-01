using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobTracker.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjoutRadarSuivi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ContactsLinkedIn",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Prenom = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Nom = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Entreprise = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Poste = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Url = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ConnecteLe = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContactsLinkedIn", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "EvenementsRadar",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    EntrepriseRadarId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Etape = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Automatique = table.Column<bool>(type: "bit", nullable: false),
                    SurvenuLeUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EvenementsRadar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EvenementsRadar_EntreprisesRadar_EntrepriseRadarId",
                        column: x => x.EntrepriseRadarId,
                        principalTable: "EntreprisesRadar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EvenementsRadar_EntrepriseRadarId",
                table: "EvenementsRadar",
                column: "EntrepriseRadarId");

            migrationBuilder.AddColumn<string>(
                name: "ProchaineAction",
                table: "EntreprisesRadar",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "ProchaineActionLe",
                table: "EntreprisesRadar",
                type: "date",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ContactsLinkedIn");

            migrationBuilder.DropTable(
                name: "EvenementsRadar");

            migrationBuilder.DropColumn(
                name: "ProchaineAction",
                table: "EntreprisesRadar");

            migrationBuilder.DropColumn(
                name: "ProchaineActionLe",
                table: "EntreprisesRadar");
        }
    }
}
