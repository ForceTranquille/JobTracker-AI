using System.Text.RegularExpressions;
using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Common;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using MediatR;

namespace JobTracker.Application.Features.FonctionPublique.ImporterAlerteCourriel;

/// <summary>
/// Lit l'alerte, ajoute les offres qui ne sont pas déjà dans JobTracker (même numéro ou même lien) et les retourne
/// évaluées. Une alerte importée deux fois n'ajoute rien la deuxième fois.
/// </summary>
public sealed class ImporterAlerteCourrielCommandHandler(
    IOffreFonctionPubliqueRepository repository,
    IUnitOfWork unitOfWork,
    EvaluationOffres evaluation) : IRequestHandler<ImporterAlerteCourrielCommand, ResultatImportAlerteDto>
{
    /// <inheritdoc />
    public async Task<ResultatImportAlerteDto> Handle(ImporterAlerteCourrielCommand request, CancellationToken cancellationToken)
    {
        if (request.Contenu is not { Length: > 0 } || request.Contenu.Length > LecteurAlerteCourriel.TailleMaxOctets)
        {
            throw new ValidationApplicationException(new Dictionary<string, string[]>
            {
                ["fichier"] = ["Envoyez le courriel d'alerte (.eml, .html ou .txt) de 2 Mo au plus."],
            });
        }

        IReadOnlyList<OffreLue> lues;
        try
        {
            lues = LecteurAlerteCourriel.Lire(request.Contenu);
        }
        catch (RegexMatchTimeoutException)
        {
            throw new ValidationApplicationException(new Dictionary<string, string[]>
            {
                ["fichier"] = ["Ce courriel est trop complexe pour être lu. Enregistrez-le de nouveau ou collez sa source."],
            });
        }

        var ajoutees = new List<OffreFonctionPublique>();
        var dejaPresentes = 0;

        foreach (var lue in lues)
        {
            if (await repository.ExisteAsync(lue.NumeroOffre, lue.Url, cancellationToken))
            {
                dejaPresentes++;
                continue;
            }

            OffreFonctionPublique offre;
            try
            {
                offre = OffreFonctionPublique.Creer(
                    lue.Titre, lue.Organisme, lue.CodeCorps, null, lue.NumeroOffre, lue.Url,
                    lue.DebutInscription, lue.FinInscription, null, null, SourceOffrePublique.AlerteCourriel);
            }
            catch (DomainException)
            {
                // Une offre mal lue (dates inversées, lien trop long) n'empêche pas d'importer les autres.
                continue;
            }

            await repository.AjouterAsync(offre, cancellationToken);
            ajoutees.Add(offre);
        }

        if (ajoutees.Count > 0)
        {
            await unitOfWork.SauvegarderAsync(cancellationToken);
        }

        var contexte = await evaluation.ChargerAsync(cancellationToken);
        return new ResultatImportAlerteDto(
            ajoutees.Select(o => EvaluationOffres.Evaluer(o, contexte)).ToList(),
            dejaPresentes,
            lues.Count);
    }
}
