using JobTracker.Domain.Enums;

namespace JobTracker.Application.Abstractions.Ia;

/// <summary>
/// Informations lues par l'IA dans un diplôme, une évaluation comparative ou un relevé de notes. Chaque champ vaut
/// <c>null</c> quand le document ne permet pas de le lire avec assurance.
/// </summary>
/// <param name="TypePiece">Nature du document.</param>
/// <param name="Titre">Intitulé du diplôme.</param>
/// <param name="Etablissement">Établissement qui l'a délivré.</param>
/// <param name="Pays">Pays de l'établissement.</param>
/// <param name="AnneeObtention">Année d'obtention.</param>
/// <param name="Niveau">Niveau du diplôme dans le système québécois le plus proche.</param>
/// <param name="Domaine">Domaine d'études.</param>
/// <param name="NiveauEquivalence">Repère québécois indiqué par une évaluation comparative.</param>
public sealed record DocumentDiplomeLu(
    TypePieceDiplome? TypePiece,
    string? Titre,
    string? Etablissement,
    string? Pays,
    int? AnneeObtention,
    NiveauScolaire? Niveau,
    string? Domaine,
    NiveauScolaire? NiveauEquivalence)
{
    /// <summary>Lecture vide : rien n'a pu être lu, l'utilisateur remplit la fiche lui-même.</summary>
    public static DocumentDiplomeLu Vide { get; } = new(null, null, null, null, null, null, null, null);
}
