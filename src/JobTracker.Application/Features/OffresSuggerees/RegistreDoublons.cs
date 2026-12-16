using JobTracker.Domain.Entities;
using JobTracker.Domain.Services;

namespace JobTracker.Application.Features.OffresSuggerees;

/// <summary>
/// Offres déjà connues, indexées par leur <see cref="SignatureOffre"/>, pour reconnaître une même annonce venue
/// d'une autre source.
/// </summary>
/// <remarks>
/// Seules les offres collectées depuis <see cref="JoursFenetre"/> jours comptent : une annonce republiée après
/// plus longtemps est traitée comme une nouvelle offre.
/// </remarks>
public sealed class RegistreDoublons
{
    /// <summary>Ancienneté maximale (en jours) d'une offre enregistrée pour qu'une nouvelle soit son doublon.</summary>
    public const int JoursFenetre = 45;

    private readonly Dictionary<string, List<Entree>> _parCle = new(StringComparer.Ordinal);

    private sealed record Entree(SignatureOffre Signature, string Source, OffreSuggeree? Offre);

    /// <summary>Registre des offres enregistrées depuis <see cref="JoursFenetre"/> jours.</summary>
    public static RegistreDoublons Construire(IEnumerable<OffreSuggeree> offres, DateTime maintenantUtc)
    {
        ArgumentNullException.ThrowIfNull(offres);
        var depuis = maintenantUtc.AddDays(-JoursFenetre);
        var registre = new RegistreDoublons();
        foreach (var offre in offres.Where(o => o.CollecteeLeUtc >= depuis).OrderBy(o => o.CollecteeLeUtc))
        {
            registre.Ajouter(SignatureOffre.Calculer(offre.Titre, offre.NomEntreprise, offre.Lieu), offre.Source, offre);
        }

        return registre;
    }

    /// <summary>Ajoute une offre (sans effet si elle n'a pas d'empreinte).</summary>
    public void Ajouter(SignatureOffre? signature, string source, OffreSuggeree? offre = null)
    {
        if (signature is null)
        {
            return;
        }

        if (!_parCle.TryGetValue(signature.Cle, out var entrees))
        {
            entrees = [];
            _parCle[signature.Cle] = entrees;
        }

        entrees.Add(new Entree(signature, source, offre));
    }

    /// <summary>
    /// Vrai si une offre d'une autre source porte la même empreinte. Deux offres de la même source, avec des
    /// identifiants différents, restent distinctes (deux postes ouverts, par exemple).
    /// </summary>
    public bool ExisteDansUneAutreSource(SignatureOffre? signature, string source) =>
        Trouver(signature, e => !string.Equals(e.Source, source, StringComparison.OrdinalIgnoreCase)) is not null;

    /// <summary>Première offre enregistrée (toutes sources) qui porte la même empreinte, ou <c>null</c>.</summary>
    public OffreSuggeree? TrouverOffre(SignatureOffre? signature) =>
        Trouver(signature, e => e.Offre is not null)?.Offre;

    private Entree? Trouver(SignatureOffre? signature, Func<Entree, bool> filtre)
    {
        if (signature is null || !_parCle.TryGetValue(signature.Cle, out var entrees))
        {
            return null;
        }

        return entrees.FirstOrDefault(e => filtre(e) && e.Signature.Correspond(signature));
    }
}
