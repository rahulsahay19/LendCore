import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  AuditEvent,
  Drawdown,
  EvaluationOutcome,
  Facility,
  FormMetadata,
  ParityResult,
  SessionInfo,
  TenantConfiguration,
} from './models';
import { IdentityService } from './identity.service';

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);
  private readonly identity = inject(IdentityService);
  private readonly base = '/api/v1';

  session(): Observable<SessionInfo> {
    return this.get<SessionInfo>('/session');
  }

  facilities(): Observable<Facility[]> {
    return this.get<Facility[]>('/facilities');
  }

  formMetadata(): Observable<FormMetadata> {
    return this.get<FormMetadata>('/drawdown-form');
  }

  configuration(): Observable<TenantConfiguration> {
    return this.get<TenantConfiguration>('/configuration');
  }

  drawdowns(): Observable<Drawdown[]> {
    return this.get<Drawdown[]>('/drawdowns');
  }

  audit(): Observable<AuditEvent[]> {
    return this.get<AuditEvent[]>('/audit');
  }

  preview(payload: object): Observable<EvaluationOutcome> {
    return this.post<EvaluationOutcome>('/drawdowns/preview', payload);
  }

  submit(payload: object, idempotencyKey: string): Observable<Drawdown> {
    const headers = this.headers().set('Idempotency-Key', idempotencyKey);
    return this.http.post<Drawdown>(`${this.base}/drawdowns`, payload, { headers });
  }

  parity(payload: object): Observable<ParityResult> {
    return this.post<ParityResult>('/parity/evaluations', payload);
  }

  approve(drawdown: Drawdown): Observable<unknown> {
    return this.post(`/drawdowns/${drawdown.id}/approvals`, {}, this.identity.approver(drawdown.approvalsReceived));
  }

  postDrawdown(id: string): Observable<Drawdown> {
    return this.post<Drawdown>(`/drawdowns/${id}/post`, {}, this.identity.identity('poster'));
  }

  private get<T>(path: string, identity = this.identity.identity()): Observable<T> {
    return this.http.get<T>(`${this.base}${path}`, { headers: this.headers(identity) });
  }

  private post<T>(path: string, body: object, identity = this.identity.identity()): Observable<T> {
    return this.http.post<T>(`${this.base}${path}`, body, { headers: this.headers(identity) });
  }

  private headers(identity = this.identity.identity()): HttpHeaders {
    return new HttpHeaders({ 'X-Development-Identity': identity });
  }
}

