using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Common;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using JobTracker.Domain.Services;
using JobTracker.Domain.ValueObjects;
using MediatR;

namespace JobTracker.Application.Features.OffresSuggerees.AjouterOffreSuggeree;

/// <summary>
/// Ajoute une offre suggérée aux candidatures, en une seule transaction.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Entreprise : celle qui porte déjà ce nom (casse ignorée), sinon une nouvelle.</item>
/// <item>Offre d'emploi : titre, lieu, URL, salaire, date de publication et compétences de la suggestion ;
/// description = extrait + « Source : {source} — {url} » ; temps plein et présentiel par défaut (modifiables).</item>
/// <item>Candidature : statut <c>Brouillon</c>, note « Ajoutée depuis les offres suggérées ({source}). », score de
/// la suggestion recopié ; à défaut, calculé si un profil existe et que l'offre a des compétences.</item>
/// </list>
/// Les objets valeur (salaire, compétences, score) sont recréés : EF Core ne permet pas qu'une même instance
/// appartienne à deux entités.
/// </remarks>
/// <exception cref="NotFoundException">Si l'offre suggérée n'existe pas.</exception>
/// <exception cref="DomainException">Si l'offre suggérée a déjà été ajoutée.</exception>
public sealed class AjouterOffreSuggereeCommandHandler(
    IOffreSuggereeRepository offreSuggereeRepository,
    IEntrepriseRepository entrepriseRepository,
    IOffreEmploiRepository offreEmploiRepository,
    ICandidatureRepository candidatureRepository,
    IProfilRepository profilRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRequestHandler<AjouterOffreSuggereeCommand, OffreSuggereeAjouteeDto>
{
    /// <inheritdoc />
    public async Task<OffreSuggereeAjouteeDto> Handle(
        AjouterOffreSuggereeCommand request,
        CancellationToken cancellationToken)
    {
        var suggestion = await offreSuggereeRepository.ObtenirParIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(OffreSuggeree), request.Id);

        if (suggestion.Statut == StatutSuggestion.Ajoutee)
        {
            throw new DomainException("Cette offre suggérée a déjà été ajoutée à vos candidatures.");
        }

        var entreprise = await entrepriseRepository.TrouverParNomAsync(suggestion.NomEntreprise, cancellationToken);
        if (entreprise is null)
        {
            entreprise = Entreprise.Creer(suggestion.NomEntreprise);
            await entrepriseRepository.AjouterAsync(entreprise, cancellationToken);
        }

        var offre = OffreEmploi.Creer(
            suggestion.Titre,
            ConstruireDescription(suggestion),
            entreprise.Id,
            TypeEmploi.TempsPlein,
            ModeTravail.Presentiel,
            suggestion.Url,
            suggestion.Lieu,
            suggestion.Salaire is { } salaire ? Salaire.Creer(salaire.Minimum, salaire.Maximum, salaire.Devise) : null,
            suggestion.DatePublication);

        foreach (var competence in suggestion.Competences)
        {
            offre.AjouterCompetence(
                CompetenceRequise.Creer(competence.Nom, competence.Importance, competence.AnneesMinimum));
        }

        var candidature = Candidature.Creer(offre.Id);
        candidature.ModifierNotes($"Ajoutée depuis les offres suggérées ({suggestion.Source}).");

        var score = await DeterminerScoreAsync(suggestion, offre, cancellationToken);
        if (score is not null)
        {
            candidature.EnregistrerScore(score);
        }

        suggestion.MarquerAjoutee(candidature.Id);

        await offreEmploiRepository.AjouterAsync(offre, cancellationToken);
        await candidatureRepository.AjouterAsync(candidature, cancellationToken);
        await unitOfWork.SauvegarderAsync(cancellationToken);

        return new OffreSuggereeAjouteeDto(candidature.Id, offre.Id);
    }

    /// <summary>Extrait de l'offre suivi de la mention de la source et du lien d'origine.</summary>
    public static string ConstruireDescription(OffreSuggeree suggestion)
    {
        ArgumentNullException.ThrowIfNull(suggestion);

        var source = $"Source : {suggestion.Source} — {suggestion.Url}";
        return string.IsNullOrWhiteSpace(suggestion.Extrait) ? source : $"{suggestion.Extrait}\n\n{source}";
    }

    /// <summary>Copie du score de la suggestion ; à défaut, score calculé sur l'offre créée (si possible).</summary>
    private async Task<ScoreCorrespondance?> DeterminerScoreAsync(
        OffreSuggeree suggestion,
        OffreEmploi offre,
        CancellationToken cancellationToken)
    {
        if (suggestion.Score is { } score)
        {
            return ScoreCorrespondance.Creer(score.Valeur, score.PointsForts, score.Manques, score.CalculeLeUtc);
        }

        if (offre.Competences.Count == 0)
        {
            return null;
        }

        var profil = await profilRepository.ObtenirAsync(cancellationToken);
        if (profil is null)
        {
            return null;
        }

        var resultat = CalculateurCorrespondance.Calculer(profil, offre);
        return ScoreCorrespondance.Creer(
            resultat.Valeur,
            resultat.PointsForts,
            resultat.Manques,
            timeProvider.GetUtcNow().UtcDateTime);
    }
}
