using JobTracker.Domain.Enums;

namespace JobTracker.Api.Contracts;

/// <summary>Fiche d'un diplôme, à la création comme à la modification.</summary>
/// <param name="Titre">Intitulé.</param>
/// <param name="Etablissement">Établissement.</param>
/// <param name="Pays">Pays d'obtention.</param>
/// <param name="AnneeObtention">Année d'obtention, si connue.</param>
/// <param name="Niveau">Niveau tel que délivré.</param>
/// <param name="Domaine">Domaine d'études, facultatif.</param>
/// <param name="NiveauEquivalence">Repère québécois de l'évaluation comparative (diplôme étranger).</param>
public sealed record DiplomeRequete(
    string Titre,
    string Etablissement,
    string Pays,
    int? AnneeObtention,
    NiveauScolaire Niveau,
    string? Domaine,
    NiveauScolaire? NiveauEquivalence);
