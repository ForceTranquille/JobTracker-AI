using JobTracker.Domain.Enums;
using JobTracker.Domain.Referentiels;

namespace JobTracker.Domain.Services;

/// <summary>
/// Juge l'admissibilité du profil à une offre de la fonction publique avec des règles simples et explicables :
/// niveau reconnu au Québec contre le minimum du corps d'emploi, puis expérience exigée. Dans le doute, le
/// verdict est « à vérifier » plutôt que « non admissible » : une offre ne doit pas disparaître à tort.
/// </summary>
public static class EvaluateurAdmissibilite
{
    /// <summary>Évalue l'admissibilité.</summary>
    /// <param name="corps">Corps d'emploi de l'offre.</param>
    /// <param name="anneesExperienceExigees">Années d'expérience exigées par l'offre, si elle le précise.</param>
    /// <param name="niveauReconnu">Plus haut niveau reconnu au Québec parmi les diplômes, ou null.</param>
    /// <param name="equivalenceEnAttente">Vrai si un diplôme étranger attend encore son repère québécois.</param>
    /// <param name="anneesExperience">Années d'expérience du profil.</param>
    public static ResultatAdmissibilite Evaluer(
        CorpsEmploiPublic corps,
        int? anneesExperienceExigees,
        NiveauScolaire? niveauReconnu,
        bool equivalenceEnAttente,
        int anneesExperience)
    {
        ArgumentNullException.ThrowIfNull(corps);

        if (corps.NiveauMinimum is not { } minimum)
        {
            return new(VerdictAdmissibilite.AVerifier, "Corps d'emploi non répertorié : lisez les exigences de l'offre.");
        }

        if (niveauReconnu is null)
        {
            return equivalenceEnAttente
                ? new(VerdictAdmissibilite.AVerifier, "Saisissez le repère de votre évaluation comparative pour savoir si vous êtes admissible.")
                : new(VerdictAdmissibilite.AVerifier, "Ajoutez vos diplômes pour connaître votre admissibilité.");
        }

        if (niveauReconnu < minimum)
        {
            var exige = Libelle(minimum);
            if (equivalenceEnAttente)
            {
                return new(VerdictAdmissibilite.AVerifier, $"Le poste demande un {exige} : le repère de votre diplôme étranger, encore à saisir, pourrait suffire.");
            }

            return corps.ExperiencePeutCompenser && anneesExperience > 0
                ? new(VerdictAdmissibilite.AVerifier, $"Le poste demande habituellement un {exige} : vérifiez si vos {anneesExperience} ans d'expérience peuvent compenser.")
                : new(VerdictAdmissibilite.NonAdmissible, $"Le poste demande un {exige} ; votre niveau reconnu est {Libelle(niveauReconnu.Value)}.");
        }

        if (anneesExperienceExigees is { } exigees && anneesExperience < exigees)
        {
            return new(VerdictAdmissibilite.AVerifier, $"L'offre demande {exigees} ans d'expérience ; votre profil en compte {anneesExperience}.");
        }

        var raison = $"Votre {Libelle(niveauReconnu.Value)} répond à l'exigence ({Libelle(minimum)} ou plus)";
        return new(VerdictAdmissibilite.Admissible, equivalenceEnAttente ? raison + ", d'après vos diplômes canadiens." : raison + ".");
    }

    /// <summary>Nom court d'un niveau, dans une phrase (« AEC », « baccalauréat »).</summary>
    public static string Libelle(NiveauScolaire niveau) => niveau switch
    {
        NiveauScolaire.Secondaire => "DES",
        NiveauScolaire.Aec => "AEC",
        NiveauScolaire.Dec => "DEC",
        NiveauScolaire.CertificatUniversitaire => "certificat universitaire",
        NiveauScolaire.Baccalaureat => "baccalauréat",
        NiveauScolaire.Maitrise => "maîtrise",
        NiveauScolaire.Doctorat => "doctorat",
        _ => niveau.ToString(),
    };
}

/// <summary>Verdict d'admissibilité et sa raison en une phrase.</summary>
/// <param name="Verdict">Admissible, à vérifier ou non admissible.</param>
/// <param name="Raison">Explication affichée sous le badge.</param>
public sealed record ResultatAdmissibilite(VerdictAdmissibilite Verdict, string Raison);
