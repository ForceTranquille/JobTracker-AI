using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Dtos;
using JobTracker.Application.Features.Candidatures.CalculerScore;
using JobTracker.Domain.Entities;
using JobTracker.Domain.ValueObjects;
using MediatR;

namespace JobTracker.Application.Features.Profils.CreerOuMettreAJourProfil;

/// <summary>
/// Crée ou met à jour le profil unique du chercheur d'emploi.
/// </summary>
public sealed class CreerOuMettreAJourProfilCommandHandler(
    IProfilRepository profilRepository,
    ActualisateurScores actualisateurScores,
    IUnitOfWork unitOfWork) : IRequestHandler<CreerOuMettreAJourProfilCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Guid> Handle(CreerOuMettreAJourProfilCommand request, CancellationToken cancellationToken)
    {
        var profil = await profilRepository.ObtenirAsync(cancellationToken);

        if (profil is null)
        {
            profil = Profil.Creer(request.NomComplet, request.Titre, request.ResumeCv, request.AnneesExperience);
            AjouterCompetences(profil, request.Competences);
            await profilRepository.AjouterAsync(profil, cancellationToken);
        }
        else
        {
            profil.ModifierIdentite(request.NomComplet, request.Titre, request.AnneesExperience);
            profil.MettreAJourCv(request.ResumeCv);

            if (request.Competences is not null)
            {
                foreach (var existante in profil.Competences.ToList())
                {
                    profil.RetirerCompetence(existante.Nom);
                }

                AjouterCompetences(profil, request.Competences);
            }
        }

        if (request.Coordonnees is { } coordonnees)
        {
            profil.ModifierCoordonnees(
                coordonnees.Courriel,
                coordonnees.Telephone,
                coordonnees.Localite,
                coordonnees.LinkedIn,
                coordonnees.SiteWeb);
        }

        // Compétences ou années changées : les scores déjà affichés suivent le nouveau profil.
        await actualisateurScores.ActualiserPourProfilAsync(profil, cancellationToken);
        await unitOfWork.SauvegarderAsync(cancellationToken);
        return profil.Id;
    }

    private static void AjouterCompetences(Profil profil, IReadOnlyList<CompetenceDto>? competences)
    {
        if (competences is null)
        {
            return;
        }

        foreach (var competence in competences)
        {
            profil.AjouterCompetence(Competence.Creer(competence.Nom, competence.AnneesExperience));
        }
    }
}
