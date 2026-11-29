namespace JobTracker.Infrastructure.Ia;

/// <summary>
/// Options du service d'IA, lues dans la section <c>Ia</c> de la configuration.
/// </summary>
/// <remarks>
/// La clé d'API ne doit jamais figurer dans <c>appsettings.json</c> : en développement, la stocker avec
/// <c>dotnet user-secrets</c> ; en production, dans une variable d'environnement ou un coffre de secrets.
/// </remarks>
public sealed class OptionsIa
{
    /// <summary>Nom de la section de configuration.</summary>
    public const string Section = "Ia";

    /// <summary>Valeur de <see cref="Fournisseur"/> pour le service factice (déterministe, hors ligne).</summary>
    public const string FournisseurFake = "Fake";

    /// <summary>Valeur de <see cref="Fournisseur"/> pour l'API Claude d'Anthropic.</summary>
    public const string FournisseurClaude = "Claude";

    /// <summary>Fournisseur utilisé : <c>Fake</c> (par défaut) ou <c>Claude</c>.</summary>
    public string Fournisseur { get; set; } = FournisseurFake;

    /// <summary>Identifiant du modèle Claude.</summary>
    public string Modele { get; set; } = "claude-sonnet-5-5";

    /// <summary>Clé d'API Anthropic (secret ; obligatoire avec le fournisseur <c>Claude</c>).</summary>
    public string? CleApi { get; set; }

    /// <summary>URL de base de l'API (doit se terminer par une barre oblique).</summary>
    public string UrlBase { get; set; } = "https://api.anthropic.com/";

    /// <summary>Nombre maximal de jetons générés par réponse.</summary>
    public int MaxTokens { get; set; } = 2048;
}
