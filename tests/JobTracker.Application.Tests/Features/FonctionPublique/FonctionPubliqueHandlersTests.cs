using JobTracker.Application.Common.Exceptions;
using JobTracker.Application.Features.FonctionPublique;
using JobTracker.Application.Features.FonctionPublique.ChangerStatutOffrePublique;
using JobTracker.Application.Features.FonctionPublique.EnregistrerOffrePublique;
using JobTracker.Application.Features.FonctionPublique.ListerOffresPubliques;
using JobTracker.Application.Tests.Fakes;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;

namespace JobTracker.Application.Tests.Features.FonctionPublique;

public class FonctionPubliqueHandlersTests
{
    private static readonly DateOnly Aujourdhui = new(2026, 12, 17);

    private readonly FakeOffreFonctionPubliqueRepository _offres = new();
    private readonly FakeDiplomeRepository _diplomes = new();
    private readonly FakeProfilRepository _profils = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeTimeProvider _temps = new(Aujourdhui);

    private EvaluationOffres Evaluation() => new(_diplomes, _profils, _temps);

    private OffreFonctionPublique Ajouter(string titre, string corps, DateOnly? fin)
    {
        var offre = OffreFonctionPublique.Creer(titre, "Revenu Québec", corps, null, null, null, null, fin, null, null);
        _offres.Offres.Add(offre);
        return offre;
    }

    public FonctionPubliqueHandlersTests()
    {
        _diplomes.Diplomes.Add(Diplome.Creer("AEC Analyste-programmeur", "Bdeb", "Canada", 2020, NiveauScolaire.Aec));
        _profils.Profil = Profil.Creer("Rabi", "Analyste-programmeur", "CV", 4);
    }

    [Fact]
    public async Task Lister_classe_les_offres_admissibles_et_urgentes_en_premier_puis_les_expirees()
    {
        Ajouter("Analyste fonctionnel", "analyste-informatique", Aujourdhui.AddDays(25));
        Ajouter("Technicien sans date", "technicien-informatique", null);
        Ajouter("Technicien urgent", "technicien-informatique", Aujourdhui.AddDays(2));
        Ajouter("Ancienne offre", "technicien-informatique", Aujourdhui.AddDays(-1));

        var resultat = await new ListerOffresPubliquesQueryHandler(_offres, Evaluation())
            .Handle(new ListerOffresPubliquesQuery(), CancellationToken.None);

        Assert.Equal(
            ["Technicien urgent", "Technicien sans date", "Analyste fonctionnel", "Ancienne offre"],
            resultat.Offres.Select(o => o.Titre));
        Assert.Equal(VerdictAdmissibilite.Admissible, resultat.Offres[0].Verdict);
        Assert.Equal(2, resultat.Offres[0].JoursRestants);
        Assert.Equal(VerdictAdmissibilite.AVerifier, resultat.Offres[2].Verdict);
        Assert.True(resultat.Offres[3].Expiree);
        Assert.Equal(0, resultat.Offres[3].Priorite);
        Assert.Equal(NiveauScolaire.Aec, resultat.NiveauReconnu);
        Assert.Equal(4, resultat.AnneesExperience);
        Assert.NotEmpty(resultat.Corps);
    }

    [Fact]
    public async Task Enregistrer_cree_puis_modifie_l_offre()
    {
        var handler = new EnregistrerOffrePubliqueCommandHandler(_offres, _unitOfWork, Evaluation());

        var creee = await handler.Handle(
            new EnregistrerOffrePubliqueCommand(null, "Technicien", "Revenu Québec", "technicien-informatique", "Montréal", null, null, null, null, null, null),
            CancellationToken.None);
        var modifiee = await handler.Handle(
            new EnregistrerOffrePubliqueCommand(creee.Id, "Technicien en programmation", "Revenu Québec", "technicien-informatique", "Québec", null, null, null, Aujourdhui.AddDays(5), null, null),
            CancellationToken.None);

        Assert.Single(_offres.Offres);
        Assert.Equal("Technicien en programmation", modifiee.Titre);
        Assert.Equal(5, modifiee.JoursRestants);
        Assert.Equal(VerdictAdmissibilite.Admissible, modifiee.Verdict);
    }

    [Fact]
    public void Le_validateur_refuse_un_corps_inconnu_et_des_dates_inversees()
    {
        var resultat = new EnregistrerOffrePubliqueCommandValidator().Validate(new EnregistrerOffrePubliqueCommand(
            null, "", "", "pompier", null, null, "pas une url", Aujourdhui, Aujourdhui.AddDays(-1), 99, null));

        Assert.Equal(
            ["Titre", "Organisme", "CodeCorps", "Url", "AnneesExperienceExigees", "FinInscription"],
            resultat.Errors.Select(e => e.PropertyName).Distinct());
    }

    [Fact]
    public async Task Marquer_la_candidature_envoyee_la_date_d_aujourd_hui_par_defaut()
    {
        var offre = Ajouter("Technicien", "technicien-informatique", Aujourdhui.AddDays(3));

        var dto = await new ChangerStatutOffrePubliqueCommandHandler(_offres, _unitOfWork, Evaluation(), _temps)
            .Handle(new ChangerStatutOffrePubliqueCommand(offre.Id, StatutOffrePublique.CandidatureEnvoyee, null), CancellationToken.None);

        Assert.Equal(StatutOffrePublique.CandidatureEnvoyee, dto.Statut);
        Assert.Equal(Aujourdhui, dto.DateCandidature);
        Assert.Equal(0, dto.Priorite);
    }

    [Fact]
    public async Task Changer_le_statut_d_une_offre_inconnue_leve_introuvable()
    {
        await Assert.ThrowsAsync<NotFoundException>(() =>
            new ChangerStatutOffrePubliqueCommandHandler(_offres, _unitOfWork, Evaluation(), _temps)
                .Handle(new ChangerStatutOffrePubliqueCommand(Guid.NewGuid(), StatutOffrePublique.Ecartee, null), CancellationToken.None));
    }
}
