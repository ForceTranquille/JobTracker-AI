import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  computed,
  inject,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';

import { messageErreur } from '../../core/http/message-erreur';
import { OffreFonctionPublique, ResultatImportAlerte } from '../../core/models/api.models';
import { ServiceFonctionPublique } from '../../core/services/fonction-publique.service';
import { depuisDateIso, versDateIso } from '../../shared/dates';
import { pluriel } from '../../shared/texte';
import { Bouton } from '../../shared/ui/bouton';
import { Icone } from '../../shared/ui/icone';

/** Extensions acceptées : courriel enregistré depuis Outlook (.eml ou page HTML) ou texte. */
const EXTENSIONS = ['.eml', '.html', '.htm', '.txt'];

/** Une journée d'alertes : combien d'offres sont arrivées ce jour-là. */
export interface JourAlertes {
  jour: string;
  nombre: number;
}

/** Regroupe les offres venues d'alertes par jour d'arrivée, le plus récent d'abord (cinq jours au plus). */
export function historiqueAlertes(offres: readonly OffreFonctionPublique[]): JourAlertes[] {
  // Clé triable (AAAA-MM-JJ, jour local), puis affichage en français.
  const parJour = new Map<string, number>();
  for (const o of offres) {
    if (o.source !== 'AlerteCourriel') continue;
    const cle = versDateIso(new Date(o.ajouteeLeUtc));
    parJour.set(cle, (parJour.get(cle) ?? 0) + 1);
  }
  return [...parJour.entries()]
    .sort(([a], [b]) => b.localeCompare(a))
    .slice(0, 5)
    .map(([cle, nombre]) => ({
      jour: depuisDateIso(cle)!.toLocaleDateString('fr-CA', { day: 'numeric', month: 'long', year: 'numeric' }),
      nombre,
    }));
}

/**
 * Importation d'une alerte d'Emplois en ligne : on dépose le courriel enregistré depuis Outlook (ou on colle son
 * texte), et les offres qu'il contient arrivent dans la liste, déjà évaluées. Les doublons sont ignorés.
 */
@Component({
  selector: 'app-import-alerte',
  imports: [Bouton, FormsModule, Icone],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <section class="alerte-import" aria-labelledby="titre-import-alerte">
      <div class="alerte-import__entete">
        <span class="alerte-import__icone" aria-hidden="true"><app-icone nom="courriel" [taille]="20" /></span>
        <div>
          <h2 id="titre-import-alerte">Alertes d’Emplois en ligne</h2>
          <p>Déposez le courriel d’alerte : ses offres arrivent ici, déjà évaluées. Une offre déjà présente n’est pas ajoutée deux fois.</p>
        </div>
      </div>

      <input #selecteur class="cdk-visually-hidden" type="file" accept=".eml,.html,.htm,.txt,message/rfc822,text/html,text/plain"
        tabindex="-1" aria-hidden="true" (change)="fichierChoisi($event)" />

      <div class="alerte-import__actions">
        <button appBouton variante="primaire" icone="televerser" type="button" [chargement]="envoi()" [disabled]="envoi()"
          (click)="selecteur.click()">Importer le courriel</button>
        <button appBouton type="button" [attr.aria-expanded]="collerOuvert()" aria-controls="alerte-texte-zone"
          (click)="collerOuvert.set(!collerOuvert())">Coller le texte</button>
      </div>

      @if (collerOuvert()) {
        <div class="champ" id="alerte-texte-zone">
          <label class="champ__libelle" for="alerte-texte">Source du courriel (avec les liens)</label>
          <textarea id="alerte-texte" class="saisie" rows="5" [(ngModel)]="texte"
            placeholder="Collez ici la source du courriel : elle contient les liens vers les offres."></textarea>
          <div>
            <button appBouton taille="sm" type="button" [disabled]="envoi() || !texte.trim()" (click)="importerTexte()">Importer le texte</button>
          </div>
        </div>
      }

      <div role="status" class="alerte-import__statut">
        @if (resultat(); as r) {
          <p class="alerte alerte--{{ r.ajoutees.length > 0 ? 'succes' : 'info' }}">
            <app-icone [nom]="r.ajoutees.length > 0 ? 'reussi' : 'info'" />
            {{ resume(r) }}
          </p>
        }
      </div>
      @if (erreur(); as m) {
        <p class="champ__erreur" role="alert"><app-icone nom="alerte" />{{ m }}</p>
      }

      @if (historique().length > 0) {
        <div class="historique">
          <h3>Dernières alertes</h3>
          <ul>
            @for (j of historique(); track j.jour) {
              <li><span>{{ j.jour }}</span><span class="chiffres">{{ nombreOffres(j.nombre) }}</span></li>
            }
          </ul>
        </div>
      }

      <details class="aide">
        <summary>Comment recevoir et enregistrer l’alerte ?</summary>
        <ol>
          <li>Sur Emplois en ligne, dans votre espace personnel, créez une alerte-emploi (par exemple « informatique », région de Montréal). Elle arrive par courriel dans Outlook.</li>
          <li>Dans Outlook sur le Web ou le nouvel Outlook : ouvrez le courriel, puis « … » &gt; « Télécharger » : vous obtenez un fichier .eml.</li>
          <li>Dans Outlook classique : « Fichier » &gt; « Enregistrer sous », type « HTML ».</li>
          <li>Déposez le fichier ici. Sur iPhone, ouvrez Outlook sur le Web dans Safari et téléchargez le courriel de la même façon : un texte copié depuis l’app Mail perd les liens des offres.</li>
          <li>« Coller le texte » accepte la source du message (Outlook sur le Web : « … » &gt; « Afficher » &gt; « Afficher la source du message »), qui garde les liens.</li>
        </ol>
      </details>
    </section>
  `,
  styles: `
    .alerte-import {
      display: flex; flex-direction: column; gap: var(--espace-3);
      padding: var(--espace-5); border: 1px solid var(--couleur-bordure-discrete); border-radius: var(--rayon-lg);
      background: var(--couleur-surface); box-shadow: var(--ombre-sm);
    }
    .alerte-import__entete { display: flex; gap: var(--espace-3); align-items: flex-start; }
    .alerte-import__entete h2 { font-size: var(--texte-md); font-weight: var(--graisse-demi); letter-spacing: var(--approche-titre); }
    .alerte-import__entete p { margin-top: 2px; color: var(--couleur-texte-secondaire); }
    .alerte-import__icone {
      display: grid; flex: none; place-items: center; width: 40px; height: 40px;
      border-radius: var(--rayon-plein); background: var(--couleur-accent-discret); color: var(--couleur-accent-texte);
    }
    .alerte-import__actions { display: flex; flex-wrap: wrap; gap: var(--espace-2); }
    .alerte-import__statut:empty { display: none; }
    textarea { resize: vertical; }
    .champ { display: grid; gap: var(--espace-2); }
    .historique h3 { font-size: var(--texte-sm); font-weight: var(--graisse-demi); color: var(--couleur-texte-secondaire); }
    .historique ul { margin: var(--espace-1-5) 0 0; padding: 0; list-style: none; display: grid; }
    .historique li {
      display: flex; justify-content: space-between; gap: var(--espace-3); padding: var(--espace-1-5) 0;
      border-bottom: 1px solid var(--couleur-bordure-discrete); font-size: var(--texte-sm);
    }
    .aide { font-size: var(--texte-sm); }
    .aide summary { display: flex; align-items: center; min-height: 32px; cursor: pointer; color: var(--couleur-accent-texte); font-weight: var(--graisse-moyenne); }
    .aide ol { margin: var(--espace-2) 0 0; padding-left: var(--espace-5); display: grid; gap: var(--espace-1-5); color: var(--couleur-texte-secondaire); }
    @media (max-width: 640px) {
      .alerte-import { padding: var(--espace-4); }
      .alerte-import__actions > * { flex: 1 1 100%; min-height: 44px; }
    }
  `,
})
export class ImportAlerte {
  private readonly service = inject(ServiceFonctionPublique);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly selecteur = viewChild.required<ElementRef<HTMLInputElement>>('selecteur');

  /** Offres déjà connues, pour l'historique des alertes. */
  readonly offres = input<OffreFonctionPublique[]>([]);
  /** Offres ajoutées par une importation. */
  readonly importees = output<OffreFonctionPublique[]>();

  protected readonly envoi = signal(false);
  protected readonly erreur = signal<string | null>(null);
  protected readonly resultat = signal<ResultatImportAlerte | null>(null);
  protected readonly collerOuvert = signal(false);
  protected texte = '';

  protected readonly historique = computed(() => historiqueAlertes(this.offres()));

  protected nombreOffres(n: number): string {
    return pluriel(n, 'offre');
  }

  protected resume(r: ResultatImportAlerte): string {
    if (r.lues === 0) {
      return 'Aucune offre trouvée dans ce courriel : vérifiez qu’il s’agit bien d’une alerte d’Emplois en ligne, avec ses liens.';
    }
    const ajout = r.ajoutees.length === 0 ? 'Aucune nouvelle offre' : `${pluriel(r.ajoutees.length, 'offre ajoutée', 'offres ajoutées')}`;
    return r.dejaPresentes > 0 ? `${ajout} · ${r.dejaPresentes} déjà dans JobTracker.` : `${ajout}.`;
  }

  protected fichierChoisi(evenement: Event): void {
    const champ = evenement.target as HTMLInputElement;
    const fichier = champ.files?.[0];
    champ.value = '';
    if (!fichier) return;
    if (!EXTENSIONS.some((e) => fichier.name.toLowerCase().endsWith(e))) {
      this.erreur.set(
        fichier.name.toLowerCase().endsWith('.msg')
          ? 'Les fichiers .msg d’Outlook ne sont pas lus : enregistrez le courriel en HTML, ou téléchargez-le en .eml.'
          : 'Déposez le courriel enregistré (.eml ou .html), ou collez son texte.',
      );
      return;
    }
    if (fichier.size > 2 * 1024 * 1024) {
      this.erreur.set('Le courriel dépasse 2 Mo.');
      return;
    }
    this.importer(fichier);
  }

  protected importerTexte(): void {
    if (this.texte.trim()) this.importer(this.texte);
  }

  /** Envoie l'alerte (fichier ou texte) et transmet les offres ajoutées à la page. */
  importer(source: File | string): void {
    if (this.envoi()) return;
    this.erreur.set(null);
    this.resultat.set(null);
    this.envoi.set(true);
    this.service
      .importerAlerte(source, { silencieux: true })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (r) => {
          this.envoi.set(false);
          this.resultat.set(r);
          if (typeof source === 'string' && r.lues > 0) {
            this.texte = '';
            this.collerOuvert.set(false);
          }
          if (r.ajoutees.length > 0) this.importees.emit(r.ajoutees);
        },
        error: (e: unknown) => {
          this.envoi.set(false);
          this.erreur.set(e instanceof HttpErrorResponse ? messageErreur(e) : 'L’alerte n’a pas pu être importée.');
        },
      });
  }
}
