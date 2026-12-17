using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Temps;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using JobTracker.Domain.Services;

namespace JobTracker.Application.Features.FonctionPublique;

/// <summary>
/// Calcule l'admissibilité et la priorité des offres pour aujourd'hui, à partir des diplômes et du profil du moment.
/// </summary>
public sealed class EvaluationOffres(
    IDiplomeRepository diplomes,
    IProfilRepository profils,
    TimeProvider temps)
{
    /// <summary>Ce qu'il faut savoir du profil pour juger une offre.</summary>
    /// <param name="NiveauReconnu">Plus haut niveau reconnu.</param>
    /// <param name="EquivalenceEnAttente">Un diplôme étranger attend son repère.</param>
    /// <param name="AnneesExperience">Années d'expérience.</param>
    /// <param name="Aujourdhui">Date locale du jour.</param>
    public sealed record Contexte(NiveauScolaire? NiveauReconnu, bool EquivalenceEnAttente, int AnneesExperience, DateOnly Aujourdhui);

    /// <summary>Lit les diplômes et le profil une seule fois, pour évaluer plusieurs offres.</summary>
    public async Task<Contexte> ChargerAsync(CancellationToken cancellationToken)
    {
        var liste = await diplomes.ListerAsync(cancellationToken);
        var profil = await profils.ObtenirAsync(cancellationToken);
        return new Contexte(
            liste.Max(d => d.NiveauReconnu),
            liste.Any(d => !d.EstObtenuAuCanada && d.NiveauEquivalence is null),
            profil?.AnneesExperience ?? 0,
            temps.Aujourdhui());
    }

    /// <summary>Construit le DTO d'une offre, évaluée dans ce contexte.</summary>
    public static OffreFonctionPubliqueDto Evaluer(OffreFonctionPublique offre, Contexte contexte)
    {
        ArgumentNullException.ThrowIfNull(offre);
        ArgumentNullException.ThrowIfNull(contexte);

        var resultat = EvaluateurAdmissibilite.Evaluer(
            offre.Corps,
            offre.AnneesExperienceExigees,
            contexte.NiveauReconnu,
            contexte.EquivalenceEnAttente,
            contexte.AnneesExperience);
        var expiree = offre.EstExpiree(contexte.Aujourdhui);
        var jours = offre.JoursRestants(contexte.Aujourdhui);

        return new OffreFonctionPubliqueDto(
            offre.Id,
            offre.Titre,
            offre.Organisme,
            CorpsEmploiDto.Depuis(offre.Corps),
            offre.Lieu,
            offre.NumeroOffre,
            offre.Url,
            offre.DebutInscription,
            offre.FinInscription,
            offre.AnneesExperienceExigees,
            offre.Exigences,
            offre.Statut,
            offre.Source,
            offre.DateCandidature,
            offre.CreatedAtUtc,
            resultat.Verdict,
            resultat.Raison,
            jours,
            expiree,
            PrioriteOffrePublique.Calculer(resultat.Verdict, offre.Statut, jours, expiree));
    }
}
