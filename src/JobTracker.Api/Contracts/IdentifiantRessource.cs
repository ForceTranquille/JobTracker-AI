namespace JobTracker.Api.Contracts;

/// <summary>
/// Identifiant de la ressource créée ou mise à jour.
/// </summary>
/// <param name="Id">Identifiant de la ressource.</param>
public sealed record IdentifiantRessource(Guid Id);
