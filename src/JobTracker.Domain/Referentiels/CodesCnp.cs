using System.Collections.ObjectModel;

namespace JobTracker.Domain.Referentiels;

/// <summary>
/// Codes de la Classification nationale des professions (CNP 2021) des métiers des technologies de l'information,
/// avec les intitulés de poste utilisés pour chercher les entreprises qui recrutent dans ce métier.
/// </summary>
public static class CodesCnp
{
    /// <summary>Codes connus, dans l'ordre d'affichage.</summary>
    public static readonly IReadOnlyList<CodeCnp> Tous = new ReadOnlyCollection<CodeCnp>(
    [
        new("21232", "Développeurs et programmeurs de logiciels", ["développeur logiciel", "programmeur", "software developer"], ["software developer", "software programmer", ".NET developer"]),
        new("21234", "Développeurs Web et programmeurs Web", ["développeur web", "développeur full stack", "web developer"], ["web developer", "full stack developer", "front end developer"]),
        new("21231", "Ingénieurs et concepteurs en logiciel", ["ingénieur logiciel", "architecte logiciel", "software engineer"], ["software engineer", "software architect", "backend engineer"]),
        new("21230", "Développeurs et programmeurs de systèmes informatiques", ["programmeur analyste", "analyste-programmeur", "systems developer"], ["systems developer", "programmer analyst", "application developer"]),
        new("21233", "Concepteurs Web", ["concepteur web", "designer UX", "web designer"], ["web designer", "UX designer", "UI designer"]),
        new("21211", "Scientifiques des données", ["scientifique des données", "data scientist", "ingénieur IA"], ["data scientist", "machine learning engineer", "AI engineer"]),
        new("21220", "Spécialistes de la cybersécurité", ["analyste cybersécurité", "sécurité informatique", "cybersecurity analyst"], ["cybersecurity analyst", "information security analyst", "security engineer"]),
        new("21221", "Spécialistes des systèmes d'affaires", ["analyste d'affaires", "analyste fonctionnel", "business analyst"], ["business analyst", "functional analyst", "business systems analyst"]),
        new("21222", "Spécialistes des systèmes d'information", ["analyste des systèmes", "administrateur systèmes", "DevOps"], ["systems analyst", "systems administrator", "DevOps engineer"]),
        new("21223", "Analystes et administrateurs de bases de données", ["administrateur de bases de données", "DBA", "analyste de données"], ["database administrator", "DBA", "data analyst"]),
        new("22220", "Techniciens de réseau informatique et du Web", ["technicien réseau", "administrateur réseau", "network technician"], ["network technician", "network administrator", "network engineer"]),
        new("22221", "Agents de soutien aux utilisateurs", ["technicien informatique", "soutien technique", "help desk"], ["IT support technician", "help desk", "desktop support"]),
        new("22222", "Évaluateurs de systèmes informatiques", ["analyste assurance qualité", "testeur logiciel", "QA analyst"], ["QA analyst", "software tester", "test automation engineer"]),
        new("20012", "Gestionnaires des systèmes informatiques", ["gestionnaire TI", "chef d'équipe développement", "IT manager"], ["IT manager", "development team lead", "engineering manager"]),
    ]);

    /// <summary>Retourne le code demandé (espaces ignorés), ou null s'il est inconnu.</summary>
    public static CodeCnp? Trouver(string? code) =>
        string.IsNullOrWhiteSpace(code) ? null : Tous.FirstOrDefault(c => c.Code == code.Trim());
}

/// <summary>Code CNP et ses intitulés de recherche.</summary>
/// <param name="Code">Code à cinq chiffres (ex. « 21232 »).</param>
/// <param name="Titre">Titre officiel, en français.</param>
/// <param name="MotsCles">Intitulés de poste cherchés au Canada et dans les pays francophones.</param>
/// <param name="MotsClesAnglais">
/// Intitulés en anglais, pour les marchés qui recrutent en anglais (États-Unis, Royaume-Uni, Golfe…) : la CNP est
/// canadienne, mais le métier, lui, se cherche partout.
/// </param>
public sealed record CodeCnp(string Code, string Titre, IReadOnlyList<string> MotsCles, IReadOnlyList<string> MotsClesAnglais);
