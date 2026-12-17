namespace JobTracker.Domain.Enums;

/// <summary>Admissibilité du profil à une offre de la fonction publique, d'après ses diplômes et son expérience.</summary>
public enum VerdictAdmissibilite
{
    /// <summary>Le niveau reconnu et l'expérience répondent aux conditions du corps d'emploi.</summary>
    Admissible,

    /// <summary>Une condition reste à vérifier dans l'offre (équivalence, expérience qui compense, corps inconnu).</summary>
    AVerifier,

    /// <summary>Le niveau reconnu est sous le minimum et l'expérience ne peut pas le compenser.</summary>
    NonAdmissible,
}
