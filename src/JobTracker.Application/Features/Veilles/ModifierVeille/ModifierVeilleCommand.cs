using MediatR;

namespace JobTracker.Application.Features.Veilles.ModifierVeille;

/// <summary>Commande qui remplace tous les champs d'une veille.</summary>
public sealed record ModifierVeilleCommand(
    Guid Id,
    string Nom,
    string MotsCles,
    string? Pays,
    IReadOnlyList<string>? Lieux,
    bool Active) : IRequest;
