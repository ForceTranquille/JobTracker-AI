using JobTracker.Domain.Enums;

namespace JobTracker.Domain.Services;

/// <summary>
/// Score de priorité (0 à 100) d'une offre de la fonction publique : par quelle offre commencer. Il combine
/// l'admissibilité (60 points au plus) et l'urgence de la date limite (40 points au plus). Calcul sans IA, pour
/// qu'on puisse toujours dire pourquoi une offre passe devant une autre.
/// </summary>
public static class PrioriteOffrePublique
{
    /// <summary>Calcule le score ; une offre expirée, écartée ou déjà envoyée vaut 0.</summary>
    /// <param name="verdict">Admissibilité de l'offre.</param>
    /// <param name="statut">Statut de l'offre.</param>
    /// <param name="joursRestants">Jours restants pour postuler ; null sans date limite.</param>
    /// <param name="expiree">Vrai si l'inscription est terminée.</param>
    public static int Calculer(VerdictAdmissibilite verdict, StatutOffrePublique statut, int? joursRestants, bool expiree)
    {
        if (expiree || statut != StatutOffrePublique.AEtudier)
        {
            return 0;
        }

        var admissibilite = verdict switch
        {
            VerdictAdmissibilite.Admissible => 60,
            VerdictAdmissibilite.AVerifier => 35,
            _ => 5,
        };

        var urgence = joursRestants switch
        {
            null => 10,
            <= 3 => 40,
            <= 7 => 30,
            <= 14 => 20,
            _ => 10,
        };

        return admissibilite + urgence;
    }
}
