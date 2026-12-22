import { Routes } from '@angular/router';
import { requireGuest, requireLogin } from './core/auth/auth.guards';
import { TranslationKey } from './i18n/en';

const title = (key: TranslationKey) => key;

export const routes: Routes = [
  {
    path: 'templates',
    canActivate: [requireLogin],
    title: title('templates'),
    children: [
      { path: '', loadComponent: () => import('./features/templates/template-gallery').then((m) => m.TemplateGallery) },
      { path: ':id', loadComponent: () => import('./features/templates/template-preview').then((m) => m.TemplatePreviewPage) },
      {
        path: ':id/customize',
        title: title('customizeHeading'),
        canDeactivate: [(editor: { canLeave(): Promise<boolean> }) => editor.canLeave()],
        loadComponent: () => import('./features/templates/editor/template-editor').then((m) => m.TemplateEditor),
      },
    ],
  },
  {
    path: '',
    canActivate: [requireLogin],
    loadComponent: () => import('./features/notebook/notebook').then((m) => m.Notebook),
    children: [
      { path: '', pathMatch: 'full', loadComponent: plan },
      { path: 'plan', title: title('plan'), loadComponent: plan },
      { path: 'plan/:goalId', title: title('plan'), loadComponent: plan },
      { path: 'today', title: title('today'), loadComponent: () => import('./features/notebook/today-page').then((m) => m.TodayPage) },
      { path: 'log', title: title('log'), loadComponent: () => import('./features/notebook/log-page').then((m) => m.LogPage) },
      { path: 'edit', title: title('edit'), loadComponent: () => import('./features/notebook/coming-page').then((m) => m.ComingPage) },
    ],
  },
  {
    path: '',
    canActivateChild: [requireGuest],
    loadComponent: () => import('./features/auth/auth-page').then((m) => m.AuthPage),
    children: [
      { path: 'login', title: title('login'), loadComponent: () => import('./features/auth/login').then((m) => m.Login) },
      { path: 'register', title: title('register'), loadComponent: () => import('./features/auth/register').then((m) => m.Register) },
    ],
  },
  { path: '**', redirectTo: '' },
];

function plan() {
  return import('./features/notebook/plan-page').then((m) => m.PlanPage);
}
