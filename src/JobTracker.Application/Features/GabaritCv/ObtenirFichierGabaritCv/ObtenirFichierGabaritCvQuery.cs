using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.GabaritCv.ObtenirFichierGabaritCv;

/// <summary>Requête qui retourne le fichier du gabarit du CV, ou <c>null</c> s'il n'y en a pas.</summary>
public sealed record ObtenirFichierGabaritCvQuery : IRequest<FichierGabaritCvDto?>;
