using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;

namespace JobTracker.Application.Dtos;

/// <summary>Pièce jointe à un diplôme, sans son contenu.</summary>
/// <param name="Id">Identifiant de la pièce.</param>
/// <param name="Type">Nature de la pièce.</param>
/// <param name="NomFichier">Nom du fichier d'origine.</param>
/// <param name="TypeContenu">Type MIME réel (PDF ou image).</param>
/// <param name="TailleOctets">Taille du fichier.</param>
/// <param name="AjouteeLeUtc">Date d'ajout (UTC).</param>
public sealed record PieceDiplomeDto(
    Guid Id,
    TypePieceDiplome Type,
    string NomFichier,
    string TypeContenu,
    int TailleOctets,
    DateTime AjouteeLeUtc);

/// <summary>Diplôme du profil avec ses pièces et ce qui manque à son dossier.</summary>
/// <param name="Id">Identifiant du diplôme.</param>
/// <param name="Titre">Intitulé.</param>
/// <param name="Etablissement">Établissement.</param>
/// <param name="Pays">Pays d'obtention.</param>
/// <param name="AnneeObtention">Année d'obtention, si connue.</param>
/// <param name="Niveau">Niveau tel que délivré.</param>
/// <param name="Domaine">Domaine d'études, si précisé.</param>
/// <param name="NiveauEquivalence">Repère québécois de l'évaluation comparative (diplôme étranger).</param>
/// <param name="EstObtenuAuCanada">Vrai si aucune équivalence n'est requise.</param>
/// <param name="NiveauReconnu">Niveau reconnu au Québec, ou <c>null</c> s'il reste à établir.</param>
/// <param name="Pieces">Pièces jointes, la plus récente d'abord.</param>
/// <param name="Manques">Ce qui manque au dossier (vide s'il est complet).</param>
public sealed record DiplomeDto(
    Guid Id,
    string Titre,
    string Etablissement,
    string Pays,
    int? AnneeObtention,
    NiveauScolaire Niveau,
    string? Domaine,
    NiveauScolaire? NiveauEquivalence,
    bool EstObtenuAuCanada,
    NiveauScolaire? NiveauReconnu,
    IReadOnlyList<PieceDiplomeDto> Pieces,
    IReadOnlyList<ManqueDossierDiplome> Manques)
{
    /// <summary>Construit le DTO d'un diplôme à partir de ses pièces (déjà sans contenu).</summary>
    public static DiplomeDto Depuis(Diplome diplome, IReadOnlyList<PieceDiplomeDto> pieces)
    {
        ArgumentNullException.ThrowIfNull(diplome);
        ArgumentNullException.ThrowIfNull(pieces);

        return new DiplomeDto(
            diplome.Id,
            diplome.Titre,
            diplome.Etablissement,
            diplome.Pays,
            diplome.AnneeObtention,
            diplome.Niveau,
            diplome.Domaine,
            diplome.NiveauEquivalence,
            diplome.EstObtenuAuCanada,
            diplome.NiveauReconnu,
            pieces.OrderByDescending(p => p.AjouteeLeUtc).ToList(),
            diplome.Manques(pieces.Select(p => p.Type)));
    }
}

/// <summary>Tous les diplômes du profil et ce qu'on en retient pour juger de l'admissibilité.</summary>
/// <param name="Diplomes">Diplômes, du plus récent au plus ancien (ceux en cours, sans année, en tête).</param>
/// <param name="NiveauLePlusEleve">Plus haut niveau reconnu au Québec, ou <c>null</c> si aucun.</param>
/// <param name="DossiersIncomplets">Nombre de diplômes auxquels il manque une pièce ou un repère.</param>
public sealed record DossierDiplomesDto(
    IReadOnlyList<DiplomeDto> Diplomes,
    NiveauScolaire? NiveauLePlusEleve,
    int DossiersIncomplets);

/// <summary>Fichier d'une pièce, pour le téléchargement.</summary>
/// <param name="NomFichier">Nom d'origine.</param>
/// <param name="TypeContenu">Type MIME réel.</param>
/// <param name="Contenu">Contenu.</param>
public sealed record FichierPieceDiplomeDto(string NomFichier, string TypeContenu, byte[] Contenu);

/// <summary>
/// Ce que l'IA a lu dans un document, pour préremplir la fiche d'un diplôme. Rien n'est enregistré : l'utilisateur
/// vérifie et confirme. Chaque champ vaut <c>null</c> quand le document ne permet pas de le lire.
/// </summary>
/// <param name="TypePiece">Nature probable du document.</param>
/// <param name="Titre">Intitulé lu.</param>
/// <param name="Etablissement">Établissement lu.</param>
/// <param name="Pays">Pays lu ou déduit de l'établissement.</param>
/// <param name="AnneeObtention">Année d'obtention lue.</param>
/// <param name="Niveau">Niveau du diplôme.</param>
/// <param name="Domaine">Domaine d'études.</param>
/// <param name="NiveauEquivalence">Repère québécois, si le document est une évaluation comparative.</param>
/// <param name="DiplomeCorrespondantId">Diplôme déjà enregistré auquel ce document se rattache probablement.</param>
public sealed record LectureDiplomeDto(
    TypePieceDiplome? TypePiece,
    string? Titre,
    string? Etablissement,
    string? Pays,
    int? AnneeObtention,
    NiveauScolaire? Niveau,
    string? Domaine,
    NiveauScolaire? NiveauEquivalence,
    Guid? DiplomeCorrespondantId);
