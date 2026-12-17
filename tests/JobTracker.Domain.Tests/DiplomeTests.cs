using JobTracker.Domain.Common;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;

namespace JobTracker.Domain.Tests;

public class DiplomeTests
{
    private static Diplome AecQuebec() => Diplome.Creer(
        "AEC Analyste-programmeur", "Collège de Bois-de-Boulogne", "Canada", 2020, NiveauScolaire.Aec, "Informatique");

    private static Diplome BacMarocain(NiveauScolaire? equivalence = null) => Diplome.Creer(
        "Baccalauréat technologique", "Lycée technique", "Maroc", 2004, NiveauScolaire.Secondaire, null, equivalence);

    [Fact]
    public void Creer_garde_les_valeurs_nettoyees()
    {
        var diplome = Diplome.Creer("  AEC  ", " Bdeb ", " Canada ", 2020, NiveauScolaire.Aec, "  ");

        Assert.Equal("AEC", diplome.Titre);
        Assert.Equal("Bdeb", diplome.Etablissement);
        Assert.Equal("Canada", diplome.Pays);
        Assert.Null(diplome.Domaine);
    }

    [Theory]
    [InlineData("Canada")]
    [InlineData("canada")]
    [InlineData("Québec")]
    [InlineData("QUEBEC")]
    [InlineData("QC")]
    public void Un_diplome_canadien_est_reconnu_a_son_propre_niveau(string pays)
    {
        var diplome = Diplome.Creer("AEC", "Bdeb", pays, 2020, NiveauScolaire.Aec);

        Assert.True(diplome.EstObtenuAuCanada);
        Assert.Equal(NiveauScolaire.Aec, diplome.NiveauReconnu);
    }

    [Fact]
    public void Un_diplome_etranger_sans_equivalence_n_a_pas_encore_de_niveau_reconnu()
    {
        var diplome = BacMarocain();

        Assert.False(diplome.EstObtenuAuCanada);
        Assert.Null(diplome.NiveauReconnu);
    }

    [Fact]
    public void Un_diplome_etranger_est_reconnu_au_niveau_de_son_equivalence()
    {
        Assert.Equal(NiveauScolaire.Dec, BacMarocain(NiveauScolaire.Dec).NiveauReconnu);
    }

    [Fact]
    public void L_equivalence_est_effacee_pour_un_diplome_canadien()
    {
        var diplome = Diplome.Creer("DEC", "Cégep", "Canada", 2010, NiveauScolaire.Dec, null, NiveauScolaire.Baccalaureat);

        Assert.Null(diplome.NiveauEquivalence);
        Assert.Equal(NiveauScolaire.Dec, diplome.NiveauReconnu);
    }

    [Theory]
    [InlineData(1949)]
    [InlineData(2101)]
    public void Une_annee_hors_limites_est_refusee(int annee)
    {
        Assert.Throws<DomainException>(() => Diplome.Creer("AEC", "Bdeb", "Canada", annee, NiveauScolaire.Aec));
    }

    [Theory]
    [InlineData("", "Bdeb", "Canada")]
    [InlineData("AEC", " ", "Canada")]
    [InlineData("AEC", "Bdeb", "")]
    public void Les_champs_obligatoires_sont_exiges(string titre, string etablissement, string pays)
    {
        Assert.Throws<DomainException>(() => Diplome.Creer(titre, etablissement, pays, null, NiveauScolaire.Aec));
    }

    [Fact]
    public void Un_niveau_inconnu_est_refuse()
    {
        Assert.Throws<DomainException>(() => Diplome.Creer("AEC", "Bdeb", "Canada", null, (NiveauScolaire)99));
    }

    [Fact]
    public void Modifier_invalide_laisse_le_diplome_inchange()
    {
        var diplome = AecQuebec();

        Assert.Throws<DomainException>(() =>
            diplome.Modifier("Nouveau", "Bdeb", "Canada", 1800, NiveauScolaire.Dec, null, null));

        Assert.Equal("AEC Analyste-programmeur", diplome.Titre);
        Assert.Equal(NiveauScolaire.Aec, diplome.Niveau);
        Assert.Null(diplome.UpdatedAtUtc);
    }

    [Fact]
    public void Modifier_change_les_valeurs_et_la_date()
    {
        var diplome = AecQuebec();

        diplome.Modifier("AEC Spécialiste en IA", "Bdeb", "Canada", 2026, NiveauScolaire.Aec, "IA", null);

        Assert.Equal("AEC Spécialiste en IA", diplome.Titre);
        Assert.Equal(2026, diplome.AnneeObtention);
        Assert.NotNull(diplome.UpdatedAtUtc);
    }

    [Fact]
    public void Un_diplome_canadien_complet_n_a_aucun_manque()
    {
        var manques = AecQuebec().Manques([TypePieceDiplome.Diplome, TypePieceDiplome.ReleveNotes]);

        Assert.Empty(manques);
    }

    [Fact]
    public void Un_diplome_canadien_sans_piece_demande_la_copie_et_le_releve_mais_pas_d_equivalence()
    {
        var manques = AecQuebec().Manques([]);

        Assert.Equal([ManqueDossierDiplome.PieceDiplome, ManqueDossierDiplome.ReleveNotes], manques);
    }

    [Fact]
    public void Un_diplome_etranger_demande_l_equivalence_et_son_repere()
    {
        var manques = BacMarocain().Manques([TypePieceDiplome.Diplome, TypePieceDiplome.ReleveNotes]);

        Assert.Equal([ManqueDossierDiplome.Equivalence, ManqueDossierDiplome.NiveauEquivalence], manques);
    }

    [Fact]
    public void Un_diplome_etranger_avec_equivalence_jointe_et_saisie_est_complet()
    {
        var manques = BacMarocain(NiveauScolaire.Dec)
            .Manques([TypePieceDiplome.Diplome, TypePieceDiplome.Equivalence, TypePieceDiplome.ReleveNotes]);

        Assert.Empty(manques);
    }
}
