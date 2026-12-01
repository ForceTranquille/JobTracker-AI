import { OffreEmploi, Profil } from '../../../core/models/api.models';
import { phrasesCv, preparationEnTexte, preparerEntrevue } from './preparation-entrevue';

const offre: OffreEmploi = {
  id: 'o1', titre: 'Développeur .NET', description: '', url: null, entrepriseId: 'e1', localisation: 'Montréal',
  typeEmploi: 'TempsPlein', modeTravail: 'Hybride', salaire: null, datePublication: null,
  competences: [
    { nom: 'C#', importance: 'Obligatoire', anneesMinimum: 3 },
    { nom: 'Kubernetes', importance: 'Obligatoire', anneesMinimum: null },
    { nom: 'Azure', importance: 'Souhaitee', anneesMinimum: null },
  ],
  createdAtUtc: '', updatedAtUtc: null,
};
const profil: Profil = {
  id: 'p', nomComplet: 'Rabi Marhoum', titre: 'Développeur full stack', anneesExperience: 5,
  resumeCv: 'Chez TELUS Santé, développement d’API en C# et ASP.NET pour 2 millions d’utilisateurs.\n- Intégration Kafka.',
  competences: [{ nom: 'C#', anneesExperience: 5 }], createdAtUtc: '', updatedAtUtc: null,
};

describe('préparation d’entrevue', () => {
  const p = preparerEntrevue({
    offre, profil, salaireADemander: '95 000 $',
    entreprise: { id: 'e1', nom: 'CGI', ville: 'Montréal', secteur: null, siteWeb: null, createdAtUtc: '', updatedAtUtc: null },
    score: { valeur: 78, pointsForts: ['C#'], manques: ['Kubernetes'], calculeLeUtc: '' },
  });

  it('découpe le CV en phrases', () => {
    expect(phrasesCv(profil.resumeCv)).toEqual([
      'Chez TELUS Santé, développement d’API en C# et ASP.NET pour 2 millions d’utilisateurs.',
      'Intégration Kafka.',
    ]);
  });

  it('reprend l’expérience du CV dans la réponse STAR', () => {
    const q = p.questions.find((x) => x.question.includes('C#'));
    expect(q?.star?.situation).toContain('TELUS Santé');
    expect(q?.star?.tache).toContain('5 ans de pratique');
  });

  it('n’utilise pas deux fois la même expérience', () => {
    const q = preparerEntrevue({
      offre: { ...offre, competences: [{ nom: 'C#', importance: 'Obligatoire', anneesMinimum: null }, { nom: 'ASP.NET', importance: 'Obligatoire', anneesMinimum: null }] },
      profil: { ...profil, resumeCv: 'Intro générale du parcours.\nAPI en C# et ASP.NET chez TELUS Santé.' },
      entreprise: null, score: null, salaireADemander: null,
    }).questions.filter((x) => x.categorie === 'Technique');
    expect(q[0].star?.situation).toContain('TELUS');
    expect(q[1].star?.situation).toMatch(/^\[/);
    expect(q[1].conseil).toContain('déjà utilisée');
  });

  it('signale une compétence absente du CV sans rien inventer', () => {
    const q = p.questions.find((x) => x.question === 'Décrivez un projet où vous avez utilisé Kubernetes.');
    expect(q?.star?.situation).toMatch(/^\[/);
    expect(q?.conseil).toContain('ne mentionne pas Kubernetes');
  });

  it('prépare la question du manque et celle du salaire', () => {
    expect(p.questions.some((x) => x.question.startsWith('Vous n’avez pas encore travaillé avec Kubernetes'))).toBe(true);
    expect(p.questions.find((x) => x.categorie === 'Conditions')?.reponse).toContain('95 000 $');
  });

  it('produit une version texte', () => {
    expect(preparationEnTexte(p, 'Développeur .NET')).toContain('1. Parlez-moi de vous. (Présentation)');
  });
});
