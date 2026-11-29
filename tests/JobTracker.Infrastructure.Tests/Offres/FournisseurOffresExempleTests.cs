using JobTracker.Application.Abstractions.Offres;
using JobTracker.Infrastructure.Ia;
using JobTracker.Infrastructure.Offres;

namespace JobTracker.Infrastructure.Tests.Offres;

public sealed class FournisseurOffresExempleTests
{
    private static readonly DateTimeOffset Maintenant = new(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);

    private readonly FournisseurOffresExemple _fournisseur = new(new TempsFige(Maintenant));

    [Fact]
    public async Task RechercherAsync_filtre_par_mot_cle_et_par_ville()
    {
        var laval = await _fournisseur.RechercherAsync(new CritereRecherche("C#", "Laval", 2, 20));
        var java = await _fournisseur.RechercherAsync(new CritereRecherche("C#", "Québec", 2, 20));
        var trois = await _fournisseur.RechercherAsync(new CritereRecherche("C#", "trois-rivieres", 2, 20));

        var offre = Assert.Single(laval);
        Assert.Equal("exemple-001", offre.IdExterne);
        Assert.Equal("Laval, QC", offre.Lieu);
        Assert.StartsWith("Exemple — ", offre.NomEntreprise, StringComparison.Ordinal);
        Assert.Equal("https://example.com/offres/exemple-001", offre.Url);
        Assert.Equal(new DateOnly(2026, 11, 29), offre.DatePublication);
        Assert.Empty(java); // offre Java à Québec : aucun mot « C# »
        Assert.Single(trois); // accents et casse ignorés
    }

    [Fact]
    public async Task RechercherAsync_avec_les_mots_cles_par_defaut_trouve_plusieurs_offres_deterministes()
    {
        var ids = new HashSet<string>();
        foreach (var motsCles in new[] { ".NET", "C#", "Angular", "développeur full stack .NET" })
        {
            foreach (var lieu in new[] { "Montréal", "Laval", "Terrebonne", "Joliette", "Trois-Rivières", "Sherbrooke", "Gatineau", "Québec", "Lévis" })
            {
                foreach (var offre in await _fournisseur.RechercherAsync(new CritereRecherche(motsCles, lieu, 2, 20)))
                {
                    ids.Add(offre.IdExterne);
                }
            }
        }

        Assert.Equal(7, ids.Count);
        Assert.DoesNotContain("exemple-005", ids);
    }

    [Fact]
    public async Task RechercherAsync_respecte_l_anciennete_et_le_nombre_maximal()
    {
        var recentes = await _fournisseur.RechercherAsync(new CritereRecherche("C#", "Sherbrooke", 1, 20));
        var limitees = await _fournisseur.RechercherAsync(new CritereRecherche("C#", "", 2, 2));

        Assert.Empty(recentes); // l'offre de Sherbrooke date d'hier
        Assert.Equal(2, limitees.Count);
    }

    [Fact]
    public async Task Offres_exemple_sont_analysees_avec_leurs_sections()
    {
        var offre = Assert.Single(await _fournisseur.RechercherAsync(new CritereRecherche("C#", "Terrebonne", 2, 20)));

        var competences = (await new FakeServiceIa().ExtraireCompetencesAsync(offre.Extrait)).ToDictionary(c => c.Nom);

        Assert.True(competences["C#"].Obligatoire);
        Assert.Equal(5, competences["C#"].AnneesMinimum);
        Assert.True(competences["WPF"].Obligatoire);
        Assert.False(competences["C++"].Obligatoire);
        Assert.False(competences["LINQ"].Obligatoire);
    }

    /// <summary>Horloge figée, en UTC.</summary>
    private sealed class TempsFige(DateTimeOffset maintenant) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => maintenant;
    }
}
