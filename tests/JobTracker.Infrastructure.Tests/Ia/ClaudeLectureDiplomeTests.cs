using JobTracker.Application.Abstractions.Ia;
using JobTracker.Domain.Enums;
using JobTracker.Infrastructure.Ia;

namespace JobTracker.Infrastructure.Tests.Ia;

public class ClaudeLectureDiplomeTests
{
    [Fact]
    public void Lit_un_objet_complet()
    {
        var lu = ClaudeServiceIa.LireDiplomeJson(
            """{"typePiece":"Equivalence","titre":"Baccalauréat","etablissement":"Lycée","pays":"Maroc","annee":2004,"niveau":"Secondaire","domaine":null,"niveauEquivalence":"Dec"}""");

        Assert.Equal(TypePieceDiplome.Equivalence, lu.TypePiece);
        Assert.Equal("Baccalauréat", lu.Titre);
        Assert.Equal(2004, lu.AnneeObtention);
        Assert.Equal(NiveauScolaire.Secondaire, lu.Niveau);
        Assert.Equal(NiveauScolaire.Dec, lu.NiveauEquivalence);
        Assert.Null(lu.Domaine);
    }

    [Fact]
    public void Ignore_les_clotures_et_le_texte_autour()
    {
        var lu = ClaudeServiceIa.LireDiplomeJson("Voici :\n```json\n{\"titre\":\"AEC\",\"niveau\":\"aec\"}\n```");

        Assert.Equal("AEC", lu.Titre);
        Assert.Equal(NiveauScolaire.Aec, lu.Niveau);
    }

    [Fact]
    public void Une_valeur_inconnue_devient_null_au_lieu_d_une_erreur()
    {
        var lu = ClaudeServiceIa.LireDiplomeJson(
            """{"typePiece":"Passeport","niveau":"Licence","niveauEquivalence":"5","annee":"deux mille"}""");

        Assert.Null(lu.TypePiece);
        Assert.Null(lu.Niveau);
        Assert.Null(lu.NiveauEquivalence);
        Assert.Null(lu.AnneeObtention);
    }

    [Theory]
    [InlineData("Je ne peux pas lire ce document.")]
    [InlineData("{ pas du json }")]
    public void Une_reponse_illisible_signale_l_indisponibilite(string reponse)
    {
        Assert.Throws<ServiceIaIndisponibleException>(() => ClaudeServiceIa.LireDiplomeJson(reponse));
    }

    [Theory]
    [InlineData("Relevé de notes 2020.pdf", TypePieceDiplome.ReleveNotes)]
    [InlineData("Evaluation comparative MIFI.pdf", TypePieceDiplome.Equivalence)]
    [InlineData("Diplôme AEC.jpg", TypePieceDiplome.Diplome)]
    public async Task Le_service_factice_devine_le_type_d_apres_le_nom(string nom, TypePieceDiplome attendu)
    {
        var lu = await new FakeServiceIa().LireDocumentDiplomeAsync(nom, [1], "application/pdf");

        Assert.Equal(attendu, lu.TypePiece);
        Assert.Null(lu.Titre);
    }

    [Fact]
    public async Task Le_service_factice_ne_devine_rien_d_un_nom_neutre()
    {
        var lu = await new FakeServiceIa().LireDocumentDiplomeAsync("IMG_0042.JPG", [1], "image/jpeg");

        Assert.Equal(DocumentDiplomeLu.Vide, lu);
    }
}
