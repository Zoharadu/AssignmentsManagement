import { getIsraelDateOnly } from './israel-business-date';

describe('getIsraelDateOnly', () => {
  it('uses the Israel winter day boundary', () => {
    expect(getIsraelDateOnly(new Date('2026-12-14T21:59:00Z'))).toBe('2026-12-14');
    expect(getIsraelDateOnly(new Date('2026-12-14T22:00:00Z'))).toBe('2026-12-15');
  });

  it('uses the Israel daylight-saving day boundary', () => {
    expect(getIsraelDateOnly(new Date('2026-07-01T20:59:00Z'))).toBe('2026-07-01');
    expect(getIsraelDateOnly(new Date('2026-07-01T21:00:00Z'))).toBe('2026-07-02');
  });
});
