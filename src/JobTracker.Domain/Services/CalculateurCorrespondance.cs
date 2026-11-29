using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using JobTracker.Domain.ValueObjects;

namespace JobTracker.Domain.Services;

/// <summary>
/// Calcule le score de correspondance (0 à 100) entre un profil et une offre d'emploi, sans IA ni dépendance :
/// le calcul est déterministe et explicable.
/// </summary>
/// <remarks>
/// <para>
/// Trois parts, chacune entre 0 et 1, sont pondérées :
/// compétences obligatoires (<see cref="PoidsObligatoires"/>), compétences souhaitées (<see cref="PoidsSouhaitees"/>)
/// et expérience (<see cref="PoidsExperience"/>).
/// </para>
/// <para>
/// Part des compétences = somme des crédits / nombre de compétences de la catégorie. Une compétence trouvée dans
/// le profil (voir <see cref="ComparateurCompetences"/>) vaut 1 ; elle vaut <see cref="CreditExperienceInsuffisante"/>
/// si l'offre demande plus d'années que le profil n'en a pour cette compétence ; une compétence absente vaut 0.
/// </para>
/// <para>
/// Part de l'expérience = min(1, années du profil / années exigées), où les années exigées sont le maximum des
/// <see cref="CompetenceRequise.AnneesMinimum"/> de l'offre ; sans exigence, la part vaut 1.
/// </para>
/// <para>
/// Si une catégorie de compétences est vide (aucune souhaitée, par exemple), son poids est redistribué
/// proportionnellement : on divise la somme pondérée par la somme des poids applicables.
/// Une offre sans aucune compétence obtient 0, avec le message <see cref="MessageOffreSansCompetence"/>.
/// </para>
/// </remarks>
public static class CalculateurCorrespondance
{
    /// <summary>Poids des compétences obligatoires.</summary>
    public const double PoidsObligatoires = 0.60;

    /// <summary>Poids des compétences souhaitées.</summary>
    public const double PoidsSouhaitees = 0.25;

    /// <summary>Poids de l'expérience.</summary>
    public const double PoidsExperience = 0.15;

    /// <summary>Crédit d'une compétence présente dont les années d'expérience sont insuffisantes.</summary>
    public const double CreditExperienceInsuffisante = 0.5;

    /// <summary>Message renvoyé pour une offre sans compétence.</summary>
    public const string MessageOffreSansCompetence =
        "Aucune compétence extraite de l'offre : lancez l'analyse de l'offre.";

    /// <summary>
    /// Calcule la correspondance entre le profil et l'offre.
    /// </summary>
    public static ResultatCorrespondance Calculer(Profil profil, OffreEmploi offre)
    {
        ArgumentNullException.ThrowIfNull(profil);
        ArgumentNullException.ThrowIfNull(offre);

        return Calculer(profil, offre.Competences);
    }

    /// <summary>
    /// Calcule la correspondance entre le profil et une liste de compétences demandées (celles d'une offre
    /// d'emploi ou d'une offre suggérée). Les éléments <c>null</c> sont ignorés.
    /// </summary>
    public static ResultatCorrespondance Calculer(Profil profil, IEnumerable<CompetenceRequise> competences)
    {
        ArgumentNullException.ThrowIfNull(profil);
        ArgumentNullException.ThrowIfNull(competences);

        var demandees = competences.Where(c => c is not null).ToList();
        if (demandees.Count == 0)
        {
            return new ResultatCorrespondance(0, [], [MessageOffreSansCompetence], []);
        }

        var pointsForts = new List<string>();
        var manques = new List<string>();
        var competencesManquantes = new List<string>();

        var partObligatoires = EvaluerCompetences(
            demandees.Where(c => c.Importance == ImportanceCompetence.Obligatoire),
            profil,
            pointsForts,
            manques,
            competencesManquantes);

        var partSouhaitees = EvaluerCompetences(
            demandees.Where(c => c.Importance == ImportanceCompetence.Souhaitee),
            profil,
            pointsForts,
            manques,
            competencesManquantes);

        var partExperience = EvaluerExperience(profil, demandees, manques);

        var sommePonderee = PoidsExperience * partExperience;
        var sommePoids = PoidsExperience;

        if (partObligatoires is { } obligatoires)
        {
            sommePonderee += PoidsObligatoires * obligatoires;
            sommePoids += PoidsObligatoires;
        }

        if (partSouhaitees is { } souhaitees)
        {
            sommePonderee += PoidsSouhaitees * souhaitees;
            sommePoids += PoidsSouhaitees;
        }

        var valeur = (int)Math.Round(100 * sommePonderee / sommePoids, MidpointRounding.AwayFromZero);
        valeur = Math.Clamp(valeur, ScoreCorrespondance.ValeurMin, ScoreCorrespondance.ValeurMax);

        return new ResultatCorrespondance(
            valeur,
            pointsForts.AsReadOnly(),
            manques.AsReadOnly(),
            competencesManquantes.AsReadOnly());
    }

    /// <summary>
    /// Évalue une catégorie de compétences demandées.
    /// </summary>
    /// <returns>La part (0 à 1), ou <c>null</c> si la catégorie est vide (poids à redistribuer).</returns>
    private static double? EvaluerCompetences(
        IEnumerable<CompetenceRequise> exigences,
        Profil profil,
        List<string> pointsForts,
        List<string> manques,
        List<string> competencesManquantes)
    {
        var credits = 0d;
        var nombre = 0;

        foreach (var exigence in exigences)
        {
            nombre++;
            var libelle = exigence.Importance == ImportanceCompetence.Obligatoire ? "obligatoire" : "souhaitée";
            var correspondance = ComparateurCompetences.TrouverCorrespondance(profil.Competences, exigence.Nom);

            if (correspondance is null)
            {
                manques.Add($"{exigence.Nom} ({libelle})");
                competencesManquantes.Add(exigence.Nom);
                continue;
            }

            if (exigence.AnneesMinimum is { } minimum && correspondance.AnneesExperience < minimum)
            {
                credits += CreditExperienceInsuffisante;
                manques.Add($"{exigence.Nom} : {DecrireEcart(minimum, correspondance.AnneesExperience)}");
                continue;
            }

            credits += 1;
            pointsForts.Add($"{exigence.Nom} ({libelle})");
        }

        return nombre == 0 ? null : credits / nombre;
    }

    /// <summary>
    /// Évalue l'expérience globale par rapport au plus grand nombre d'années exigé (liste non vide).
    /// </summary>
    private static double EvaluerExperience(
        Profil profil,
        IReadOnlyList<CompetenceRequise> competences,
        List<string> manques)
    {
        var anneesExigees = competences.Max(c => c.AnneesMinimum);
        if (anneesExigees is not { } exigees || exigees <= 0 || profil.AnneesExperience >= exigees)
        {
            return 1;
        }

        manques.Add($"Expérience : {DecrireEcart(exigees, profil.AnneesExperience)}");
        return (double)profil.AnneesExperience / exigees;
    }

    /// <summary>Ex. « 5 ans demandés, 3 ans au profil » (« an » au singulier pour 0 et 1).</summary>
    private static string DecrireEcart(int demandees, int auProfil) =>
        $"{Annees(demandees)} demandé{(demandees > 1 ? "s" : string.Empty)}, {Annees(auProfil)} au profil";

    private static string Annees(int nombre) => nombre > 1 ? $"{nombre} ans" : $"{nombre} an";
}
