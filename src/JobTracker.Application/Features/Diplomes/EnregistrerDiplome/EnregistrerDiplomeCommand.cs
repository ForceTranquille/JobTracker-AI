using JobTracker.Application.Dtos;
using JobTracker.Domain.Enums;
using MediatR;

namespace JobTracker.Application.Features.Diplomes.EnregistrerDiplome;

/// <summary>Commande qui crée un diplôme, ou modifie celui dont l'identifiant est donné.</summary>
/// <param name="Id">Diplôme à modifier ; <c>null</c> pour en créer un.</param>
/// <param name="Titre">Intitulé (obligatoire).</param>
/// <param name="Etablissement">Établissement (obligatoire).</param>
/// <param name="Pays">Pays d'obtention (obligatoire).</param>
/// <param name="AnneeObtention">Année d'obtention, si connue.</param>
/// <param name="Niveau">Niveau tel que délivré.</param>
/// <param name="Domaine">Domaine d'études, facultatif.</param>
/// <param name="NiveauEquivalence">Repère québécois de l'évaluation comparative, pour un diplôme étranger.</param>
public sealed record EnregistrerDiplomeCommand(
    Guid? Id,
    string Titre,
    string Etablissement,
    string Pays,
    int? AnneeObtention,
    NiveauScolaire Niveau,
    string? Domaine,
    NiveauScolaire? NiveauEquivalence) : IRequest<DiplomeDto>;
