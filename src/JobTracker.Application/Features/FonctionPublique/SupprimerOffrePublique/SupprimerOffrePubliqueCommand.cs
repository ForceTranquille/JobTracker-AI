using MediatR;

namespace JobTracker.Application.Features.FonctionPublique.SupprimerOffrePublique;

/// <summary>Commande qui supprime une offre de la fonction publique.</summary>
/// <param name="Id">Offre à supprimer.</param>
public sealed record SupprimerOffrePubliqueCommand(Guid Id) : IRequest;
