using JobTracker.Application.Abstractions.Alertes;
using JobTracker.Application.Common.Options;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Options;

namespace JobTracker.Application.Features.Alertes.TesterAlertes;

/// <summary>
/// Gère <see cref="TesterAlertesCommand"/> : envoie une offre fictive, clairement marquée comme un essai.
/// </summary>
public sealed class TesterAlertesCommandHandler(
    IServiceAlertes serviceAlertes,
    IOptions<OptionsAlertes> options) : IRequestHandler<TesterAlertesCommand, TestAlertesDto>
{
    /// <summary>Offre fictive envoyée par l'essai.</summary>
    public static readonly OffreAlerte OffreEssai = new(
        "Essai JobTracker-AI : développeur full stack .NET / Angular",
        "Entreprise fictive",
        "Montréal, QC",
        92,
        "https://forcetranquille.github.io/",
        "Essai",
        "Alerte d'essai",
        ModeTravail.Hybride);

    /// <inheritdoc />
    public async Task<TestAlertesDto> Handle(TesterAlertesCommand request, CancellationToken cancellationToken)
    {
        if (serviceAlertes.Canaux.Count == 0)
        {
            return new TestAlertesDto(
                [],
                ["Aucun canal d'alerte n'est configuré : renseignez Alertes:Courriel ou Alertes:Ntfy (voir README)."]);
        }

        var erreurs = await serviceAlertes.EnvoyerAsync([OffreEssai], options.Value.SeuilScore, cancellationToken);
        return new TestAlertesDto(serviceAlertes.Canaux, erreurs);
    }
}
