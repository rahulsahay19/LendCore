import { Component, ViewChild, effect, inject, signal } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { ApiService } from '../../core/api.service';
import { IdentityService } from '../../core/identity.service';
import { FormMetadata, ParityResult } from '../../core/models';
import { MetadataFormComponent } from '../../shared/metadata-form.component';

@Component({
  imports: [CurrencyPipe, ReactiveFormsModule, MetadataFormComponent],
  template: `
    <header class="page-head"><div><p class="eyebrow">Differential verification</p><h1>Modernization Parity Lab</h1><p>Compare normalized business outcomes—not source code.</p></div><span class="config-chip">{{ metadata()?.configurationVersion }}</span></header>
    <section class="panel parity-controls"><label class="field"><span>Comparison amount</span><div class="money-input"><b>{{ metadata()?.currency }}</b><input type="number" [formControl]="amount" /></div></label>@if (metadata()) {<app-metadata-form [fields]="metadata()!.fields" (valueChange)="customFields.set($event)" />}<button class="button primary" (click)="run()" [disabled]="loading()">Run comparison</button></section>
    @if (loading()) { <div class="skeleton tall"></div> }
    @if (result(); as comparison) {
      <section class="parity-grid">
        <article class="panel outcome"><div class="panel-head"><div><p class="eyebrow">Legacy processor</p><h2>Hard-coded branches</h2></div><span class="badge">Baseline</span></div><dl class="outcome-list"><div><dt>Base fee</dt><dd>{{ comparison.legacy.baseFee | currency:comparison.legacy.currency }}</dd></div><div><dt>Final fee</dt><dd>{{ comparison.legacy.finalFee | currency:comparison.legacy.currency }}</dd></div><div><dt>Approvals</dt><dd>{{ comparison.legacy.requiredApprovals }}</dd></div><div><dt>Integration</dt><dd>{{ comparison.legacy.integrationRoute }}</dd></div></dl></article>
        <article class="panel outcome modern"><div class="panel-head"><div><p class="eyebrow">Modern processor</p><h2>Configuration + extensions</h2></div><span class="badge success">Target</span></div><dl class="outcome-list"><div><dt>Base fee</dt><dd>{{ comparison.modern.baseFee | currency:comparison.modern.currency }}</dd></div><div><dt>Final fee</dt><dd>{{ comparison.modern.finalFee | currency:comparison.modern.currency }}</dd></div><div><dt>Approvals</dt><dd>{{ comparison.modern.requiredApprovals }}</dd></div><div><dt>Integration</dt><dd>{{ comparison.modern.integrationRoute }}</dd></div></dl></article>
      </section>
      <article class="panel parity-result" [class.failed]="!comparison.parityAchieved"><div class="result-title"><span>{{ comparison.parityAchieved ? '✓' : '!' }}</span><div><h2>{{ comparison.parityAchieved ? 'Behavioural parity achieved' : 'Parity difference detected' }}</h2><p>Normalized results across the supported contract.</p></div></div><div class="comparison-list">@for (item of comparison.comparisons; track item.key) {<div><span>{{ item.label }}</span><b [class.match]="item.matches">{{ item.matches ? 'Matched' : 'Different' }}</b></div>}</div></article>
    }
  `,
})
export class ParityComponent {
  private readonly api = inject(ApiService);
  private readonly identity = inject(IdentityService);
  @ViewChild(MetadataFormComponent) metadataForm?: MetadataFormComponent;
  readonly metadata = signal<FormMetadata | null>(null);
  readonly customFields = signal<Record<string, string | null>>({});
  readonly result = signal<ParityResult | null>(null);
  readonly loading = signal(false);
  readonly amount = new FormControl(1_500_000, [Validators.required, Validators.min(.01)]);
  constructor() { effect(() => { this.identity.revision(); this.result.set(null); this.api.formMetadata().subscribe((value) => this.metadata.set(value)); }); }
  run(): void { this.amount.markAsTouched(); this.metadataForm?.markTouched(); if (this.amount.invalid || !this.metadataForm?.valid || !this.metadata()) return; this.loading.set(true); this.api.parity({ amount: this.amount.value, currency: this.metadata()!.currency, customFields: this.customFields() }).subscribe({ next: (value) => { this.result.set(value); this.loading.set(false); }, error: () => this.loading.set(false) }); }
}

