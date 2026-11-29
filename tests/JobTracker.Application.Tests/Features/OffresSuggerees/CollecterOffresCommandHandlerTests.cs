using JobTracker.Application.Abstractions.Ia;
using JobTracker.Application.Abstractions.Offres;
using JobTracker.Application.Common.Options;
using JobTracker.Application.Features.OffresSuggerees.CollecterOffres;
using JobTracker.Application.Tests.Fakes;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using JobTracker.Domain.ValueObjects;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace JobTracker.Application.Tests.Features.OffresSuggerees;

public class CollecterOffresCommandHandlerTests
{
    private static readonly DateTimeOffset Maintenant = new(2026, 11, 29, 12, 30, 0, TimeSpan.Zero);

    private readonly FakeFournisseurOffres _fournisseur = new() { Nom = "Adzuna" };
    private readonly FakeOffreSuggereeRepository _suggestions = new();
    private readonly FakeProfilRepository _profils = new();
    private readonly FakeServiceIa _serviceIa = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly OptionsCollecte _options = new()
    {
        MotsCles = ["C#", ".NET"],
        Lieux = ["Laval", "Joliette"],
        JoursMax = 2,
        NombreMaxParRecherche = 20,
        MaxAnalysesIaParCollecte = 20,
    };

    private CollecterOffresCommandHandler CreerHandler() => new(
        _fournisseur,
        _suggestions,
        _profils,
        _serviceIa,
        _unitOfWork,
        Options.Create(_options),
        new FakeTimeProvider(Maintenant),
        NullLogger<CollecterOffresCommandHandler>.Instance);

    private static OffreExterne Offre(string id, string titre = "Développeur .NET", decimal? min = null, decimal? max = null) =>
        new(id, titre, "Contoso", "Laval, Québec", $"https://www.adzuna.ca/land/ad/{id}", "C# et Angular.", new DateOnly(2026, 11, 28), min, max);

    private static Profil CreerProfil()
    {
        var profil = Profil.Creer("Jean Tremblay", "Développeur .NET", "CV", 5);
        profil.AjouterCompetence(Competence.Creer("C#", 5));
        return profil;
    }

    [Fact]
    public async Task Handle_LanceUneRechercheParMotsClesEtLieuAvecLesOptions()
    {
        var resultat = await CreerHandler().Handle(new CollecterOffresCommand(), CancellationToken.None);

        Assert.Equal(4, resultat.Recherches);
        Assert.Equal("Adzuna", resultat.Fournisseur);
        Assert.Equal(
            new[] { ("C#", "Laval"), ("C#", "Joliette"), (".NET", "Laval"), (".NET", "Joliette") },
            _fournisseur.Criteres.Select(c => (c.MotsCles, c.Lieu)));
        Assert.All(_fournisseur.Criteres, c =>
        {
            Assert.Equal(2, c.JoursMax);
            Assert.Equal(20, c.NombreMax);
        });
        Assert.Equal(0, _unitOfWork.NombreSauvegardes);
    }

    [Fact]
    public async Task Handle_DedoublonneDansLaCollecteEtAvecLaBase()
    {
        var dejaEnregistree = OffreSuggeree.Creer(
            "Adzuna", "2", "Ancienne", "Contoso", "https://www.adzuna.ca/land/ad/2", "", Maintenant.UtcDateTime);
        _suggestions.Offres.Add(dejaEnregistree);
        _fournisseur.Offres.AddRange([Offre("1"), Offre("2"), Offre("1")]);

        var resultat = await CreerHandler().Handle(new CollecterOffresCommand(), CancellationToken.None);

        Assert.Equal(12, resultat.Trouvees); // 3 offres × 4 recherches
        Assert.Equal(1, resultat.Nouvelles);
        Assert.Equal(2, _suggestions.Offres.Count);
        Assert.Equal(2, _suggestions.NombreVerificationsExistence); // une fois par identifiant distinct
        Assert.Equal(1, _unitOfWork.NombreSauvegardes);

        var nouvelle = _suggestions.Offres.Single(o => o.IdExterne == "1");
        Assert.Equal("Adzuna", nouvelle.Source);
        Assert.Equal(StatutSuggestion.Nouvelle, nouvelle.Statut);
        Assert.Equal(Maintenant.UtcDateTime, nouvelle.CollecteeLeUtc);
    }

    [Fact]
    public async Task Handle_ExtraitLesCompetencesEtCalculeLeScoreAvecLeProfil()
    {
        _profils.Profil = CreerProfil();
        _fournisseur.Offres.Add(Offre("1", min: 80000m, max: 95000m));
        _serviceIa.CompetencesRetournees.AddRange(
        [
            new CompetenceExtraite("C#", Obligatoire: true, AnneesMinimum: 3),
            new CompetenceExtraite("Angular", Obligatoire: false, AnneesMinimum: null),
            new CompetenceExtraite("ASP.NET Core", Obligatoire: false, AnneesMinimum: 2),
            new CompetenceExtraite(".NET", Obligatoire: true, AnneesMinimum: 4), // équivalente : fusionnée
        ]);

        var resultat = await CreerHandler().Handle(new CollecterOffresCommand(), CancellationToken.None);

        Assert.Equal(1, resultat.Analysees);
        Assert.Empty(resultat.Erreurs);
        var offre = Assert.Single(_suggestions.Offres);
        Assert.Equal("Développeur .NET\nC# et Angular.", _serviceIa.DernierTexteAnalyse);
        Assert.Equal(new[] { "C#", "Angular", "ASP.NET Core" }, offre.Competences.Select(c => c.Nom));
        var aspNet = offre.Competences.Single(c => c.Nom == "ASP.NET Core");
        Assert.Equal(ImportanceCompetence.Obligatoire, aspNet.Importance);
        Assert.Equal(4, aspNet.AnneesMinimum);

        Assert.NotNull(offre.Score);
        Assert.InRange(offre.Score.Valeur, 1, 99);
        Assert.Contains("C# (obligatoire)", offre.Score.PointsForts);
        Assert.Equal(Maintenant.UtcDateTime, offre.Score.CalculeLeUtc);
        Assert.NotNull(offre.Salaire);
        Assert.Equal(80000m, offre.Salaire.Minimum);
    }

    [Fact]
    public async Task Handle_SansProfil_EnregistreLesCompetencesSansScore()
    {
        _fournisseur.Offres.Add(Offre("1"));
        _serviceIa.CompetencesRetournees.Add(new CompetenceExtraite("C#", true, null));

        await CreerHandler().Handle(new CollecterOffresCommand(), CancellationToken.None);

        var offre = Assert.Single(_suggestions.Offres);
        Assert.Single(offre.Competences);
        Assert.Null(offre.Score);
    }

    [Fact]
    public async Task Handle_RespecteLeNombreMaximalDAnalyses()
    {
        _options.MaxAnalysesIaParCollecte = 2;
        _fournisseur.Offres.AddRange([Offre("1"), Offre("2"), Offre("3")]);
        _serviceIa.CompetencesRetournees.Add(new CompetenceExtraite("C#", true, null));

        var resultat = await CreerHandler().Handle(new CollecterOffresCommand(), CancellationToken.None);

        Assert.Equal(3, resultat.Nouvelles);
        Assert.Equal(2, resultat.Analysees);
        Assert.Equal(1, _suggestions.Offres.Count(o => o.Competences.Count == 0));
    }

    [Fact]
    public async Task Handle_RechercheEnPanne_ContinueEtSignaleLErreur()
    {
        _fournisseur.LieuxEnPanne.Add("Joliette");
        _fournisseur.Offres.Add(Offre("1"));

        var resultat = await CreerHandler().Handle(new CollecterOffresCommand(), CancellationToken.None);

        Assert.Equal(4, resultat.Recherches);
        Assert.Equal(2, resultat.Trouvees);
        Assert.Equal(1, resultat.Nouvelles);
        Assert.Equal(2, resultat.Erreurs.Count);
        Assert.Contains(resultat.Erreurs, e => e.Contains("Joliette", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Handle_IaEnPanne_EnregistreLesOffresSansCompetencesEtSignaleUneSeuleErreur()
    {
        _profils.Profil = CreerProfil();
        _serviceIa.Echouer = true;
        _fournisseur.Offres.AddRange([Offre("1"), Offre("2")]);

        var resultat = await CreerHandler().Handle(new CollecterOffresCommand(), CancellationToken.None);

        Assert.Equal(2, resultat.Nouvelles);
        Assert.Equal(0, resultat.Analysees);
        Assert.Single(resultat.Erreurs);
        Assert.All(_suggestions.Offres, o =>
        {
            Assert.Empty(o.Competences);
            Assert.Null(o.Score);
        });
    }

    [Fact]
    public async Task Handle_OffreInvalide_EstIgnoreeEtTexteTropLongTronque()
    {
        var titreLong = new string('T', 300);
        _fournisseur.Offres.AddRange(
        [
            new OffreExterne("1", "Sans URL", "Contoso", null, "pas une url", "Texte"),
            new OffreExterne("2", titreLong, "  ", null, "https://exemple.com/2", new string('x', 5000), null, 90000m, 80000m),
        ]);

        var resultat = await CreerHandler().Handle(new CollecterOffresCommand(), CancellationToken.None);

        Assert.Equal(1, resultat.Nouvelles);
        var offre = Assert.Single(_suggestions.Offres);
        Assert.Equal(OffreSuggeree.LongueurMaxTitre, offre.Titre.Length);
        Assert.Equal(OffreSuggeree.LongueurMaxExtrait, offre.Extrait.Length);
        Assert.Equal(CollecterOffresCommandHandler.NomEntrepriseInconnue, offre.NomEntreprise);
        Assert.Null(offre.Salaire); // minimum supérieur au maximum : fourchette ignorée
    }

    [Fact]
    public void OptionsCollecte_ListesVides_UtilisentLesValeursParDefaut()
    {
        var options = new OptionsCollecte { MotsCles = ["  ", "C#", "c#"] };

        Assert.Equal(new[] { "C#" }, options.ObtenirMotsCles());
        Assert.Equal(OptionsCollecte.LieuxParDefaut, options.ObtenirLieux());
        Assert.Equal(9, options.ObtenirLieux().Count);
        Assert.Contains("Joliette", options.ObtenirLieux());
    }
}
