import { addDays, fromIsoDate, mondayOf, toIsoDate } from './dates';

describe('dates', () => {
  it('finds the Monday of a mid-week date', () => {
    expect(mondayOf(new Date(2026, 11, 31))).toBe('2026-12-28'); // Thursday 31 Dec
  });

  it('keeps a Monday as its own week start', () => {
    expect(mondayOf(new Date(2026, 11, 28))).toBe('2026-12-28');
  });

  it('treats Sunday as the last day of the week, not the first', () => {
    expect(mondayOf(new Date(2027, 0, 3))).toBe('2026-12-28'); // Sunday 3 Jan
  });

  it('adds days across a month and year boundary', () => {
    expect(addDays('2026-12-28', 7)).toBe('2027-01-04');
  });

  it('round-trips a date without shifting it by timezone', () => {
    expect(toIsoDate(fromIsoDate('2027-03-31'))).toBe('2027-03-31');
  });
});