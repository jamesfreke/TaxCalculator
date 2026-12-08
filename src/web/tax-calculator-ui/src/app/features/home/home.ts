import { DOCUMENT } from '@angular/common';
import { Component, ElementRef, inject, viewChild } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';
import { AuthStore } from '../../core/auth/auth-store';
import { prefersReducedMotion } from '../../shared/scroll/page-scroll';
import { Reveal } from '../../shared/scroll/reveal';
import { Estimator } from './estimator';

@Component({
  selector: 'app-home',
  imports: [Estimator, RouterLink, MatButtonModule, Reveal],
  templateUrl: './home.html',
  styleUrl: './home.scss',
})
export class Home {
  protected readonly auth = inject(AuthStore);
  private readonly view = inject(DOCUMENT).defaultView;
  private readonly estimator = viewChild.required<ElementRef<HTMLElement>>('estimator');

  protected readonly covered = [
    {
      title: 'Income tax',
      text: 'Bands for England, Wales and Northern Ireland or for Scotland, including the personal allowance taper above £100,000.',
    },
    {
      title: 'National Insurance',
      text: 'Class 4 contributions on your self-employment profit, at the main and higher rates.',
    },
    {
      title: 'Student loans',
      text: 'Plans 1, 2, 4 and 5 and Postgraduate loans, repaid through your tax bill.',
    },
    {
      title: 'Pensions and other income',
      text: 'Relief on personal pension contributions, alongside employment, rental, savings and dividend income.',
    },
  ];

  protected readonly steps = [
    { title: 'Record invoices', text: 'Add each invoice and the date it was paid. Income counts in the tax year the money arrived.' },
    { title: 'Add your expenses', text: 'Pick a category for each cost and see straight away which ones reduce your tax.' },
    { title: 'Run the calculation', text: 'Get a full breakdown for the tax year, saved so you can compare it later.' },
  ];

  protected scrollToEstimator(): void {
    this.estimator().nativeElement.scrollIntoView?.({
      behavior: prefersReducedMotion(this.view) ? 'auto' : 'smooth',
      block: 'start',
    });
  }
}
