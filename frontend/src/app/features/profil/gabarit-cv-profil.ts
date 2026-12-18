import { HttpErrorResponse } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  Injector,
  afterNextRender,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';

import { messageErreur } from '../../core/http/message-erreur';
import { GabaritCv } from '../../core/models/api.models';
import { ServiceNotifications } from '../../core/notifications/service-notifications';
import { ServiceGabaritCv } from '../../core/services/gabarit-cv.service';
import { dateRelative } from '../../shared/dates';
import { Bouton } from '../../shared/ui/bouton';
import { Icone } from '../../shared/ui/icone';
import { ServiceConfirmation } from '../../shared/ui/service-confirmation';
import { telecharger } from '../candidatures/detail/export-cv';
import { ErreurGabarit, VerificationGabarit, genererGabaritExemple, verifierGabarit } from '../candidatures/detail/gabarit-cv';

/** Taille maximale acceptée par l'API (5 Mo). */
export const TAILLE_MAX_GABARIT = 5 * 1024 * 1024;

/** État du chargement du gabarit enregistré. */
type Etat = 'chargement' | 'pret' | 'erreur';

/**
 * Gabarit Word du CV, dans la page Profil : téléverser son propre .docx (vérifié avant l'envoi), le
 * télécharger, le remplacer ou le supprimer, et récupérer un gabarit d'exemple avec toutes les balises.
 * Le CV adapté de chaque candidature est ensuite exporté dans cette mise en page.
 */
@Component({
  selector: 'app-gabarit-cv-profil',
  imports: [Bouton, Icone],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <input
      #selecteur
      class="cdk-visually-hidden"
      type="file"
      accept=".docx,application/vnd.openxmlformats-officedocument.wordprocessingml.document"
      tabindex="-1"
      aria-hidden="true"
      (change)="fichierChoisi($event)"
    />

    @switch (etat()) {
      @case ('chargement') {
        <p class="neutre" role="status">Chargement du gabarit…</p>
      }
      @case ('erreur') {
        <div class="alerte alerte--danger">
          <app-icone nom="alerte" />
          <p>Le gabarit n’a pas pu être chargé.</p>
          <button appBouton variante="fantome" taille="sm" type="button" (click)="charger()">Réessayer</button>
        </div>
      }
      @default {
        @if (gabarit(); as g) {
          <div class="fichier">
            <span class="fichier__icone" aria-hidden="true"><app-icone nom="document" /></span>
            <div class="fichier__texte">
              <p class="fichier__nom">{{ g.nomFichier }}</p>
              <p class="fichier__meta">{{ taille(g.tailleOctets) }} · enregistré {{ quand(g.modifieLeUtc) }}</p>
            </div>
            <div class="fichier__actions">
              <button
                appBouton
                variante="fantome"
                taille="sm"
                icone="telecharger"
                type="button"
                [chargement]="telechargement()"
                [disabled]="telechargement()"
                (click)="telechargerGabarit()"
              >
                Télécharger
              </button>
              <button
                id="gabarit-action"
                appBouton
                taille="sm"
                icone="televerser"
                type="button"
                [chargement]="envoi()"
                [disabled]="envoi()"
                (click)="choisir()"
              >
                Remplacer
              </button>
              <button
                appBouton
                variante="fantome"
                taille="sm"
                icone="supprimer"
                type="button"
                [disabled]="envoi()"
                (click)="supprimer()"
              >
                Supprimer
              </button>
            </div>
          </div>
        } @else {
          <div class="vide">
            <p>
              Aucun gabarit : le CV adapté sort dans la mise en page par défaut. Ajoutez votre propre CV Word
              avec quelques balises, et chaque CV adapté gardera votre style.
            </p>
            <div class="vide__actions">
              <button
                id="gabarit-action"
                appBouton
                variante="primaire"
                icone="televerser"
                type="button"
                [chargement]="envoi()"
                [disabled]="envoi()"
                (click)="choisir()"
              >
                Téléverser mon gabarit (.docx)
              </button>
              <button appBouton icone="telecharger" type="button" [disabled]="exemple()" (click)="telechargerExemple()">
                Gabarit d’exemple
              </button>
            </div>
          </div>
        }

        @if (erreur(); as m) {
          <p class="champ__erreur" role="alert"><app-icone nom="alerte" />{{ m }}</p>
        }
        <!-- Région toujours présente : seul son contenu change, pour que les lecteurs d'écran l'annoncent. -->
        <div class="annonces" role="status">
          @if (verification(); as v) {
            @if (v.absentes.length > 0) {
              <div class="alerte alerte--avertissement">
                <app-icone nom="avertissement" />
                <p>
                  Balises absentes de votre gabarit : <code>{{ v.absentes.join(', ') }}</code>. Le CV sortira sans ces
                  informations : ajoutez-les dans Word, puis remplacez le fichier.
                </p>
              </div>
            }
            @if (v.enLigne.length > 0) {
              <div class="alerte alerte--avertissement">
                <app-icone nom="avertissement" />
                <p>
                  Ces balises partagent leur ligne avec du texte : <code>{{ v.enLigne.join(' ') }}</code>. Placez chacune
                  seule sur sa ligne, sinon le CV aura des lignes ou des puces vides.
                </p>
              </div>
            }
            @if (v.conseillees.length > 0) {
              <div class="alerte alerte--info">
                <app-icone nom="info" />
                <p>
                  Sans <code>{{ v.conseillees.join(' ni ') }}</code>, le titre visé ou les lignes placées avant la
                  première section ne sortiront pas. C’est voulu ? Alors tout va bien.
                </p>
              </div>
            }
          }
        </div>

        <details class="aide">
          <summary>Comment préparer mon gabarit ?</summary>
          <ol>
            <li>Partez du <button type="button" class="lien" (click)="telechargerExemple()">gabarit d’exemple</button> ou de votre propre CV Word.</li>
            <li>Gardez votre mise en page et vos couleurs : tout ce qui n’est pas une balise reste tel quel. Pour vos coordonnées, utilisez la balise <code>{{ '{' }}coordonnees{{ '}' }}</code> (remplie depuis la section Coordonnées du profil) ou écrivez-les à la main, pas les deux.</li>
            <li>Remplacez le contenu qui change d’une offre à l’autre par ces balises. Les balises <code>#</code> et <code>/</code> sont chacune seules sur leur ligne : ces lignes disparaissent du CV final.</li>
          </ol>
          <pre><code>{{ guide }}</code></pre>
          <p class="neutre">Mettez en forme la ligne <code>{{ '{' }}texte{{ '}' }}</code> de chaque bloc comme vous voulez la voir : en-tête de poste en gras, puce avec le style de liste de Word, etc.</p>
        </details>
      }
    }
  `,
  styles: `
    :host {
      display: flex;
      flex-direction: column;
      gap: var(--espace-4);
      min-width: 0;
    }
    .fichier,
    .vide {
      padding: var(--espace-4);
      border: 1px solid var(--couleur-bordure-discrete);
      border-radius: var(--rayon-lg);
      background: var(--couleur-surface);
    }
    .fichier {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: var(--espace-3);
    }
    .fichier__icone {
      display: grid;
      place-items: center;
      width: 40px;
      height: 40px;
      border-radius: var(--rayon-md);
      background: var(--couleur-accent-discret);
      color: var(--couleur-accent-texte);
    }
    .fichier__texte {
      flex: 1 1 200px;
      min-width: 0;
    }
    .fichier__nom {
      font-weight: var(--graisse-demi);
      overflow-wrap: anywhere;
    }
    .fichier__meta,
    .neutre {
      font-size: var(--texte-sm);
      color: var(--couleur-texte-secondaire);
    }
    .fichier__actions,
    .vide__actions {
      display: flex;
      flex-wrap: wrap;
      gap: var(--espace-2);
    }
    .vide p {
      margin-bottom: var(--espace-3);
      color: var(--couleur-texte-secondaire);
    }
    .aide summary {
      cursor: pointer;
      font-weight: var(--graisse-demi);
      min-height: 44px;
      display: flex;
      align-items: center;
    }
    .aide ol {
      margin: var(--espace-2) 0 var(--espace-3);
      padding-left: var(--espace-5);
      display: grid;
      gap: var(--espace-1-5);
    }
    .aide pre {
      margin: 0 0 var(--espace-3);
      padding: var(--espace-3);
      border-radius: var(--rayon-md);
      background: var(--couleur-surface-creuse);
      border: 1px solid var(--couleur-bordure-discrete);
      font-size: var(--texte-sm);
      line-height: 1.6;
      overflow-x: auto;
    }
    .annonces {
      display: grid;
      gap: var(--espace-2);
    }
    .lien {
      padding: 0;
      border: 0;
      background: none;
      color: var(--couleur-accent-texte);
      text-decoration: underline;
      cursor: pointer;
      font: inherit;
    }
  `,
})
export class GabaritCvProfil {
  private readonly service = inject(ServiceGabaritCv);
  private readonly notifications = inject(ServiceNotifications);
  private readonly confirmation = inject(ServiceConfirmation);
  private readonly destroyRef = inject(DestroyRef);
  // Champ fichier masqué : le bouton visible l'ouvre, pour garder un libellé et un focus cohérents.
  private readonly selecteur = viewChild.required<ElementRef<HTMLInputElement>>('selecteur');

  /** État du chargement du gabarit. */
  protected readonly etat = signal<Etat>('chargement');
  /** Gabarit enregistré, ou null si l'utilisateur n'en a pas (CV exportés dans la mise en page par défaut). */
  protected readonly gabarit = signal<GabaritCv | null>(null);
  /** Vérification puis téléversement en cours. */
  protected readonly envoi = signal(false);
  /** Génération du gabarit d'exemple en cours (les bibliothèques Word sont chargées à la demande). */
  protected readonly exemple = signal(false);
  /** Téléchargement du gabarit enregistré en cours. */
  protected readonly telechargement = signal(false);
  /** Erreur affichée sous les boutons : fichier refusé, balise invalide ou échec de l'API. */
  protected readonly erreur = signal<string | null>(null);
  /** Résultat de la vérification du dernier fichier envoyé (avertissements affichés). */
  protected readonly verification = signal<VerificationGabarit | null>(null);
  private readonly hote = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injecteur = inject(Injector);

  /**
   * Structure des balises affichée dans l'aide, la même que dans candidatures/detail/gabarit-cv.ts. Les balises
   * de boucle (« # » et « / ») doivent être seules sur leur ligne dans Word, sinon le CV final garde des lignes
   * vides en trop.
   */
  protected readonly guide = [
    '{nom}',
    '{titre}',
    '{coordonnees}      ← ville · courriel · téléphone · liens du profil',
    '{coordonneesLignes} ← les mêmes, une par ligne',
    '{#introduction}',
    '{texte}',
    '{/introduction}',
    '{#sections}',
    '{titre}            ← titre de la section',
    '{#elements}',
    '{#entete}',
    '{texte}            ← « Employeur, ville (dates) : poste »,',
    '                     ou {entreprise}, {periode} et {poste} séparément',
    '{/entete}',
    '{#puce}',
    '{texte}            ← une réalisation',
    '{/puce}',
    '{#paragraphe}',
    '{texte}',
    '{/paragraphe}',
    '{/elements}',
    '{/sections}',
  ].join('\n');

  constructor() {
    this.charger();
  }

  /** Charge le gabarit enregistré ; requête silencieuse, l'échec s'affiche dans le bloc avec « Réessayer ». */
  protected charger(): void {
    this.etat.set('chargement');
    this.service
      .obtenir({ silencieux: true })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (gabarit) => {
          this.gabarit.set(gabarit);
          this.etat.set('pret');
        },
        error: () => this.etat.set('erreur'),
      });
  }

  /** Après un envoi ou une suppression, le bouton cliqué disparaît : le focus passe au nouveau bouton principal. */
  private focaliserAction(): void {
    afterNextRender(() => this.hote.nativeElement.querySelector<HTMLElement>('#gabarit-action')?.focus(), {
      injector: this.injecteur,
    });
  }

  /** Taille lisible : en Ko sous 1 Mo (au moins 1 Ko), en Mo avec une décimale au-delà. */
  protected taille(octets: number): string {
    return octets < 1024 * 1024
      ? `${Math.max(1, Math.round(octets / 1024))} Ko`
      : `${(octets / (1024 * 1024)).toLocaleString('fr-CA', { maximumFractionDigits: 1 })} Mo`;
  }

  /** Date relative de la dernière modification du gabarit. */
  protected quand(date: string): string {
    return dateRelative(date);
  }

  /** Ouvre le sélecteur de fichier après avoir effacé l'erreur précédente. */
  protected choisir(): void {
    this.erreur.set(null);
    this.selecteur().nativeElement.click();
  }

  /** Envoie le fichier choisi dans le sélecteur. */
  protected async fichierChoisi(evenement: Event): Promise<void> {
    const champ = evenement.target as HTMLInputElement;
    const fichier = champ.files?.[0];
    // Le même fichier peut être choisi de nouveau après une correction.
    champ.value = '';
    if (fichier) {
      await this.envoyer(fichier);
    }
  }

  /** Vérifie le fichier dans le navigateur (extension, taille, balises), puis l'envoie. */
  async envoyer(fichier: File): Promise<void> {
    this.erreur.set(null);
    this.verification.set(null);
    if (!fichier.name.toLowerCase().endsWith('.docx')) {
      this.erreur.set('Choisissez un document Word au format .docx (pas .doc ni .pdf).');
      return;
    }
    if (fichier.size > TAILLE_MAX_GABARIT) {
      this.erreur.set('Le gabarit ne doit pas dépasser 5 Mo. Réduisez la taille des images dans Word.');
      return;
    }

    this.envoi.set(true);
    let verification: VerificationGabarit;
    try {
      // Un fichier illisible ou aux balises invalides est refusé ici, avant tout aller-retour avec l'API.
      verification = await verifierGabarit(await fichier.arrayBuffer());
    } catch (e) {
      this.envoi.set(false);
      this.erreur.set(e instanceof ErreurGabarit ? e.message : 'Ce fichier n’a pas pu être lu.');
      return;
    }

    this.service
      .televerser(fichier, { silencieux: true })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (gabarit) => {
          this.envoi.set(false);
          this.gabarit.set(gabarit);
          this.verification.set(verification);
          this.notifications.succes('Gabarit enregistré : vos CV adaptés suivront cette mise en page.');
          this.focaliserAction();
        },
        error: (e: unknown) => {
          this.envoi.set(false);
          this.erreur.set(e instanceof HttpErrorResponse ? messageErreur(e) : 'Le gabarit n’a pas pu être envoyé.');
        },
      });
  }

  /**
   * Télécharge le gabarit enregistré sous son nom d'origine ; ignoré si un téléchargement est déjà en cours.
   */
  protected telechargerGabarit(): void {
    const gabarit = this.gabarit();
    if (!gabarit || this.telechargement()) return;
    this.telechargement.set(true);
    this.service
      .telecharger()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (contenu) => {
          this.telechargement.set(false);
          telecharger(
            new Blob([contenu], { type: 'application/vnd.openxmlformats-officedocument.wordprocessingml.document' }),
            gabarit.nomFichier,
          );
        },
        error: () => this.telechargement.set(false),
      });
  }

  /**
   * Génère dans le navigateur un gabarit d'exemple qui contient toutes les balises, pour partir d'un fichier
   * valide plutôt que d'une page blanche.
   */
  protected async telechargerExemple(): Promise<void> {
    this.exemple.set(true);
    try {
      telecharger(await genererGabaritExemple(), 'Gabarit CV - JobTracker.docx');
    } catch {
      this.notifications.erreur('Le gabarit d’exemple n’a pas pu être créé.');
    } finally {
      this.exemple.set(false);
    }
  }

  /** Supprime le gabarit après confirmation ; les CV suivants reprennent la mise en page par défaut. */
  protected supprimer(): void {
    this.confirmation
      .confirmer({
        titre: 'Supprimer le gabarit ?',
        message: 'Les prochains CV adaptés sortiront dans la mise en page par défaut. Votre fichier Word d’origine n’est pas touché.',
        libelleConfirmer: 'Supprimer',
        danger: true,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((ok) => {
        if (!ok) return;
        this.service
          .supprimer()
          .pipe(takeUntilDestroyed(this.destroyRef))
          .subscribe(() => {
            this.gabarit.set(null);
            this.verification.set(null);
            this.notifications.succes('Gabarit supprimé.');
            this.focaliserAction();
          });
      });
  }
}
