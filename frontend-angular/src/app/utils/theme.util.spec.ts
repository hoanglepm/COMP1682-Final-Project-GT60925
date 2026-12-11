import { calculate_score, should_fail_gate, get_severity_config, GATE_THRESHOLD } from './theme.util';

describe('theme utils', () => {
  describe('calculate_score', () => {
    it('sums weights correctly', () => {
      expect(calculate_score([{ severity: 'critical' }, { severity: 'high' }, { severity: 'low' }])).toBe(16); // 10+5+1
    });
    it('returns 0 for empty array', () => { expect(calculate_score([])).toBe(0); });
  });

  describe('should_fail_gate', () => {
    it('fails if any critical finding', () => {
      expect(should_fail_gate([{ severity: 'critical' }])).toBeTrue();
    });
    it('fails if score >= threshold', () => {
      const findings = Array(3).fill({ severity: 'high' }); // 15 pts
      expect(should_fail_gate(findings)).toBeTrue();
    });
    it('passes if no critical and score < threshold', () => {
      expect(should_fail_gate([{ severity: 'low' }])).toBeFalse();
    });
    it('gate threshold is 15', () => { expect(GATE_THRESHOLD).toBe(15); });
  });

  describe('get_severity_config', () => {
    it('returns correct weight for critical', () => { expect(get_severity_config('critical').weight).toBe(10); });
    it('returns correct weight for high', () => { expect(get_severity_config('high').weight).toBe(5); });
    it('is case insensitive', () => { expect(get_severity_config('MEDIUM').weight).toBe(2); });
    it('falls back to low for unknown', () => { expect(get_severity_config('unknown').weight).toBe(1); });
  });
});
