import { PlanDto, SubscriptionChargeDto, SubscriptionDto } from '../../api/models';

/** Synthetic subscription data for the unit tests (S-06). */

export function planOf(overrides: Partial<PlanDto> = {}): PlanDto {
  return {
    id: 'p1',
    code: 'standart',
    name: 'Standart',
    description: null,
    billingPeriod: 'Monthly',
    basePrice: { amount: '1000.00', currency: 'TRY' },
    tiers: [
      { upToStudents: 50, price: { amount: '0.00', currency: 'TRY' } },
      { upToStudents: null, price: { amount: '500.00', currency: 'TRY' } },
    ],
    limits: { students: 200, coaches: null, groups: 20, storageMb: null },
    features: ['reports'],
    trialDays: 14,
    isDefault: false,
    status: 'Active',
    ...overrides,
  };
}

export function chargeOf(overrides: Partial<SubscriptionChargeDto> = {}): SubscriptionChargeDto {
  return {
    id: 'c1',
    periodStart: '2026-11-01',
    periodEnd: '2026-11-30',
    dueOn: '2026-11-01',
    planName: 'Standart',
    activeStudents: 42,
    tierUpToStudents: 50,
    amount: { amount: '1000.00', currency: 'TRY' },
    paid: { amount: '0.00', currency: 'TRY' },
    balance: { amount: '1000.00', currency: 'TRY' },
    isOverdue: false,
    isPaid: false,
    payments: [],
    voidReason: null,
    voidedAt: null,
    ...overrides,
  };
}

export function subscriptionOf(overrides: Partial<SubscriptionDto> = {}): SubscriptionDto {
  return {
    id: 'sub1',
    schoolId: 's1',
    planId: 'p1',
    planCode: 'standart',
    planName: 'Standart',
    billingPeriod: 'Monthly',
    status: 'Active',
    phase: 'Active',
    today: '2026-11-30',
    trialEndsOn: null,
    periodStart: '2026-11-01',
    periodEnd: '2026-11-30',
    autoRenew: true,
    cancelledOn: null,
    suspendedAt: null,
    suspensionReason: null,
    customPrice: null,
    customLimits: null,
    limits: { students: 200, coaches: null, groups: 20, storageMb: null },
    access: { access: 'Full', reason: 'None', since: null, readOnlyFrom: null },
    openBalance: { amount: '1000.00', currency: 'TRY' },
    nextPeriodPrice: { amount: '1000.00', currency: 'TRY' },
    activeStudents: 42,
    usage: [
      { kind: 'Students', used: 42, limit: 200, level: 'Ok' },
      { kind: 'Coaches', used: 3, limit: null, level: 'Ok' },
      { kind: 'Groups', used: 18, limit: 20, level: 'Near' },
      { kind: 'Storage', used: 5, limit: null, level: 'Ok' },
    ],
    charges: [chargeOf()],
    ...overrides,
  };
}
