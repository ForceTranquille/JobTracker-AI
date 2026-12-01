namespace JobTracker.Application.Features.Radar;

/// <summary>
/// Comparaison de noms d'entreprise déjà normalisés (<see cref="Domain.Entities.EntrepriseSuivie.Normaliser"/>),
/// pour croiser une entreprise du radar avec des noms venus d'ailleurs (relations LinkedIn, fournisseurs du SEAO).
/// </summary>
public static class CorrespondanceNoms
{
    /// <summary>Nombre maximal d'entreprises par demande de signaux.</summary>
    public const int MaxNoms = 200;

    /// <summary>
    /// Vrai si le nom trouvé désigne l'entreprise cherchée : noms égaux ; nom cherché contenu dans le nom trouvé
    /// (« CGI » dans « Groupe CGI ») ; ou nom trouvé contenu dans le nom cherché seulement s'il compte au moins deux
    /// mots (« Banque Nationale » dans « Banque Nationale du Canada »), pour qu'un mot isolé et générique (« Bell »,
    /// « Canada », « Groupe ») ne corresponde pas à toutes les entreprises qui le contiennent.
    /// </summary>
    public static bool Correspondent(string cherche, string trouve)
    {
        if (cherche.Length == 0 || trouve.Length == 0)
        {
            return false;
        }

        if (cherche == trouve || $" {trouve} ".Contains($" {cherche} ", StringComparison.Ordinal))
        {
            return true;
        }

        return trouve.Contains(' ', StringComparison.Ordinal)
            && $" {cherche} ".Contains($" {trouve} ", StringComparison.Ordinal);
    }
}

/// <summary>
/// Index de noms normalisés par mot : seuls les éléments qui partagent un mot avec le nom cherché sont comparés,
/// au lieu de tout parcourir pour chaque entreprise.
/// </summary>
/// <typeparam name="T">Élément indexé (relation, contrat).</typeparam>
public sealed class IndexNoms<T>
{
    private readonly List<(string Cle, T Element)> _elements = [];
    private readonly Dictionary<string, List<int>> _parMot = new(StringComparer.Ordinal);

    /// <summary>Construit l'index ; les éléments dont la clé est vide sont ignorés.</summary>
    public IndexNoms(IEnumerable<T> elements, Func<T, string> cle)
    {
        foreach (var element in elements)
        {
            var valeur = cle(element);
            if (valeur.Length == 0)
            {
                continue;
            }

            var index = _elements.Count;
            _elements.Add((valeur, element));
            foreach (var mot in valeur.Split(' ').Distinct(StringComparer.Ordinal))
            {
                if (!_parMot.TryGetValue(mot, out var liste))
                {
                    _parMot[mot] = liste = [];
                }

                liste.Add(index);
            }
        }
    }

    /// <summary>Éléments dont le nom correspond au nom cherché (déjà normalisé), dans l'ordre d'origine.</summary>
    public IEnumerable<T> Chercher(string cle)
    {
        if (cle.Length == 0)
        {
            return [];
        }

        var candidats = new SortedSet<int>();
        foreach (var mot in cle.Split(' ').Distinct(StringComparer.Ordinal))
        {
            if (_parMot.TryGetValue(mot, out var liste))
            {
                candidats.UnionWith(liste);
            }
        }

        return candidats
            .Select(i => _elements[i])
            .Where(e => CorrespondanceNoms.Correspondent(cle, e.Cle))
            .Select(e => e.Element);
    }
}
