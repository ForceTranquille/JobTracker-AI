namespace JobTracker.Domain.Common;

/// <summary>
/// Exception levée lorsqu'une règle métier du domaine est violée.
/// </summary>
/// <param name="message">Description de la règle violée, en français.</param>
public sealed class DomainException(string message) : Exception(message);
