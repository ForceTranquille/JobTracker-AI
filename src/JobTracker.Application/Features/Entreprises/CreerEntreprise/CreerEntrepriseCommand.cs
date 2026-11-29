using MediatR;

namespace JobTracker.Application.Features.Entreprises.CreerEntreprise;

/// <summary>
/// Commande de création d'une entreprise. Retourne l'identifiant de l'entreprise créée.
/// </summary>
public sealed record CreerEntrepriseCommand(
    string Nom,
    string? Ville = null,
    string? Secteur = null,
    string? SiteWeb = null) : IRequest<Guid>;
