import { Injectable, computed, signal } from '@angular/core';
import { TenantProfile } from './models';

@Injectable({ providedIn: 'root' })
export class IdentityService {
  readonly tenants: TenantProfile[] = [
    {
      code: 'BANK_A',
      label: 'Bank A',
      region: 'UK',
      maker: 'bank-a-maker',
      approvers: ['bank-a-approver-1', 'bank-a-approver-2'],
      poster: 'bank-a-poster',
    },
    {
      code: 'BANK_B',
      label: 'Bank B',
      region: 'EMEA',
      maker: 'bank-b-maker',
      approvers: ['bank-b-approver-1', 'bank-b-approver-2', 'bank-b-approver-3'],
      poster: 'bank-b-poster',
    },
    {
      code: 'BANK_C',
      label: 'Bank C',
      region: 'EMEA',
      maker: 'bank-c-maker',
      approvers: ['bank-c-approver-1', 'bank-c-approver-2'],
      poster: 'bank-c-poster',
    },
  ];

  private readonly activeCode = signal(this.restoreTenant());
  readonly revision = signal(0);
  readonly active = computed(
    () => this.tenants.find((tenant) => tenant.code === this.activeCode()) ?? this.tenants[0],
  );

  switchTenant(code: string): void {
    if (code === this.activeCode()) return;
    this.activeCode.set(code);
    sessionStorage.setItem('lendcore.tenant', code);
    this.revision.update((value) => value + 1);
  }

  identity(role: 'maker' | 'poster' = 'maker'): string {
    return this.active()[role];
  }

  approver(index: number): string {
    const approvers = this.active().approvers;
    return approvers[Math.min(index, approvers.length - 1)];
  }

  private restoreTenant(): string {
    const stored = sessionStorage.getItem('lendcore.tenant');
    return this.tenants.some((tenant) => tenant.code === stored) ? stored! : this.tenants[0].code;
  }
}

