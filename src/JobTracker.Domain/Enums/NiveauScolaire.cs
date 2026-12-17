namespace JobTracker.Domain.Enums;

/// <summary>
/// Niveau d'un diplôme selon le système scolaire québécois. Pour un diplôme obtenu hors du Canada, c'est le repère
/// donné par l'évaluation comparative du MIFI qui compte. L'ordre des valeurs sert à comparer deux niveaux.
/// </summary>
public enum NiveauScolaire
{
    /// <summary>Diplôme d'études secondaires (DES) ou équivalent.</summary>
    Secondaire = 1,

    /// <summary>Attestation d'études collégiales (AEC).</summary>
    Aec = 2,

    /// <summary>Diplôme d'études collégiales (DEC).</summary>
    Dec = 3,

    /// <summary>Certificat ou microprogramme universitaire de premier cycle.</summary>
    CertificatUniversitaire = 4,

    /// <summary>Baccalauréat (premier cycle universitaire).</summary>
    Baccalaureat = 5,

    /// <summary>Maîtrise ou DESS (deuxième cycle).</summary>
    Maitrise = 6,

    /// <summary>Doctorat (troisième cycle).</summary>
    Doctorat = 7,
}
