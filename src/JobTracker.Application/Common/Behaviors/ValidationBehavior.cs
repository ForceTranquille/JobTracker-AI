using FluentValidation;
using JobTracker.Application.Common.Exceptions;
using MediatR;

namespace JobTracker.Application.Common.Behaviors;

/// <summary>
/// Comportement de pipeline MediatR qui exécute tous les validateurs FluentValidation de la requête
/// avant son gestionnaire. En cas d'échec, lève une <see cref="ValidationApplicationException"/>
/// et le gestionnaire n'est pas appelé.
/// </summary>
/// <typeparam name="TRequest">Type de la commande ou de la requête.</typeparam>
/// <typeparam name="TResponse">Type de la réponse.</typeparam>
public sealed class ValidationBehavior<TRequest, TResponse>(IEnumerable<IValidator<TRequest>> validateurs)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly IValidator<TRequest>[] _validateurs = validateurs.ToArray();

    /// <inheritdoc />
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (_validateurs.Length == 0)
        {
            return await next();
        }

        var contexte = new ValidationContext<TRequest>(request);
        var resultats = new List<FluentValidation.Results.ValidationResult>(_validateurs.Length);
        foreach (var validateur in _validateurs)
        {
            resultats.Add(await validateur.ValidateAsync(contexte, cancellationToken));
        }

        var erreurs = resultats
            .SelectMany(r => r.Errors)
            .Where(e => e is not null)
            .GroupBy(e => e.PropertyName, e => e.ErrorMessage)
            .ToDictionary(g => g.Key, g => g.Distinct().ToArray());

        if (erreurs.Count > 0)
        {
            throw new ValidationApplicationException(erreurs);
        }

        return await next();
    }
}
