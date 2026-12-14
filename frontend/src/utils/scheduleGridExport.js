import { downloadBlob } from './download';
import { buildCourseColorMap, normalizeTimeRange, plainCourseName } from './courseColors';

// Ekrandaki haftalık ızgaranın (WeeklyGrid) birebir aynısını, kendi kendine yeten
// (stil gömülü) yazdırılabilir bir HTML belgesi olarak üretip indirir.
// WeeklyGrid.jsx ile AYNI eşleme ve renk mantığı kullanılır (utils/courseColors),
// böylece indirilen tablo arayüzde görünenle aynı olur.

const DEFAULT_DAYS = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday'];

function esc(value) {
  return String(value ?? '')
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;');
}

// WeeklyGrid ile aynı: timeSlots'tan benzersiz saat aralıkları; yoksa item.timeRange'den fallback.
function buildTimeRanges(timeSlots, items) {
  const ranges = new Map();
  if (timeSlots?.length) {
    [...timeSlots]
      .sort((a, b) => (a.startTime || '').localeCompare(b.startTime || ''))
      .forEach((ts) => {
        const label = `${ts.startTime?.slice(0, 5)} - ${ts.endTime?.slice(0, 5)}`;
        if (!ranges.has(label)) ranges.set(label, label);
      });
  }
  if (items?.length && ranges.size === 0) {
    const seen = new Set();
    [...items]
      .sort((a, b) => (a.timeRange || '').localeCompare(b.timeRange || ''))
      .forEach((item) => {
        if (!seen.has(item.timeRange)) {
          seen.add(item.timeRange);
          const label = item.timeRange?.replace(/(\d{2}:\d{2})-(\d{2}:\d{2})/, '$1 - $2') || item.timeRange;
          ranges.set(label, label);
        }
      });
  }
  return [...ranges.values()];
}

// Çizelgeyi HTML belgesine dönüştürür (string). downloadScheduleGrid içinden çağrılır,
// testler ve önizleme için ayrıca dışa aktarılır.
export function buildScheduleGridHtml({ title = 'Çizelge', subtitle = '', items = [], timeSlots = [], days, translateDay, colorKeys } = {}) {
  const DAYS = days || DEFAULT_DAYS;
  const labelOf = (day) => (translateDay ? translateDay(day) : day);
  const timeRanges = buildTimeRanges(timeSlots, items);

  // day + saat etiketi → o hücredeki kayıtlar (WeeklyGrid cellMap ile aynı normalizasyon).
  const cellMap = {};
  (items || []).forEach((item) => {
    const key = `${item.day}__${normalizeTimeRange(item.timeRange)}`;
    if (!cellMap[key]) cellMap[key] = [];
    cellMap[key].push(item);
  });

  const colorMap = buildCourseColorMap(items, colorKeys);
  // Tek sınıfın programında grup kodu her kartta tekrar etmesin (WeeklyGrid ile aynı kural).
  const showGroup = new Set((items || []).map((i) => i.studentGroupCode).filter(Boolean)).size > 1;

  const legend = [...new Map((items || [])
    .filter((i) => i.courseCode)
    .map((i) => [i.courseCode, plainCourseName(i.courseName)])).entries()]
    .sort((a, b) => a[0].localeCompare(b[0], 'tr'))
    .map(([code, name]) => (
      `<span class="legend-item"><i style="background:${colorMap.get(code)}"></i><b>${esc(code)}</b> ${esc(name)}</span>`
    )).join('');

  const headRow = `<tr><th class="time-col"></th>${DAYS.map((d) => `<th>${esc(labelOf(d))}</th>`).join('')}</tr>`;

  const bodyRows = timeRanges.map((slotLabel) => {
    const [start, end] = String(slotLabel).split(' - ');
    const cells = DAYS.map((day) => {
      const entries = cellMap[`${day}__${slotLabel}`] || [];
      const inner = entries.map((e) => {
        const color = colorMap.get(e.courseCode) || '#0d9488';
        const tip = `${e.courseCode || ''} - ${e.courseName || ''}\n${e.instructorName || ''}\n${e.studentGroupCode || ''}\n${e.roomCode || ''}`;
        return (
          `<div class="entry" style="--c:${color}" title="${esc(tip)}">` +
          `<span class="code">${esc(e.courseCode)}${showGroup && e.studentGroupCode ? `<em>${esc(e.studentGroupCode)}</em>` : ''}</span>` +
          (e.courseName ? `<span class="name">${esc(e.courseName)}</span>` : '') +
          (e.roomCode ? `<span class="detail">⌖ ${esc(e.roomCode)}</span>` : '') +
          (e.instructorName ? `<span class="detail">${esc(e.instructorName)}</span>` : '') +
          `</div>`
        );
      }).join('');
      return `<td class="${entries.length ? 'filled' : ''}">${inner}</td>`;
    }).join('');
    return `<tr><td class="time-cell"><b>${esc(start)}</b>${end ? `<small>${esc(end)}</small>` : ''}</td>${cells}</tr>`;
  }).join('');

  const emptyNote = timeRanges.length === 0
    ? '<p class="empty">Bu çizelge için görüntülenecek kayıt bulunamadı.</p>'
    : '';

  return `<!DOCTYPE html>
<html lang="tr">
<head>
<meta charset="utf-8" />
<meta name="viewport" content="width=device-width, initial-scale=1" />
<title>${esc(title)}</title>
<style>
  * { box-sizing: border-box; }
  body { font-family: Inter, -apple-system, "Segoe UI", Roboto, Arial, sans-serif; color: #0f1f33; margin: 0; padding: 24px; background: #f5f7fa; }
  .toolbar { display: flex; justify-content: space-between; align-items: center; gap: 12px; margin-bottom: 12px; padding-bottom: 12px; border-bottom: 3px solid #0d9488; }
  h1 { font-size: 20px; margin: 0; color: #0f2a44; }
  .subtitle { color: #64748b; font-size: 13px; margin-top: 2px; }
  button.print { border: 1px solid #0b7a70; background: #0b7a70; color: #fff; border-radius: 8px; padding: 8px 14px; font-size: 14px; cursor: pointer; }
  .legend { display: flex; flex-wrap: wrap; gap: 6px 14px; margin: 0 0 12px; font-size: 11px; color: #475569; }
  .legend-item { display: inline-flex; align-items: center; gap: 5px; }
  .legend-item i { width: 10px; height: 10px; border-radius: 3px; display: inline-block; }
  .legend-item b { color: #0f1f33; }
  table { border-collapse: separate; border-spacing: 0; width: 100%; background: #fff; border: 1px solid #e3e8ef; border-radius: 12px; overflow: hidden; table-layout: fixed; }
  th, td { border-bottom: 1px solid #e3e8ef; border-left: 1px solid #e3e8ef; vertical-align: top; }
  th:first-child, td:first-child { border-left: none; }
  tbody tr:last-child td { border-bottom: none; }
  th { background: #0f2a44; color: #fff; padding: 9px 8px; font-size: 13px; text-align: center; letter-spacing: .02em; }
  .time-col { width: 70px; }
  td.time-cell { width: 70px; background: #f8fafc; text-align: right; padding: 6px 8px; white-space: nowrap; }
  td.time-cell b { display: block; font-size: 12px; color: #0f1f33; }
  td.time-cell small { display: block; font-size: 10px; color: #94a3b8; }
  td { padding: 4px; height: 60px; }
  .entry { --c: #0d9488; position: relative; border-radius: 6px; padding: 4px 6px 4px 9px; margin-bottom: 3px; font-size: 10.5px; line-height: 1.3; overflow: hidden;
           background: color-mix(in srgb, var(--c) 10%, #fff); border: 1px solid color-mix(in srgb, var(--c) 25%, transparent); }
  .entry::before { content: ''; position: absolute; left: 0; top: 0; bottom: 0; width: 4px; background: var(--c); }
  .entry .code { display: flex; justify-content: space-between; gap: 4px; font-weight: 800; font-size: 11.5px; color: color-mix(in srgb, var(--c) 72%, #0f1f33); }
  .entry .code em { font-style: normal; font-weight: 600; font-size: 9.5px; color: #0f1f33; background: color-mix(in srgb, var(--c) 18%, transparent); padding: 0 5px; border-radius: 99px; }
  .entry .name { display: block; font-weight: 500; color: #0f1f33; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
  .entry .detail { display: block; color: #475569; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
  .empty { color: #64748b; text-align: center; padding: 24px; }
  @media print {
    body { padding: 0; background: #fff; }
    .toolbar button { display: none; }
    @page { size: A4 landscape; margin: 10mm; }
    th, .entry, .entry::before, .legend-item i { -webkit-print-color-adjust: exact; print-color-adjust: exact; }
  }
</style>
</head>
<body>
  <div class="toolbar">
    <div>
      <h1>${esc(title)}</h1>
      ${subtitle ? `<div class="subtitle">${esc(subtitle)}</div>` : ''}
    </div>
    <button class="print" onclick="window.print()">Yazdır / PDF</button>
  </div>
  ${emptyNote}
  ${legend ? `<div class="legend">${legend}</div>` : ''}
  <table>
    <thead>${headRow}</thead>
    <tbody>${bodyRows}</tbody>
  </table>
</body>
</html>`;
}

// HTML belgesini üretip .html dosyası olarak indirir.
export function downloadScheduleGrid(options = {}) {
  const html = buildScheduleGridHtml(options);
  const fileName = options.fileName || 'cizelge.html';
  const blob = new Blob([html], { type: 'text/html;charset=utf-8' });
  downloadBlob(blob, fileName);
}

export default downloadScheduleGrid;
