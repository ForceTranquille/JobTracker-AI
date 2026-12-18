using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Services;
using JobTracker.Domain.ValueObjects;

namespace JobTracker.Application.Features.Candidatures.CalculerScore;

/// <summary>
/// Remet à jour les scores déjà calculés quand l'offre ou le profil change, pour qu'un score affiché ne soit jamais
/// périmé. Le calcul est déterministe et sans IA (<see cref="CalculateurCorrespondance"/>) : il ne coûte rien.
/// </summary>
/// <remarks>
/// Seules les candidatures qui ont déjà un score et qui ne sont pas terminées sont touchées : un score jamais
/// demandé reste absent, et celui d'une démarche close garde la valeur qu'il avait. Les changements sont
/// enregistrés par l'appelant, avec le reste de sa modification.
/// </remarks>
public sealed class ActualisateurScores(
    ICandidatureRepository candidatureRepository,
    IOffreEmploiRepository offreEmploiRepository,
    IProfilRepository profilRepository,
    TimeProvider timeProvider)
{
    /// <summary>
    /// Recalcule les scores des candidatures liées à cette offre. Retourne le nombre de scores qui ont changé (un
    /// score identique n'est pas réécrit).
    /// </summary>
    public async Task<int> ActualiserPourOffreAsync(OffreEmploi offre, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(offre);
        var profil = await profilRepository.ObtenirAsync(cancellationToken);
        if (profil is null)
        {
            return 0;
        }

        var candidatures = (await candidatureRepository.ListerPourMiseAJourAsync(offre.Id, cancellationToken))
            .Where(AActualiser);
        return Actualiser(profil, candidatures.Select(c => (c, offre)));
    }

    /// <summary>Recalcule les scores de toutes les candidatures en cours, avec ce profil.</summary>
    public async Task<int> ActualiserPourProfilAsync(Profil profil, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(profil);
        var candidatures = (await candidatureRepository.ListerPourMiseAJourAsync(null, cancellationToken))
            .Where(AActualiser)
            .ToList();
        if (candidatures.Count == 0)
        {
            return 0;
        }

        var offres = (await offreEmploiRepository.ListerAsync(null, cancellationToken)).ToDictionary(o => o.Id);
        return Actualiser(
            profil,
            candidatures.Where(c => offres.ContainsKey(c.OffreEmploiId)).Select(c => (c, offres[c.OffreEmploiId])));
    }

    private static bool AActualiser(Candidature candidature) => candidature.Score is not null && !candidature.EstTerminee;

    private int Actualiser(Profil profil, IEnumerable<(Candidature Candidature, OffreEmploi Offre)> paires)
    {
        var maintenant = timeProvider.GetUtcNow().UtcDateTime;
        var nombre = 0;
        foreach (var (candidature, offre) in paires)
        {
            var resultat = CalculateurCorrespondance.Calculer(profil, offre);
            // Score inchangé : on ne touche à rien, pour ne pas faire passer la candidature pour « active à l'instant ».
            if (candidature.Score is { } actuel
                && actuel.Valeur == resultat.Valeur
                && actuel.PointsForts.SequenceEqual(resultat.PointsForts)
                && actuel.Manques.SequenceEqual(resultat.Manques))
            {
                continue;
            }

            candidature.EnregistrerScore(
                ScoreCorrespondance.Creer(resultat.Valeur, resultat.PointsForts, resultat.Manques, maintenant));
            nombre++;
        }

        return nombre;
    }
}
