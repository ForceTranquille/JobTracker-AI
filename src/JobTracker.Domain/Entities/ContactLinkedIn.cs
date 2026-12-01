using JobTracker.Domain.Common;

namespace JobTracker.Domain.Entities;

/// <summary>
/// Relation LinkedIn importée depuis l'export « Connections.csv » : sert à voir qui l'on connaît déjà dans une
/// entreprise du radar.
/// </summary>
public sealed class ContactLinkedIn : BaseEntity
{
    /// <summary>Longueur maximale du prénom et du nom.</summary>
    public const int LongueurMaxNom = 100;

    /// <summary>Longueur maximale de l'entreprise et du poste.</summary>
    public const int LongueurMaxTexte = 200;

    /// <summary>Longueur maximale de l'adresse du profil.</summary>
    public const int LongueurMaxUrl = 500;

    /// <summary>Constructeur réservé à EF Core.</summary>
    private ContactLinkedIn()
    {
    }

    /// <summary>Prénom.</summary>
    public string Prenom { get; private set; } = null!;

    /// <summary>Nom de famille (peut être vide dans l'export).</summary>
    public string? Nom { get; private set; }

    /// <summary>Entreprise actuelle indiquée sur LinkedIn.</summary>
    public string? Entreprise { get; private set; }

    /// <summary>Poste actuel.</summary>
    public string? Poste { get; private set; }

    /// <summary>Profil LinkedIn.</summary>
    public string? Url { get; private set; }

    /// <summary>Date de la mise en relation.</summary>
    public DateOnly? ConnecteLe { get; private set; }

    /// <summary>Nom complet affiché.</summary>
    public string NomComplet => string.IsNullOrWhiteSpace(Nom) ? Prenom : $"{Prenom} {Nom}";

    /// <summary>Crée un contact. Les textes trop longs sont tronqués (données venues d'un export).</summary>
    /// <exception cref="DomainException">Si le prénom et le nom sont tous deux vides.</exception>
    public static ContactLinkedIn Creer(
        string? prenom,
        string? nom,
        string? entreprise,
        string? poste,
        string? url,
        DateOnly? connecteLe)
    {
        var p = Couper(prenom, LongueurMaxNom);
        var n = Couper(nom, LongueurMaxNom);
        if (p is null && n is null)
        {
            throw new DomainException("Un contact doit avoir au moins un prénom ou un nom.");
        }

        var adresse = Couper(url, LongueurMaxUrl);
        if (adresse is not null
            && !(Uri.TryCreate(adresse, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)))
        {
            adresse = null;
        }

        return new ContactLinkedIn
        {
            Prenom = p ?? n!,
            Nom = p is null ? null : n,
            Entreprise = Couper(entreprise, LongueurMaxTexte),
            Poste = Couper(poste, LongueurMaxTexte),
            Url = adresse,
            ConnecteLe = connecteLe,
        };
    }

    private static string? Couper(string? valeur, int longueurMax)
    {
        if (string.IsNullOrWhiteSpace(valeur))
        {
            return null;
        }

        var texte = valeur.Trim();
        return texte.Length <= longueurMax ? texte : texte[..longueurMax];
    }
}
