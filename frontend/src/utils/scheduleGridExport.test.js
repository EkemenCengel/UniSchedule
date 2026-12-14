import { describe, expect, it } from 'vitest';
import { buildCourseColorMap, COURSE_PALETTE } from './courseColors';
import { buildScheduleGridHtml } from './scheduleGridExport';

const item = (overrides) => ({
  day: 'Monday',
  timeRange: '08:00-09:00',
  courseCode: 'CENG301',
  courseName: 'Algorithms',
  instructorName: 'Dr. Ayse Yilmaz',
  studentGroupCode: 'CENG3A',
  roomCode: '306',
  ...overrides,
});

describe('buildCourseColorMap', () => {
  it('gives every course in a class a distinct colour', () => {
    const items = ['CENG301', 'CENG303', 'CENG305', 'MATH201'].map((code) => item({ courseCode: code }));
    const colors = [...buildCourseColorMap(items).values()];
    expect(new Set(colors).size).toBe(4);
    colors.forEach((c) => expect(COURSE_PALETTE).toContain(c));
  });

  it('keeps a course on the same colour across views when the full course list is given', () => {
    const all = ['ARCH101', 'CENG301', 'CENG303', 'EE201'];
    const classView = buildCourseColorMap([item({ courseCode: 'CENG301' })], all);
    const generalView = buildCourseColorMap(all.map((code) => item({ courseCode: code })), all);
    expect(classView.get('CENG301')).toBe(generalView.get('CENG301'));
  });
});

describe('buildScheduleGridHtml', () => {
  it('renders detailed cards and a course legend', () => {
    const html = buildScheduleGridHtml({ title: 'CENG · 3. Sınıf', items: [item()] });
    expect(html).toContain('Algorithms');
    expect(html).toContain('Dr. Ayse Yilmaz'); // tam ad (eskiden yalnız soyad)
    expect(html).toContain('class="legend"');
    // Tek grubun programında grup rozeti tekrar edilmez.
    expect(html).not.toContain('<em>CENG3A</em>');
  });

  it('shows the group badge when the view mixes several groups', () => {
    const html = buildScheduleGridHtml({
      items: [item(), item({ courseCode: 'EE201', studentGroupCode: 'EE2A', day: 'Tuesday' })],
    });
    expect(html).toContain('<em>CENG3A</em>');
    expect(html).toContain('<em>EE2A</em>');
  });
});
