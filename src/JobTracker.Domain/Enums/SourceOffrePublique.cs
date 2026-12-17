namespace JobTracker.Domain.Enums;

/// <summary>Comment une offre de la fonction publique est arrivée dans JobTracker.</summary>
public enum SourceOffrePublique
{
    /// <summary>Saisie ou collée à la main.</summary>
    Manuelle,

    /// <summary>Importée d'une alerte courriel d'Emplois en ligne.</summary>
    AlerteCourriel,
}
