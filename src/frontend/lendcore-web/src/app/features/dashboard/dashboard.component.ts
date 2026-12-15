import { Component, effect, inject, signal } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { forkJoin } from 'rxjs';
import { ApiService } from '../../core/api.service';
import { IdentityService } from '../../core/identity.service';
import { Drawdown, Facility, TenantConfiguration } from '../../core/models';

@Component({
  imports: [CurrencyPipe],
  template: `
    <header class="page-head">
      <div><p class="eyebrow">Portfolio overview</p><h1>Modernization dashboard</h1><p>Operational view of the active tenant’s lending workspace.</p></div>
      <span class="status-pill"><i></i> Platform online</span>
    </header>
    @if (loading()) { <div class="skeleton tall"></div> } @else {
      <section class="metrics">
        <article class="metric"><span>Facility capacity</span><strong>{{ totalLimit() | currency:'GBP':'symbol':'1.0-0' }}</strong><small>Across {{ facilities().length }} active facilities</small></article>
        <article class="metric"><span>Available liquidity</span><strong>{{ totalAvailable() | currency:'GBP':'symbol':'1.0-0' }}</strong><small>{{ utilization() }}% utilized</small></article>
        <article class="metric"><span>Pending approvals</span><strong>{{ pendingCount() }}</strong><small>Items requiring review</small></article>
        <article class="metric accent"><span>Configuration</span><strong>{{ configuration()?.version }}</strong><small>Validated and active</small></article>
      </section>
      <section class="content-grid">
        <article class="panel span-2">
          <div class="panel-head"><div><h2>Recent drawdowns</h2><p>Tenant-scoped transaction activity</p></div><span class="muted">{{ drawdowns().length }} total</span></div>
          @if (drawdowns().length === 0) { <div class="empty"><strong>No drawdowns yet</strong><span>Create the first transaction from New drawdown.</span></div> }
          @for (item of drawdowns().slice(0, 5); track item.id) {
            <div class="list-row"><div><strong>{{ item.amount | currency:item.currency }}</strong><span>{{ item.approvalPolicy }}</span></div><div class="align-right"><span class="badge" [class.success]="item.status === 'Posted'">{{ item.status }}</span><small>{{ item.approvalsReceived }}/{{ item.requiredApprovals }} approvals</small></div></div>
          }
        </article>
        <article class="panel">
          <div class="panel-head"><div><h2>Policy snapshot</h2><p>Resolved at runtime</p></div></div>
          <dl class="policy-list">
            <div><dt>Pricing</dt><dd>{{ configuration()?.pricing?.strategyId }}</dd></div>
            <div><dt>Approvals</dt><dd>{{ configuration()?.approval?.policyName }}</dd></div>
            <div><dt>Integration</dt><dd>{{ configuration()?.integration?.route }}</dd></div>
          </dl>
        </article>
      </section>
    }
  `,
})
export class DashboardComponent {
  private readonly api = inject(ApiService);
  private readonly identity = inject(IdentityService);
  readonly facilities = signal<Facility[]>([]);
  readonly drawdowns = signal<Drawdown[]>([]);
  readonly configuration = signal<TenantConfiguration | null>(null);
  readonly loading = signal(true);

  constructor() { effect(() => { this.identity.revision(); this.load(); }); }

  totalLimit(): number { return this.facilities().reduce((sum, item) => sum + item.limit, 0); }
  totalAvailable(): number { return this.facilities().reduce((sum, item) => sum + item.available, 0); }
  utilization(): string { const total = this.totalLimit(); return total ? (((total - this.totalAvailable()) / total) * 100).toFixed(1) : '0.0'; }
  pendingCount(): number { return this.drawdowns().filter((item) => item.status === 'PendingApproval').length; }

  private load(): void {
    this.loading.set(true);
    forkJoin({ facilities: this.api.facilities(), drawdowns: this.api.drawdowns(), configuration: this.api.configuration() })
      .subscribe({ next: (data) => { this.facilities.set(data.facilities); this.drawdowns.set(data.drawdowns); this.configuration.set(data.configuration); this.loading.set(false); }, error: () => this.loading.set(false) });
  }
}

