using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.FonctionPublique.ImporterAlerteCourriel;

/// <summary>Commande qui importe les offres d'une alerte courriel d'Emplois en ligne.</summary>
/// <param name="Contenu">Courriel enregistré (.eml), page HTML ou texte copié.</param>
public sealed record ImporterAlerteCourrielCommand(byte[] Contenu) : IRequest<ResultatImportAlerteDto>;
