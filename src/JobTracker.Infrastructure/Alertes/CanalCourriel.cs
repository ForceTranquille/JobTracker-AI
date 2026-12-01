using System.Net;
using System.Net.Mail;
using System.Net.Mime;
using JobTracker.Application.Abstractions.Alertes;
using JobTracker.Application.Dtos;
using Microsoft.Extensions.Options;

namespace JobTracker.Infrastructure.Alertes;

/// <summary>Envoie l'alerte par courriel (SMTP), en texte et en HTML.</summary>
public sealed class CanalCourriel(IOptions<OptionsCourriel> options) : ICanalAlerte
{
    /// <summary>Nom du canal.</summary>
    public const string NomCanal = "Courriel";

    /// <inheritdoc />
    public string Nom => NomCanal;

    /// <inheritdoc />
    public async Task EnvoyerAsync(IReadOnlyList<OffreAlerte> offres, int seuil, CancellationToken cancellationToken)
    {
        using var message = ConstruireMessage(offres, seuil, options.Value);
        await EnvoyerMessageAsync(message, cancellationToken);
    }

    /// <inheritdoc />
    public async Task EnvoyerRecapitulatifAsync(RecapitulatifDto recapitulatif, CancellationToken cancellationToken)
    {
        using var message = ConstruireRecapitulatif(recapitulatif, options.Value);
        await EnvoyerMessageAsync(message, cancellationToken);
    }

    /// <summary>Construit le courriel du récapitulatif sans l'envoyer.</summary>
    public static MailMessage ConstruireRecapitulatif(RecapitulatifDto recapitulatif, OptionsCourriel configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var message = new MailMessage(
            new MailAddress(configuration.De.Trim(), "JobTracker-AI"),
            new MailAddress(configuration.A.Trim()))
        {
            Subject = $"JobTracker-AI · {MessageRecapitulatif.Titre(recapitulatif)}",
            Body = MessageRecapitulatif.CorpsTexte(recapitulatif),
            IsBodyHtml = false,
            SubjectEncoding = System.Text.Encoding.UTF8,
            BodyEncoding = System.Text.Encoding.UTF8,
        };
        message.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(
            MessageRecapitulatif.CorpsHtml(recapitulatif), System.Text.Encoding.UTF8, MediaTypeNames.Text.Html));
        return message;
    }

    private async Task EnvoyerMessageAsync(MailMessage message, CancellationToken cancellationToken)
    {
        var configuration = options.Value;
        using var client = new SmtpClient(configuration.Hote.Trim(), configuration.Port)
        {
            EnableSsl = configuration.Ssl,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            Timeout = 30_000,
        };

        if (!string.IsNullOrWhiteSpace(configuration.Utilisateur))
        {
            client.UseDefaultCredentials = false;
            client.Credentials = new NetworkCredential(configuration.Utilisateur.Trim(), configuration.MotDePasse);
        }

        try
        {
            await client.SendMailAsync(message, cancellationToken);
        }
        catch (SmtpException ex)
        {
            // Message clair sans le mot de passe ; l'exception d'origine reste disponible pour le journal.
            throw new InvalidOperationException(
                $"envoi refusé par {configuration.Hote}:{configuration.Port} ({ex.StatusCode}) : {ex.Message}", ex);
        }
    }

    /// <summary>Construit le courriel (sujet, texte et HTML) sans l'envoyer.</summary>
    public static MailMessage ConstruireMessage(IReadOnlyList<OffreAlerte> offres, int seuil, OptionsCourriel configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var message = new MailMessage(
            new MailAddress(configuration.De.Trim(), "JobTracker-AI"),
            new MailAddress(configuration.A.Trim()))
        {
            Subject = $"JobTracker-AI · {MessageAlerte.Titre(offres, seuil)}",
            Body = MessageAlerte.CorpsTexte(offres, seuil),
            IsBodyHtml = false,
            SubjectEncoding = System.Text.Encoding.UTF8,
            BodyEncoding = System.Text.Encoding.UTF8,
        };
        message.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(
            MessageAlerte.CorpsHtml(offres, seuil), System.Text.Encoding.UTF8, MediaTypeNames.Text.Html));
        return message;
    }
}
