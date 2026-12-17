using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobTracker.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AjoutFonctionPublique : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OffresFonctionPublique",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Titre = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Organisme = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CodeCorps = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Lieu = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    NumeroOffre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Url = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    DebutInscription = table.Column<DateOnly>(type: "date", nullable: true),
                    FinInscription = table.Column<DateOnly>(type: "date", nullable: true),
                    AnneesExperienceExigees = table.Column<int>(type: "int", nullable: true),
                    Exigences = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    Statut = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Source = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    DateCandidature = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OffresFonctionPublique", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OffresFonctionPublique_NumeroOffre",
                table: "OffresFonctionPublique",
                column: "NumeroOffre");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OffresFonctionPublique");
        }
    }
}
