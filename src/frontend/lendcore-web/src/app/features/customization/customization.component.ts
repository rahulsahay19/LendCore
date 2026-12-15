import { Component, effect, inject, signal } from '@angular/core';
import { PercentPipe } from '@angular/common';
import { ApiService } from '../../core/api.service';
import { IdentityService } from '../../core/identity.service';
import { TenantConfiguration } from '../../core/models';

@Component({
  imports: [PercentPipe],
  template: `
    <header class="page-head"><div><p class="eyebrow">Configuration, not forks</p><h1>Tenant customization</h1><p>Validated metadata and approved extension selections for the active tenant.</p></div><span class="status-pill"><i></i> Active</span></header>
    @if (config(); as item) {
      <section class="configuration-hero panel"><div><span class="tenant-mark">{{ item.tenantCode.slice(-1) }}</span><div><p class="eyebrow">{{ item.tenantCode }}</p><h2>{{ item.version }}</h2><p>Immutable configuration snapshot · {{ item.currency }}</p></div></div><span class="badge success">Schema valid</span></section>
      <section class="config-grid">
        <article class="panel"><div class="number">01</div><h2>Form metadata</h2><p>The shared renderer receives these fields from the API.</p>@for (field of item.fields; track field.key) {<div class="config-item"><div><strong>{{ field.label }}</strong><span>{{ field.key }} · {{ field.type }}</span></div><span class="badge">{{ field.required ? 'Required' : 'Optional' }}</span></div>}</article>
        <article class="panel"><div class="number">02</div><h2>Pricing strategy</h2><p>Approved calculation selected by registry identifier.</p><dl class="policy-list"><div><dt>Extension</dt><dd>{{ item.pricing.strategyId }}</dd></div><div><dt>Base rate</dt><dd>{{ item.pricing.feeRate | percent:'1.2-2' }}</dd></div><div><dt>Adjustment</dt><dd>{{ item.pricing.adjustmentRate | percent:'1.0-0' }}</dd></div></dl></article>
        <article class="panel"><div class="number">03</div><h2>Approval policy</h2><p>Deterministic rules evaluated after pricing.</p><dl class="policy-list"><div><dt>Extension</dt><dd>{{ item.approval.policyId }}</dd></div><div><dt>Policy</dt><dd>{{ item.approval.policyName }}</dd></div><div><dt>Default</dt><dd>{{ item.approval.defaultApprovals }} approval(s)</dd></div></dl></article>
        <article class="panel"><div class="number">04</div><h2>Integration routing</h2><p>Committed outbox records use this approved adapter.</p><dl class="policy-list"><div><dt>Resolver</dt><dd>{{ item.integration.resolverId }}</dd></div><div><dt>Route</dt><dd>{{ item.integration.route }}</dd></div></dl></article>
      </section>
    } @else { <div class="skeleton tall"></div> }
  `,
})
export class CustomizationComponent {
  private readonly api = inject(ApiService);
  private readonly identity = inject(IdentityService);
  readonly config = signal<TenantConfiguration | null>(null);
  constructor() { effect(() => { this.identity.revision(); this.config.set(null); this.api.configuration().subscribe((value) => this.config.set(value)); }); }
}

