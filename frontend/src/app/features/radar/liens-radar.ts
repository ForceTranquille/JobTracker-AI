/**
 * Liens du radar d'embauche, construits dans le navigateur : recherche LinkedIn du recruteur ou de la direction
 * RH, page carrières, et libellé de la tendance des offres. Aucun service payant, aucune donnée envoyée ailleurs
 * que sur le site visé, au clic.
 */
import { ContactLinkedIn, ContratPublic } from '../../core/models/api.models';
import { StatutRadar } from '../../core/models/enums';

/** Recherche de personnes sur LinkedIn (connexion requise côté LinkedIn). */
function recherchePersonnes(motsCles: string): string {
  return `https://www.linkedin.com/search/results/people/?keywords=${encodeURIComponent(motsCles)}`;
}

/** Recherche LinkedIn des recruteurs de l'entreprise. */
export function lienRecruteur(entreprise: string): string {
  return recherchePersonnes(`recruteur ${entreprise.trim()}`);
}

/** Recherche LinkedIn de la direction des ressources humaines de l'entreprise. */
export function lienRh(entreprise: string): string {
  return recherchePersonnes(`ressources humaines ${entreprise.trim()}`);
}

/**
 * Vos relations directes (1er niveau) dont le profil mentionne l'entreprise : la recherche est faite par LinkedIn,
 * donc toujours à jour, même quand l'export LinkedIn ne contiendra plus l'entreprise des relations.
 */
export function lienRelations(entreprise: string): string {
  return `https://www.linkedin.com/search/results/people/?keywords=${encodeURIComponent(entreprise.trim())}&network=%5B%22F%22%5D`;
}

/** Page de l'entreprise sur LinkedIn (recherche d'entreprises). */
export function lienPageLinkedIn(entreprise: string): string {
  return `https://www.linkedin.com/search/results/companies/?keywords=${encodeURIComponent(entreprise.trim())}`;
}

/** Page carrières : celle notée sur la fiche, sinon une recherche web « <entreprise> carrières ». */
export function lienCarrieres(entreprise: string, siteCarrieres: string | null = null): string {
  const site = siteCarrieres?.trim();
  if (site && /^https?:\/\//i.test(site)) {
    return site;
  }
  return `https://duckduckgo.com/?q=${encodeURIComponent(`${entreprise.trim()} carrières emplois`)}`;
}

/** « 7 offres actives », « 1 offre active », « Aucune offre active ». */
export function libelleOffres(nombre: number | null): string {
  if (nombre === null) return 'Offres non vérifiées';
  if (nombre === 0) return 'Aucune offre active';
  return nombre === 1 ? '1 offre active' : `${nombre} offres actives`;
}

/**
 * Tendance des offres d'un favori : valeur courte affichée (« +2 »), phrase complète pour les lecteurs d'écran et
 * l'infobulle, et ton visuel ; null s'il n'y a pas de point de comparaison.
 */
export function tendance(
  ecart: number | null,
): { court: string; texte: string; ton: 'hausse' | 'baisse' | 'stable' } | null {
  if (ecart === null) return null;
  if (ecart === 0) return { court: 'Stable', texte: 'Stable depuis la dernière recherche', ton: 'stable' };
  const nombre = Math.abs(ecart);
  const offres = nombre > 1 ? 'offres' : 'offre';
  return ecart > 0
    ? { court: `+${ecart}`, texte: `${nombre} ${offres} de plus depuis la dernière recherche`, ton: 'hausse' }
    : { court: `${ecart}`, texte: `${nombre} ${offres} de moins depuis la dernière recherche`, ton: 'baisse' };
}

/** Ordre d'affichage des statuts : les démarches actives d'abord. */
export const ORDRE_STATUTS: readonly StatutRadar[] = ['AContacter', 'Contactee', 'CandidatureEnvoyee', 'EnDiscussion', 'PasPourMoi'];

/** Vrai si deux noms d'entreprise s'écrivent pareil (sans tenir compte de la casse, des accents ni des espaces). */
function memeNom(a: string, b: string): boolean {
  const simple = (n: string) => n.normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/\s+/g, ' ').trim().toLowerCase();
  return simple(a) === simple(b);
}

/**
 * « Vous connaissez Julie Roy », « … Julie Roy et Marc Tremblay », « … Julie Roy, Marc Tremblay et 2 autres ».
 * Si l'entreprise notée sur LinkedIn s'écrit autrement que celle de la carte, elle est précisée (« chez Groupe
 * CGI ») pour que la correspondance puisse être vérifiée d'un coup d'œil.
 */
export function libelleContacts(contacts: readonly ContactLinkedIn[], nomEntreprise = ''): string | null {
  if (contacts.length === 0) return null;
  const noms = contacts.map((c) => c.nomComplet);
  const autres = noms.length - 2;
  const qui =
    noms.length === 1
      ? noms[0]
      : noms.length === 2
        ? `${noms[0]} et ${noms[1]}`
        : `${noms[0]}, ${noms[1]} et ${autres} ${autres > 1 ? 'autres' : 'autre'}`;
  const ecrite = contacts[0].entreprise;
  const chez = ecrite && nomEntreprise && !memeNom(ecrite, nomEntreprise) ? ` (chez ${ecrite})` : '';
  return `Vous connaissez ${qui}${chez}`;
}

const MONTANT = new Intl.NumberFormat('fr-CA', { style: 'currency', currency: 'CAD', maximumFractionDigits: 0 });

/**
 * « Contrat public de 450 000 $ avec Hydro-Québec, le 20 nov. » (les parties inconnues sont omises). Si le
 * fournisseur s'écrit autrement que l'entreprise de la carte, il est précisé (« attribué à CGI inc. »).
 */
export function libelleContrat(contrat: ContratPublic, nomEntreprise = ''): string {
  const montant = contrat.montant !== null ? ` de ${MONTANT.format(contrat.montant)}` : '';
  const acheteur = contrat.acheteur ? ` avec ${contrat.acheteur}` : '';
  const date = contrat.date
    ? `, le ${new Date(`${contrat.date}T12:00:00`).toLocaleDateString('fr-CA', { day: 'numeric', month: 'short' })}`
    : '';
  const fournisseur = nomEntreprise && !memeNom(contrat.fournisseur, nomEntreprise) ? ` (attribué à ${contrat.fournisseur})` : '';
  return `Contrat public${montant}${acheteur}${date}${fournisseur}`;
}
