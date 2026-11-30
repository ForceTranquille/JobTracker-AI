using JobTracker.Infrastructure.Offres;

namespace JobTracker.Infrastructure.Tests.Offres;

/// <summary>
/// Calcul de la prochaine collecte quotidienne (fonction pure), dans le fuseau de Toronto (heure de l'Est).
/// </summary>
public sealed class CollecteQuotidienneServiceTests
{
    private static readonly TimeOnly SeptHeuresTrente = new(7, 30);
    private static readonly TimeZoneInfo Toronto = CollecteQuotidienneService.TrouverFuseau("America/Toronto");

    [Theory]
    // Hiver (UTC−5) : 07:30 à Toronto = 12:30 UTC.
    [InlineData("2026-11-29T12:00:00Z", "2026-11-29T12:30:00Z")]
    [InlineData("2026-11-29T12:30:00Z", "2026-11-30T12:30:00Z")]
    [InlineData("2026-11-29T23:59:00Z", "2026-11-30T12:30:00Z")]
    // Été (UTC−4) : 07:30 à Toronto = 11:30 UTC.
    [InlineData("2026-07-15T11:00:00Z", "2026-07-15T11:30:00Z")]
    [InlineData("2026-07-15T11:31:00Z", "2026-07-16T11:30:00Z")]
    // Passage à l'heure d'été le 8 mars 2026 : 07:30 existe et vaut 11:30 UTC.
    [InlineData("2026-03-08T05:00:00Z", "2026-03-08T11:30:00Z")]
    // Retour à l'heure normale le 1er novembre 2026 : 07:30 vaut 12:30 UTC.
    [InlineData("2026-11-01T05:00:00Z", "2026-11-01T12:30:00Z")]
    public void CalculerProchaineExecution_aujourd_hui_si_l_heure_n_est_pas_passee_sinon_demain(
        string maintenant,
        string attendu)
    {
        var prochaine = CollecteQuotidienneService.CalculerProchaineExecution(
            DateTimeOffset.Parse(maintenant, System.Globalization.CultureInfo.InvariantCulture),
            SeptHeuresTrente,
            Toronto);

        Assert.Equal(DateTimeOffset.Parse(attendu, System.Globalization.CultureInfo.InvariantCulture), prochaine);
        Assert.Equal(TimeSpan.Zero, prochaine.Offset);
    }

    [Fact]
    public void CalculerProchaineExecution_heure_inexistante_au_passage_a_l_heure_d_ete_est_decalee()
    {
        // Le 8 mars 2026 à Toronto, les horloges passent de 02:00 à 03:00 : 02:30 n'existe pas → 03:30 HAE.
        var prochaine = CollecteQuotidienneService.CalculerProchaineExecution(
            new DateTimeOffset(2026, 3, 8, 5, 0, 0, TimeSpan.Zero),
            new TimeOnly(2, 30),
            Toronto);

        Assert.Equal(new DateTimeOffset(2026, 3, 8, 7, 30, 0, TimeSpan.Zero), prochaine);
    }

    [Fact]
    public void TrouverFuseau_identifiant_inconnu_utilise_un_repli()
    {
        // Repli : « Eastern Standard Time » (converti depuis l'identifiant Windows), sinon le fuseau local.
        Assert.NotNull(CollecteQuotidienneService.TrouverFuseau("Fuseau/Inexistant"));
        Assert.NotNull(CollecteQuotidienneService.TrouverFuseau(null));
    }

    [Theory]
    [InlineData("07:30", 7, 30, true)]
    [InlineData("6:05", 6, 5, true)]
    [InlineData(" 18:00 ", 18, 0, true)]
    [InlineData("7h30", 7, 30, false)]
    [InlineData(null, 7, 30, false)]
    public void LireHeure_lit_HH_mm_sinon_7h30(string? texte, int heures, int minutes, bool valide)
    {
        var lue = CollecteQuotidienneService.LireHeure(texte, out var heure);

        Assert.Equal(valide, lue);
        Assert.Equal(new TimeOnly(heures, minutes), heure);
    }
}
