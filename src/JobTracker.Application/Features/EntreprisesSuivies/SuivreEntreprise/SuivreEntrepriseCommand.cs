using MediatR;

namespace JobTracker.Application.Features.EntreprisesSuivies.SuivreEntreprise;

/// <summary>
/// Commande qui ajoute une entreprise aux entreprises suivies. Si une entreprise suivie porte déjà ce nom
/// (même nom normalisé), son identifiant est retourné et rien n'est créé.
/// </summary>
public sealed record SuivreEntrepriseCommand(string Nom) : IRequest<Guid>;
