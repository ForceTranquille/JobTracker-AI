using JobTracker.Application.Abstractions.Alertes;

namespace JobTracker.Application.Tests.Fakes;

/// <summary>Service d'alertes factice : mémorise les alertes envoyées et peut simuler un canal en panne.</summary>
public sealed class FakeServiceAlertes : IServiceAlertes
{
    /// <summary>Alertes reçues (offres et seuil), dans l'ordre.</summary>
    public List<(IReadOnlyList<OffreAlerte> Offres, int Seuil)> Envoyees { get; } = [];

    /// <summary>Messages d'échec retournés à chaque envoi (canal en panne simulé).</summary>
    public List<string> EchecsRetournes { get; } = [];

    /// <inheritdoc />
    public IReadOnlyList<string> Canaux { get; set; } = ["Faux canal"];

    /// <inheritdoc />
    public Task<IReadOnlyList<string>> EnvoyerAsync(
        IReadOnlyList<OffreAlerte> offres,
        int seuil,
        CancellationToken cancellationToken = default)
    {
        Envoyees.Add((offres, seuil));
        return Task.FromResult<IReadOnlyList<string>>(EchecsRetournes.ToList());
    }
}
