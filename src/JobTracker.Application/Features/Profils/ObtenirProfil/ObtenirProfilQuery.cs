using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.Profils.ObtenirProfil;

/// <summary>
/// Requête qui retourne le profil du chercheur d'emploi, ou <c>null</c> s'il n'a pas encore été créé.
/// </summary>
public sealed record ObtenirProfilQuery : IRequest<ProfilDto?>;
