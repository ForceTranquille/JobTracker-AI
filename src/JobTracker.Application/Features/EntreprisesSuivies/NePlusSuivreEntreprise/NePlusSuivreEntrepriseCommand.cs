using MediatR;

namespace JobTracker.Application.Features.EntreprisesSuivies.NePlusSuivreEntreprise;

/// <summary>Commande qui retire une entreprise des entreprises suivies.</summary>
public sealed record NePlusSuivreEntrepriseCommand(Guid Id) : IRequest;
