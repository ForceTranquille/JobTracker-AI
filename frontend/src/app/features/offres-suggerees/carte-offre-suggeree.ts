import { ChangeDetectionStrategy, Component, computed, input, output, signal } from '@angular/core';
import { RouterLink } from '@angular/router';

import { OffreSuggeree } from '../../core/models/api.models';
import { SOURCE_ADZUNA, SOURCE_EXEMPLE } from '../../core/services/offres-suggerees.service';
import { dateRelative, depuisDateIso } from '../../shared/dates';
import { LIBELLES_MODE_TRAVAIL } from '../../shared/libelles';
import { libellePays } from '../veilles/pays';
import { idUnique } from '../../shared/texte';
import { Badge } from '../../shared/ui/badge';
import { Bouton } from '../../shared/ui/bouton';
import { Icone } from '../../shared/ui/icone';
import { PastilleScore } from '../../shared/ui/pastille-score';
import { libelleSalaire, manquesPrincipaux, pointsFortsPrincipaux } from './offres-suggerees';

/**
 * Carte d'une offre suggérée : score, titre (lien vers l'annonce d'origine, nouvel onglet), entreprise, lieu,
 * date, salaire, compétences à travailler et points forts, extrait repliable, source et actions.
 */
@Component({
  selector: 'app-carte-offre-suggeree',
  imports: [RouterLink, Badge, Bouton, Icone, PastilleScore],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './carte-offre-suggeree.html',
  styleUrl: './carte-offre-suggeree.scss',
})
export class CarteOffreSuggeree {
  /** Offre à afficher. */
  readonly offre = input.required<OffreSuggeree>();
  /** Une action (ajout, ignorer, restaurer) est en cours pour cette offre. */
  readonly occupee = input(false);
  /** Date de référence des dates relatives (tests). */
  readonly maintenant = input<Date | null>(null);

  /** Créer une candidature à partir de l'offre. */
  readonly ajouter = output<OffreSuggeree>();
  /** Écarter l'offre ; elle reste consultable avec le filtre des offres ignorées. */
  readonly ignorer = output<OffreSuggeree>();
  /** Remettre une offre ignorée parmi les nouvelles. */
  readonly restaurer = output<OffreSuggeree>();
  /** Suivre l'employeur de l'offre. */
  readonly suivre = output<OffreSuggeree>();

  /** Libellés des modes de travail, exposés au gabarit. */
  protected readonly libellesMode = LIBELLES_MODE_TRAVAIL;
  /** Pays affiché seulement hors du Canada (« Maroc », « Émirats arabes unis »…). */
  protected readonly paysEtranger = computed(() => {
    const pays = this.offre().pays;
    return pays && pays !== 'ca' ? libellePays(pays) : null;
  });

  /** Les offres Adzuna affichent un lien vers Adzuna, attribution exigée par leurs conditions. */
  protected readonly sourceAdzuna = SOURCE_ADZUNA;
  /** Les offres d'exemple portent un badge, pour ne jamais être prises pour de vraies annonces. */
  protected readonly sourceExemple = SOURCE_EXEMPLE;
  /** Identifiants uniques du titre (aria-labelledby) et de l'extrait (aria-controls de « Voir plus »). */
  protected readonly ids = { titre: idUnique('suggestion-titre'), extrait: idUnique('suggestion-extrait') };
  /** Extrait affiché en entier. */
  protected readonly extraitDeplie = signal(false);

  /** Compétences principales qui manquent au profil pour cette offre. */
  protected readonly manques = computed(() => manquesPrincipaux(this.offre()));
  /** Compétences principales du profil que l'offre demande. */
  protected readonly pointsForts = computed(() => pointsFortsPrincipaux(this.offre()));
  /** Fourchette de salaire lisible, ou null si l'offre n'en donne pas. */
  protected readonly salaire = computed(() => libelleSalaire(this.offre().salaire));
  /** L'extrait mérite un bouton « Voir plus » (au-delà de ~3 lignes). */
  protected readonly extraitLong = computed(() => {
    const extrait = this.offre().extrait;
    return extrait.length > 220 || extrait.split('\n').length > 3;
  });
  /** Date relative de publication, ou de collecte quand la source ne donne pas de date. */
  protected readonly quand = computed(() => {
    const offre = this.offre();
    const date = depuisDateIso(offre.datePublication) ?? new Date(offre.collecteeLeUtc);
    const texte = dateRelative(date, this.maintenant() ?? new Date());
    // Une date de publication n'a pas d'heure : « il y a 3 h » deviendrait « aujourd'hui ».
    return /\b(min|h)$|instant/.test(texte) ? 'aujourd’hui' : texte;
  });

  /** Déplie ou replie l'extrait. */
  protected basculerExtrait(): void {
    this.extraitDeplie.update((v) => !v);
  }
}
