namespace JobTracker.Application.Dtos;

/// <summary>Étape de la chronologie d'une entreprise sous le radar.</summary>
public sealed record EvenementRadarDto(Guid Id, string Description, bool Automatique, DateTime SurvenuLeUtc);

/// <summary>Bilan d'un import des relations LinkedIn.</summary>
/// <param name="NombreImportes">Relations enregistrées.</param>
/// <param name="NombreIgnores">Lignes ignorées (sans nom).</param>
public sealed record ImportContactsDto(int NombreImportes, int NombreIgnores);

/// <summary>Relations LinkedIn importées : nombre et date du dernier import.</summary>
public sealed record ResumeContactsDto(int Nombre, DateTime? ImporteLeUtc);

/// <summary>Relation LinkedIn qui travaille dans une entreprise (avec le nom d'entreprise tel qu'écrit sur LinkedIn).</summary>
public sealed record ContactLinkedInDto(string NomComplet, string? Poste, string? Url, string? Entreprise);

/// <summary>Relations connues dans une entreprise.</summary>
public sealed record ContactsEntrepriseDto(string Nom, IReadOnlyList<ContactLinkedInDto> Contacts);

/// <summary>Contrat public récent d'une entreprise.</summary>
public sealed record ContratPublicDto(string Fournisseur, string? Acheteur, string? Titre, decimal? Montant, DateOnly? Date);

/// <summary>Contrats publics récents d'une entreprise.</summary>
public sealed record ContratsEntrepriseDto(string Nom, IReadOnlyList<ContratPublicDto> Contrats);

/// <summary>Signal des contrats publics pour une liste d'entreprises.</summary>
/// <param name="Entreprises">Entreprises qui ont au moins un contrat récent.</param>
/// <param name="Source">Description de la source lue.</param>
/// <param name="Erreur">Message si la source n'a pas pu être lue.</param>
/// <param name="Desactive">Vrai si le signal est désactivé par la configuration.</param>
public sealed record SignalContratsDto(IReadOnlyList<ContratsEntrepriseDto> Entreprises, string? Source, string? Erreur, bool Desactive);

/// <summary>Courriel de candidature spontanée rédigé pour une entreprise.</summary>
public sealed record CourrielSpontaneDto(string Objet, string Corps, string? Destinataire);
