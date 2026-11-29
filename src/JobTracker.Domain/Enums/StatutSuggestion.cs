namespace JobTracker.Domain.Enums;

/// <summary>
/// État d'une offre suggérée (collectée automatiquement) dans la boîte de réception des suggestions.
/// </summary>
public enum StatutSuggestion
{
    /// <summary>Offre collectée, pas encore traitée.</summary>
    Nouvelle,

    /// <summary>Offre écartée par l'utilisateur (peut être restaurée).</summary>
    Ignoree,

    /// <summary>Offre ajoutée aux candidatures (état final).</summary>
    Ajoutee,
}
