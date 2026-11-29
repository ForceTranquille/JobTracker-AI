using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobTracker.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Entreprises",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Nom = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Ville = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Secteur = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SiteWeb = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Entreprises", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Profils",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NomComplet = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Titre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ResumeCv = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AnneesExperience = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Profils", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OffresEmploi",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Titre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Url = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    EntrepriseId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Localisation = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    TypeEmploi = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ModeTravail = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Salaire_Minimum = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Salaire_Maximum = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Salaire_Devise = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    DatePublication = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OffresEmploi", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OffresEmploi_Entreprises_EntrepriseId",
                        column: x => x.EntrepriseId,
                        principalTable: "Entreprises",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProfilCompetences",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nom = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    AnneesExperience = table.Column<int>(type: "int", nullable: false),
                    ProfilId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProfilCompetences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProfilCompetences_Profils_ProfilId",
                        column: x => x.ProfilId,
                        principalTable: "Profils",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Candidatures",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OffreEmploiId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Statut = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    DateCandidature = table.Column<DateOnly>(type: "date", nullable: true),
                    Score_Valeur = table.Column<int>(type: "int", nullable: true),
                    Score_PointsForts = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Score_Manques = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Score_CalculeLeUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LettreMotivation = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DateRelance = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Candidatures", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Candidatures_OffresEmploi_OffreEmploiId",
                        column: x => x.OffreEmploiId,
                        principalTable: "OffresEmploi",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OffreEmploiCompetences",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nom = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Importance = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    AnneesMinimum = table.Column<int>(type: "int", nullable: true),
                    OffreEmploiId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OffreEmploiCompetences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OffreEmploiCompetences_OffresEmploi_OffreEmploiId",
                        column: x => x.OffreEmploiId,
                        principalTable: "OffresEmploi",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EvenementsCandidature",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CandidatureId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AncienStatut = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    NouveauStatut = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Commentaire = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    SurvenuLeUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EvenementsCandidature", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EvenementsCandidature_Candidatures_CandidatureId",
                        column: x => x.CandidatureId,
                        principalTable: "Candidatures",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Candidatures_DateRelance",
                table: "Candidatures",
                column: "DateRelance");

            migrationBuilder.CreateIndex(
                name: "IX_Candidatures_OffreEmploiId",
                table: "Candidatures",
                column: "OffreEmploiId");

            migrationBuilder.CreateIndex(
                name: "IX_Candidatures_Statut",
                table: "Candidatures",
                column: "Statut");

            migrationBuilder.CreateIndex(
                name: "IX_Entreprises_Nom",
                table: "Entreprises",
                column: "Nom");

            migrationBuilder.CreateIndex(
                name: "IX_EvenementsCandidature_CandidatureId",
                table: "EvenementsCandidature",
                column: "CandidatureId");

            migrationBuilder.CreateIndex(
                name: "IX_OffreEmploiCompetences_OffreEmploiId",
                table: "OffreEmploiCompetences",
                column: "OffreEmploiId");

            migrationBuilder.CreateIndex(
                name: "IX_OffresEmploi_EntrepriseId",
                table: "OffresEmploi",
                column: "EntrepriseId");

            migrationBuilder.CreateIndex(
                name: "IX_ProfilCompetences_ProfilId",
                table: "ProfilCompetences",
                column: "ProfilId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EvenementsCandidature");

            migrationBuilder.DropTable(
                name: "OffreEmploiCompetences");

            migrationBuilder.DropTable(
                name: "ProfilCompetences");

            migrationBuilder.DropTable(
                name: "Candidatures");

            migrationBuilder.DropTable(
                name: "Profils");

            migrationBuilder.DropTable(
                name: "OffresEmploi");

            migrationBuilder.DropTable(
                name: "Entreprises");
        }
    }
}
