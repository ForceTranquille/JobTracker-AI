using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobTracker.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Etape10VeillesEtCv : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CvAdapte",
                table: "Candidatures",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "EntreprisesSuivies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nom = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EntreprisesSuivies", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OffresSuggerees",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Source = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IdExterne = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Titre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NomEntreprise = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Lieu = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Url = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Extrait = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    DatePublication = table.Column<DateOnly>(type: "date", nullable: true),
                    Salaire_Minimum = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Salaire_Maximum = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Salaire_Devise = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    Score_Valeur = table.Column<int>(type: "int", nullable: true),
                    Score_PointsForts = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Score_Manques = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Score_CalculeLeUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Statut = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CandidatureId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CollecteeLeUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Pays = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    NomVeille = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ModeTravail = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OffresSuggerees", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Veilles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nom = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MotsCles = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Pays = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Lieux = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Active = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Veilles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OffreSuggereeCompetences",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nom = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Importance = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    AnneesMinimum = table.Column<int>(type: "int", nullable: true),
                    OffreSuggereeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OffreSuggereeCompetences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OffreSuggereeCompetences_OffresSuggerees_OffreSuggereeId",
                        column: x => x.OffreSuggereeId,
                        principalTable: "OffresSuggerees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OffresSuggerees_Source_IdExterne",
                table: "OffresSuggerees",
                columns: new[] { "Source", "IdExterne" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OffresSuggerees_Statut",
                table: "OffresSuggerees",
                column: "Statut");

            migrationBuilder.CreateIndex(
                name: "IX_OffreSuggereeCompetences_OffreSuggereeId",
                table: "OffreSuggereeCompetences",
                column: "OffreSuggereeId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EntreprisesSuivies");

            migrationBuilder.DropTable(
                name: "OffreSuggereeCompetences");

            migrationBuilder.DropTable(
                name: "Veilles");

            migrationBuilder.DropTable(
                name: "OffresSuggerees");

            migrationBuilder.DropColumn(
                name: "CvAdapte",
                table: "Candidatures");
        }
    }
}
