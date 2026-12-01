using JobTracker.Application.Dtos;
using JobTracker.Domain.Entities;

namespace JobTracker.Application.Abstractions.Persistence;

/// <summary>
/// Dépôt du gabarit Word du CV (au plus un gabarit).
/// </summary>
public interface IGabaritCvRepository
{
    /// <summary>Retourne le gabarit, contenu compris (suivi pour modification), ou <c>null</c>.</summary>
    Task<GabaritCv?> ObtenirAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Retourne le nom, la taille et la date du gabarit sans charger son contenu, ou <c>null</c> s'il n'y en a pas.
    /// </summary>
    Task<GabaritCvDto?> ObtenirInfoAsync(CancellationToken cancellationToken = default);

    /// <summary>Ajoute le gabarit (enregistré lors de <see cref="IUnitOfWork.SauvegarderAsync"/>).</summary>
    Task AjouterAsync(GabaritCv gabarit, CancellationToken cancellationToken = default);

    /// <summary>Retire le gabarit (effectif lors de <see cref="IUnitOfWork.SauvegarderAsync"/>).</summary>
    void Supprimer(GabaritCv gabarit);
}
