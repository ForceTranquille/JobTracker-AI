namespace JobTracker.Domain.Enums;

/// <summary>Où en est l'utilisateur avec une offre de la fonction publique.</summary>
public enum StatutOffrePublique
{
    /// <summary>Offre notée, candidature pas encore déposée.</summary>
    AEtudier,

    /// <summary>Candidature déposée sur la plateforme d'emplois du gouvernement.</summary>
    CandidatureEnvoyee,

    /// <summary>Offre écartée par l'utilisateur.</summary>
    Ecartee,
}
