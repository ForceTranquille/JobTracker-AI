namespace JobTracker.Domain.Enums;

/// <summary>Nature d'une pièce jointe à un diplôme.</summary>
public enum TypePieceDiplome
{
    /// <summary>Le diplôme lui-même (ou l'attestation de réussite).</summary>
    Diplome,

    /// <summary>Évaluation comparative des études effectuées hors du Québec (MIFI).</summary>
    Equivalence,

    /// <summary>Relevé de notes.</summary>
    ReleveNotes,

    /// <summary>Autre document (attestation de stage, traduction certifiée…).</summary>
    Autre,
}
