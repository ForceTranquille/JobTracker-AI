using JobTracker.Application.Abstractions.Ia;
using JobTracker.Application.Features.OffresSuggerees.CapturerOffre;
using JobTracker.Application.Tests.Fakes;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using JobTracker.Domain.ValueObjects;
using Microsoft.Extensions.Logging.Abstractions;

namespace JobTracker.Application.Tests.Features.OffresSuggerees;

public class CapturerOffreCommandHandlerTests
{
    private static readonly DateTimeOffset Maintenant = new(2026, 12, 16, 15, 0, 0, TimeSpan.Zero);

    private readonly FakeOffreSuggereeRepository _suggestions = new();
    private readonly FakeProfilRepository _profils = new();
    private readonly FakeServiceIa _serviceIa = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    private CapturerOffreCommandHandler CreerHandler() => new(
        _suggestions,
        _profils,
        _serviceIa,
        _unitOfWork,
        new FakeTimeProvider(Maintenant),
        NullLogger<CapturerOffreCommandHandler>.Instance);

    private static Profil CreerProfil()
    {
        var profil = Profil.Creer("Rabi", "Développeur full stack .NET", "C# et Angular.", 5);
        profil.AjouterCompetence(Competence.Creer("C#", 5));
        profil.AjouterCompetence(Competence.Creer("Angular", 3));
        return profil;
    }

    private static CapturerOffreCommand Commande(string url = "https://www.linkedin.com/jobs/view/4123456789/?trk=abc") => new(
        "Développeur .NET",
        url,
        "Contoso",
        "Nous cherchons un développeur C# et Angular. Poste hybride, 2 jours par semaine au bureau.",
        "Montréal, QC",
        new DateOnly(2026, 12, 15),
        85000m,
        100000m);

    [Fact]
    public async Task Handle_EnregistreLOffreAvecSourceExtensionCompetencesEtScore()
    {
        _profils.Profil = CreerProfil();
        _serviceIa.CompetencesRetournees.AddRange(
        [
            new CompetenceExtraite("C#", Obligatoire: true, AnneesMinimum: 3),
            new CompetenceExtraite("Angular", Obligatoire: false, AnneesMinimum: null),
        ]);

        var resultat = await CreerHandler().Handle(Commande(), CancellationToken.None);

        Assert.False(resultat.DejaCapturee);
        Assert.Null(resultat.Avertissement);
        var offre = Assert.Single(_suggestions.Offres);
        Assert.Equal(CapturerOffreCommandHandler.Source, offre.Source);
        Assert.Equal("https://www.linkedin.com/jobs/view/4123456789", offre.Url);
        Assert.Equal(UrlOffre.Empreinte(offre.Url), offre.IdExterne);
        Assert.Equal("Contoso", offre.NomEntreprise);
        Assert.Equal("Montréal, QC", offre.Lieu);
        Assert.Equal(new DateOnly(2026, 12, 15), offre.DatePublication);
        Assert.Equal(Salaire.Creer(85000m, 100000m), offre.Salaire);
        Assert.Equal(ModeTravail.Hybride, offre.ModeTravail);
        Assert.Equal(StatutSuggestion.Nouvelle, offre.Statut);
        Assert.Equal(2, offre.Competences.Count);
        Assert.NotNull(offre.Score);
        Assert.Equal(offre.Score!.Valeur, resultat.Offre.Score!.Valeur);
        Assert.Contains("Nous cherchons un développeur C#", _serviceIa.DernierTexteAnalyse, StringComparison.Ordinal);
        Assert.Equal(1, _unitOfWork.NombreSauvegardes);
    }

    [Fact]
    public async Task Handle_MemeAnnonceParUnAutreLien_RenvoieLOffreExistanteSansRienAjouter()
    {
        _profils.Profil = CreerProfil();
        _serviceIa.CompetencesRetournees.Add(new CompetenceExtraite("C#", true, null));
        var premiere = await CreerHandler().Handle(Commande(), CancellationToken.None);

        var seconde = await CreerHandler().Handle(
            Commande("https://ca.linkedin.com/jobs/search/?currentJobId=4123456789&keywords=.NET"),
            CancellationToken.None);

        Assert.True(seconde.DejaCapturee);
        Assert.Equal(premiere.Offre.Id, seconde.Offre.Id);
        Assert.Single(_suggestions.Offres);
        Assert.Equal(1, _unitOfWork.NombreSauvegardes);
    }

    [Fact]
    public async Task Handle_MemeOffreDejaRecueDUneAutreSource_RenvoieCelleCiAvecSaSource()
    {
        var adzuna = OffreSuggeree.Creer(
            "Adzuna", "4321", "Développeur .NET (H/F)", "Contoso Inc.", "https://www.adzuna.ca/land/ad/4321", "",
            Maintenant.UtcDateTime.AddDays(-2), lieu: "Montréal, Québec");
        _suggestions.Offres.Add(adzuna);

        var resultat = await CreerHandler().Handle(Commande(), CancellationToken.None);

        Assert.True(resultat.DejaCapturee);
        Assert.Equal(adzuna.Id, resultat.Offre.Id);
        Assert.Contains("Adzuna", resultat.Avertissement, StringComparison.Ordinal);
        Assert.Single(_suggestions.Offres);
        Assert.Equal(0, _unitOfWork.NombreSauvegardes);
        Assert.Null(_serviceIa.DernierTexteAnalyse);
    }

    [Fact]
    public async Task Handle_IaEnPanne_EnregistreSansScoreAvecAvertissement()
    {
        _profils.Profil = CreerProfil();
        _serviceIa.Echouer = true;

        var resultat = await CreerHandler().Handle(Commande(), CancellationToken.None);

        var offre = Assert.Single(_suggestions.Offres);
        Assert.Null(offre.Score);
        Assert.Empty(offre.Competences);
        Assert.Contains("IA", resultat.Avertissement, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Handle_SansProfil_EnregistreSansScoreAvecAvertissement()
    {
        _serviceIa.CompetencesRetournees.Add(new CompetenceExtraite("C#", true, null));

        var resultat = await CreerHandler().Handle(Commande(), CancellationToken.None);

        Assert.Null(Assert.Single(_suggestions.Offres).Score);
        Assert.Contains("profil", resultat.Avertissement, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Handle_SansEntrepriseNiSalaireCoherent_UtiliseLesValeursParDefaut()
    {
        var commande = Commande() with { NomEntreprise = "  ", SalaireMin = 120000m, SalaireMax = 90000m };

        await CreerHandler().Handle(commande, CancellationToken.None);

        var offre = Assert.Single(_suggestions.Offres);
        Assert.Equal(CapturerOffreCommandHandler.NomEntrepriseInconnue, offre.NomEntreprise);
        Assert.Null(offre.Salaire);
    }

    [Fact]
    public async Task Handle_DescriptionLongue_ConserveUnExtraitMaisAnalyseLeTexteComplet()
    {
        var description = new string('a', OffreSuggeree.LongueurMaxExtrait + 500) + " C# fin";
        _serviceIa.CompetencesRetournees.Add(new CompetenceExtraite("C#", true, null));

        await CreerHandler().Handle(Commande() with { Description = description }, CancellationToken.None);

        var offre = Assert.Single(_suggestions.Offres);
        Assert.True(offre.Extrait.Length <= OffreSuggeree.LongueurMaxExtrait);
        Assert.EndsWith("C# fin", _serviceIa.DernierTexteAnalyse, StringComparison.Ordinal);
    }
}
