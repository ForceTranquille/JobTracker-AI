using JobTracker.Application.Abstractions.Offres;

namespace JobTracker.Application.Tests.Fakes;

/// <summary>
/// Source d'offres factice : résultats fixés par le test pour chaque couple mots-clés × lieu (ou pour tous),
/// critères reçus mémorisés et pannes simulées par lieu.
/// </summary>
public sealed class FakeFournisseurOffres : IFournisseurOffres
{
    /// <inheritdoc />
    public string Nom { get; set; } = "Test";

    /// <summary>Offres renvoyées pour toute recherche.</summary>
    public List<OffreExterne> Offres { get; } = [];

    /// <summary>Lieux pour lesquels la recherche échoue.</summary>
    public HashSet<string> LieuxEnPanne { get; } = new(StringComparer.Ordinal);

    /// <summary>Critères reçus, dans l'ordre des appels.</summary>
    public List<CritereRecherche> Criteres { get; } = [];

    /// <summary>Pays pris en charge ; <c>null</c> pour tous.</summary>
    public HashSet<string>? PaysPris { get; set; }

    /// <inheritdoc />
    public bool PrendEnCharge(string pays) => PaysPris is null || PaysPris.Contains(pays);

    /// <inheritdoc />
    public Task<IReadOnlyList<OffreExterne>> RechercherAsync(
        CritereRecherche critere,
        CancellationToken cancellationToken = default)
    {
        Criteres.Add(critere);
        if (LieuxEnPanne.Contains(critere.Lieu))
        {
            throw new FournisseurOffresIndisponibleException($"Source simulée en panne pour {critere.Lieu}.");
        }

        return Task.FromResult<IReadOnlyList<OffreExterne>>(Offres.ToList());
    }
}
