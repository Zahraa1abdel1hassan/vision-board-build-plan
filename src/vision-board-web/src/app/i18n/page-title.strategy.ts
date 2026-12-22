import { Injectable, inject } from '@angular/core';
import { RouterStateSnapshot, TitleStrategy } from '@angular/router';
import { TranslationKey } from './en';
import { I18nService } from './i18n.service';

/** Route titles are translation keys, so the browser tab follows the language. */
@Injectable()
export class PageTitleStrategy extends TitleStrategy {
  private readonly i18n = inject(I18nService);

  override updateTitle(snapshot: RouterStateSnapshot): void {
    this.i18n.pageTitle.set((this.buildTitle(snapshot) as TranslationKey | undefined) ?? null);
  }
}
