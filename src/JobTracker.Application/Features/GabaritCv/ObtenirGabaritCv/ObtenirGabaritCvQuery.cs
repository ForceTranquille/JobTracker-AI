using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.GabaritCv.ObtenirGabaritCv;

/// <summary>Requête qui retourne les informations du gabarit du CV, ou <c>null</c> s'il n'y en a pas.</summary>
public sealed record ObtenirGabaritCvQuery : IRequest<GabaritCvDto?>;
