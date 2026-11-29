using System.ComponentModel.DataAnnotations;

namespace JobTracker.Api.Contracts;

/// <summary>
/// Corps de la requête de planification d'une relance.
/// </summary>
/// <param name="Date">Date de relance (format <c>AAAA-MM-JJ</c>), postérieure à la date du jour.</param>
public sealed record PlanifierRelanceRequete(
    [Required(ErrorMessage = "La date de relance est obligatoire.")] DateOnly? Date);
