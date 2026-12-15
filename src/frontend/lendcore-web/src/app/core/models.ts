export interface TenantProfile {
  code: string;
  label: string;
  region: string;
  maker: string;
  approvers: string[];
  poster: string;
}

export interface SessionInfo {
  tenantCode: string;
  subjectId: string;
  roles: string[];
}

export interface Facility {
  id: string;
  name: string;
  currency: string;
  limit: number;
  available: number;
}

export interface FieldDefinition {
  key: string;
  label: string;
  type: 'text' | 'select';
  required: boolean;
  options: string[];
}

export interface FormMetadata {
  configurationVersion: string;
  currency: string;
  fields: FieldDefinition[];
}

export interface EvaluationOutcome {
  accepted: boolean;
  errors: { code: string; field: string; message: string }[];
  currency: string;
  baseFee: number | null;
  pricingAdjustment: number | null;
  finalFee: number | null;
  requiredApprovals: number | null;
  approvalPolicy: string | null;
  integrationRoute: string | null;
  configurationVersion: string;
}

export interface Drawdown {
  id: string;
  facilityId: string;
  amount: number;
  currency: string;
  customFields: Record<string, string | null>;
  baseFee: number;
  pricingAdjustment: number;
  finalFee: number;
  requiredApprovals: number;
  approvalsReceived: number;
  status: string;
  approvalPolicy: string;
  integrationRoute: string;
  configurationVersion: string;
}

export interface AuditEvent {
  id: string;
  eventType: string;
  drawdownId: string | null;
  actorId: string;
  details: string;
  createdAt: string;
}

export interface TenantConfiguration {
  tenantCode: string;
  version: string;
  active: boolean;
  currency: string;
  fields: Array<FieldDefinition & { validatorId: string }>;
  pricing: { strategyId: string; feeRate: number; adjustmentRate: number };
  approval: {
    policyId: string;
    policyName: string;
    defaultApprovals: number;
    rules: unknown[];
  };
  integration: { resolverId: string; route: string };
}

export interface ParityResult {
  legacy: EvaluationOutcome;
  modern: EvaluationOutcome;
  comparisons: { key: string; label: string; matches: boolean }[];
  parityAchieved: boolean;
}

