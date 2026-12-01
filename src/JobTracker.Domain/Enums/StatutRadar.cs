namespace JobTracker.Domain.Enums;

/// <summary>
/// Où en est la démarche auprès d'une entreprise gardée sous le radar.
/// </summary>
public enum StatutRadar
{
    /// <summary>Entreprise repérée, personne n'a encore été contacté.</summary>
    AContacter,

    /// <summary>Un recruteur ou la direction RH a été contacté.</summary>
    Contactee,

    /// <summary>Une candidature (spontanée ou sur une offre) a été envoyée.</summary>
    CandidatureEnvoyee,

    /// <summary>Échanges en cours : réponse reçue, appel ou entrevue prévue.</summary>
    EnDiscussion,

    /// <summary>Entreprise écartée : pas d'ouverture ou pas d'intérêt.</summary>
    PasPourMoi,
}
