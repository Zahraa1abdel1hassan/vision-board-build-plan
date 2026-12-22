import { IconName } from '../icon';

export type Section = 'cover' | 'today' | 'plan' | 'log' | 'edit';

export const sections: { name: Section & IconName; path: string }[] = [
  { name: 'cover', path: '/' },
  { name: 'today', path: '/today' },
  { name: 'plan', path: '/plan' },
  { name: 'log', path: '/log' },
  { name: 'edit', path: '/edit' },
];
