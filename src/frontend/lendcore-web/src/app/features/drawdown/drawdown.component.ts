import { Component, ViewChild, effect, inject, signal } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { forkJoin } from 'rxjs';
import { ApiService } from '../../core/api.service';
import { IdentityService } from '../../core/identity.service';
import { Drawdown, EvaluationOutcome, Facility, FormMetadata } from '../../core/models';
import { MetadataFormComponent } from '../../shared/metadata-form.component';

@Component({
  imports: [CurrencyPipe, ReactiveFormsModule, MetadataFormComponent],
  template: `
    <header class="page-head"><div><p class="eyebrow">Transaction workspace</p><h1>Corporate drawdown</h1><p>One shared workflow, configured for the authenticated tenant.</p></div><span class="config-chip">{{ metadata()?.configurationVersion }}</span></header>
    <section class="drawdown-layout">
      <article class="panel form-panel">
        <div class="section-title"><span>01</span><div><h2>Drawdown details</h2><p>Facility and transaction amount</p></div></div>
        <form [formGroup]="form" class="form-grid">
          <label class="field full"><span>Facility</span><select formControlName="facilityId">@for (facility of facilities(); track facility.id) {<option [value]="facility.id">{{ facility.name }} · {{ facility.available | currency:facility.currency }}</option>}</select></label>
          <label class="field full"><span>Drawdown amount</span><div class="money-input"><b>{{ metadata()?.currency }}</b><input type="number" min="0.01" formControlName="amount" /></div></label>
        </form>
        <div class="section-title spaced"><span>02</span><div><h2>Tenant-specific information</h2><p>Fields supplied by versioned metadata</p></div></div>
        @if (metadata()) { <app-metadata-form [fields]="metadata()!.fields" (valueChange)="customFields.set($event)" /> }
        <div class="actions"><button class="button secondary" type="button" (click)="preview()" [disabled]="busy()">Preview pricing</button><button class="button primary" type="button" (click)="submit()" [disabled]="busy() || !previewResult()?.accepted">Submit drawdown</button></div>
        @if (message()) { <div class="notice" [class.error]="messageType() === 'error'">{{ message() }}</div> }
      </article>
      <aside class="panel summary-panel">
        <div class="panel-head"><div><h2>Evaluation summary</h2><p>Deterministic policy output</p></div></div>
        @if (!previewResult()) { <div class="empty compact"><strong>Ready to evaluate</strong><span>Enter the drawdown details to resolve pricing and policy.</span></div> }
        @if (previewResult(); as result) {
          <div class="fee-card"><div><span>Base fee</span><strong>{{ result.baseFee | currency:result.currency }}</strong></div><div><span>Pricing adjustment</span><strong [class.positive]="(result.pricingAdjustment ?? 0) < 0">{{ result.pricingAdjustment | currency:result.currency }}</strong></div><hr><div class="total"><span>Final fee</span><strong>{{ result.finalFee | currency:result.currency }}</strong></div></div>
          <dl class="policy-list compact-list"><div><dt>Approvals required</dt><dd>{{ result.requiredApprovals }}</dd></div><div><dt>Approval policy</dt><dd>{{ result.approvalPolicy }}</dd></div><div><dt>Integration route</dt><dd>{{ result.integrationRoute }}</dd></div></dl>
        }
        @if (submitted(); as item) { <div class="success-box"><strong>Drawdown submitted</strong><span>{{ item.id }}</span><small>{{ item.status }} · {{ item.approvalsReceived }}/{{ item.requiredApprovals }} approvals</small></div> }
      </aside>
    </section>
  `,
})
export class DrawdownComponent {
  private readonly api = inject(ApiService);
  private readonly identity = inject(IdentityService);
  @ViewChild(MetadataFormComponent) metadataForm?: MetadataFormComponent;
  readonly facilities = signal<Facility[]>([]);
  readonly metadata = signal<FormMetadata | null>(null);
  readonly customFields = signal<Record<string, string | null>>({});
  readonly previewResult = signal<EvaluationOutcome | null>(null);
  readonly submitted = signal<Drawdown | null>(null);
  readonly busy = signal(false);
  readonly message = signal('');
  readonly messageType = signal<'info' | 'error'>('info');
  readonly form = new FormGroup({ facilityId: new FormControl('', Validators.required), amount: new FormControl(1_500_000, [Validators.required, Validators.min(.01)]) });

  constructor() { effect(() => { this.identity.revision(); this.load(); }); }

  preview(): void {
    this.form.markAllAsTouched(); this.metadataForm?.markTouched();
    if (this.form.invalid || !this.metadataForm?.valid || !this.metadata()) return;
    this.busy.set(true); this.message.set(''); this.submitted.set(null);
    this.api.preview(this.payload()).subscribe({ next: (result) => { this.previewResult.set(result); this.busy.set(false); }, error: (error) => { this.previewResult.set(null); this.fail(error); } });
  }

  submit(): void {
    this.busy.set(true); this.message.set('');
    this.api.submit(this.payload(), crypto.randomUUID()).subscribe({ next: (result) => { this.submitted.set(result); this.busy.set(false); this.messageType.set('info'); this.message.set('Submission recorded with its applied configuration version.'); }, error: (error) => this.fail(error) });
  }

  private payload(): object { return { facilityId: this.form.value.facilityId, amount: this.form.value.amount, currency: this.metadata()!.currency, configurationVersion: this.metadata()!.configurationVersion, customFields: this.customFields() }; }
  private load(): void { this.previewResult.set(null); this.submitted.set(null); this.customFields.set({}); forkJoin({ facilities: this.api.facilities(), metadata: this.api.formMetadata() }).subscribe(({ facilities, metadata }) => { this.facilities.set(facilities); this.metadata.set(metadata); this.form.patchValue({ facilityId: facilities[0]?.id ?? '', amount: 1_500_000 }); }); }
  private fail(error: { error?: { detail?: string } }): void { this.busy.set(false); this.messageType.set('error'); this.message.set(error.error?.detail ?? 'The request could not be completed.'); }
}

