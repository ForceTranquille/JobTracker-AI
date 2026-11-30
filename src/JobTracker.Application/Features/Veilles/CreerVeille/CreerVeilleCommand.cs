using MediatR;

namespace JobTracker.Application.Features.Veilles.CreerVeille;

/// <summary>
/// Commande de création d'une veille personnalisée. Retourne l'identifiant de la veille créée.
/// </summary>
/// <param name="Nom">Nom affiché (ex. « C# back-end »).</param>
/// <param name="MotsCles">Mots-clés recherchés (ex. « développeur C# back-end »).</param>
/// <param name="Pays">Code du pays (« ca » par défaut).</param>
/// <param name="Lieux">Villes ; vide pour tout le pays.</param>
/// <param name="Active">Vrai pour que la collecte exécute la veille.</param>
public sealed record CreerVeilleCommand(
    string Nom,
    string MotsCles,
    string? Pays = null,
    IReadOnlyList<string>? Lieux = null,
    bool Active = true) : IRequest<Guid>;
