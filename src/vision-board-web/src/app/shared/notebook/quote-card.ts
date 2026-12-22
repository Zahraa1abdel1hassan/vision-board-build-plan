import { Component, computed, input } from '@angular/core';

@Component({
  selector: 'app-quote-card',
  template: `
    <blockquote>
      <p dir="auto">{{ quoted() }}</p>
      @if (source(); as source) {
        <cite><bdi>{{ source }}</bdi></cite>
      }
    </blockquote>
  `,
  styles: `
    blockquote {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      justify-content: space-between;
      gap: 0.25rem 1rem;
      margin: 0;
      padding: 0.875rem 1rem;
      border: 1px solid var(--outline-variant);
      border-radius: 14px;
      background: var(--surface-container-low);
    }
    p {
      min-inline-size: 0;
      font: 700 1.25rem/1.875rem var(--font-display);
      text-align: var(--page-start);
      text-wrap: pretty;
      overflow-wrap: anywhere;
    }
    cite {
      color: var(--on-surface-variant);
      font-size: 0.75rem;
      font-style: normal;
      font-weight: 600;
    }
  `,
})
export class QuoteCard {
  readonly quote = input.required<string>();
  readonly source = input<string | null>(null);

  protected readonly quoted = computed(() => withQuoteMarks(this.quote()));
}

/** Marks follow the language of the text. Text the user already marked stays as typed. */
export function withQuoteMarks(text: string): string {
  const quote = text.trim();
  if (/^["“«]/.test(quote)) return quote;
  return /[\u0600-\u06ff]/.test(quote) ? `«${quote}»` : `“${quote}”`;
}
