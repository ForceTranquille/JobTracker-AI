using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.Profils.ObtenirProfil;

/// <summary>
/// Retourne le profil du chercheur d'emploi, s'il existe.
/// </summary>
public sealed class ObtenirProfilQueryHandler(IProfilRepository profilRepository)
    : IRequestHandler<ObtenirProfilQuery, ProfilDto?>
{
    /// <inheritdoc />
    public async Task<ProfilDto?> Handle(ObtenirProfilQuery request, CancellationToken cancellationToken)
    {
        var profil = await profilRepository.ObtenirAsync(cancellationToken);
        return profil is null ? null : ProfilDto.FromEntity(profil);
    }
}
