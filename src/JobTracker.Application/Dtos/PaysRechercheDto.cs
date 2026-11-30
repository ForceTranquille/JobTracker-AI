using JobTracker.Domain.Referentiels;

namespace JobTracker.Application.Dtos;

/// <summary>
/// Pays proposé dans les veilles, avec les sources qui savent y chercher.
/// </summary>
/// <param name="Code">Code ISO en minuscules (ex. « ma »).</param>
/// <param name="Libelle">Nom en français.</param>
/// <param name="Region">Regroupement : « AmeriqueDuNord », « Europe », « Maghreb » ou « Golfe ».</param>
/// <param name="Sources">Sources configurées qui couvrent ce pays (vide : aucune, la veille ne trouvera rien).</param>
public sealed record PaysRechercheDto(string Code, string Libelle, RegionPays Region, IReadOnlyList<string> Sources);
