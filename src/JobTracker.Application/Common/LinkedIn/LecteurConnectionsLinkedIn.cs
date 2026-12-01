using System.Globalization;
using System.Text;

namespace JobTracker.Application.Common.LinkedIn;

/// <summary>
/// Lit le fichier « Connections.csv » de l'export de données LinkedIn. Le fichier commence souvent par quelques
/// lignes de notes avant l'en-tête (« First Name,Last Name,URL,Email Address,Company,Position,Connected On ») ;
/// les colonnes sont trouvées par leur nom, en anglais ou en français.
/// </summary>
public static class LecteurConnectionsLinkedIn
{
    /// <summary>Nombre maximal de relations lues.</summary>
    public const int MaxContacts = 30_000;

    private static readonly string[] _prenoms = ["first name", "prénom", "prenom"];
    private static readonly string[] _noms = ["last name", "nom"];
    private static readonly string[] _urls = ["url", "profile url"];
    private static readonly string[] _entreprises = ["company", "entreprise", "société"];
    private static readonly string[] _postes = ["position", "poste", "titre"];
    private static readonly string[] _dates = ["connected on", "connecté le", "date de connexion"];

    private static readonly string[] _formatsDate = ["dd MMM yyyy", "d MMM yyyy", "yyyy-MM-dd", "MM/dd/yyyy", "dd/MM/yyyy"];

    /// <summary>Ligne de contact lue (avant validation par le domaine).</summary>
    public sealed record LigneContact(string? Prenom, string? Nom, string? Url, string? Entreprise, string? Poste, DateOnly? ConnecteLe);

    /// <summary>
    /// Lit les relations. Retourne null si aucun en-tête reconnaissable n'est trouvé (ce n'est pas l'export attendu).
    /// </summary>
    public static IReadOnlyList<LigneContact>? Lire(string contenu)
    {
        var lignes = DecouperLignes(contenu);
        var indexEntete = lignes.FindIndex(l => Colonne(l, _prenoms) >= 0 && Colonne(l, _entreprises) >= 0);
        if (indexEntete < 0)
        {
            return null;
        }

        var entete = lignes[indexEntete];
        int prenom = Colonne(entete, _prenoms), nom = Colonne(entete, _noms), url = Colonne(entete, _urls),
            entreprise = Colonne(entete, _entreprises), poste = Colonne(entete, _postes), date = Colonne(entete, _dates);

        var contacts = new List<LigneContact>();
        foreach (var champs in lignes.Skip(indexEntete + 1))
        {
            if (champs.All(string.IsNullOrWhiteSpace))
            {
                continue;
            }

            contacts.Add(new LigneContact(
                Valeur(champs, prenom), Valeur(champs, nom), Valeur(champs, url), Valeur(champs, entreprise),
                Valeur(champs, poste), LireDate(Valeur(champs, date))));
            if (contacts.Count >= MaxContacts)
            {
                break;
            }
        }

        return contacts;
    }

    private static int Colonne(List<string> entete, string[] noms) =>
        entete.FindIndex(c => noms.Contains(c.Trim().ToLowerInvariant()));

    private static string? Valeur(List<string> champs, int index) =>
        index >= 0 && index < champs.Count && !string.IsNullOrWhiteSpace(champs[index]) ? champs[index].Trim() : null;

    private static DateOnly? LireDate(string? valeur)
    {
        if (valeur is null)
        {
            return null;
        }

        foreach (var culture in new[] { CultureInfo.InvariantCulture, CultureInfo.GetCultureInfo("fr-CA") })
        {
            if (DateOnly.TryParseExact(valeur, _formatsDate, culture, DateTimeStyles.None, out var date))
            {
                return date;
            }
        }

        return null;
    }

    /// <summary>Découpe un CSV (séparateur virgule, champs entre guillemets, guillemets doublés, retours à la ligne).</summary>
    private static List<List<string>> DecouperLignes(string contenu)
    {
        var lignes = new List<List<string>>();
        var champs = new List<string>();
        var champ = new StringBuilder();
        var entreGuillemets = false;
        var texte = contenu.TrimStart('\uFEFF');

        for (var i = 0; i < texte.Length; i++)
        {
            var c = texte[i];
            if (entreGuillemets)
            {
                if (c == '"' && i + 1 < texte.Length && texte[i + 1] == '"')
                {
                    champ.Append('"');
                    i++;
                }
                else if (c == '"')
                {
                    entreGuillemets = false;
                }
                else
                {
                    champ.Append(c);
                }

                continue;
            }

            switch (c)
            {
                // Un guillemet n'ouvre un champ entre guillemets qu'en début de champ ; ailleurs, il est gardé tel quel.
                case '"' when champ.Length == 0:
                    entreGuillemets = true;
                    break;
                case ',':
                    champs.Add(champ.ToString());
                    champ.Clear();
                    break;
                case '\r':
                    break;
                case '\n':
                    champs.Add(champ.ToString());
                    champ.Clear();
                    lignes.Add(champs);
                    champs = [];
                    break;
                default:
                    champ.Append(c);
                    break;
            }
        }

        if (champ.Length > 0 || champs.Count > 0)
        {
            champs.Add(champ.ToString());
            lignes.Add(champs);
        }

        return lignes;
    }
}
