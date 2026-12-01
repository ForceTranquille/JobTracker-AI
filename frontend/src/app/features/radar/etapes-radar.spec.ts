import { EvenementRadar } from '../../core/models/api.models';
import { dateEtape, echeance, grouperParJour, suggestionApres, titreEtape } from './etapes-radar';

const evenement = (id: string, survenuLeUtc: string, etape: EvenementRadar['etape'] = 'Note', description: string | null = 'x'): EvenementRadar => ({
  id, etape, description, automatique: etape === 'ChangementStatut', survenuLeUtc,
});

describe('étapes du radar', () => {
  const maintenant = new Date(2026, 11, 1, 10, 0);

  it('regroupe les étapes par jour, de la plus récente à la plus ancienne', () => {
    const jours = grouperParJour(
      [evenement('a', new Date(2026, 10, 21, 9).toISOString()), evenement('b', new Date(2026, 10, 30, 15).toISOString()), evenement('c', new Date(2026, 10, 21, 16).toISOString())],
      maintenant,
    );

    expect(jours.map((j) => j.cle)).toEqual(['2026-11-30', '2026-11-21']);
    expect(jours[1].evenements.map((e) => e.id)).toEqual(['c', 'a']);
    expect(jours[0].date).toMatch(/^30 nov\.?$/);
  });

  it('montre l’année seulement hors de l’année en cours', () => {
    const [jour] = grouperParJour([evenement('a', new Date(2025, 4, 3, 12).toISOString())], maintenant);
    expect(jour.date).toContain('2025');
  });

  it('titre un changement de statut par le statut atteint', () => {
    expect(titreEtape(evenement('a', '', 'ChangementStatut', 'Contactée → En discussion'))).toBe('Passée à « En discussion »');
    expect(titreEtape(evenement('b', '', 'CvEnvoye', null))).toBe('CV envoyé');
  });

  it('décrit l’échéance de la prochaine étape', () => {
    expect(echeance('2026-12-01', maintenant)).toEqual({ texte: 'aujourd’hui', enRetard: false });
    expect(echeance('2026-12-02', maintenant)?.texte).toBe('demain');
    expect(echeance('2026-12-08', maintenant)?.texte).toBe('dans 7 jours');
    expect(echeance('2026-11-30', maintenant)).toEqual({ texte: 'en retard d’un jour', enRetard: true });
    expect(echeance('2026-11-28', maintenant)?.texte).toBe('en retard de 3 jours');
    expect(echeance(null, maintenant)).toBeNull();
  });

  it('propose une relance une semaine après un envoi, un remerciement après un entretien', () => {
    expect(suggestionApres('CvEnvoye', 'Julie', maintenant)).toEqual({ action: 'Relancer Julie', le: '2026-12-08' });
    expect(suggestionApres('Entretien', null, maintenant)).toEqual({ action: 'Envoyer un remerciement', le: '2026-12-02' });
    expect(suggestionApres('Refus', 'Julie', maintenant)).toBeNull();
  });

  it('date une étape d’aujourd’hui à l’instant, une étape passée à midi', () => {
    expect(dateEtape('2026-12-01', maintenant)).toBe(maintenant.toISOString());
    expect(new Date(dateEtape('2026-11-25', maintenant)).getHours()).toBe(12);
  });
});
