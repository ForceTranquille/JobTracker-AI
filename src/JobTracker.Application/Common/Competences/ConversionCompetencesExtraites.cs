using JobTracker.Application.Abstractions.Ia;
using JobTracker.Domain.Enums;
using JobTracker.Domain.Services;
using JobTracker.Domain.ValueObjects;

namespace JobTracker.Application.Common.Competences;

/// <summary>
/// Convertit les compétences renvoyées par le service d'IA en compétences requises du domaine.
/// </summary>
public static class ConversionCompetencesExtraites
{
    /// <summary>
    /// Convertit et fusionne les compétences extraites.
    /// </summary>
    /// <remarks>
    /// Les noms vides ou trop longs sont ignorés. Deux noms équivalents (même nom sans tenir compte de la casse,
    /// ou <see cref="ComparateurCompetences.Correspond"/> : « ASP.NET Core » et « .NET ») sont fusionnés sous le
    /// premier nom rencontré : la compétence est obligatoire si l'une des deux l'est, et garde le plus grand
    /// nombre d'années. Les années négatives sont ignorées.
    /// </remarks>
    public static IReadOnlyList<CompetenceRequise> Convertir(IEnumerable<CompetenceExtraite?>? extraites)
    {
        var fusionnees = new List<(string Nom, bool Obligatoire, int? Annees)>();

        foreach (var extraite in extraites ?? Enumerable.Empty<CompetenceExtraite?>())
        {
            if (extraite is null || string.IsNullOrWhiteSpace(extraite.Nom))
            {
                continue;
            }

            var nom = extraite.Nom.Trim();
            if (nom.Length > CompetenceRequise.LongueurMaxNom)
            {
                continue;
            }

            var annees = extraite.AnneesMinimum is >= 0 ? extraite.AnneesMinimum : null;
            var index = fusionnees.FindIndex(f =>
                string.Equals(f.Nom, nom, StringComparison.OrdinalIgnoreCase) || ComparateurCompetences.Correspond(f.Nom, nom));

            if (index < 0)
            {
                fusionnees.Add((nom, extraite.Obligatoire, annees));
                continue;
            }

            var existante = fusionnees[index];
            fusionnees[index] = (
                existante.Nom,
                existante.Obligatoire || extraite.Obligatoire,
                Maximum(existante.Annees, annees));
        }

        return fusionnees
            .Select(f => CompetenceRequise.Creer(
                f.Nom,
                f.Obligatoire ? ImportanceCompetence.Obligatoire : ImportanceCompetence.Souhaitee,
                f.Annees))
            .ToList();
    }

    private static int? Maximum(int? a, int? b) =>
        a is null ? b : b is null ? a : Math.Max(a.Value, b.Value);
}
