using System.Globalization;
using System.Text;
using JobTracker.Application.Abstractions.Offres;

namespace JobTracker.Infrastructure.Offres;

/// <summary>
/// Source d'offres d'exemple, déterministe et hors ligne, utilisée tant que les clés Adzuna ne sont pas
/// configurées (développement, démonstration, tests d'intégration).
/// </summary>
/// <remarks>
/// Huit offres québécoises fictives (entreprises « Exemple — … », liens <c>https://example.com/offres/…</c>), aux
/// technologies variées, rédigées avec des sections (exigences, atouts) pour exercer l'extraction des compétences.
/// Le filtre est volontairement souple : une offre est renvoyée si l'un des mots du critère apparaît dans son titre
/// ou son texte, et si sa ville correspond au lieu demandé. Les dates de publication sont relatives à la date du
/// jour (<see cref="TimeProvider"/>) : aujourd'hui ou hier.
/// </remarks>
public sealed class FournisseurOffresExemple(TimeProvider timeProvider) : IFournisseurOffres
{
    /// <summary>Nom de la source, enregistré avec chaque offre.</summary>
    public const string NomSource = "Exemple";

    /// <summary>Mots trop généraux pour filtrer (« développeur full stack .NET » filtre sur « .NET »).</summary>
    private static readonly HashSet<string> _motsIgnores = new(StringComparer.Ordinal)
    {
        "developpeur", "developpeuse", "developer", "full", "stack", "fullstack", "de", "et", "en", "le", "la", "les",
    };

    private static readonly ModeleOffre[] _modeles =
    [
        new(
            "exemple-001",
            "Développeur full stack .NET / Angular",
            "Exemple — Services financiers Laval",
            "Laval",
            0,
            85000m,
            105000m,
            """
            Équipe produit d'une coopérative financière fictive, en mode hybride.
            Exigences :
            - 3 ans d'expérience en C# et .NET
            - Angular 17 ou plus récent, TypeScript
            - SQL Server et Entity Framework
            Atouts :
            - Azure DevOps, Docker
            - Connaissance de Kafka
            """),
        new(
            "exemple-002",
            "Analyste-programmeur C# (applications de bureau)",
            "Exemple — Manufacturier de Terrebonne",
            "Terrebonne",
            0,
            null,
            null,
            """
            Maintenance et modernisation d'applications de bureau industrielles.
            Exigences :
            - 5 ans d'expérience en C#
            - WPF et WinForms
            Atouts :
            - C++, SQL, LINQ
            """),
        new(
            "exemple-003",
            "Développeuse ou développeur .NET – solutions infonuagiques",
            "Exemple — Énergie Montréal",
            "Montréal",
            1,
            90000m,
            115000m,
            """
            Profil recherché
            - ASP.NET Core et API REST
            - Azure (App Service, Functions, Service Bus)
            - Tests automatisés et CI/CD
            Considérés comme des atouts
            - Terraform ou Bicep
            - Kubernetes
            """),
        new(
            "exemple-004",
            "Programmeur Angular",
            "Exemple — Agence numérique de Joliette",
            "Joliette",
            0,
            65000m,
            80000m,
            """
            Intégration d'interfaces accessibles pour des PME de Lanaudière.
            Exigences :
            - 2 ans d'expérience en Angular et TypeScript
            - JavaScript, HTML et CSS
            Atouts :
            - Node.js, une expérience avec .NET serait un plus
            """),
        new(
            "exemple-005",
            "Développeur back-end Java",
            "Exemple — Assurances de Québec",
            "Québec",
            1,
            80000m,
            98000m,
            """
            Exigences :
            - 4 ans d'expérience en Java et Spring Boot
            - PostgreSQL
            Atouts :
            - Kafka, Docker, OpenShift
            """),
        new(
            "exemple-006",
            "Développeur .NET – intégration Dynamics 365",
            "Exemple — Distribution Trois-Rivières",
            "Trois-Rivières",
            0,
            null,
            null,
            """
            Exigences :
            - 3 ans d'expérience en C# et .NET
            - Dynamics 365 et Power Platform
            Atouts :
            - SharePoint, Azure
            """),
        new(
            "exemple-007",
            "Développeur full stack C# / React",
            "Exemple — Santé numérique Sherbrooke",
            "Sherbrooke",
            1,
            78000m,
            95000m,
            """
            Exigences :
            - C#, ASP.NET Core
            - React et TypeScript
            - SQL Server
            Atouts :
            - Docker, GitHub Actions
            - IA générative (Azure OpenAI)
            """),
        new(
            "exemple-008",
            "Spécialiste en développement logiciel et IA",
            "Exemple — Services publics de Gatineau",
            "Gatineau",
            0,
            92000m,
            120000m,
            """
            Modernisation d'applications et intégration de modèles de langage.
            Exigences :
            - 5 ans d'expérience en C# et .NET
            - Python
            - IA générative (LLM)
            Atouts :
            - Machine learning, Kubernetes
            """),
    ];

    /// <inheritdoc />
    public string Nom => NomSource;

    /// <inheritdoc />
    public Task<IReadOnlyList<OffreExterne>> RechercherAsync(
        CritereRecherche critere,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(critere);
        cancellationToken.ThrowIfCancellationRequested();

        if (!PrendEnCharge(critere.Pays))
        {
            return Task.FromResult<IReadOnlyList<OffreExterne>>([]);
        }

        if (critere.RechercheEntreprise)
        {
            var employeur = Normaliser(critere.MotsCles);
            IReadOnlyList<OffreExterne> parEmployeur = _modeles
                .Where(m => employeur.Length > 0 && Normaliser(m.Entreprise).Contains(employeur, StringComparison.Ordinal))
                .Select(m => Convertir(m, DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime)))
                .ToList();
            return Task.FromResult(parEmployeur);
        }

        var aujourdhui = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        var mots = Mots(critere.MotsCles);
        var lieu = Normaliser(critere.Lieu);

        IReadOnlyList<OffreExterne> offres = _modeles
            .Where(m => m.AgeJours < Math.Max(1, critere.JoursMax))
            .Where(m => lieu.Length == 0 || Normaliser(m.Ville) == lieu)
            .Where(m => mots.Count == 0 || mots.Any(mot => Normaliser($"{m.Titre} {m.Texte}").Contains(mot, StringComparison.Ordinal)))
            .Take(Math.Max(0, critere.NombreMax))
            .Select(m => Convertir(m, aujourdhui))
            .ToList();

        return Task.FromResult(offres);
    }

    /// <summary>Offres d'exemple québécoises : Canada seulement.</summary>
    public bool PrendEnCharge(string pays) => string.Equals(pays.Trim(), "ca", StringComparison.OrdinalIgnoreCase);

    private static OffreExterne Convertir(ModeleOffre m, DateOnly aujourdhui) => new(
        m.Id,
        m.Titre,
        m.Entreprise,
        $"{m.Ville}, QC",
        $"https://example.com/offres/{m.Id}",
        $"{m.Titre}\n{m.Texte}",
        aujourdhui.AddDays(-m.AgeJours),
        m.SalaireMin,
        m.SalaireMax);

    /// <summary>Mots significatifs du critère, normalisés (« développeur full stack .NET » → « .net »).</summary>
    private static List<string> Mots(string motsCles) =>
        Normaliser(motsCles)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(m => !_motsIgnores.Contains(m))
            .ToList();

    /// <summary>Minuscules, sans accents, espaces regroupés.</summary>
    private static string Normaliser(string? texte)
    {
        if (string.IsNullOrWhiteSpace(texte))
        {
            return string.Empty;
        }

        var decompose = texte.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var resultat = new StringBuilder(decompose.Length);
        foreach (var caractere in decompose)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caractere) != UnicodeCategory.NonSpacingMark)
            {
                resultat.Append(char.IsWhiteSpace(caractere) ? ' ' : caractere);
            }
        }

        return string.Join(' ', resultat.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>Offre d'exemple : identifiant, textes, ville, ancienneté (jours) et salaire facultatif.</summary>
    private sealed record ModeleOffre(
        string Id,
        string Titre,
        string Entreprise,
        string Ville,
        int AgeJours,
        decimal? SalaireMin,
        decimal? SalaireMax,
        string Texte);
}
