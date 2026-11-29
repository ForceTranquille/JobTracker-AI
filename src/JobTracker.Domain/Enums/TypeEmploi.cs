namespace JobTracker.Domain.Enums;

/// <summary>
/// Type de contrat proposé par une offre d'emploi.
/// </summary>
public enum TypeEmploi
{
    /// <summary>Emploi à temps plein.</summary>
    TempsPlein,

    /// <summary>Emploi à temps partiel.</summary>
    TempsPartiel,

    /// <summary>Contrat à durée déterminée ou mandat.</summary>
    Contrat,

    /// <summary>Stage.</summary>
    Stage,
}
