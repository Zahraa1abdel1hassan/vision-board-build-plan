import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { I18nService } from '../i18n/i18n.service';
import { NumberInput, parseNumber, wholeNumber } from './number-input';

@Component({ imports: [NumberInput, ReactiveFormsModule], template: '<input appNumber [formControl]="control" />' })
class Host {
  readonly control = new FormControl<number | null>(35, wholeNumber(1, 100));
}

describe('NumberInput', () => {
  it.each([
    ['٣٥', 35], ['۳۵', 35], ['35', 35], ['١٢٫٥', 12.5], ['1,000', 1000], ['', null], [' ', null],
  ])('reads "%s"', (text, value) => expect(parseNumber(text)).toBe(value));

  it.each(['abc', '-5', '1.2.3', '1e5', '12,5'])('rejects "%s"', (text) => expect(parseNumber(text)).toBeNaN());

  it('shows the digits of the interface language and keeps the number', async () => {
    const i18n = TestBed.inject(I18nService);
    i18n.language.set('ar');
    const fixture = TestBed.createComponent(Host);
    await fixture.whenStable();
    const input = (fixture.nativeElement as HTMLElement).querySelector('input')!;
    expect(input.value).toBe('٣٥');

    input.value = '٤٥';
    input.dispatchEvent(new Event('input'));
    i18n.language.set('en');
    await fixture.whenStable();
    expect(input.value).toBe('45');
    expect(fixture.componentInstance.control.value).toBe(45);

    input.value = 'many';
    input.dispatchEvent(new Event('input'));
    input.dispatchEvent(new Event('blur'));
    expect(input.value).toBe('many');
    expect(fixture.componentInstance.control.valid).toBe(false);
  });
});
