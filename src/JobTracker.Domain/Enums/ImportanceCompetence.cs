namespace JobTracker.Domain.Enums;

/// <summary>
/// Niveau d'exigence d'une compétence dans une offre d'emploi.
/// </summary>
public enum ImportanceCompetence
{
    /// <summary>Compétence indispensable.</summary>
    Obligatoire,

    /// <summary>Compétence appréciée mais non indispensable.</summary>
    Souhaitee,
}
