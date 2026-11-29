using System.Linq.Expressions;
using MediatR;

namespace JobTracker.Application.Tests.Fakes;

/// <summary>
/// Construit le délégué <c>next</c> d'un comportement de pipeline MediatR à partir d'une simple fonction.
/// </summary>
/// <remarks>
/// La signature de <see cref="RequestHandlerDelegate{TResponse}"/> a évolué au fil des versions de MediatR
/// (sans paramètre, puis avec un <see cref="CancellationToken"/> facultatif). Le délégué est donc construit
/// à partir de sa méthode <c>Invoke</c>, ce qui fonctionne quelle que soit la signature.
/// </remarks>
public static class DelegueSuivant
{
    /// <summary>Crée un délégué <c>next</c> qui exécute <paramref name="fonction"/>.</summary>
    public static RequestHandlerDelegate<TResponse> Creer<TResponse>(Func<Task<TResponse>> fonction)
    {
        ArgumentNullException.ThrowIfNull(fonction);

        var parametres = typeof(RequestHandlerDelegate<TResponse>)
            .GetMethod("Invoke")!
            .GetParameters()
            .Select(p => Expression.Parameter(p.ParameterType, p.Name))
            .ToArray();

        var corps = Expression.Invoke(Expression.Constant(fonction));
        return Expression.Lambda<RequestHandlerDelegate<TResponse>>(corps, parametres).Compile();
    }
}
