import { describe, it, expect } from 'vitest';
import {
  deliveryPinSchema,
  strongPasswordSchema,
  phoneSchema,
  registerSchema,
  validateOrMessage
} from '../shared/validation/schemas';

describe('Zod validation schemas (CodeLab IN4529 & DT18)', () => {
  it('validates 6-digit delivery confirmation PIN (QT03)', () => {
    expect(validateOrMessage(deliveryPinSchema, '193847').ok).toBe(true);
    expect(validateOrMessage(deliveryPinSchema, '000000').ok).toBe(true);
    expect(validateOrMessage(deliveryPinSchema, '12345').ok).toBe(false);
    expect(validateOrMessage(deliveryPinSchema, '12345a').ok).toBe(false);
  });

  it('enforces strong password policy (min 8 chars, uppercase, digit)', () => {
    expect(validateOrMessage(strongPasswordSchema, 'FoodCL#123').ok).toBe(true);
    expect(validateOrMessage(strongPasswordSchema, 'short1A').ok).toBe(false);
    expect(validateOrMessage(strongPasswordSchema, 'nouppercase1').ok).toBe(false);
    expect(validateOrMessage(strongPasswordSchema, 'NoDigitsHere').ok).toBe(false);
  });

  it('validates Vietnamese phone format and driver plate requirement', () => {
    expect(validateOrMessage(phoneSchema, '0901000001').ok).toBe(true);
    expect(validateOrMessage(phoneSchema, '123').ok).toBe(false);

    const missingPlate = validateOrMessage(registerSchema, {
      phone: '0909123456',
      password: 'Password1',
      fullName: 'Shipper Moi',
      role: 'Driver',
      plateNumber: ''
    });
    expect(missingPlate.ok).toBe(false);
    expect(missingPlate.error).toContain('biển số');
  });
});
