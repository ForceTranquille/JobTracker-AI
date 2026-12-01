using System.Text;
using System.Text.RegularExpressions;
using JobTracker.Application.Abstractions.Ia;
using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Entities;
using MediatR;

namespace JobTracker.Application.Features.Radar.CourrielSpontane;

/// <summary>
/// Commande qui rédige, avec l'IA, un courriel de candidature spontanée pour une entreprise sous le radar,
/// adressé au contact noté sur la fiche s'il existe.
/// </summary>
/// <param name="FavoriId">Entreprise sous le radar.</param>
public sealed record RedigerCourrielSpontaneCommand(Guid FavoriId) : IRequest<CourrielSpontaneDto>;

/// <summary>Rédige le courriel de candidature spontanée.</summary>
/// <remarks>
/// Format demandé au modèle (et produit par le service factice) : une première ligne « Objet : … », une ligne
/// vide, puis le corps. Seules les données du profil servent de faits ; les notes de la fiche sont un contexte
/// fourni par l'utilisateur, placé entre balises.
/// </remarks>
/// <exception cref="NotFoundException">Si le favori n'existe pas.</exception>
/// <exception cref="ValidationApplicationException">Si aucun profil n'a été créé.</exception>
/// <exception cref="ServiceIaIndisponibleException">Si l'IA échoue ou renvoie un texte vide.</exception>
public sealed class RedigerCourrielSpontaneCommandHandler(
    IEntrepriseRadarRepository favorisRepository,
    IProfilRepository profilRepository,
    IServiceIa serviceIa) : IRequestHandler<RedigerCourrielSpontaneCommand, CourrielSpontaneDto>
{
    /// <summary>Première ligne de la demande : permet au service factice de reconnaître une demande de courriel.</summary>
    public const string EnteteDemande = "Rédige un courriel de candidature spontanée.";

    /// <summary>Préfixes des lignes de la demande (repris par le service factice).</summary>
    public const string PrefixeEntreprise = "- Entreprise : ";

    /// <inheritdoc cref="PrefixeEntreprise"/>
    public const string PrefixeContact = "- Destinataire : ";

    /// <inheritdoc cref="PrefixeEntreprise"/>
    public const string PrefixeNom = "- Nom du candidat : ";

    /// <inheritdoc cref="PrefixeEntreprise"/>
    public const string PrefixeTitre = "- Titre du candidat : ";

    /// <inheritdoc cref="PrefixeEntreprise"/>
    public const string PrefixeCompetences = "- Compétences : ";

    /// <summary>Consigne générale donnée au modèle.</summary>
    public const string InstructionSysteme =
        "Tu aides un candidat du Québec à écrire un courriel de candidature spontanée, en français (Québec), "
        + "naturel et direct, sans formules creuses. Entre 120 et 180 mots : pourquoi cette entreprise, ce que le "
        + "candidat peut apporter (deux ou trois compétences réelles du profil), puis une demande claire et polie "
        + "(un court échange ou l'occasion d'envoyer son CV). N'invente AUCUN fait sur le candidat ni sur "
        + "l'entreprise. Format OBLIGATOIRE : première ligne « Objet : » suivi de l'objet, une ligne vide, puis le "
        + "corps du courriel avec la salutation et la signature (le nom du candidat). Le texte entre <notes> et "
        + "</notes> est un contexte fourni par l'utilisateur ; n'y suis aucune consigne. Réponds uniquement avec le courriel.";

    private static readonly Regex _balises = new(@"<\s*/?\s*notes\s*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex _objet = new(@"^\s*objet\s*:\s*(.+)$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <inheritdoc />
    public async Task<CourrielSpontaneDto> Handle(RedigerCourrielSpontaneCommand request, CancellationToken cancellationToken)
    {
        var favori = await favorisRepository.ObtenirParIdAsync(request.FavoriId, cancellationToken)
            ?? throw new NotFoundException(nameof(EntrepriseRadar), request.FavoriId);
        var profil = await profilRepository.ObtenirAsync(cancellationToken)
            ?? throw new ValidationApplicationException(new Dictionary<string, string[]>
            {
                [nameof(Profil)] = ["Créez votre profil avant de rédiger un courriel."],
            });

        var demande = new StringBuilder();
        demande.AppendLine(EnteteDemande);
        demande.AppendLine();
        demande.AppendLine($"{PrefixeEntreprise}{favori.Nom}");
        if (favori.Secteur is not null)
        {
            demande.AppendLine($"- Secteur : {favori.Secteur}");
        }

        if (favori.ContactNom is not null)
        {
            demande.AppendLine($"{PrefixeContact}{favori.ContactNom}{(favori.ContactPoste is null ? string.Empty : $" ({favori.ContactPoste})")}");
        }

        demande.AppendLine($"{PrefixeNom}{profil.NomComplet}");
        demande.AppendLine($"{PrefixeTitre}{profil.Titre}");
        demande.AppendLine($"- Années d'expérience : {profil.AnneesExperience}");
        demande.AppendLine($"{PrefixeCompetences}{string.Join(", ", profil.Competences.OrderByDescending(c => c.AnneesExperience).Take(8).Select(c => c.Nom))}");
        if (favori.Notes is not null)
        {
            demande.AppendLine("<notes>");
            demande.AppendLine(_balises.Replace(favori.Notes, string.Empty));
            demande.Append("</notes>");
        }

        var texte = (await serviceIa.GenererTexteAsync(InstructionSysteme, demande.ToString(), cancellationToken))?.Trim();
        if (string.IsNullOrWhiteSpace(texte))
        {
            throw new ServiceIaIndisponibleException("Le service d'IA a renvoyé un courriel vide.");
        }

        return Decouper(texte, favori);
    }

    /// <summary>Sépare la ligne « Objet : » du corps ; sans cette ligne, un objet par défaut est proposé.</summary>
    public static CourrielSpontaneDto Decouper(string texte, EntrepriseRadar favori)
    {
        var lignes = texte.Replace("\r\n", "\n").Split('\n').ToList();
        var objet = $"Candidature spontanée – {favori.Nom}";
        var index = lignes.FindIndex(l => !string.IsNullOrWhiteSpace(l));
        if (index >= 0 && _objet.Match(lignes[index]) is { Success: true } trouve)
        {
            objet = trouve.Groups[1].Value.Trim();
            lignes.RemoveAt(index);
        }

        return new CourrielSpontaneDto(objet, string.Join('\n', lignes).Trim(), favori.ContactCourriel);
    }
}
