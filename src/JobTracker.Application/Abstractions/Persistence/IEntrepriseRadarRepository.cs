using JobTracker.Domain.Entities;

namespace JobTracker.Application.Abstractions.Persistence;

/// <summary>
/// Dépôt des entreprises gardées sous le radar (favoris).
/// </summary>
public interface IEntrepriseRadarRepository
{
    /// <summary>Retourne tous les favoris, suivis pour modification, triés par nom.</summary>
    Task<IReadOnlyList<EntrepriseRadar>> ListerAsync(CancellationToken cancellationToken = default);

    /// <summary>Retourne le favori portant cet identifiant (suivi), ou <c>null</c>.</summary>
    Task<EntrepriseRadar?> ObtenirParIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Ajoute un favori (enregistré lors de <see cref="IUnitOfWork.SauvegarderAsync"/>).</summary>
    Task AjouterAsync(EntrepriseRadar entreprise, CancellationToken cancellationToken = default);

    /// <summary>Retire un favori (effectif lors de <see cref="IUnitOfWork.SauvegarderAsync"/>).</summary>
    void Supprimer(EntrepriseRadar entreprise);
}
