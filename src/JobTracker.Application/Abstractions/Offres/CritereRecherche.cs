namespace JobTracker.Application.Abstractions.Offres;

/// <summary>
/// Critère d'une recherche d'offres auprès d'un <see cref="IFournisseurOffres"/>.
/// </summary>
/// <param name="MotsCles">Mots-clés (ex. « C# », « développeur full stack .NET »).</param>
/// <param name="Lieu">Ville ou région (ex. « Laval »).</param>
/// <param name="JoursMax">Ancienneté maximale des offres, en jours.</param>
/// <param name="NombreMax">Nombre maximal d'offres renvoyées.</param>
public sealed record CritereRecherche(string MotsCles, string Lieu, int JoursMax, int NombreMax);
