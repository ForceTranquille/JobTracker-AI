using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.FonctionPublique.EnregistrerOffrePublique;

/// <summary>Commande qui crée une offre de la fonction publique, ou modifie celle dont l'identifiant est donné.</summary>
/// <param name="Id">Offre à modifier ; <c>null</c> pour en créer une.</param>
/// <param name="Titre">Titre de l'emploi.</param>
/// <param name="Organisme">Ministère ou organisme.</param>
/// <param name="CodeCorps">Code du corps d'emploi.</param>
/// <param name="Lieu">Lieu de travail.</param>
/// <param name="NumeroOffre">Numéro sur la plateforme.</param>
/// <param name="Url">Adresse de l'offre.</param>
/// <param name="DebutInscription">Début de l'inscription.</param>
/// <param name="FinInscription">Dernier jour pour postuler.</param>
/// <param name="AnneesExperienceExigees">Expérience exigée.</param>
/// <param name="Exigences">Exigences recopiées de l'offre.</param>
public sealed record EnregistrerOffrePubliqueCommand(
    Guid? Id,
    string Titre,
    string Organisme,
    string CodeCorps,
    string? Lieu,
    string? NumeroOffre,
    string? Url,
    DateOnly? DebutInscription,
    DateOnly? FinInscription,
    int? AnneesExperienceExigees,
    string? Exigences) : IRequest<OffreFonctionPubliqueDto>;
