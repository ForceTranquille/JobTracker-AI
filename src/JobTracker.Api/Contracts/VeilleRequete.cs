namespace JobTracker.Api.Contracts;

/// <summary>
/// Corps de la modification d'une veille (l'identifiant est dans l'URL).
/// </summary>
/// <param name="Nom">Nom affiché (ex. « C# back-end »).</param>
/// <param name="MotsCles">Mots-clés recherchés.</param>
/// <param name="Pays">Code du pays (« ca » par défaut).</param>
/// <param name="Lieux">Villes ; vide pour tout le pays.</param>
/// <param name="Active">Vrai pour que la collecte exécute la veille.</param>
public sealed record VeilleRequete(
    string Nom,
    string MotsCles,
    string? Pays,
    IReadOnlyList<string>? Lieux,
    bool Active = true);
