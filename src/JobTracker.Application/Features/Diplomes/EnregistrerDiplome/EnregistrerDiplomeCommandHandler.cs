using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Entities;
using MediatR;

namespace JobTracker.Application.Features.Diplomes.EnregistrerDiplome;

/// <summary>Crée ou modifie un diplôme, puis le retourne avec ses pièces et ses manques.</summary>
/// <exception cref="NotFoundException">Si le diplôme à modifier n'existe pas.</exception>
public sealed class EnregistrerDiplomeCommandHandler(IDiplomeRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<EnregistrerDiplomeCommand, DiplomeDto>
{
    /// <inheritdoc />
    public async Task<DiplomeDto> Handle(EnregistrerDiplomeCommand request, CancellationToken cancellationToken)
    {
        Diplome diplome;
        if (request.Id is { } id)
        {
            diplome = await repository.ObtenirAsync(id, cancellationToken)
                ?? throw new NotFoundException(nameof(Diplome), id);
            diplome.Modifier(
                request.Titre,
                request.Etablissement,
                request.Pays,
                request.AnneeObtention,
                request.Niveau,
                request.Domaine,
                request.NiveauEquivalence);
        }
        else
        {
            diplome = Diplome.Creer(
                request.Titre,
                request.Etablissement,
                request.Pays,
                request.AnneeObtention,
                request.Niveau,
                request.Domaine,
                request.NiveauEquivalence);
            await repository.AjouterAsync(diplome, cancellationToken);
        }

        await unitOfWork.SauvegarderAsync(cancellationToken);

        var pieces = await repository.ListerPiecesAsync([diplome.Id], cancellationToken);
        return DiplomeDto.Depuis(diplome, pieces.TryGetValue(diplome.Id, out var p) ? p : []);
    }
}
