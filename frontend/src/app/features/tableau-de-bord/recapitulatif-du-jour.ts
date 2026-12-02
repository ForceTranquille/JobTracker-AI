import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';

import { messageErreur } from '../../core/http/message-erreur';
import { Recapitulatif } from '../../core/models/api.models';
import { ServiceNotifications } from '../../core/notifications/service-notifications';
import { ServiceRecapitulatif } from '../../core/services/recapitulatif.service';
import { LIBELLES_MODE_TRAVAIL } from '../../shared/libelles';
import { Bouton } from '../../shared/ui/bouton';
import { Carte } from '../../shared/ui/carte';
import { Icone } from '../../shared/ui/icone';
import { NomIcone } from '../../shared/ui/icones';
import { PastilleScore } from '../../shared/ui/pastille-score';

/** Offres détaillées sur le tableau de bord (le courriel peut en montrer plus). */
const MAX_OFFRES_AFFICHEES = 5;

/** Une chose à faire : ce qu'il faut faire, pourquoi maintenant, et où le faire dans l'application. */
interface ChoseAFaire {
  cle: string;
  icone: NomIcone;
  texte: string;
  detail: string;
  urgent: boolean;
  lien: string;
  parametres?: Record<string, string>;
  score?: number;
}

/** Groupe de la liste (« Relances », « Radar d'embauche »…), affiché seulement s'il contient quelque chose. */
interface Groupe {
  cle: string;
  titre: string;
  elements: ChoseAFaire[];
}

// « 1 jour » ou « 3 jours ».
const jours = (n: number) => (n > 1 ? `${n} jours` : '1 jour');

/**
 * « À faire aujourd'hui » du tableau de bord : le récapitulatif du jour (relances dues, étapes du radar,
 * candidatures préparées, meilleures offres sans candidature), avec un lien vers l'endroit où agir. Le même
 * récapitulatif est envoyé chaque matin après la collecte ; le bouton l'envoie tout de suite.
 */
@Component({
  selector: 'app-recapitulatif-du-jour',
  imports: [Bouton, Carte, Icone, PastilleScore, RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-carte titre="À faire aujourd’hui" [description]="description()" idTitre="titre-recapitulatif" [sansMarge]="true">
      <button actions appBouton variante="fantome" taille="sm" icone="courriel" type="button"
        [chargement]="envoi()" [disabled]="envoi() || !recapitulatif()" (click)="envoyer()">
        M’envoyer le récapitulatif
      </button>

      @if (erreur()) {
        <p class="message" role="alert">Le récapitulatif n’a pas pu être chargé. <button type="button" class="lien" (click)="charger()">Réessayer</button></p>
      } @else if (!recapitulatif()) {
        <p class="message neutre" role="status">Chargement…</p>
      } @else if (groupes().length === 0) {
        <p class="message vide"><app-icone nom="reussi" [taille]="20" />Rien n’attend de réponse aujourd’hui. Un bon moment pour noter une démarche dans le radar.</p>
      } @else {
        @for (g of groupes(); track g.cle) {
          <section class="groupe" [attr.aria-labelledby]="'recap-' + g.cle">
            <h3 class="groupe__titre" [id]="'recap-' + g.cle">{{ g.titre }}</h3>
            <ul class="lignes">
              @for (e of g.elements; track e.cle) {
                <li>
                  <a class="ligne" [routerLink]="e.lien" [queryParams]="e.parametres ?? null" [class.ligne--urgente]="e.urgent">
                    <span class="ligne__icone" aria-hidden="true"><app-icone [nom]="e.icone" [taille]="16" /></span>
                    <span class="ligne__textes">
                      <span class="ligne__texte" [attr.title]="e.texte">{{ e.texte }}</span>
                      <span class="ligne__detail">{{ e.detail }}</span>
                    </span>
                    @if (e.score !== undefined) {
                      <app-pastille-score [valeur]="e.score" />
                    }
                    <app-icone class="ligne__fleche" nom="chevronDroite" [taille]="16" />
                  </a>
                </li>
              }
            </ul>
          </section>
        }
      }
    </app-carte>
  `,
  styles: `
    :host { display: block; }
    .message { display: flex; align-items: center; gap: var(--espace-2); padding: var(--espace-3) var(--espace-5) var(--espace-4); }
    .vide { color: var(--couleur-texte-secondaire); }
    .vide app-icone { color: var(--succes-texte); flex: none; }
    .neutre { color: var(--couleur-texte-secondaire); }
    .lien { padding: 0; border: 0; background: none; color: var(--couleur-accent-texte); font: inherit; text-decoration: underline; cursor: pointer; }
    .groupe + .groupe { border-top: 1px solid var(--couleur-bordure-discrete); }
    .groupe__titre {
      padding: var(--espace-3) var(--espace-5) var(--espace-1); font-size: var(--texte-sm);
      font-weight: var(--graisse-demi); color: var(--couleur-texte-secondaire);
    }
    .lignes { margin: 0; padding: 0 0 var(--espace-2); list-style: none; }
    .ligne {
      display: flex; align-items: center; gap: var(--espace-3); min-height: 48px; padding: var(--espace-2) var(--espace-5);
      color: inherit; text-decoration: none;
    }
    .ligne:hover { background: var(--couleur-surface-survol); }
    .ligne:focus-visible { outline: 2px solid var(--couleur-focus); outline-offset: -2px; }
    .ligne__icone {
      flex: none; display: grid; place-items: center; width: 30px; height: 30px; border-radius: var(--rayon-md);
      background: var(--couleur-accent-discret); color: var(--couleur-accent-texte);
    }
    .ligne--urgente .ligne__icone { background: var(--avertissement-fond); color: var(--avertissement-texte); }
    .ligne--urgente .ligne__detail { color: var(--avertissement-texte); font-weight: var(--graisse-moyenne); }
    .ligne__textes { flex: 1; min-width: 0; display: flex; flex-direction: column; }
    .ligne__texte { font-weight: var(--graisse-moyenne); overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
    .ligne__detail { font-size: var(--texte-sm); color: var(--couleur-texte-secondaire); }
    .ligne__fleche { flex: none; color: var(--couleur-texte-attenue); }
  `,
})
export class RecapitulatifDuJour {
  private readonly service = inject(ServiceRecapitulatif);
  private readonly notifications = inject(ServiceNotifications);
  private readonly destroyRef = inject(DestroyRef);

  /** Récapitulatif reçu de l'API ; null pendant le chargement. */
  protected readonly recapitulatif = signal<Recapitulatif | null>(null);
  /** Le chargement a échoué : un lien « Réessayer » remplace la liste. */
  protected readonly erreur = signal(false);
  /** Envoi du récapitulatif en cours. */
  protected readonly envoi = signal(false);

  /** Sous-titre de la carte : le nombre de choses à faire, sinon le rappel de l'envoi automatique. */
  protected readonly description = computed(() => {
    const r = this.recapitulatif();
    if (!r) return '';
    const n = this.groupes().reduce((total, g) => total + g.elements.length, 0);
    if (n === 0) return 'Aussi envoyé chaque matin après la collecte';
    return `${n} ${n > 1 ? 'choses' : 'chose'} à faire, la plus urgente en premier`;
  });

  /**
   * Choses à faire, regroupées dans l'ordre de priorité. Est urgent : une relance ou une étape du radar en
   * retard, un brouillon qui attend depuis trois jours ou plus. Les offres ne le sont jamais.
   */
  protected readonly groupes = computed<Groupe[]>(() => {
    const r = this.recapitulatif();
    if (!r) return [];
    const affichees = r.offresAPostuler.slice(0, MAX_OFFRES_AFFICHEES);
    const groupes: Groupe[] = [
      {
        cle: 'relances',
        titre: 'Relances',
        elements: r.relancesDues.map((c) => ({
          cle: `relance-${c.id}`,
          icone: 'relance',
          texte: `Relancer ${c.entreprise}`,
          detail: `${c.titre}, ${c.jours === 0 ? 'prévue aujourd’hui' : `prévue il y a ${jours(c.jours)}`}`,
          urgent: c.jours > 0,
          lien: `/candidatures/${c.id}`,
        })),
      },
      {
        cle: 'radar',
        titre: 'Radar d’embauche',
        elements: r.etapesRadar.map((e) => ({
          cle: `radar-${e.favoriId}`,
          icone: 'calendrier',
          texte: `${e.entreprise} : ${e.action}`,
          detail: e.joursDeRetard === 0 ? 'Prévue aujourd’hui' : `En retard de ${jours(e.joursDeRetard)}`,
          urgent: e.joursDeRetard > 0,
          lien: '/radar',
          // ?fiche= ouvre directement la fiche du favori dans la page Radar.
          parametres: { fiche: e.favoriId },
        })),
      },
      {
        cle: 'brouillons',
        titre: 'Candidatures préparées, pas encore envoyées',
        elements: r.candidaturesAEnvoyer.map((c) => ({
          cle: `brouillon-${c.id}`,
          icone: 'envoi',
          texte: `${c.titre} chez ${c.entreprise}`,
          detail: c.jours === 0 ? 'Préparée aujourd’hui' : `Préparée il y a ${jours(c.jours)}`,
          urgent: c.jours >= 3,
          lien: `/candidatures/${c.id}`,
        })),
      },
      {
        cle: 'offres',
        titre:
          r.nombreOffresAPostuler > affichees.length
            ? `Offres à ${r.scoreMin} % ou plus sans candidature (${affichees.length > 1 ? `${affichees.length} meilleures` : 'la meilleure'} sur ${r.nombreOffresAPostuler})`
            : `Offres à ${r.scoreMin} % ou plus sans candidature`,
        elements: affichees.map((o) => ({
          cle: `offre-${o.id}`,
          icone: 'offres',
          texte: `${o.titre} chez ${o.entreprise}`,
          detail: [o.lieu, o.modeTravail ? LIBELLES_MODE_TRAVAIL[o.modeTravail].toLowerCase() : null,
            o.joursEnAttente === 0 ? 'trouvée aujourd’hui' : `trouvée il y a ${jours(o.joursEnAttente)}`]
            .filter(Boolean)
            .join(', '),
          urgent: false,
          lien: '/offres-suggerees',
          score: o.score,
        })),
      },
    ];
    return groupes.filter((g) => g.elements.length > 0);
  });

  constructor() {
    this.charger();
  }

  /** Charge le récapitulatif ; requête silencieuse, l'échec s'affiche dans la carte. */
  protected charger(): void {
    this.erreur.set(false);
    this.service
      .obtenir({ silencieux: true })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: (r) => this.recapitulatif.set(r), error: () => this.erreur.set(true) });
  }

  /**
   * Envoie le récapitulatif tout de suite et met la carte à jour avec la version envoyée. Un envoi réussi sur
   * certains canaux seulement donne un avertissement qui nomme ceux qui ont échoué.
   */
  protected envoyer(): void {
    this.envoi.set(true);
    this.service
      .envoyer({ silencieux: true })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (resultat) => {
          this.envoi.set(false);
          this.recapitulatif.set(resultat.recapitulatif);
          if (resultat.envoye && resultat.erreurs.length === 0) {
            this.notifications.succes('Récapitulatif envoyé.');
          } else if (resultat.envoye) {
            this.notifications.avertissement(`Récapitulatif envoyé, sauf par : ${resultat.erreurs.join(' ; ')}`);
          } else {
            this.notifications.erreur(resultat.raison || resultat.erreurs.join(' ; ') || 'Le récapitulatif n’a pas été envoyé.');
          }
        },
        error: (e: unknown) => {
          this.envoi.set(false);
          this.notifications.erreur(e instanceof HttpErrorResponse ? messageErreur(e) : 'Le récapitulatif n’a pas été envoyé.');
        },
      });
  }
}
