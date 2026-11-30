namespace JobTracker.Application.Abstractions.Offres;

/// <summary>
/// Critère d'une recherche d'offres auprès d'un <see cref="IFournisseurOffres"/>.
/// </summary>
/// <param name="MotsCles">Mots-clés (ex. « C# », « développeur full stack .NET »), ou nom de l'employeur quand
/// <paramref name="RechercheEntreprise"/> est vrai.</param>
/// <param name="Lieu">Ville ou région (ex. « Laval ») ; vide pour tout le pays.</param>
/// <param name="JoursMax">Ancienneté maximale des offres, en jours.</param>
/// <param name="NombreMax">Nombre maximal d'offres renvoyées.</param>
/// <param name="Pays">Code du pays (ex. « ca », « fr », « ma », « ae »).</param>
/// <param name="RechercheEntreprise">Vrai pour chercher les offres d'un employeur (entreprise suivie).</param>
public sealed record CritereRecherche(
    string MotsCles,
    string Lieu,
    int JoursMax,
    int NombreMax,
    string Pays = "ca",
    bool RechercheEntreprise = false);
