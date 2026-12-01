namespace JobTracker.Domain.Enums;

/// <summary>
/// Nature d'une étape de la chronologie d'une entreprise sous le radar : ce que la timeline affiche (icône, couleur)
/// et ce qui fait avancer le statut de la démarche.
/// </summary>
public enum EtapeRadar
{
    /// <summary>Note libre (« Vu son stand au salon de l'emploi »).</summary>
    Note,

    /// <summary>Lettre de motivation envoyée.</summary>
    LettreEnvoyee,

    /// <summary>CV envoyé.</summary>
    CvEnvoye,

    /// <summary>Courriel envoyé (candidature spontanée, prise de contact).</summary>
    CourrielEnvoye,

    /// <summary>Appel ou message à un recruteur.</summary>
    Appel,

    /// <summary>Relance faite.</summary>
    Relance,

    /// <summary>Réponse reçue de l'entreprise.</summary>
    ReponseRecue,

    /// <summary>Entretien passé ou fixé.</summary>
    Entretien,

    /// <summary>Offre d'emploi reçue.</summary>
    OffreRecue,

    /// <summary>Refus de l'entreprise.</summary>
    Refus,

    /// <summary>Changement de statut, ajouté par l'application.</summary>
    ChangementStatut,
}
