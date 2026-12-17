using JobTracker.Domain.Enums;
using JobTracker.Domain.Referentiels;

namespace JobTracker.Application.Dtos;

/// <summary>Corps d'emploi et sa condition de scolarité habituelle.</summary>
/// <param name="Code">Identifiant stable.</param>
/// <param name="Libelle">Nom affiché.</param>
/// <param name="Categorie">Technique, Professionnel, Bureau…</param>
/// <param name="NiveauMinimum">Niveau habituellement exigé.</param>
/// <param name="Conditions">Conditions habituelles, en clair.</param>
public sealed record CorpsEmploiDto(
    string Code,
    string Libelle,
    string Categorie,
    NiveauScolaire? NiveauMinimum,
    string Conditions)
{
    /// <summary>Construit le DTO d'un corps du référentiel.</summary>
    public static CorpsEmploiDto Depuis(CorpsEmploiPublic corps)
    {
        ArgumentNullException.ThrowIfNull(corps);
        return new(corps.Code, corps.Libelle, corps.Categorie, corps.NiveauMinimum, corps.Conditions);
    }
}

/// <summary>Offre de la fonction publique avec son admissibilité et sa priorité, calculées pour aujourd'hui.</summary>
/// <param name="Id">Identifiant.</param>
/// <param name="Titre">Titre de l'emploi.</param>
/// <param name="Organisme">Ministère ou organisme.</param>
/// <param name="Corps">Corps d'emploi.</param>
/// <param name="Lieu">Lieu de travail.</param>
/// <param name="NumeroOffre">Numéro sur la plateforme.</param>
/// <param name="Url">Adresse de l'offre.</param>
/// <param name="DebutInscription">Début de l'inscription.</param>
/// <param name="FinInscription">Dernier jour pour postuler ; null sans date limite.</param>
/// <param name="AnneesExperienceExigees">Expérience exigée.</param>
/// <param name="Exigences">Exigences recopiées de l'offre.</param>
/// <param name="Statut">Où en est l'utilisateur.</param>
/// <param name="Source">Saisie manuelle ou alerte courriel.</param>
/// <param name="DateCandidature">Date du dépôt de la candidature.</param>
/// <param name="AjouteeLeUtc">Date d'ajout dans JobTracker.</param>
/// <param name="Verdict">Admissible, à vérifier ou non admissible.</param>
/// <param name="Raison">Pourquoi, en une phrase.</param>
/// <param name="JoursRestants">Jours restants pour postuler ; null sans date limite ou une fois expirée.</param>
/// <param name="Expiree">Vrai si l'inscription est terminée (l'offre est archivée).</param>
/// <param name="Priorite">Score de priorité de 0 à 100.</param>
public sealed record OffreFonctionPubliqueDto(
    Guid Id,
    string Titre,
    string Organisme,
    CorpsEmploiDto Corps,
    string? Lieu,
    string? NumeroOffre,
    string? Url,
    DateOnly? DebutInscription,
    DateOnly? FinInscription,
    int? AnneesExperienceExigees,
    string? Exigences,
    StatutOffrePublique Statut,
    SourceOffrePublique Source,
    DateOnly? DateCandidature,
    DateTime AjouteeLeUtc,
    VerdictAdmissibilite Verdict,
    string Raison,
    int? JoursRestants,
    bool Expiree,
    int Priorite);

/// <summary>Offres de la fonction publique, actives d'abord, et ce qu'on sait du profil pour les juger.</summary>
/// <param name="Offres">Offres à l'étude classées par priorité, puis les autres (envoyées, écartées, expirées).</param>
/// <param name="NiveauReconnu">Plus haut niveau reconnu au Québec.</param>
/// <param name="AnneesExperience">Années d'expérience du profil.</param>
/// <param name="Corps">Corps d'emploi connus.</param>
public sealed record FonctionPubliqueDto(
    IReadOnlyList<OffreFonctionPubliqueDto> Offres,
    NiveauScolaire? NiveauReconnu,
    int AnneesExperience,
    IReadOnlyList<CorpsEmploiDto> Corps);

/// <summary>Résultat de l'importation d'une alerte courriel.</summary>
/// <param name="Ajoutees">Offres ajoutées, évaluées.</param>
/// <param name="DejaPresentes">Offres de l'alerte déjà dans JobTracker (ignorées).</param>
/// <param name="Lues">Offres trouvées dans l'alerte.</param>
public sealed record ResultatImportAlerteDto(
    IReadOnlyList<OffreFonctionPubliqueDto> Ajoutees,
    int DejaPresentes,
    int Lues);
