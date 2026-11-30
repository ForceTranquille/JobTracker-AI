using JobTracker.Domain.Common;
using JobTracker.Domain.Referentiels;

namespace JobTracker.Domain.Entities;

/// <summary>
/// Veille personnalisée : recherche d'offres par mots-clés (ex. « C# back-end », « Angular front-end »,
/// « full stack .NET »), dans un pays et, au besoin, dans quelques villes. Chaque veille active est
/// exécutée par la collecte des offres suggérées.
/// </summary>
public sealed class Veille : BaseEntity
{
    /// <summary>Longueur maximale du nom.</summary>
    public const int LongueurMaxNom = 100;

    /// <summary>Longueur maximale des mots-clés.</summary>
    public const int LongueurMaxMotsCles = 200;

    /// <summary>Longueur maximale d'une ville.</summary>
    public const int LongueurMaxLieu = 100;

    /// <summary>Nombre maximal de villes par veille (maîtrise du nombre de recherches).</summary>
    public const int NombreMaxLieux = 12;

    /// <summary>Constructeur réservé à EF Core.</summary>
    private Veille()
    {
    }

    /// <summary>Nom affiché (ex. « C# back-end »), repris sur chaque offre trouvée.</summary>
    public string Nom { get; private set; } = null!;

    /// <summary>Mots-clés transmis aux sources d'offres (ex. « développeur C# back-end »).</summary>
    public string MotsCles { get; private set; } = null!;

    /// <summary>Code du pays (voir <see cref="PaysRecherche"/>).</summary>
    public string Pays { get; private set; } = PaysRecherche.ParDefaut;

    /// <summary>Villes recherchées ; vide pour tout le pays.</summary>
    public IReadOnlyList<string> Lieux { get; private set; } = [];

    /// <summary>Indique si la veille est exécutée par la collecte.</summary>
    public bool Active { get; private set; }

    /// <summary>Crée une veille validée.</summary>
    /// <exception cref="DomainException">Si un champ est vide, trop long, ou si le pays est inconnu.</exception>
    public static Veille Creer(string nom, string motsCles, string? pays, IEnumerable<string>? lieux, bool active = true)
    {
        var veille = new Veille();
        veille.Appliquer(nom, motsCles, pays, lieux, active);
        return veille;
    }

    /// <summary>Remplace tous les champs de la veille.</summary>
    /// <exception cref="DomainException">Si un champ est vide, trop long, ou si le pays est inconnu.</exception>
    public void Modifier(string nom, string motsCles, string? pays, IEnumerable<string>? lieux, bool active)
    {
        Appliquer(nom, motsCles, pays, lieux, active);
        MarquerModifie();
    }

    private void Appliquer(string nom, string motsCles, string? pays, IEnumerable<string>? lieux, bool active)
    {
        var code = PaysRecherche.Normaliser(pays);
        if (!PaysRecherche.EstConnu(code))
        {
            throw new DomainException($"Le pays « {pays} » n'est pas pris en charge par les veilles.");
        }

        var villes = (lieux ?? Enumerable.Empty<string>())
            .Where(l => !string.IsNullOrWhiteSpace(l))
            .Select(l => Guard.AgainstLongueurMax(l.Trim(), LongueurMaxLieu, nameof(Lieux)))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (villes.Count > NombreMaxLieux)
        {
            throw new DomainException($"Une veille ne peut pas compter plus de {NombreMaxLieux} villes.");
        }

        Nom = Guard.AgainstNullOrWhiteSpace(nom, nameof(Nom), LongueurMaxNom);
        MotsCles = Guard.AgainstNullOrWhiteSpace(motsCles, nameof(MotsCles), LongueurMaxMotsCles);
        Pays = code;
        Lieux = villes.AsReadOnly();
        Active = active;
    }
}
