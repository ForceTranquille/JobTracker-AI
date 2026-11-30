/**
 * Vérifie les contrastes WCAG 2.2 AA des paires de jetons de src/styles/_tokens.scss,
 * pour le thème clair ET le thème sombre. Code de sortie 1 si une paire est sous le seuil.
 *
 *   node scripts/verifier-contrastes.ts       (Node 22.18+ : types TypeScript retirés nativement)
 *
 * Texte : 4,5:1 (1.4.3). Composants d'interface et objets graphiques : 3:1 (1.4.11).
 */
import { readFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

import { SEUIL_INTERFACE, SEUIL_TEXTE, rapportContraste } from '../src/app/shared/a11y/contraste.ts';

type Paire = [premierPlan: string, arrierePlan: string, seuil: number, usage: string];

const T = SEUIL_TEXTE;
const I = SEUIL_INTERFACE;

const STATUTS = ['brouillon', 'postulee', 'entrevue', 'offre', 'acceptee', 'refusee', 'abandonnee'];
const SEMANTIQUES = ['succes', 'avertissement', 'danger', 'info'];
const SURFACES = ['couleur-fond', 'couleur-surface', 'couleur-surface-discrete', 'couleur-surface-survol'];

const PAIRES: Paire[] = [
  // Texte sur toutes les surfaces
  ...SURFACES.flatMap((s): Paire[] => [
    ['couleur-texte', s, T, 'texte principal'],
    ['couleur-texte-secondaire', s, T, 'texte secondaire'],
    ['couleur-texte-attenue', s, T, 'texte atténué / indications'],
    ['couleur-accent-texte', s, T, 'liens et texte accent'],
    ['couleur-focus', s, I, 'anneau de focus'],
    ['couleur-bordure-forte', s, I, 'contour des champs de saisie'],
  ]),
  ['couleur-texte', 'couleur-surface-superposee', T, 'texte des menus et dialogues'],
  ['couleur-texte-secondaire', 'couleur-surface-superposee', T, 'texte secondaire des menus'],
  ['couleur-focus', 'couleur-surface-superposee', I, 'focus dans les menus'],
  ['couleur-texte', 'couleur-surface-active', T, 'élément de navigation actif'],
  // Page Candidatures (tableau à la Azure Boards)
  ['couleur-texte-secondaire', 'couleur-surface-active', T, 'compteur de couloir, bouton de colonne survolé'],
  ['avertissement-texte', 'couleur-surface-discrete', T, '« Limite dépassée » dans l’en-tête de colonne'],
  ['couleur-accent-texte', 'couleur-surface-discrete', T, 'filtre actif dans la barre'],
  ['couleur-accent', 'couleur-surface', I, 'contour d’un filtre actif'],
  ['couleur-accent', 'couleur-fond', I, 'contour d’un filtre actif (sur le fond de page)'],
  ['couleur-bordure-forte', 'couleur-surface', I, 'barre de carte sans score'],
  // Offres suggérées : point du compteur de la navigation en barre repliée
  ['couleur-accent-texte', 'couleur-surface-active', I, 'point « nouvelles offres suggérées » sur le lien actif'],
  ['couleur-accent-texte', 'couleur-fond', I, 'point « nouvelles offres suggérées » (barre repliée)'],
  // Accent
  ['couleur-sur-accent', 'couleur-accent', T, 'texte du bouton principal'],
  ['couleur-sur-accent', 'couleur-accent-survol', T, 'bouton principal survolé'],
  ['couleur-accent-texte', 'couleur-accent-discret', T, 'texte sur fond accent discret'],
  ['couleur-accent-texte', 'couleur-accent-discret-survol', T, 'texte accent discret survolé'],
  ['sur-danger', 'danger-plein', T, 'bouton destructif'],
  ['sur-danger', 'danger-plein-survol', T, 'bouton destructif survolé'],
  // Sémantique
  ...SEMANTIQUES.flatMap((s): Paire[] => [
    [`${s}-texte`, `${s}-fond`, T, `message ${s}`],
    [`${s}-texte`, 'couleur-surface', T, `texte ${s} sur surface`],
    [`${s}-plein`, 'couleur-surface', I, `graphique ${s} (anneau, icône)`],
  ]),
  // Statuts
  ...STATUTS.map((s): Paire => [`statut-${s}-texte`, `statut-${s}-fond`, T, `pastille ${s}`]),
  // Avatars
  ...[1, 2, 3, 4, 5, 6, 7, 8].map((n): Paire => [`avatar-${n}-texte`, `avatar-${n}-fond`, T, `avatar ${n}`]),
];

function extraireBloc(source: string, nom: string): string {
  const debut = source.indexOf(`@mixin ${nom} {`);
  if (debut < 0) {
    throw new Error(`Mixin ${nom} introuvable`);
  }
  let profondeur = 0;
  for (let i = source.indexOf('{', debut); i < source.length; i++) {
    if (source[i] === '{') profondeur++;
    if (source[i] === '}' && --profondeur === 0) {
      return source.slice(debut, i);
    }
  }
  throw new Error(`Mixin ${nom} non fermé`);
}

function lireJetons(bloc: string): Map<string, string> {
  const jetons = new Map<string, string>();
  for (const [, nom, valeur] of bloc.matchAll(/--([a-z0-9-]+):\s*([^;]+);/g)) {
    jetons.set(nom, valeur.trim());
  }
  return jetons;
}

function resoudre(jetons: Map<string, string>, nom: string, pile: string[] = []): string {
  const valeur = jetons.get(nom);
  if (valeur === undefined) {
    throw new Error(`Jeton --${nom} introuvable`);
  }
  const reference = /^var\(--([a-z0-9-]+)\)$/.exec(valeur);
  if (reference) {
    if (pile.includes(reference[1])) {
      throw new Error(`Référence circulaire : ${[...pile, nom].join(' → ')}`);
    }
    return resoudre(jetons, reference[1], [...pile, nom]);
  }
  if (!/^#[0-9a-f]{3,8}$/i.test(valeur)) {
    throw new Error(`--${nom} n'est pas une couleur hexadécimale : ${valeur}`);
  }
  return valeur;
}

const ici = dirname(fileURLToPath(import.meta.url));
const source = readFileSync(join(ici, '..', 'src', 'styles', '_tokens.scss'), 'utf8');
let echecs = 0;
let verifications = 0;

for (const [theme, mixin] of [
  ['clair', 'jetons-clairs'],
  ['sombre', 'jetons-sombres'],
] as const) {
  const jetons = lireJetons(extraireBloc(source, mixin));
  console.log(`\nThème ${theme}`);
  for (const [avant, arriere, seuil, usage] of PAIRES) {
    const ratio = rapportContraste(resoudre(jetons, avant), resoudre(jetons, arriere));
    verifications++;
    const ok = ratio >= seuil;
    if (!ok) echecs++;
    const ligne = `${ok ? '  ok ' : '  ÉCHEC'} ${ratio.toFixed(2).padStart(5)}:1 ≥ ${seuil}  --${avant} / --${arriere}  (${usage})`;
    if (!ok || process.argv.includes('--detail')) {
      console.log(ligne);
    }
  }
}

console.log(`\n${verifications} paires vérifiées, ${echecs} échec(s).`);
process.exit(echecs > 0 ? 1 : 0);
