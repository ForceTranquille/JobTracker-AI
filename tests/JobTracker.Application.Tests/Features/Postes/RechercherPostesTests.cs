using JobTracker.Application.Abstractions.Offres;
using JobTracker.Application.Features.Postes.RechercherPostes;
using JobTracker.Application.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace JobTracker.Application.Tests.Features.Postes;

public class RechercherPostesTests
{
    private readonly FakeFournisseurOffres _adzuna = new() { Nom = "Adzuna" };

    private static OffreExterne Offre(string id, string lieu, int jour = 1) =>
        new(id, "Développeur", "CGI", lieu, $"https://exemple.test/{id}", "extrait", new DateOnly(2026, 12, jour));

    private RechercherPostesQueryHandler Handler(params IFournisseurOffres[] autres) =>
        new([_adzuna, .. autres], NullLogger<RechercherPostesQueryHandler>.Instance);

    [Fact]
    public async Task Sans_province_interroge_tout_le_pays_sous_la_limite_d_Adzuna()
    {
        await Handler().Handle(new RechercherPostesQuery(null, "21232", null), CancellationToken.None);

        Assert.True(_adzuna.Criteres.Count <= 25);
        Assert.All(_adzuna.Criteres, c => Assert.Equal("ca", c.Pays));
        Assert.Contains(_adzuna.Criteres, c => c.Lieu == "Quebec" && c.MotsCles == "développeur logiciel");
        Assert.Contains(_adzuna.Criteres, c => c.Lieu == "British Columbia" && c.MotsCles == "software developer");
        Assert.Contains(_adzuna.Criteres, c => c.Lieu == "Nunavut");
        Assert.Equal(14, _adzuna.Criteres.Select(c => c.Lieu).Distinct().Count());
    }

    [Fact]
    public async Task Les_mots_cles_seuls_sont_cherches_tels_quels()
    {
        await Handler().Handle(new RechercherPostesQuery("on", null, " gestion documentaire "), CancellationToken.None);

        var critere = Assert.Single(_adzuna.Criteres);
        Assert.Equal(("gestion documentaire", "Ontario"), (critere.MotsCles, critere.Lieu));
    }

    [Fact]
    public async Task Le_metier_et_les_mots_cles_se_combinent()
    {
        var resultat = await Handler().Handle(new RechercherPostesQuery("AB", "21232", "Angular"), CancellationToken.None);

        Assert.Equal(3, resultat.MotsCles.Count);
        Assert.All(resultat.MotsCles, m => Assert.EndsWith(" Angular", m, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Ecarte_les_postes_d_une_autre_province_et_les_doublons()
    {
        _adzuna.Offres.AddRange([Offre("1", "Toronto, Ontario", 2), Offre("2", "Gatineau, QC"), Offre("3", "Ottawa", 5)]);

        var resultat = await Handler().Handle(new RechercherPostesQuery("ON", "21232", null), CancellationToken.None);

        Assert.Equal(["Adzuna:3", "Adzuna:1"], resultat.Postes.Select(p => p.Cle));
        Assert.All(resultat.Postes, p => Assert.Equal("ON", p.Province));
    }

    [Fact]
    public async Task Une_source_en_panne_garde_ses_premiers_postes_et_n_arrete_pas_les_autres()
    {
        _adzuna.Offres.Add(Offre("1", "Laval, QC"));
        _adzuna.LieuxEnPanne.Add("Ontario");
        var jooble = new FakeFournisseurOffres { Nom = "Jooble" };
        jooble.Offres.Add(Offre("2", "Halifax, Nova Scotia"));

        var resultat = await Handler(jooble).Handle(new RechercherPostesQuery(null, null, ".NET"), CancellationToken.None);

        Assert.Equal(["NS", "QC"], resultat.Postes.Select(p => p.Province).Order());
        Assert.Equal("Adzuna : Source simulée en panne pour Ontario.", Assert.Single(resultat.Erreurs));
    }

    [Theory]
    [InlineData(null, null, null, false)]
    [InlineData("QC", " ", " ", false)]
    [InlineData("ZZ", "21232", null, false)]
    [InlineData(null, "99999", null, false)]
    [InlineData(null, null, "Angular", true)]
    [InlineData("bc", "21232", null, true)]
    public void Valide_les_criteres(string? province, string? cnp, string? motsCles, bool valide)
    {
        var resultat = new RechercherPostesQueryValidator().Validate(new RechercherPostesQuery(province, cnp, motsCles));

        Assert.Equal(valide, resultat.IsValid);
    }
}
