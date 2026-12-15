import { DatePipe } from '@angular/common';
import { Component, effect, inject, signal } from '@angular/core';
import { ApiService } from '../../core/api.service';
import { IdentityService } from '../../core/identity.service';
import { AuditEvent } from '../../core/models';

@Component({
  imports: [DatePipe],
  template: `
    <header class="page-head"><div><p class="eyebrow">Traceability</p><h1>Audit trail</h1><p>Tenant-scoped record of submitted, approved, and posted transactions.</p></div><button class="button secondary" (click)="load()">Refresh</button></header>
    <article class="panel"><div class="panel-head"><div><h2>Recorded events</h2><p>Newest activity first</p></div><span class="count-badge">{{ events().length }}</span></div>
      @if (events().length === 0) {<div class="empty"><strong>No audit events</strong><span>Workflow activity will be recorded automatically.</span></div>}
      <div class="timeline">@for (event of events(); track event.id) {<div class="timeline-item"><span class="timeline-dot"></span><div><div class="event-head"><strong>{{ label(event.eventType) }}</strong><time>{{ event.createdAt | date:'medium' }}</time></div><p>{{ event.details }}</p><small>{{ event.actorId }} @if (event.drawdownId) {· {{ event.drawdownId }}}</small></div></div>}</div>
    </article>
  `,
})
export class AuditComponent {
  private readonly api = inject(ApiService);
  private readonly identity = inject(IdentityService);
  readonly events = signal<AuditEvent[]>([]);
  constructor() { effect(() => { this.identity.revision(); this.load(); }); }
  load(): void { this.api.audit().subscribe((items) => this.events.set(items)); }
  label(value: string): string { return value.replace(/([A-Z])/g, ' $1').trim(); }
}

