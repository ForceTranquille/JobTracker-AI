namespace JobTracker.Domain.Enums;

/// <summary>
/// Étapes du cycle de vie d'une candidature.
/// </summary>
public enum StatutCandidature
{
    /// <summary>Candidature en préparation, pas encore envoyée.</summary>
    Brouillon,

    /// <summary>Candidature envoyée à l'employeur.</summary>
    Postulee,

    /// <summary>Au moins une entrevue est en cours ou planifiée.</summary>
    Entrevue,

    /// <summary>Une offre d'emploi a été reçue.</summary>
    Offre,

    /// <summary>L'offre a été acceptée (état final).</summary>
    Acceptee,

    /// <summary>La candidature a été refusée (état final).</summary>
    Refusee,

    /// <summary>Le candidat a abandonné la démarche (état final).</summary>
    Abandonnee,
}
