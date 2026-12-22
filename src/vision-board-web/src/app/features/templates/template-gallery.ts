import { Component, OnDestroy, computed, inject, input } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { I18nService } from '../../i18n/i18n.service';
import { Language } from '../../models/user';
import { BoardStore } from '../../services/board.store';
import { TemplateService } from '../../services/template.service';
import { Icon } from '../../shared/icon';
import { LanguageToggle } from '../../shared/language-toggle';
import { load } from '../../shared/load';
import { LogoutButton } from '../../shared/logout-button';
import { PageFocus } from '../../shared/page-focus';
import { ApplyTemplate } from './apply-template';
import { TemplateCard } from './template-card';

const FEATURED = 'featured';

/** Search and filters live in the address, so Back and reload keep them. */
@Component({
  selector: 'app-template-gallery',
  imports: [ApplyTemplate, Icon, LanguageToggle, LogoutButton, PageFocus, RouterLink, TemplateCard],
  templateUrl: './template-gallery.html',
  styleUrl: './template-gallery.scss',
})
export class TemplateGallery implements OnDestroy {
  private readonly service = inject(TemplateService);
  private readonly router = inject(Router);
  protected readonly store = inject(BoardStore);
  protected readonly i18n = inject(I18nService);
  protected readonly t = this.i18n.t;

  // Query parameters.
  readonly lang = input<string>();
  readonly q = input<string>();
  readonly category = input<string>();

  protected readonly language = computed(() => templateLanguage(this.lang(), this.i18n.language()));
  protected readonly templates = load(
    computed(() => ({ language: this.language(), search: this.q() ?? '' }), {
      equal: (a, b) => a.language === b.language && a.search === b.search,
    }),
    ({ language, search }) => this.service.list(language, search),
  );
  protected readonly categories = load(this.i18n.language, (language) => this.service.categories(language));

  protected readonly filters = computed(() => {
    const all = this.templates.data() ?? [];
    return [
      { key: '', name: this.t().all, count: all.length },
      { key: FEATURED, name: this.t().featured, count: all.filter((item) => item.isFeatured).length },
      ...(this.categories.data() ?? []).map(({ key, name }) => ({
        key, name, count: all.filter((item) => item.categoryKey === key).length,
      })),
    ];
  });
  protected readonly shown = computed(() => {
    const wanted = this.category();
    return (this.templates.data() ?? [])
      .map((template, index) => ({ template, number: index + 1 }))
      .filter(({ template }) =>
        !wanted || (wanted === FEATURED ? template.isFeatured : template.categoryKey === wanted));
  });

  private typing?: ReturnType<typeof setTimeout>;

  constructor() {
    // Only decides whether to offer a way back to the notebook, so a failure can be ignored.
    if (!this.store.isLoaded()) this.store.load().catch(() => {});
  }

  ngOnDestroy(): void {
    clearTimeout(this.typing);
  }

  protected search(text: string): void {
    clearTimeout(this.typing);
    this.typing = setTimeout(() => this.setQuery({ q: text.trim() || null }), 300);
  }

  protected setQuery(queryParams: { lang?: string; q?: string | null; category?: string | null }): void {
    void this.router.navigate([], { queryParams, queryParamsHandling: 'merge', replaceUrl: true });
  }
}

/** The language asked for in the address, or else the interface language. */
export function templateLanguage(asked: string | undefined, current: Language): Language {
  return asked === 'ar' || asked === 'en' ? asked : current;
}
