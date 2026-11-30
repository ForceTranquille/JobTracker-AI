namespace JobTracker.Infrastructure.Alertes;

/// <summary>
/// Envoi des alertes par courriel (SMTP), section <c>Alertes:Courriel</c>. Le mot de passe va dans les secrets
/// utilisateur, jamais dans appsettings.json.
/// </summary>
/// <remarks>
/// Outlook.com n'accepte plus l'authentification SMTP par mot de passe : pour envoyer, utilisez un service SMTP
/// (Brevo, gratuit jusqu'à 300 courriels par jour) ou Gmail avec un mot de passe d'application. Le destinataire
/// (<see cref="A"/>) peut être votre adresse Outlook.
/// </remarks>
public sealed class OptionsCourriel
{
    /// <summary>Nom de la section de configuration.</summary>
    public const string Section = "Alertes:Courriel";

    /// <summary>Active le canal (il faut aussi <see cref="Hote"/>, <see cref="De"/> et <see cref="A"/>).</summary>
    public bool Active { get; set; }

    /// <summary>Serveur SMTP, ex. smtp-relay.brevo.com ou smtp.gmail.com.</summary>
    public string Hote { get; set; } = string.Empty;

    /// <summary>Port SMTP (587 avec STARTTLS).</summary>
    public int Port { get; set; } = 587;

    /// <summary>Chiffrement TLS de la connexion (STARTTLS).</summary>
    public bool Ssl { get; set; } = true;

    /// <summary>Identifiant SMTP ; vide pour un serveur sans authentification.</summary>
    public string Utilisateur { get; set; } = string.Empty;

    /// <summary>Mot de passe ou clé SMTP (secrets utilisateur).</summary>
    public string MotDePasse { get; set; } = string.Empty;

    /// <summary>Adresse de l'expéditeur (autorisée par le service SMTP).</summary>
    public string De { get; set; } = string.Empty;

    /// <summary>Adresse qui reçoit les alertes.</summary>
    public string A { get; set; } = string.Empty;

    /// <summary>Vrai si le canal est actif et a le minimum pour envoyer.</summary>
    public bool EstConfiguree =>
        Active && !string.IsNullOrWhiteSpace(Hote) && !string.IsNullOrWhiteSpace(De) && !string.IsNullOrWhiteSpace(A);
}
