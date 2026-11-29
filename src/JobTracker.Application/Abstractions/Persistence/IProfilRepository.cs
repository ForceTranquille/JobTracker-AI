using JobTracker.Domain.Entities;

namespace JobTracker.Application.Abstractions.Persistence;

/// <summary>
/// Dépôt du profil du chercheur d'emploi. L'application est mono-utilisateur pour l'instant :
/// il existe au plus un profil.
/// </summary>
public interface IProfilRepository
{
    /// <summary>Retourne le profil, avec ses compétences, ou <c>null</c> s'il n'a pas encore été créé.</summary>
    Task<Profil?> ObtenirAsync(CancellationToken cancellationToken = default);

    /// <summary>Ajoute le profil (enregistré lors de <see cref="IUnitOfWork.SauvegarderAsync"/>).</summary>
    Task AjouterAsync(Profil profil, CancellationToken cancellationToken = default);
}
