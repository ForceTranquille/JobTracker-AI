import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';

import { ContactLinkedIn, ContratPublic, DateIso } from '../../core/models/api.models';
import { StatutRadar } from '../../core/models/enums';
import { LIBELLES_STATUT_RADAR } from '../../shared/libelles';
import { Avatar } from '../../shared/ui/avatar';
import { Bouton } from '../../shared/ui/bouton';
import { Icone } from '../../shared/ui/icone';
import { dateCourte, echeance } from './etapes-radar';
import { libelleContacts, libelleContrat, lienCarrieres, lienRecruteur, lienRelations, libelleOffres, tendance } from './liens-radar';

// Compteur partagé par toutes les cartes, pour des identifiants de titre uniques dans la page.
let compteurCartes = 0;

/** Ce qu'affiche une carte, qu'elle vienne d'une recherche ou de la liste des favoris. */
export interface CarteRadar {
  nom: string;
  nombreOffres: number | null;
  postes: string[];
  lieux: string[];
  statut: StatutRadar | null;
  tendance: number | null;
  siteCarrieres: string | null;
  urlOffre: string | null;
  /** Ligne secondaire facultative (contact noté, secteur…). */
  detail?: string | null;
  /** Prochaine étape prévue (favoris). */
  prochaineEtape?: { action: string; le: DateIso | null } | null;
  /** Dernière étape notée (« CV envoyé, il y a 3 j »). */
  derniereEtape?: string | null;
}

/**
 * Fiche-carte d'une entreprise du radar : initiales, nom, nombre d'offres actives et tendance, postes ouverts,
 * statut de la démarche, puis les actions (garder sous le radar ou ouvrir la fiche, recruteur sur LinkedIn,
 * page carrières, dernière offre). Les liens externes s'ouvrent dans un nouvel onglet.
 */
@Component({
  selector: 'app-carte-entreprise-radar',
  imports: [Avatar, Bouton, Icone],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <article class="carte" [attr.aria-labelledby]="idTitre">
      <header class="entete">
        <app-avatar [nom]="entreprise().nom" [taille]="44" />
        <div class="identite">
          <h3 class="nom" [id]="idTitre" tabindex="-1">{{ entreprise().nom }}</h3>
          <p class="offres">
            <span>{{ offres() }}</span>
            @if (evolution(); as t) {
              <span class="tendance" [class]="'tendance--' + t.ton" [attr.title]="t.texte">
                <app-icone [nom]="t.ton === 'hausse' ? 'flecheHaut' : t.ton === 'baisse' ? 'flecheBas' : 'deplacer'" [taille]="14" />
                <span aria-hidden="true">{{ t.court }}</span><span class="cdk-visually-hidden">, {{ t.texte }}</span>
              </span>
            }
          </p>
        </div>
        @if (entreprise().statut; as s) {
          <span class="statut" [attr.data-statut]="s">{{ libelleStatut(s) }}</span>
        }
      </header>

      @if (entreprise().postes.length > 0) {
        <ul class="postes" aria-label="Postes ouverts">
          @for (poste of entreprise().postes; track poste) {
            <li>{{ poste }}</li>
          }
        </ul>
      }
      @if (entreprise().lieux.length > 0 || entreprise().detail) {
        <p class="lieux">
          @if (entreprise().lieux.length > 0) {
            <app-icone nom="lieu" [taille]="14" />{{ entreprise().lieux.join(' · ') }}
          }
          @if (entreprise().detail; as d) {
            <span class="detail">{{ d }}</span>
          }
        </p>
      }

      @if (entreprise().prochaineEtape || entreprise().derniereEtape) {
        <div class="suivi">
          @if (entreprise().derniereEtape; as d) {
            <p class="suivi__derniere">{{ d }}</p>
          }
          @if (entreprise().prochaineEtape; as p) {
            <p class="suivi__prochaine" [class.suivi__prochaine--retard]="delai()?.enRetard">
              <app-icone [nom]="delai()?.enRetard ? 'alerte' : 'calendrier'" [taille]="14" />
              <span>{{ p.action }}@if (p.le) {<span class="suivi__date">, {{ dateProchaine() }} ({{ delai()?.texte }})</span>}</span>
            </p>
          }
        </div>
      }

      @if (texteContacts() || contrat()) {
        <ul class="signaux" aria-label="Signaux">
          @if (texteContacts(); as t) {
            <li class="signal signal--contacts">
              <app-icone nom="profil" [taille]="14" />
              @if (contacts()[0].url; as url) {
                <a [href]="url" target="_blank" rel="noopener noreferrer">{{ t }}<span class="cdk-visually-hidden"> (profil LinkedIn, nouvel onglet)</span></a>
              } @else {
                <span>{{ t }}</span>
              }
            </li>
          }
          @if (contrat(); as c) {
            <li class="signal signal--contrat" [attr.title]="c.titre">
              <app-icone nom="salaire" [taille]="14" /><span>{{ texteContrat() }}</span>
            </li>
          }
        </ul>
      }

      <footer class="actions">
        <!-- Un seul bouton dont le libellé change : après « Garder », le focus reste dessus. -->
        <button
          appBouton
          taille="sm"
          type="button"
          [variante]="entreprise().statut ? 'secondaire' : 'primaire'"
          [icone]="entreprise().statut ? 'modifier' : 'suivre'"
          [chargement]="ajoutEnCours()"
          [disabled]="ajoutEnCours()"
          (click)="entreprise().statut ? ouvrirFiche.emit() : garder.emit()"
        >
          {{ entreprise().statut ? 'Ouvrir la fiche' : 'Garder sous le radar' }}
        </button>
        <a class="lien" [href]="relations()" target="_blank" rel="noopener noreferrer">
          <app-icone nom="relations" [taille]="14" />Mes relations<span class="cdk-visually-hidden"> liées à {{ entreprise().nom }} sur LinkedIn (ouvre un nouvel onglet)</span>
        </a>
        <a class="lien" [href]="recruteur()" target="_blank" rel="noopener noreferrer">
          <app-icone nom="profil" [taille]="14" />Recruteur sur LinkedIn<span class="cdk-visually-hidden"> chez {{ entreprise().nom }} (ouvre un nouvel onglet)</span>
        </a>
        <a class="lien" [href]="carrieres()" target="_blank" rel="noopener noreferrer">
          <app-icone nom="entreprise" [taille]="14" />Page carrières<span class="cdk-visually-hidden"> (ouvre un nouvel onglet)</span>
        </a>
        @if (entreprise().urlOffre; as url) {
          <a class="lien" [href]="url" target="_blank" rel="noopener noreferrer">
            <app-icone nom="lienExterne" [taille]="14" />Dernière offre<span class="cdk-visually-hidden"> (ouvre un nouvel onglet)</span>
          </a>
        }
      </footer>
    </article>
  `,
  styles: `
    :host { display: block; height: 100%; }
    .carte {
      display: flex; flex-direction: column; gap: var(--espace-3); height: 100%;
      padding: var(--espace-5); border: 1px solid var(--couleur-bordure-discrete); border-radius: var(--rayon-xl);
      background: var(--couleur-surface);
      transition: border-color var(--duree-rapide) var(--courbe-standard), box-shadow var(--duree-rapide) var(--courbe-standard);
    }
    .carte:hover { border-color: var(--couleur-bordure); box-shadow: 0 8px 24px rgb(0 0 0 / 6%); }
    .entete { display: flex; align-items: flex-start; gap: var(--espace-3); }
    .identite { flex: 1; min-width: 0; }
    .nom:focus { outline: none; }
    .nom:focus-visible { outline: 2px solid var(--couleur-focus); outline-offset: 2px; }
    .nom { font-size: var(--texte-md); font-weight: var(--graisse-demi); line-height: 1.3; overflow-wrap: anywhere; }
    .offres {
      display: flex; flex-wrap: wrap; align-items: center; gap: var(--espace-1) var(--espace-2);
      margin-top: 2px; font-size: var(--texte-sm); color: var(--couleur-texte-secondaire);
    }
    .tendance { display: inline-flex; align-items: center; gap: 2px; font-weight: var(--graisse-moyenne); }
    .tendance--hausse { color: var(--succes-texte); }
    .tendance--baisse { color: var(--danger-texte); }
    .statut {
      flex: none; padding: 2px var(--espace-2); border-radius: var(--rayon-plein);
      background: var(--couleur-surface-discrete); font-size: var(--texte-xs); font-weight: var(--graisse-moyenne);
      white-space: nowrap;
    }
    .statut[data-statut='CandidatureEnvoyee'], .statut[data-statut='EnDiscussion'] {
      background: var(--couleur-accent-discret); color: var(--couleur-accent-texte);
    }
    .postes { display: grid; gap: 2px; margin: 0; padding: 0; list-style: none; font-size: var(--texte-sm); }
    .postes li { overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
    .lieux {
      display: flex; flex-wrap: wrap; align-items: center; gap: var(--espace-1);
      font-size: var(--texte-sm); color: var(--couleur-texte-secondaire);
    }
    .detail::before { content: '·'; margin: 0 var(--espace-1); }
    .suivi { display: grid; gap: 2px; padding-left: var(--espace-2-5); border-left: 2px solid var(--couleur-accent-bordure); font-size: var(--texte-sm); }
    .suivi__derniere { color: var(--couleur-texte-secondaire); }
    .suivi__prochaine { display: flex; align-items: flex-start; gap: var(--espace-1-5); font-weight: var(--graisse-moyenne); }
    .suivi__prochaine app-icone { flex: none; margin-top: 2px; color: var(--couleur-accent-texte); }
    .suivi__prochaine--retard, .suivi__prochaine--retard app-icone { color: var(--avertissement-texte); }
    .suivi__date { font-weight: var(--graisse-normale); }
    .signaux { display: grid; gap: var(--espace-1); margin: 0; padding: 0; list-style: none; }
    .signal {
      display: flex; align-items: flex-start; gap: var(--espace-1-5); padding: var(--espace-1-5) var(--espace-2);
      border-radius: var(--rayon-md); font-size: var(--texte-sm); line-height: 1.35;
    }
    .signal app-icone { flex: none; margin-top: 2px; }
    .signal--contacts { background: var(--couleur-accent-discret); color: var(--couleur-accent-texte); }
    .signal--contacts a { color: inherit; }
    .signal--contrat { background: var(--couleur-surface-discrete); }
    .actions {
      display: flex; flex-wrap: wrap; align-items: center; gap: 0 var(--espace-3);
      margin-top: auto; padding-top: var(--espace-3); border-top: 1px solid var(--couleur-bordure-discrete);
    }
    .actions button { margin-right: var(--espace-1); }
    .lien {
      display: inline-flex; align-items: center; gap: var(--espace-1); min-height: 44px; white-space: nowrap;
      font-size: var(--texte-sm); color: var(--couleur-accent-texte); text-decoration: none;
    }
    .lien:hover { text-decoration: underline; }
  `,
})
export class CarteEntrepriseRadar {
  /** Données à afficher, déjà mises en forme par la page (résultat de recherche ou favori). */
  readonly entreprise = input.required<CarteRadar>();
  /** Ajout aux favoris en cours : le bouton affiche son indicateur et refuse un deuxième clic. */
  readonly ajoutEnCours = input(false);
  /** Relations LinkedIn qui travaillent dans l'entreprise. */
  readonly contacts = input<ContactLinkedIn[]>([]);
  /** Contrat public récent le plus pertinent, s'il y en a un. */
  readonly contrat = input<ContratPublic | null>(null);
  /** Garder l'entreprise sous le radar (carte sans statut). */
  readonly garder = output<void>();
  /** Ouvrir la fiche du favori (carte avec statut). */
  readonly ouvrirFiche = output<void>();

  /** Identifiant unique du titre (les noms arabes, ou la même entreprise dans les deux onglets, ne collisionnent pas). */
  protected readonly idTitre = `radar-carte-${++compteurCartes}`;
  /** « 7 offres actives », ou « Offres non vérifiées » quand le nombre est inconnu. */
  protected readonly offres = computed(() => libelleOffres(this.entreprise().nombreOffres));
  /** Tendance des offres depuis la dernière recherche ; null cache l'indicateur. */
  protected readonly evolution = computed(() => tendance(this.entreprise().tendance));
  /** Recherche LinkedIn des recruteurs de l'entreprise. */
  protected readonly recruteur = computed(() => lienRecruteur(this.entreprise().nom));
  /** Recherche LinkedIn des relations de 1er niveau liées à l'entreprise. */
  protected readonly relations = computed(() => lienRelations(this.entreprise().nom));
  /** Page carrières notée sur la fiche, sinon une recherche web. */
  protected readonly carrieres = computed(() => lienCarrieres(this.entreprise().nom, this.entreprise().siteCarrieres));
  /** « Vous connaissez … » ; null s'il n'y a aucune relation connue. */
  protected readonly texteContacts = computed(() => libelleContacts(this.contacts(), this.entreprise().nom));
  /** Phrase du contrat public, vide sans contrat (le bloc n'est alors pas affiché). */
  protected readonly texteContrat = computed(() => {
    const c = this.contrat();
    return c ? libelleContrat(c, this.entreprise().nom) : '';
  });

  /** Échéance de la prochaine étape ; en retard, la ligne passe en ton d'avertissement. */
  protected readonly delai = computed(() => echeance(this.entreprise().prochaineEtape?.le));
  /** « le 2 déc. » pour la prochaine étape. */
  protected readonly dateProchaine = computed(() => {
    const le = this.entreprise().prochaineEtape?.le;
    if (!le) return '';
    // Date construite en heure locale : new Date('2026-12-02') serait minuit UTC, donc la veille au Québec.
    const [a, m, j] = le.split('-').map(Number);
    return `le ${dateCourte(new Date(a, m - 1, j))}`;
  });

  /** Libellé lisible du statut, pour la pastille. */
  protected libelleStatut(statut: StatutRadar): string {
    return LIBELLES_STATUT_RADAR[statut];
  }
}
