import { Candidature } from '../../../core/models/api.models';
import { StatutCandidature } from '../../../core/models/enums';
import { CarteTableau } from './carte-tableau';
import { FILTRES_VIDES, filtrerCartes } from './filtrer-cartes';
import {
  etatLimite,
  extraireEtiquettes,
  grouperParCouloir,
  idCourt,
  nettoyerManque,
  plageScoreCarte,
} from './organisation-tableau';

function carte(
  id: string,
  statut: StatutCandidature,
  relanceDue: boolean,
  extra: Partial<CarteTableau> = {},
): CarteTableau {
  return {
    statut,
    candidature: { id, statut, relanceEstDue: relanceDue, score: null } as unknown as Candidature,
    titreOffre: `Poste ${id}`,
    nomEntreprise: 'Desjardins',
    activiteLe: '2026-11-01T00:00:00Z',
    ...extra,
  };
}

const score = (manques: string[]) => ({ valeur: 60, pointsForts: [], manques, calculeLeUtc: '' });

describe('limite de travail en cours (WIP)', () => {
  it('sans limite : le simple nombre', () => {
    expect(etatLimite(3, null)).toEqual({
      texte: '3',
      depassee: false,
      description: '3 candidatures',
    });
    expect(etatLimite(1, undefined).description).toBe('1 candidature');
  });

  it('atteinte n’est pas dépassée ; au-delà, la description le dit en texte', () => {
    expect(etatLimite(5, 5)).toMatchObject({ texte: '5/5', depassee: false });
    expect(etatLimite(5, 5).description).toBe('5 candidatures sur une limite de 5');
    const depassee = etatLimite(6, 5);
    expect(depassee).toMatchObject({ texte: '6/5', depassee: true });
    expect(depassee.description).toBe('6 candidatures, limite de 5 dépassée');
  });
});

describe('couloirs', () => {
  it('sépare « À relancer » et « Autres » en conservant l’ordre', () => {
    const [relancer, autres] = grouperParCouloir([
      carte('a', 'Postulee', true),
      carte('b', 'Brouillon', false),
      carte('c', 'Entrevue', true),
    ]);
    expect(relancer.libelle).toBe('À relancer');
    expect(relancer.cartes.map((c) => c.candidature.id)).toEqual(['a', 'c']);
    expect(autres.cartes.map((c) => c.candidature.id)).toEqual(['b']);
  });

  it('donne toujours deux couloirs, même vides', () => {
    expect(grouperParCouloir([]).map((c) => c.cartes.length)).toEqual([0, 0]);
  });
});

describe('étiquettes des compétences manquantes', () => {
  it('retire les suffixes et les explications', () => {
    expect(nettoyerManque('Kafka (obligatoire)')).toBe('Kafka');
    expect(nettoyerManque('Azure DevOps : peu d’expérience récente')).toBe('Azure DevOps');
    expect(nettoyerManque('Docker – souhaité')).toBe('Docker');
    expect(nettoyerManque('Entity Framework Core 8')).toBe('Entity Framework Core 8');
  });

  it('garde au plus 3 étiquettes distinctes puis « +N »', () => {
    const resultat = extraireEtiquettes(
      score(['Kafka (obligatoire)', 'kafka', 'Java', 'Kubernetes (souhaitée)', 'AWS', 'MLOps']),
    );
    expect(resultat).toEqual({ visibles: ['Kafka', 'Java', 'Kubernetes'], reste: 2 });
  });

  it('sans score ou sans manque : aucune étiquette', () => {
    expect(extraireEtiquettes(null)).toEqual({ visibles: [], reste: 0 });
    expect(extraireEtiquettes(score([]))).toEqual({ visibles: [], reste: 0 });
  });
});

describe('numéro court et plage de score', () => {
  it('prend les 4 premiers caractères hexadécimaux du Guid', () => {
    expect(idCourt('a3f2c9d1-0000-4000-8000-000000000000')).toBe('#A3F2');
    expect(idCourt('c1')).toBe('#C1');
  });

  it('colore la barre : ≥ 70, 40 à 69, < 40, sans score', () => {
    expect(plageScoreCarte(70)).toBe('eleve');
    expect(plageScoreCarte(69)).toBe('moyen');
    expect(plageScoreCarte(40)).toBe('moyen');
    expect(plageScoreCarte(39)).toBe('faible');
    expect(plageScoreCarte(null)).toBe('aucun');
  });
});

describe('filtres étendus', () => {
  const cartes = [
    carte('a', 'Postulee', false, {
      entrepriseId: 'e1',
      typeEmploi: 'TempsPlein',
      modeTravail: 'Hybride',
    }),
    carte('b', 'Postulee', false, {
      entrepriseId: 'e2',
      typeEmploi: 'Contrat',
      modeTravail: 'Teletravail',
    }),
    carte('c', 'Postulee', false, {}),
  ];

  it('filtre par entreprise, type d’emploi et mode de travail (OU dans un critère, ET entre critères)', () => {
    const ids = (f: Partial<typeof FILTRES_VIDES>) =>
      filtrerCartes(cartes, { ...FILTRES_VIDES, ...f }).map((c) => c.candidature.id);
    expect(ids({ entreprises: ['e1', 'e2'] })).toEqual(['a', 'b']);
    expect(ids({ typesEmploi: ['Contrat'] })).toEqual(['b']);
    expect(ids({ modesTravail: ['Hybride'], entreprises: ['e2'] })).toEqual([]);
    expect(ids({})).toEqual(['a', 'b', 'c']);
  });
});

describe('extraireEtiquettes avec manque d’années', () => {
  it('marque « (expérience) » une compétence à la fois forte et manquante', () => {
    const etiquettes = extraireEtiquettes({
      valeur: 58,
      pointsForts: ['C# (obligatoire)'],
      manques: ['C# : 5 ans demandés, 3 ans au profil', 'WPF (obligatoire)'],
      calculeLeUtc: '2026-11-29T00:00:00Z',
    });
    expect(etiquettes.visibles).toEqual(['C# (expérience)', 'WPF']);
  });
});
