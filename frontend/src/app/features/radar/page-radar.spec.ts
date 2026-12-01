import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import axe from 'axe-core';

import { EntrepriseRadar, RechercheRadar } from '../../core/models/api.models';
import { PageRadar, messageImport } from './page-radar';

const PAYS = [
  { code: 'ca', libelle: 'Canada', region: 'AmeriqueDuNord', sources: ['Adzuna'] },
  { code: 'ma', libelle: 'Maroc', region: 'Maghreb', sources: [] },
];

const CNP = [{ code: '21232', titre: 'Développeurs et programmeurs de logiciels' }];
const RECHERCHE: RechercheRadar = {
  entreprises: [
    {
      nom: 'Desjardins', nombreOffres: 5, postes: ['Développeur .NET', 'Analyste-programmeur'], lieux: ['Lévis', 'Montréal'],
      sources: ['Adzuna'], derniereOffre: '2026-11-29', urlOffre: 'https://exemple.test/1', favoriId: null, statut: null, tendance: null,
    },
    {
      nom: 'CGI', nombreOffres: 2, postes: ['Développeur Java'], lieux: ['Montréal'], sources: ['Adzuna'],
      derniereOffre: '2026-11-28', urlOffre: null, favoriId: 'f-cgi', statut: 'Contactee', tendance: 1,
    },
  ],
  motsCles: ['développeur logiciel', 'programmeur', 'software developer'],
  nombreOffres: 9,
  erreurs: [],
  criteres: 'ca|montréal|21232|',
};

function favori(id: string, nom: string, statut: EntrepriseRadar['statut'], autres: Partial<EntrepriseRadar> = {}): EntrepriseRadar {
  return {
    id, nom, ville: 'Montréal', secteur: null, siteCarrieres: null, statut, contactNom: null, contactPoste: null,
    contactCourriel: null, contactLinkedIn: null, notes: null, offresActives: 2, tendance: null, offresVuesLeUtc: null,
    createdAtUtc: '2026-11-30T12:00:00Z', updatedAtUtc: null, ...autres,
  };
}

describe('PageRadar', () => {
  let fixture: ComponentFixture<PageRadar>;
  let http: HttpTestingController;
  let racine: HTMLElement;

  const noms = (panneau: string) =>
    [...racine.querySelectorAll(`#panneau-${panneau} .nom`)].map((e) => e.textContent?.trim());

  async function demarrer(favoris: EntrepriseRadar[] = [favori('f-cgi', 'CGI', 'Contactee', { contactNom: 'Julie Roy' })]): Promise<void> {
    TestBed.configureTestingModule({
      imports: [PageRadar],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    fixture = TestBed.createComponent(PageRadar);
    http = TestBed.inject(HttpTestingController);
    racine = fixture.nativeElement;
    http.expectOne('/api/radar/cnp').flush(CNP);
    http.expectOne('/api/veilles/pays').flush(PAYS);
    http.expectOne('/api/radar/favoris').flush(favoris);
    http.expectOne('/api/radar/contacts').flush({ nombre: 0, importeLeUtc: null });
    viderSignaux();
    await fixture.whenStable();
  }

  /** Répond aux demandes de contrats publics en attente (aucun contrat). */
  function viderSignaux(): void {
    http.match('/api/radar/contrats').forEach((r) => r.flush({ entreprises: [], source: null, erreur: null, desactive: false }));
  }

  async function chercher(): Promise<void> {
    racine.querySelector<HTMLFormElement>('form.recherche')!.dispatchEvent(new Event('submit'));
    const requete = http.expectOne('/api/radar/recherche');
    expect(requete.request.body).toEqual({ lieu: 'Montréal', pays: 'ca', secteur: null, codeCnp: '21232' });
    requete.flush(RECHERCHE);
    // Un favori a été retrouvé : la liste est rechargée (nouvelle tendance).
    http.expectOne('/api/radar/favoris').flush([favori('f-cgi', 'CGI', 'Contactee', { contactNom: 'Julie Roy', tendance: 1 })]);
    viderSignaux();
    await fixture.whenStable();
  }

  afterEach(() => {
    viderSignaux();
    http.verify();
  });

  it('invite à lancer une recherche et propose les codes CNP', async () => {
    await demarrer();

    expect(racine.textContent).toContain('Qui embauche près de chez vous ?');
    expect(racine.querySelector('#radar-cnp option[value="21232"]')?.textContent).toContain('21232 · Développeurs');
    expect(racine.querySelector('#onglet-favoris .compteur')?.textContent).toBe('1');
  });

  it('affiche les entreprises trouvées, leur statut et les liens LinkedIn', async () => {
    await demarrer();
    await chercher();

    expect(noms('recherche')).toEqual(['Desjardins', 'CGI']);
    expect(racine.textContent).toContain('2 entreprises');
    expect(racine.textContent).toContain('à partir de 9 offres');
    const cartes = racine.querySelectorAll('#panneau-recherche app-carte-entreprise-radar');
    expect(cartes[0].textContent).toContain('5 offres actives');
    expect(cartes[0].textContent).toContain('Garder sous le radar');
    expect(cartes[0].querySelector('a[href*="recruteur%20Desjardins"]')).not.toBeNull();
    expect(cartes[1].textContent).toContain('Contactée');
    expect(cartes[1].textContent).toContain('1 offre de plus depuis la dernière recherche');
    expect(cartes[1].textContent).toContain('Contact : Julie Roy');
    expect(cartes[1].textContent).toContain('Ouvrir la fiche');
  });

  it('garde une entreprise sous le radar', async () => {
    await demarrer();
    await chercher();

    const bouton = [...racine.querySelectorAll<HTMLButtonElement>('#panneau-recherche button')].find((b) =>
      b.textContent?.includes('Garder sous le radar'),
    )!;
    bouton.click();
    const ajout = http.expectOne((r) => r.method === 'POST' && r.url === '/api/radar/favoris');
    expect(ajout.request.body).toEqual({
      nom: 'Desjardins', ville: 'Montréal', secteur: null, offresActives: 5, criteres: 'ca|montréal|21232|',
    });
    ajout.flush({ id: 'f-desj' });
    await fixture.whenStable();

    // Avant même le rechargement de la liste, le favori est connu : le bouton (le même, focus conservé) ouvre la fiche.
    const carte = racine.querySelector('#panneau-recherche app-carte-entreprise-radar')!;
    expect(carte.textContent).toContain('À contacter');
    expect(bouton.textContent).toContain('Ouvrir la fiche');
    expect(bouton.isConnected).toBe(true);
    expect(racine.querySelector('#onglet-favoris .compteur')?.textContent).toBe('2');

    http.expectOne('/api/radar/favoris').flush([
      favori('f-cgi', 'CGI', 'Contactee'),
      favori('f-desj', 'Desjardins', 'AContacter'),
    ]);
    await fixture.whenStable();
    expect(racine.querySelector('#onglet-favoris .compteur')?.textContent).toBe('2');
  });

  it('filtre « Mes entreprises » par statut', async () => {
    await demarrer([
      favori('1', 'Mirego', 'AContacter'),
      favori('2', 'CGI', 'CandidatureEnvoyee'),
      favori('3', 'Desjardins', 'AContacter'),
    ]);
    racine.querySelector<HTMLButtonElement>('#onglet-favoris')!.click();
    await fixture.whenStable();

    expect(noms('favoris')).toEqual(['Desjardins', 'Mirego', 'CGI']);

    const filtre = [...racine.querySelectorAll<HTMLButtonElement>('.filtre')].find((b) => b.textContent?.includes('Candidature envoyée'))!;
    expect(filtre.textContent).toContain('1');
    filtre.click();
    await fixture.whenStable();

    expect(filtre.getAttribute('aria-pressed')).toBe('true');
    expect(noms('favoris')).toEqual(['CGI']);
  });

  it('montre sur la carte la dernière étape et la prochaine, en retard s’il le faut', async () => {
    await demarrer([
      favori('2', 'CGI', 'CandidatureEnvoyee', {
        evenements: [
          { id: 'e2', etape: 'ChangementStatut', description: 'À contacter → Candidature envoyée', automatique: true, survenuLeUtc: new Date().toISOString() },
          { id: 'e1', etape: 'CvEnvoye', description: null, automatique: false, survenuLeUtc: new Date().toISOString() },
        ],
        prochaineAction: 'Relancer Julie',
        prochaineActionLe: '2020-01-06',
      }),
    ]);
    racine.querySelector<HTMLButtonElement>('#onglet-favoris')!.click();
    await fixture.whenStable();

    const suivi = racine.querySelector('#panneau-favoris .suivi')!;
    expect(suivi.textContent).toContain('CV envoyé');
    expect(suivi.querySelector('.suivi__prochaine--retard')?.textContent).toContain('Relancer Julie');
  });

  it('affiche les relations LinkedIn et le contrat public sur la carte', async () => {
    TestBed.configureTestingModule({
      imports: [PageRadar],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    fixture = TestBed.createComponent(PageRadar);
    http = TestBed.inject(HttpTestingController);
    racine = fixture.nativeElement;
    http.expectOne('/api/radar/cnp').flush(CNP);
    http.expectOne('/api/veilles/pays').flush(PAYS);
    http.expectOne('/api/radar/contacts').flush({ nombre: 12, importeLeUtc: '2026-11-30T12:00:00Z' });
    http.expectOne('/api/radar/favoris').flush([]);
    await fixture.whenStable();

    racine.querySelector<HTMLFormElement>('form.recherche')!.dispatchEvent(new Event('submit'));
    http.expectOne('/api/radar/recherche').flush({ ...RECHERCHE, entreprises: [RECHERCHE.entreprises[0]] });
    const contacts = http.expectOne('/api/radar/contacts/correspondances');
    expect(contacts.request.body).toEqual({ noms: ['Desjardins'] });
    contacts.flush([{ nom: 'Desjardins', contacts: [{ nomComplet: 'Marc Tremblay', poste: 'Développeur', url: 'https://www.linkedin.com/in/marc' }] }]);
    http.expectOne('/api/radar/contrats').flush({
      entreprises: [{ nom: 'Desjardins', contrats: [{ fournisseur: 'Desjardins', acheteur: 'SAAQ', titre: 'Portail', montant: 120000, date: '2026-11-18' }] }],
      source: 'SEAO', erreur: null, desactive: false,
    });
    await fixture.whenStable();

    const carte = racine.querySelector('#panneau-recherche app-carte-entreprise-radar')!;
    expect(carte.textContent).toContain('Vous connaissez Marc Tremblay');
    expect(carte.querySelector('a[href="https://www.linkedin.com/in/marc"]')).not.toBeNull();
    expect(carte.textContent).toMatch(/Contrat public de 120\s000\s\$ avec SAAQ/);
    const relations = [...carte.querySelectorAll<HTMLAnchorElement>('a')].find((a) => a.textContent?.includes('Mes relations'))!;
    expect(relations.href).toContain('keywords=Desjardins');
    expect(relations.textContent).toContain('liées à Desjardins');
  });

  it('demande les relations des favoris quand le résumé arrive après eux', async () => {
    TestBed.configureTestingModule({
      imports: [PageRadar],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    fixture = TestBed.createComponent(PageRadar);
    http = TestBed.inject(HttpTestingController);
    racine = fixture.nativeElement;
    http.expectOne('/api/radar/cnp').flush(CNP);
    http.expectOne('/api/veilles/pays').flush(PAYS);
    http.expectOne('/api/radar/favoris').flush([favori('f-cgi', 'CGI', 'Contactee')]);
    viderSignaux();
    http.expectNone('/api/radar/contacts/correspondances');

    http.expectOne('/api/radar/contacts').flush({ nombre: 1, importeLeUtc: '2026-11-30T12:00:00Z' });

    const contacts = http.expectOne('/api/radar/contacts/correspondances');
    expect(contacts.request.body).toEqual({ noms: ['CGI'] });
    contacts.flush([]);
    await fixture.whenStable();
    expect(racine.textContent).toContain('1 relation importée');
  });

  it('résume un import de relations, au singulier comme au pluriel', () => {
    expect(messageImport({ nombreImportes: 1, nombreIgnores: 0 })).toBe('1 relation LinkedIn importée.');
    expect(messageImport({ nombreImportes: 312, nombreIgnores: 4 })).toBe('312 relations LinkedIn importées (4 lignes ignorées, sans nom).');
  });

  it('masque le message d’un signal de contrats désactivé', async () => {
    await demarrer();
    racine.querySelector<HTMLFormElement>('form.recherche')!.dispatchEvent(new Event('submit'));
    http.expectOne('/api/radar/recherche').flush(RECHERCHE);
    http.match('/api/radar/favoris').forEach((r) => r.flush([favori('f-cgi', 'CGI', 'Contactee')]));
    http.match('/api/radar/contrats').forEach((r) =>
      r.flush({ entreprises: [], source: null, erreur: 'Le signal des contrats publics est désactivé.', desactive: true }),
    );
    await fixture.whenStable();

    expect(racine.textContent).not.toContain('Contrats publics :');
  });

  it('propose les villes du pays choisi', async () => {
    await demarrer();
    const pays = racine.querySelector<HTMLSelectElement>('#radar-pays')!;

    pays.value = 'ma';
    pays.dispatchEvent(new Event('change'));
    await fixture.whenStable();

    const villes = [...racine.querySelectorAll('#radar-villes option')].map((o) => o.getAttribute('value'));
    expect(villes).toContain('Casablanca');
    expect(villes).not.toContain('Joliette');
  });

  it('refuse un fichier de relations qui n’est pas un CSV', async () => {
    await demarrer();
    const champ = racine.querySelector<HTMLInputElement>('#panneau-favoris input[type=file]')!;
    Object.defineProperty(champ, 'files', { value: [new File(['x'], 'relations.xlsx')] });

    champ.dispatchEvent(new Event('change'));
    await fixture.whenStable();

    expect(racine.querySelector('.relations [role="alert"]')?.textContent).toContain('Connections.csv');
  });

  it('signale un pays sans source dans la liste, et après une recherche', async () => {
    await demarrer();
    const pays = racine.querySelector<HTMLSelectElement>('#radar-pays')!;
    const maroc = [...pays.options].find((o) => o.value === 'ma')!;
    expect(maroc.textContent).toContain('(aucune source)');
    expect([...pays.options].find((o) => o.value === 'ca')!.textContent).not.toContain('aucune source');

    pays.value = 'ma';
    pays.dispatchEvent(new Event('change'));
    await fixture.whenStable();
    expect(racine.querySelector('#radar-pays-aide')?.textContent).toContain('Aucune source');
    expect(pays.getAttribute('aria-describedby')).toBe('radar-pays-aide');

    racine.querySelector<HTMLFormElement>('form.recherche')!.dispatchEvent(new Event('submit'));
    http.expectOne('/api/radar/recherche').flush({ entreprises: [], motsCles: ['développeur'], nombreOffres: 0, erreurs: [], criteres: 'ma||', aucuneSource: true });
    viderSignaux();
    await fixture.whenStable();

    expect(racine.textContent).toContain('Aucune source d’offres pour ce pays');
    expect(racine.textContent).toContain('Jooble');
    expect(racine.querySelector('[role="status"]')?.textContent).toContain('Aucune source d’offres pour ce pays.');
    expect(racine.textContent).not.toContain('Élargissez la recherche');

    pays.value = 'ca';
    pays.dispatchEvent(new Event('change'));
    await fixture.whenStable();
    expect(pays.getAttribute('aria-describedby')).toBeNull();
    expect(racine.querySelector('.bilan')).toBeNull();
  });

  it('ne montre le code CNP qu’au Canada et dit dans quelle langue le métier est cherché ailleurs', async () => {
    await demarrer();
    const libelle = () => racine.querySelector('label[for="radar-cnp"]')!.textContent!.trim();
    const option = () => [...racine.querySelectorAll<HTMLOptionElement>('#radar-cnp option')][1].textContent!.trim();
    expect(libelle()).toBe('Métier (code CNP)');
    expect(option()).toBe('21232 · Développeurs et programmeurs de logiciels');

    const pays = racine.querySelector<HTMLSelectElement>('#radar-pays')!;
    pays.value = 'us';
    pays.dispatchEvent(new Event('change'));
    await fixture.whenStable();

    expect(libelle()).toBe('Métier');
    expect(option()).toBe('Développeurs et programmeurs de logiciels');
    expect(racine.querySelector('#radar-cnp-aide')?.textContent).toContain('en anglais');
  });

  it('retire la ville du Québec quand le pays change', async () => {
    await demarrer();
    const pays = racine.querySelector<HTMLSelectElement>('#radar-pays')!;

    pays.value = 'ma';
    pays.dispatchEvent(new Event('change'));
    await fixture.whenStable();

    expect(racine.querySelector<HTMLInputElement>('#radar-lieu')!.value).toBe('');
  });

  it('annonce le résultat dans une seule région vivante', async () => {
    await demarrer();
    await chercher();

    const regions = racine.querySelectorAll('[aria-live]');
    expect(regions.length).toBe(1);
    expect(regions[0].textContent?.trim()).toBe('2 entreprises trouvées.');
  });

  it('explique une recherche refusée', async () => {
    await demarrer();
    racine.querySelector<HTMLFormElement>('form.recherche')!.dispatchEvent(new Event('submit'));
    http.expectOne('/api/radar/recherche').flush(
      { title: 'Données invalides.', errors: { codeCnp: ['Code CNP inconnu : choisissez un métier dans la liste.'] } },
      { status: 400, statusText: 'Bad Request' },
    );
    await fixture.whenStable();

    expect(racine.textContent).toContain('La recherche a échoué');
    expect(racine.textContent).toContain('Code CNP inconnu');
  });

  it('ne présente aucune violation d’accessibilité', async () => {
    await demarrer();
    await chercher();

    const resultat = await axe.run(racine, {
      runOnly: { type: 'tag', values: ['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'] },
      rules: { 'color-contrast': { enabled: false }, 'target-size': { enabled: false } },
    });
    expect(resultat.violations.map((v) => `${v.id}: ${v.nodes[0]?.html}`)).toEqual([]);
  });
});
