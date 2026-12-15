import { CurrencyPipe } from '@angular/common';
import { Component, effect, inject, signal } from '@angular/core';
import { ApiService } from '../../core/api.service';
import { IdentityService } from '../../core/identity.service';
import { Drawdown } from '../../core/models';

@Component({
  imports: [CurrencyPipe],
  template: `
    <header class="page-head"><div><p class="eyebrow">Controlled workflow</p><h1>Approval queue</h1><p>Separation of duties enforced by authenticated roles.</p></div><button class="button secondary" (click)="load()">Refresh</button></header>
    <article class="panel">
      <div class="panel-head"><div><h2>Pending decisions</h2><p>Actions use distinct fictional approver and poster identities.</p></div><span class="count-badge">{{ pending().length }}</span></div>
      @if (loading()) { <div class="skeleton tall"></div> }
      @if (!loading() && pending().length === 0) { <div class="empty"><strong>Queue is clear</strong><span>Submitted drawdowns awaiting approval will appear here.</span></div> }
      @for (item of pending(); track item.id) {
        <div class="approval-row">
          <div class="approval-main"><div class="avatar">{{ item.currency }}</div><div><strong>{{ item.amount | currency:item.currency }}</strong><span>{{ item.id }}</span></div></div>
          <div class="progress-block"><div><span>Approval progress</span><b>{{ item.approvalsReceived }}/{{ item.requiredApprovals }}</b></div><div class="progress"><i [style.width.%]="item.approvalsReceived / item.requiredApprovals * 100"></i></div><small>{{ item.approvalPolicy }}</small></div>
          <div class="approval-actions"><button class="button secondary small" (click)="approve(item)" [disabled]="busyId() === item.id || item.approvalsReceived >= item.requiredApprovals">Record approval</button><button class="button primary small" (click)="post(item)" [disabled]="busyId() === item.id || item.approvalsReceived < item.requiredApprovals">Post</button></div>
        </div>
      }
      @if (message()) { <div class="notice" [class.error]="hasError()">{{ message() }}</div> }
    </article>
  `,
})
export class ApprovalsComponent {
  private readonly api = inject(ApiService);
  private readonly identity = inject(IdentityService);
  readonly drawdowns = signal<Drawdown[]>([]);
  readonly loading = signal(true);
  readonly busyId = signal('');
  readonly message = signal('');
  readonly hasError = signal(false);
  readonly pending = () => this.drawdowns().filter((item) => item.status !== 'Posted');

  constructor() { effect(() => { this.identity.revision(); this.load(); }); }
  load(): void { this.loading.set(true); this.api.drawdowns().subscribe({ next: (items) => { this.drawdowns.set(items); this.loading.set(false); }, error: () => { this.loading.set(false); this.show('Unable to load approval queue.', true); } }); }
  approve(item: Drawdown): void { this.busyId.set(item.id); this.api.approve(item).subscribe({ next: () => { this.show('Approval recorded using a distinct approver identity.'); this.load(); }, error: (error) => { this.busyId.set(''); this.show(error.error?.detail ?? 'Approval failed.', true); } }); }
  post(item: Drawdown): void { this.busyId.set(item.id); this.api.postDrawdown(item.id).subscribe({ next: () => { this.show('Drawdown posted and an outbox event was created.'); this.load(); }, error: (error) => { this.busyId.set(''); this.show(error.error?.detail ?? 'Posting failed.', true); } }); }
  private show(message: string, error = false): void { this.message.set(message); this.hasError.set(error); this.busyId.set(''); }
}

