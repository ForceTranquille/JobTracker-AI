using JobTracker.Domain.Entities;

namespace JobTracker.Application.Abstractions.Persistence;

/// <summary>Dépôt des offres de la fonction publique.</summary>
public interface IOffreFonctionPubliqueRepository
{
    /// <summary>Retourne toutes les offres (sans suivi des modifications).</summary>
    Task<IReadOnlyList<OffreFonctionPublique>> ListerAsync(CancellationToken cancellationToken = default);

    /// <summary>Retourne l'offre (suivie pour modification), ou <c>null</c>.</summary>
    Task<OffreFonctionPublique?> ObtenirAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Vrai si une offre porte déjà ce numéro ou cette adresse (pour ne pas importer deux fois).</summary>
    Task<bool> ExisteAsync(string? numeroOffre, string? url, CancellationToken cancellationToken = default);

    /// <summary>Ajoute une offre (enregistrée lors de <see cref="IUnitOfWork.SauvegarderAsync"/>).</summary>
    Task AjouterAsync(OffreFonctionPublique offre, CancellationToken cancellationToken = default);

    /// <summary>Retire une offre (effectif lors de <see cref="IUnitOfWork.SauvegarderAsync"/>).</summary>
    void Supprimer(OffreFonctionPublique offre);
}
