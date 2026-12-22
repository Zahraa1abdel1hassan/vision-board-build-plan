import { Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { I18nService } from '../../i18n/i18n.service';
import { LanguageToggle } from '../../shared/language-toggle';
import { SpiralBinding } from '../../shared/notebook/spiral-binding';

/** The open notebook around the login and registration forms (Stitch screen "auth_desktop"). */
@Component({
  selector: 'app-auth-page',
  imports: [LanguageToggle, RouterLink, RouterLinkActive, RouterOutlet, SpiralBinding],
  templateUrl: './auth-page.html',
  styleUrl: './auth-page.scss',
})
export class AuthPage {
  protected readonly t = inject(I18nService).t;
}
