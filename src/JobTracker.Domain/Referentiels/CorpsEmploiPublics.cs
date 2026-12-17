using System.Collections.ObjectModel;
using JobTracker.Domain.Enums;

namespace JobTracker.Domain.Referentiels;

/// <summary>
/// Corps d'emploi de la fonction publique du Québec qui correspondent au profil (TI et gestion documentaire), avec
/// leur condition de scolarité habituelle. Ce sont des repères : chaque offre précise ses propres conditions, et
/// c'est elle qui fait foi.
/// </summary>
public static class CorpsEmploiPublics
{
    /// <summary>Code du corps « autre », pour une offre qui n'entre dans aucun corps connu.</summary>
    public const string CodeAutre = "autre";

    /// <summary>Corps connus, dans l'ordre d'affichage.</summary>
    public static readonly IReadOnlyList<CorpsEmploiPublic> Tous = new ReadOnlyCollection<CorpsEmploiPublic>(
    [
        new(
            "technicien-informatique",
            "Technicienne ou technicien en informatique",
            "Technique",
            NiveauScolaire.Aec,
            ExperiencePeutCompenser: true,
            "DEC en informatique, ou AEC pertinente d'au moins un an d'études (grade stagiaire)."),
        new(
            "technicien-administration",
            "Technicienne ou technicien en administration (gestion documentaire)",
            "Technique",
            NiveauScolaire.Dec,
            ExperiencePeutCompenser: true,
            "DEC pertinent ; certaines offres acceptent une AEC ou une expérience équivalente."),
        new(
            "agent-secretariat",
            "Agente ou agent de secrétariat",
            "Bureau",
            NiveauScolaire.Secondaire,
            ExperiencePeutCompenser: true,
            "Diplôme d'études secondaires (DES) ou équivalent."),
        new(
            "analyste-informatique",
            "Analyste en informatique (professionnel)",
            "Professionnel",
            NiveauScolaire.Baccalaureat,
            ExperiencePeutCompenser: true,
            "Baccalauréat pertinent (16 années de scolarité) ; selon l'offre, une expérience pertinente peut compenser des années d'études."),
        new(
            "conseiller-ia",
            "Conseillère ou conseiller en intelligence artificielle (professionnel)",
            "Professionnel",
            NiveauScolaire.Baccalaureat,
            ExperiencePeutCompenser: true,
            "Baccalauréat en informatique, génie ou mathématiques ; vérifiez si l'expérience peut compenser."),
        new(
            CodeAutre,
            "Autre corps d'emploi",
            "Autre",
            null,
            ExperiencePeutCompenser: true,
            "Conditions propres à l'offre : lisez la section « Exigences » de l'annonce."),
    ]);

    /// <summary>Retourne le corps demandé, ou null s'il est inconnu.</summary>
    public static CorpsEmploiPublic? Trouver(string? code) =>
        string.IsNullOrWhiteSpace(code)
            ? null
            : Tous.FirstOrDefault(c => string.Equals(c.Code, code.Trim(), StringComparison.OrdinalIgnoreCase));
}

/// <summary>Corps d'emploi et sa condition de scolarité habituelle.</summary>
/// <param name="Code">Identifiant stable (ex. « technicien-informatique »).</param>
/// <param name="Libelle">Nom affiché.</param>
/// <param name="Categorie">Catégorie d'emploi (Technique, Professionnel, Bureau…).</param>
/// <param name="NiveauMinimum">Niveau scolaire habituellement exigé ; null si inconnu.</param>
/// <param name="ExperiencePeutCompenser">Vrai si l'expérience peut, selon l'offre, compenser une scolarité plus faible.</param>
/// <param name="Conditions">Conditions habituelles, en clair.</param>
public sealed record CorpsEmploiPublic(
    string Code,
    string Libelle,
    string Categorie,
    NiveauScolaire? NiveauMinimum,
    bool ExperiencePeutCompenser,
    string Conditions);
