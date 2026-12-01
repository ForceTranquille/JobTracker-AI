using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobTracker.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjoutRadar : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EntreprisesRadar",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nom = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Ville = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Secteur = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SiteCarrieres = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Statut = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ContactNom = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ContactPoste = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ContactCourriel = table.Column<string>(type: "nvarchar(320)", maxLength: 320, nullable: true),
                    ContactLinkedIn = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    OffresActives = table.Column<int>(type: "int", nullable: true),
                    OffresActivesPrecedentes = table.Column<int>(type: "int", nullable: true),
                    OffresVuesLeUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CriteresObservation = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EntreprisesRadar", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EntreprisesRadar");
        }
    }
}
