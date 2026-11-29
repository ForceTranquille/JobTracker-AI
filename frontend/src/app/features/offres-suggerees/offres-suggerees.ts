import { CollecteResultat, OffreSuggeree, Salaire } from '../../core/models/api.models';
import { StatutSuggestion } from '../../core/models/enums';
import { pluriel } from '../../shared/texte';
import { Etiquettes, extraireEtiquettes, nettoyerManque } from '../candidatures/kanban/organisation-tableau';

/** Seuils proposés dans le filtre « Score minimal ». */
export const SEUILS_SCORE = [50, 70, 85] as const;

/** Libellés des onglets (statuts) de la page. */
export const LIBELLES_ONGLET: Record<StatutSuggestion, string> = {
  Nouvelle: 'Nouvelles',
  Ignoree: 'Ignorées',
  Ajoutee: 'Ajoutées',
};

/**
 * Ordre d'affichage (le même que l'API) : score décroissant, offres sans score en dernier, puis date de
 * publication (à défaut, de collecte) décroissante.
 */
export function trierOffres(offres: readonly OffreSuggeree[]): OffreSuggeree[] {
  const date = (o: OffreSuggeree) => o.datePublication ?? o.collecteeLeUtc.slice(0, 10);
  return [...offres].sort(
    (a, b) =>
      (b.score?.valeur ?? -1) - (a.score?.valeur ?? -1) ||
      date(b).localeCompare(date(a)) ||
      b.collecteeLeUtc.localeCompare(a.collecteeLeUtc) ||
      a.titre.localeCompare(b.titre, 'fr-CA'),
  );
}

/** Offres dont le score atteint le seuil (sans seuil : toutes ; sans score : exclues dès qu'il y a un seuil). */
export function filtrerParScore(offres: readonly OffreSuggeree[], scoreMin: number | null): OffreSuggeree[] {
  return scoreMin == null ? [...offres] : offres.filter((o) => (o.score?.valeur ?? -1) >= scoreMin);
}

/** Liste affichée : filtrée puis triée. */
export function offresVisibles(offres: readonly OffreSuggeree[], scoreMin: number | null): OffreSuggeree[] {
  return trierOffres(filtrerParScore(offres, scoreMin));
}

/** Jusqu'à 3 compétences manquantes, nettoyées (« Kafka (obligatoire) » → « Kafka »), puis « +N ». */
export function manquesPrincipaux(offre: OffreSuggeree, max = 3): Etiquettes {
  return extraireEtiquettes(offre.score, max);
}

/** Jusqu'à 3 points forts, nettoyés comme les manques et sans doublon. */
export function pointsFortsPrincipaux(offre: OffreSuggeree, max = 3): string[] {
  const vus = new Set<string>();
  const resultat: string[] = [];
  for (const point of offre.score?.pointsForts ?? []) {
    const nom = nettoyerManque(point);
    const cle = nom.toLocaleLowerCase('fr-CA');
    if (nom && !vus.has(cle)) {
      vus.add(cle);
      resultat.push(nom);
    }
  }
  return resultat.slice(0, max);
}

const FORMATS_MONNAIE = new Map<string, Intl.NumberFormat>();

function formaterMontant(montant: number, devise: string): string {
  let format = FORMATS_MONNAIE.get(devise);
  if (!format) {
    try {
      format = new Intl.NumberFormat('fr-CA', { style: 'currency', currency: devise, maximumFractionDigits: 0 });
    } catch {
      format = new Intl.NumberFormat('fr-CA', { maximumFractionDigits: 0 });
    }
    FORMATS_MONNAIE.set(devise, format);
  }
  return format.format(montant);
}

/** « 85 000 $ à 105 000 $ », « À partir de 85 000 $ », « Jusqu’à 105 000 $ », ou null. */
export function libelleSalaire(salaire: Salaire | null): string | null {
  if (!salaire || (salaire.minimum == null && salaire.maximum == null)) {
    return null;
  }
  const { minimum, maximum, devise } = salaire;
  if (minimum != null && maximum != null) {
    return minimum === maximum
      ? formaterMontant(minimum, devise)
      : `${formaterMontant(minimum, devise)} à ${formaterMontant(maximum, devise)}`;
  }
  return minimum != null
    ? `À partir de ${formaterMontant(minimum, devise)}`
    : `Jusqu’à ${formaterMontant(maximum!, devise)}`;
}

/** Message de la notification après « Actualiser maintenant » : « 12 offres trouvées, 5 nouvelles ». */
export function messageCollecte(resultat: CollecteResultat): string {
  const trouvees = pluriel(resultat.trouvees, 'offre trouvée', 'offres trouvées');
  if (resultat.nouvelles === 0) {
    return `${trouvees}, aucune nouvelle`;
  }
  return `${trouvees}, ${pluriel(resultat.nouvelles, 'nouvelle', 'nouvelles')}`;
}

/** Nom accessible du lien de navigation : « Offres suggérées, 12 nouvelles ». */
export function libelleNavigation(nombreNouvelles: number | null | undefined): string {
  return nombreNouvelles
    ? `Offres suggérées, ${pluriel(nombreNouvelles, 'nouvelle', 'nouvelles')}`
    : 'Offres suggérées';
}
