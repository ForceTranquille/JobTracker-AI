import { Entreprise, OffreEmploi, Profil, ScoreCorrespondance } from '../../../core/models/api.models';
import { LIBELLES_MODE_TRAVAIL, LIBELLES_TYPE_EMPLOI } from '../../../shared/libelles';
import { contientMot, de, normaliser } from '../../../shared/texte';

/** Réponse structurée selon la méthode STAR (Situation, Tâche, Action, Résultat). */
export interface ReponseStar {
  situation: string;
  tache: string;
  action: string;
  resultat: string;
}

/** Catégorie affichée à côté de chaque question, pour repérer le type de réponse attendu. */
export type CategorieQuestion = 'Présentation' | 'Technique' | 'Comportementale' | 'Motivation' | 'Conditions';

/** Question probable avec sa réponse suggérée. Une seule de star et reponse est remplie. */
export interface QuestionEntrevue {
  categorie: CategorieQuestion;
  question: string;
  /** Réponse STAR pour les questions d'expérience, ou texte libre pour les autres. */
  star: ReponseStar | null;
  reponse: string | null;
  conseil: string;
}

/** Contenu complet de l'onglet Entrevue. */
export interface PreparationEntrevue {
  /** Ce que l'on sait de l'entreprise et du poste, en phrases courtes. */
  entreprise: string[];
  /** À vérifier avant l'entrevue (sources externes). */
  aVerifier: string[];
  questions: QuestionEntrevue[];
  questionsAPoser: string[];
}

/** Tout ce qu'il faut pour préparer l'entrevue ; entreprise, profil et score peuvent manquer. */
export interface DonneesEntrevue {
  offre: OffreEmploi;
  entreprise: Entreprise | null;
  profil: Profil | null;
  score: ScoreCorrespondance | null;
  /** Montant à demander (voir salaires.ts), pour préparer la question des attentes salariales. */
  salaireADemander: string | null;
}

/** Phrases du CV, pour retrouver l'expérience qui mentionne une compétence. */
export function phrasesCv(cv: string): string[] {
  return cv
    .split(/(?<=[.!?])\s+|\n+/)
    .map((p) => p.replace(/^[-•*\s]+/, '').trim())
    .filter((p) => p.length > 12);
}

/** Première phrase du CV qui cite la compétence et n'a pas déjà servi (une expérience = un exemple). */
function phraseQuiMentionne(phrases: string[], competence: string, dejaUtilisees: Set<string>): string | null {
  return phrases.find((p) => !dejaUtilisees.has(p) && contientMot(p, competence)) ?? null;
}

/**
 * Met la première lettre en minuscule sans toucher aux sigles :
 * « Développeur .NET » → « développeur .NET », mais « QA analyste » et « .NET » restent tels quels.
 */
export const enMinuscule = (texte: string) =>
  /^[A-ZÀ-Ý][a-zà-ÿ]/.test(texte) ? texte.charAt(0).toLowerCase() + texte.slice(1) : texte;

/** Années d'expérience déclarées dans le profil pour une compétence, ou null si elle n'y figure pas. */
function annees(profil: Profil | null, competence: string): number | null {
  const cle = normaliser(competence);
  return profil?.competences.find((c) => normaliser(c.nom) === cle)?.anneesExperience ?? null;
}

/** Retire le point final, pour insérer une phrase du CV au milieu d'une autre. */
const sansPoint = (texte: string) => texte.replace(/[.\s]+$/, '');

/**
 * Prépare une entrevue sans IA, à partir de l'offre, du profil et du score : questions probables,
 * réponses suggérées (méthode STAR pour les questions d'expérience) et questions à poser à l'employeur.
 * Les passages entre crochets sont à compléter avec un exemple réel : rien n'est inventé.
 */
export function preparerEntrevue(d: DonneesEntrevue): PreparationEntrevue {
  const { offre, entreprise, profil, score } = d;
  const nomEntreprise = entreprise?.nom ?? 'l’entreprise';
  const phrases = phrasesCv(profil?.resumeCv ?? '');
  const obligatoires = offre.competences.filter((c) => c.importance === 'Obligatoire').map((c) => c.nom);
  const souhaitees = offre.competences.filter((c) => c.importance === 'Souhaitee').map((c) => c.nom);
  // Seulement ce que le candidat a réellement : points forts du score, sinon exigences présentes dans son profil.
  const atouts = (
    score?.pointsForts.length
      ? score.pointsForts
      : obligatoires.filter((c) => profil?.competences.some((p) => normaliser(p.nom) === normaliser(c)))
  ).slice(0, 3);
  const manques = score?.manques ?? [];

  // ---------------------------------------------------------------- Entreprise et poste
  const infos: string[] = [];
  const lieu = [entreprise?.ville, entreprise?.secteur].filter(Boolean).join(', ');
  infos.push(`${nomEntreprise}${lieu ? ` (${lieu})` : ''} recrute pour le poste ${de(offre.titre)}.`);
  infos.push(
    `${LIBELLES_TYPE_EMPLOI[offre.typeEmploi]}, ${LIBELLES_MODE_TRAVAIL[offre.modeTravail].toLowerCase()}` +
      `${offre.localisation ? `, ${offre.localisation}` : ''}.`,
  );
  if (obligatoires.length) infos.push(`Exigences : ${obligatoires.join(', ')}.`);
  if (souhaitees.length) infos.push(`Atouts : ${souhaitees.join(', ')}.`);
  if (score) infos.push(`Votre correspondance : ${score.valeur} sur 100.`);

  const aVerifier = [
    entreprise?.siteWeb ? `Le site ${entreprise.siteWeb} : produits, clients, valeurs.` : `Le site de ${nomEntreprise} : produits, clients, valeurs.`,
    `La page LinkedIn de ${nomEntreprise} : taille de l’équipe, publications récentes, profil de la personne qui vous reçoit.`,
    `Les actualités des derniers mois (projets, acquisitions, embauches) pour montrer votre intérêt.`,
  ];

  // ---------------------------------------------------------------- Questions
  const questions: QuestionEntrevue[] = [];
  const titre = profil?.titre?.trim() || null;
  const utilisees = new Set<string>();
  // La présentation résume la première expérience ; une question technique peut ensuite la détailler.
  const recente = phrases[0] ?? null;
  const ans0 = profil?.anneesExperience ?? 0;
  const presentation = titre
    ? `Je suis ${enMinuscule(titre)}${ans0 > 0 ? ` avec ${ans0} an${ans0 > 1 ? 's' : ''} d’expérience` : ''}. `
    : '[Votre titre et vos années d’expérience.] ';

  questions.push({
    categorie: 'Présentation',
    question: 'Parlez-moi de vous.',
    star: null,
    reponse:
      presentation +
      (atouts.length ? `Je travaille surtout avec ${atouts.join(', ')}, ce qui correspond à ce que vous cherchez. ` : '') +
      (recente ? `Récemment : ${sansPoint(recente)}. ` : '[Votre dernier poste et votre principale réalisation.] ') +
      `Le poste ${de(offre.titre)} m’intéresse parce que [ce qui vous attire chez ${nomEntreprise}].`,
    conseil: 'Deux minutes au maximum : présent, passé, puis pourquoi ce poste. Pas de parcours chronologique complet.',
  });

  // Quatre exigences au plus : au-delà, la liste devient trop longue pour être préparée sérieusement.
  for (const competence of obligatoires.slice(0, 4)) {
    const phrase = phraseQuiMentionne(phrases, competence, utilisees);
    if (phrase) utilisees.add(phrase);
    // Sert seulement au conseil : distingue « déjà utilisée plus haut » de « absente du CV ».
    const citee = phrases.some((p) => contientMot(p, competence));
    const ans = annees(profil, competence);
    questions.push({
      categorie: 'Technique',
      question: `Décrivez un projet où vous avez utilisé ${competence}.`,
      star: {
        situation: phrase
          ? `${sansPoint(phrase)}.`
          : `[Le projet et le contexte : employeur, équipe, enjeu.]`,
        tache: `Ma responsabilité : [ce que vous deviez livrer avec ${competence}]${ans ? ` (${ans} an${ans > 1 ? 's' : ''} de pratique)` : ''}.`,
        action: `J’ai [conçu, développé, optimisé…] en ${competence} : [deux ou trois décisions techniques précises].`,
        resultat: `[Un résultat mesurable : temps de réponse, bogues en moins, délai tenu, utilisateurs servis.]`,
      },
      reponse: null,
      conseil: phrase
        ? 'Cette expérience vient de votre CV : ajoutez un chiffre au résultat.'
        : citee
          ? `Votre CV cite ${competence} dans une expérience déjà utilisée plus haut : choisissez un autre projet pour varier.`
          : `Votre CV ne mentionne pas ${competence} : préparez un exemple concret, même un projet personnel ou de formation.`,
    });
  }

  questions.push(
    {
      categorie: 'Comportementale',
      question: 'Racontez une situation où vous avez dû livrer sous une forte pression de délai.',
      star: {
        situation: '[Le projet, la date limite et ce qui la rendait difficile.]',
        tache: '[Ce qui dépendait de vous.]',
        action: 'J’ai priorisé avec l’équipe, découpé le travail en petites livraisons et signalé tôt les risques au gestionnaire.',
        resultat: '[Livré à temps, ou ce qui a été livré et ce que vous avez appris.]',
      },
      reponse: null,
      conseil: 'Montrez la méthode (priorités, communication), pas seulement les heures supplémentaires.',
    },
    {
      categorie: 'Comportementale',
      question: 'Parlez-moi d’un désaccord avec un collègue et de la façon dont vous l’avez réglé.',
      star: {
        situation: '[Le désaccord : choix technique, revue de code, priorité.]',
        tache: 'Trouver une solution sans bloquer l’équipe.',
        action: 'J’ai écouté ses arguments, proposé de comparer les deux options sur des critères concrets (performance, maintenance) et nous avons tranché ensemble.',
        resultat: '[La décision prise et la relation de travail après.]',
      },
      reponse: null,
      conseil: 'Restez factuel et positif sur l’autre personne.',
    },
  );

  // Un seul manque, le premier du score : assez pour préparer la question sans alourdir la liste.
  if (manques.length) {
    const manque = manques[0];
    questions.push({
      categorie: 'Comportementale',
      question: `Vous n’avez pas encore travaillé avec ${manque}. Comment comptez-vous combler cet écart ?`,
      star: {
        situation: '[Une fois où vous avez appris une technologie rapidement pour un projet.]',
        tache: `Être autonome rapidement, comme je le serais avec ${manque}.`,
        action: `J’ai suivi la documentation officielle, fait un petit projet d’essai et demandé une revue à un collègue. Pour ${manque}, j’ai déjà commencé [formation, projet personnel].`,
        resultat: '[En combien de temps vous étiez productif.]',
      },
      reponse: null,
      conseil: 'Ne cachez pas le manque : montrez un plan et une preuve que vous apprenez vite.',
    });
  }

  questions.push(
    {
      categorie: 'Motivation',
      question: `Pourquoi voulez-vous travailler chez ${nomEntreprise} ?`,
      star: null,
      reponse:
        `Ce qui m’attire, c’est [un projet, un produit ou une valeur de ${nomEntreprise} trouvé dans vos recherches]. ` +
        (atouts.length ? `Le poste demande ${atouts.join(', ')}, que je pratique au quotidien, ` : 'Le poste correspond à mon expérience, ') +
        `et je veux contribuer à [l’enjeu de l’équipe] tout en progressant.`,
      conseil: 'Citez un élément précis de l’entreprise : c’est ce qui distingue une réponse préparée.',
    },
    {
      categorie: 'Conditions',
      question: 'Quelles sont vos attentes salariales ?',
      star: null,
      reponse: d.salaireADemander
        ? `Selon le poste et le marché, je vise environ ${d.salaireADemander} par année. Je reste ouvert à discuter de l’ensemble des conditions (avantages, télétravail, formation).`
        : 'Je vise un salaire aligné sur le marché pour ce poste et mon expérience ; pouvez-vous me donner la fourchette prévue ?',
      conseil: 'Donnez un chiffre précis plutôt qu’une fourchette large : le premier chiffre sert d’ancrage.',
    },
  );

  const questionsAPoser = [
    'À quoi ressemble une journée type dans l’équipe ?',
    `Quels sont les principaux défis techniques des six prochains mois${obligatoires[0] ? ` avec ${obligatoires[0]}` : ''} ?`,
    'Comment se passent l’accueil et la formation des nouvelles personnes ?',
    'Quelles sont les prochaines étapes du processus de sélection ?',
  ];

  return { entreprise: infos, aVerifier, questions, questionsAPoser };
}

/** Version texte, pour copier la préparation dans un document ou des notes. */
export function preparationEnTexte(p: PreparationEntrevue, poste: string): string {
  const lignes = [`Préparation d’entrevue – ${poste}`, '', 'Entreprise et poste', ...p.entreprise.map((l) => `- ${l}`), ''];
  lignes.push('À vérifier', ...p.aVerifier.map((l) => `- ${l}`), '');
  p.questions.forEach((q, i) => {
    lignes.push(`${i + 1}. ${q.question} (${q.categorie})`);
    if (q.star) {
      lignes.push(`   Situation : ${q.star.situation}`, `   Tâche : ${q.star.tache}`, `   Action : ${q.star.action}`, `   Résultat : ${q.star.resultat}`);
    } else if (q.reponse) {
      lignes.push(`   ${q.reponse}`);
    }
    lignes.push(`   Conseil : ${q.conseil}`, '');
  });
  lignes.push('Questions à poser', ...p.questionsAPoser.map((l) => `- ${l}`));
  return lignes.join('\n');
}
