using FluentValidation;
using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Application.Common.LinkedIn;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Common;
using JobTracker.Domain.Entities;
using MediatR;

namespace JobTracker.Application.Features.Radar.Contacts;

/// <summary>
/// Commande qui importe l'export « Connections.csv » de LinkedIn ; les relations déjà importées sont remplacées.
/// </summary>
/// <param name="Contenu">Texte du fichier CSV.</param>
public sealed record ImporterContactsLinkedInCommand(string Contenu) : IRequest<ImportContactsDto>;

/// <summary>Valide la commande <see cref="ImporterContactsLinkedInCommand"/>.</summary>
public sealed class ImporterContactsLinkedInCommandValidator : AbstractValidator<ImporterContactsLinkedInCommand>
{
    /// <summary>Longueur maximale du fichier (environ 5 Mo de texte).</summary>
    public const int LongueurMax = 5 * 1024 * 1024;

    /// <summary>Déclare les règles de validation.</summary>
    public ImporterContactsLinkedInCommandValidator()
    {
        RuleFor(x => x.Contenu)
            .NotEmpty().WithMessage("Le fichier est vide.")
            .MaximumLength(LongueurMax).WithMessage("Le fichier ne doit pas dépasser 5 Mo.");
    }
}

/// <summary>Importe les relations LinkedIn (remplace l'import précédent).</summary>
/// <exception cref="ValidationApplicationException">Si le fichier n'est pas l'export « Connections.csv ».</exception>
public sealed class ImporterContactsLinkedInCommandHandler(IContactLinkedInRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<ImporterContactsLinkedInCommand, ImportContactsDto>
{
    /// <inheritdoc />
    public async Task<ImportContactsDto> Handle(ImporterContactsLinkedInCommand request, CancellationToken cancellationToken)
    {
        var lignes = LecteurConnectionsLinkedIn.Lire(request.Contenu)
            ?? throw new ValidationApplicationException(new Dictionary<string, string[]>
            {
                ["fichier"] = ["Ce fichier n'est pas l'export « Connections.csv » de LinkedIn (colonnes First Name, Last Name, Company…)."],
            });

        var contacts = new List<ContactLinkedIn>(lignes.Count);
        var ignores = 0;
        foreach (var ligne in lignes)
        {
            try
            {
                contacts.Add(ContactLinkedIn.Creer(ligne.Prenom, ligne.Nom, ligne.Entreprise, ligne.Poste, ligne.Url, ligne.ConnecteLe));
            }
            catch (DomainException)
            {
                ignores++;
            }
        }

        // Un fichier sans aucune relation valide n'efface pas l'import précédent.
        if (contacts.Count == 0)
        {
            throw new ValidationApplicationException(new Dictionary<string, string[]>
            {
                ["fichier"] = ["Aucune relation valide dans ce fichier : vos relations déjà importées sont conservées."],
            });
        }

        await repository.RemplacerToutesAsync(contacts, cancellationToken);
        await unitOfWork.SauvegarderAsync(cancellationToken);
        return new ImportContactsDto(contacts.Count, ignores);
    }
}

/// <summary>Requête qui retourne le nombre de relations importées et la date de l'import.</summary>
public sealed record ResumerContactsLinkedInQuery : IRequest<ResumeContactsDto>;

/// <summary>Résume les relations importées.</summary>
public sealed class ResumerContactsLinkedInQueryHandler(IContactLinkedInRepository repository)
    : IRequestHandler<ResumerContactsLinkedInQuery, ResumeContactsDto>
{
    /// <inheritdoc />
    public async Task<ResumeContactsDto> Handle(ResumerContactsLinkedInQuery request, CancellationToken cancellationToken)
    {
        var (nombre, importeLe) = await repository.ResumerAsync(cancellationToken);
        return new ResumeContactsDto(nombre, importeLe);
    }
}

/// <summary>Commande qui supprime toutes les relations importées.</summary>
public sealed record SupprimerContactsLinkedInCommand : IRequest;

/// <summary>Supprime toutes les relations importées.</summary>
public sealed class SupprimerContactsLinkedInCommandHandler(IContactLinkedInRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<SupprimerContactsLinkedInCommand>
{
    /// <inheritdoc />
    public async Task Handle(SupprimerContactsLinkedInCommand request, CancellationToken cancellationToken)
    {
        await repository.RemplacerToutesAsync([], cancellationToken);
        await unitOfWork.SauvegarderAsync(cancellationToken);
    }
}

/// <summary>Requête qui retourne, pour chaque entreprise, les relations LinkedIn qui y travaillent.</summary>
/// <param name="Noms">Noms des entreprises (au plus 200).</param>
public sealed record ContactsDansEntreprisesQuery(IReadOnlyList<string> Noms) : IRequest<IReadOnlyList<ContactsEntrepriseDto>>;

/// <summary>Valide la requête <see cref="ContactsDansEntreprisesQuery"/>.</summary>
public sealed class ContactsDansEntreprisesQueryValidator : AbstractValidator<ContactsDansEntreprisesQuery>
{
    /// <summary>Déclare les règles de validation.</summary>
    public ContactsDansEntreprisesQueryValidator()
    {
        RuleFor(x => x.Noms).NotNull().Must(n => n is null || n.Count <= CorrespondanceNoms.MaxNoms)
            .WithMessage($"Au plus {CorrespondanceNoms.MaxNoms} entreprises à la fois.");
    }
}

/// <summary>
/// Trouve les relations de chaque entreprise (mêmes règles de comparaison des noms que les entreprises suivies).
/// Les entreprises sans relation ne sont pas renvoyées.
/// </summary>
public sealed class ContactsDansEntreprisesQueryHandler(IContactLinkedInRepository repository)
    : IRequestHandler<ContactsDansEntreprisesQuery, IReadOnlyList<ContactsEntrepriseDto>>
{
    /// <summary>Relations renvoyées au plus par entreprise.</summary>
    public const int MaxParEntreprise = 10;

    /// <inheritdoc />
    public async Task<IReadOnlyList<ContactsEntrepriseDto>> Handle(ContactsDansEntreprisesQuery request, CancellationToken cancellationToken)
    {
        var index = new IndexNoms<ContactLinkedIn>(
            (await repository.ListerAsync(cancellationToken)).Where(c => c.Entreprise is not null),
            c => EntrepriseSuivie.Normaliser(c.Entreprise));

        var resultats = new List<ContactsEntrepriseDto>();
        foreach (var nom in request.Noms.Where(n => !string.IsNullOrWhiteSpace(n)).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var trouves = index.Chercher(EntrepriseSuivie.Normaliser(nom))
                .OrderBy(c => c.NomComplet, StringComparer.CurrentCultureIgnoreCase)
                .Take(MaxParEntreprise)
                .Select(c => new ContactLinkedInDto(c.NomComplet, c.Poste, c.Url, c.Entreprise))
                .ToList();
            if (trouves.Count > 0)
            {
                resultats.Add(new ContactsEntrepriseDto(nom, trouves));
            }
        }

        return resultats;
    }
}
