namespace JobTracker.Domain.Enums;

/// <summary>Ce qui manque au dossier d'un diplôme pour qu'on puisse le joindre à une candidature.</summary>
public enum ManqueDossierDiplome
{
    /// <summary>Aucune copie du diplôme n'est jointe.</summary>
    PieceDiplome,

    /// <summary>Diplôme obtenu hors du Canada sans évaluation comparative jointe.</summary>
    Equivalence,

    /// <summary>Diplôme obtenu hors du Canada sans repère scolaire québécois saisi.</summary>
    NiveauEquivalence,

    /// <summary>Aucun relevé de notes joint (souvent demandé, rarement obligatoire).</summary>
    ReleveNotes,
}
