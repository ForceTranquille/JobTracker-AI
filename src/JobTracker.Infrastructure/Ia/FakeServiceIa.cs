using System.Text.RegularExpressions;
using JobTracker.Application.Abstractions.Ia;

namespace JobTracker.Infrastructure.Ia;

/// <summary>
/// Service d'IA factice et déterministe, utilisé par défaut (développement, tests, démonstration hors ligne).
/// Il détecte les compétences par mots-clés et renvoie un texte de substitution clairement identifié.
/// </summary>
public sealed class FakeServiceIa : IServiceIa
{
    /// <summary>Compétences reconnues (nom canonique renvoyé tel quel).</summary>
    private static readonly string[] _motsCles =
    [
        "C#", ".NET", "ASP.NET Core", "Entity Framework", "Angular", "TypeScript", "JavaScript", "React",
        "SQL Server", "PostgreSQL", "Azure", "AWS", "Docker", "Kubernetes", "Kafka", "Python", "Java",
        "Git", "CI/CD", "Scrum", "Agile",
    ];

    /// <summary>Expressions de recherche, une par mot-clé, dans le même ordre que <see cref="_motsCles"/>.</summary>
    private static readonly Regex[] _expressions = [.. _motsCles.Select(CreerExpression)];

    /// <inheritdoc />
    public Task<IReadOnlyList<CompetenceExtraite>> ExtraireCompetencesAsync(
        string texte,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(texte))
        {
            return Task.FromResult<IReadOnlyList<CompetenceExtraite>>([]);
        }

        var competences = new List<CompetenceExtraite>();
        for (var i = 0; i < _motsCles.Length; i++)
        {
            if (_expressions[i].IsMatch(texte))
            {
                competences.Add(new CompetenceExtraite(_motsCles[i], Obligatoire: true, AnneesMinimum: null));
            }
        }

        return Task.FromResult<IReadOnlyList<CompetenceExtraite>>(competences);
    }

    /// <inheritdoc />
    public Task<string> GenererTexteAsync(
        string instructionSysteme,
        string demande,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var texte =
            "[Texte factice généré par FakeServiceIa — aucune IA n'a été appelée]\n\n"
            + "Ceci est un texte de substitution. Configurez « Ia:Fournisseur » à « Claude » et une clé d'API "
            + "pour obtenir une génération réelle.\n\n"
            + $"Demande reçue : {demande?.Trim()}";

        return Task.FromResult(texte);
    }

    /// <summary>
    /// Construit une expression insensible à la casse qui exige que le mot-clé ne soit pas collé à une lettre,
    /// un chiffre ou un symbole de nom technique (ex. « Java » ne correspond pas à « JavaScript »,
    /// « .NET » ne correspond pas à l'intérieur de « ASP.NET »).
    /// </summary>
    private static Regex CreerExpression(string motCle) =>
        new(
            $@"(?<![\w#+.]){Regex.Escape(motCle)}(?![\w#+])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
}
