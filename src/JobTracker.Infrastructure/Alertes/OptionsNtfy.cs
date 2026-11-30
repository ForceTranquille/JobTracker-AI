namespace JobTracker.Infrastructure.Alertes;

/// <summary>
/// Notifications push sur le téléphone avec ntfy (application gratuite, iPhone et Android), section
/// <c>Alertes:Ntfy</c>.
/// </summary>
/// <remarks>
/// Sur ntfy.sh, un sujet est public pour qui connaît son nom : choisissez un nom long et imprévisible
/// (ex. jobtracker-rabi-7f3k9q2x) et gardez-le dans les secrets utilisateur.
/// </remarks>
public sealed class OptionsNtfy
{
    /// <summary>Nom de la section de configuration.</summary>
    public const string Section = "Alertes:Ntfy";

    /// <summary>Serveur ntfy par défaut.</summary>
    public const string ServeurParDefaut = "https://ntfy.sh/";

    /// <summary>Active le canal (il faut aussi <see cref="Sujet"/>).</summary>
    public bool Active { get; set; }

    /// <summary>Adresse du serveur ntfy.</summary>
    public string Serveur { get; set; } = ServeurParDefaut;

    /// <summary>Sujet auquel l'application ntfy du téléphone est abonnée.</summary>
    public string Sujet { get; set; } = string.Empty;

    /// <summary>Jeton d'accès, seulement pour un serveur ou un sujet protégé.</summary>
    public string Jeton { get; set; } = string.Empty;

    /// <summary>Vrai si le canal est actif et a un sujet.</summary>
    public bool EstConfiguree => Active && !string.IsNullOrWhiteSpace(Sujet);
}
