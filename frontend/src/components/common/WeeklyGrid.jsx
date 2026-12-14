import { useMemo, useCallback, useState } from 'react';
import {
  HiOutlineSearch,
  HiOutlineX,
  HiOutlineLocationMarker,
  HiOutlineUser,
  HiOutlinePencil,
} from 'react-icons/hi';
import { useLanguage } from '../../context/LanguageContext';
import { buildCourseColorMap, normalizeTimeRange, plainCourseName } from '../../utils/courseColors';
import './WeeklyGrid.css';

const DAY_NAMES = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];
const DEFAULT_DAYS = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday'];

const lower = (value) => String(value ?? '').toLocaleLowerCase('tr');

function entryMatches(entry, query) {
  if (!query) return true;
  return lower([
    entry.courseCode,
    entry.courseName,
    entry.instructorName,
    entry.roomCode,
    entry.studentGroupCode,
  ].join(' ')).includes(query);
}

/**
 * Haftalık ders/sınav ızgarası.
 * - Renkler derse göre (aynı ders her yerde aynı renk) — lejant üstte, tıklanınca o ders vurgulanır.
 * - Arama kutusu: ders/hoca/derslik/grup eşleşen kartları öne çıkarır, diğerlerini soluklaştırır.
 * - editable: kart sürükle-bırak ile taşınır; karta tıklama/Enter → onCellClick(entry).
 */
export default function WeeklyGrid({
  items,
  timeSlots,
  days,
  translateDay,
  onCellClick,
  onDrop,
  editable,
  showLegend = true,
  searchable = true,
  colorKeys,
}) {
  const { t } = useLanguage();
  const [dragOverKey, setDragOverKey] = useState(null);
  const [search, setSearch] = useState('');
  const query = lower(search.trim());

  // colorKeys: sistemdeki tüm ders kodları (varsa) → ders rengi tüm görünümlerde sabit kalır.
  const colorMap = useMemo(() => buildCourseColorMap(items, colorKeys), [items, colorKeys]);

  const uniqueTimeRanges = useMemo(() => {
    const ranges = new Map();
    if (timeSlots?.length) {
      [...timeSlots]
        .sort((a, b) => (a.startTime || '').localeCompare(b.startTime || ''))
        .forEach((ts) => {
          const label = `${ts.startTime?.slice(0, 5)} - ${ts.endTime?.slice(0, 5)}`;
          if (!ranges.has(label)) {
            ranges.set(label, { label, start: ts.startTime?.slice(0, 5), end: ts.endTime?.slice(0, 5) });
          }
        });
    }
    if (items?.length && ranges.size === 0) {
      // Backend timeRange "08:00-09:00" (boşluksuz) döner; hücre anahtarlarıyla eşleşsin diye normalize edilir.
      [...items]
        .sort((a, b) => (a.timeRange || '').localeCompare(b.timeRange || ''))
        .forEach((item) => {
          const label = normalizeTimeRange(item.timeRange);
          if (label && !ranges.has(label)) {
            const [start, end] = label.split(' - ');
            ranges.set(label, { label, start, end });
          }
        });
    }
    return [...ranges.values()];
  }, [timeSlots, items]);

  // gün + saat etiketi → timeSlotId (sürükle-bırak hedefi için)
  const dayTimeSlotMap = useMemo(() => {
    const map = {};
    (timeSlots || []).forEach((ts) => {
      const dayName = typeof ts.dayOfWeek === 'number' ? DAY_NAMES[ts.dayOfWeek] : ts.dayOfWeek;
      map[`${dayName}__${ts.startTime?.slice(0, 5)} - ${ts.endTime?.slice(0, 5)}`] = ts.id;
    });
    return map;
  }, [timeSlots]);

  const DAYS = days || DEFAULT_DAYS;

  const cellMap = useMemo(() => {
    const map = {};
    (items || []).forEach((item) => {
      const key = `${item.day}__${normalizeTimeRange(item.timeRange)}`;
      if (!map[key]) map[key] = [];
      map[key].push(item);
    });
    return map;
  }, [items]);

  const dayCounts = useMemo(() => {
    const counts = {};
    (items || []).forEach((item) => { counts[item.day] = (counts[item.day] || 0) + 1; });
    return counts;
  }, [items]);

  // Lejant: görünümdeki dersler (kod, ad, haftalık oturum sayısı), renk sırasıyla.
  const legend = useMemo(() => {
    const byCode = new Map();
    (items || []).forEach((item) => {
      if (!item.courseCode) return;
      const current = byCode.get(item.courseCode) || { code: item.courseCode, name: plainCourseName(item.courseName), count: 0 };
      current.count += 1;
      byCode.set(item.courseCode, current);
    });
    return [...byCode.values()].sort((a, b) => a.code.localeCompare(b.code, 'tr'));
  }, [items]);

  // Birden fazla grup içeren görünümlerde (genel, bölüm, hoca, derslik) kartta grup kodu gösterilir;
  // tek sınıfın programında gereksiz tekrar olacağından gizlenir.
  const showGroup = useMemo(
    () => new Set((items || []).map((i) => i.studentGroupCode).filter(Boolean)).size > 1,
    [items],
  );

  const matchCount = useMemo(
    () => (query ? (items || []).filter((item) => entryMatches(item, query)).length : 0),
    [items, query],
  );

  const handleDragStart = useCallback((e, entry) => {
    e.dataTransfer.setData('application/json', JSON.stringify({
      entryId: entry.entryId,
      courseCode: entry.courseCode,
      roomId: entry.roomId,
    }));
    e.dataTransfer.effectAllowed = 'move';
  }, []);

  const handleDragOver = useCallback((e, cellKey) => {
    e.preventDefault();
    e.dataTransfer.dropEffect = 'move';
    setDragOverKey(cellKey);
  }, []);

  const handleDragLeave = useCallback(() => setDragOverKey(null), []);

  const handleDrop = useCallback((e, day, slotLabel) => {
    e.preventDefault();
    setDragOverKey(null);
    if (!onDrop) return;
    try {
      const data = JSON.parse(e.dataTransfer.getData('application/json'));
      const timeSlotId = dayTimeSlotMap[`${day}__${slotLabel}`];
      if (timeSlotId && data.entryId) {
        onDrop({ entryId: data.entryId, newTimeSlotId: timeSlotId, newRoomId: data.roomId });
      }
    } catch {
      // bozuk sürükleme verisi → yok say
    }
  }, [onDrop, dayTimeSlotMap]);

  const openEntry = (entry) => {
    if (editable && onCellClick) onCellClick(entry);
  };

  if (!uniqueTimeRanges.length) {
    return null;
  }

  const hasItems = (items?.length || 0) > 0;

  return (
    <div className="weekly-grid-wrapper">
      {hasItems && (searchable || showLegend) && (
        <div className="weekly-grid__toolbar">
          {searchable && (
            <div className="weekly-grid__search">
              <HiOutlineSearch className="weekly-grid__search-icon" aria-hidden="true" />
              <input
                type="search"
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                placeholder={t('weeklyGrid.searchPlaceholder')}
                aria-label={t('weeklyGrid.searchPlaceholder')}
              />
              {search && (
                <button
                  type="button"
                  className="weekly-grid__search-clear"
                  onClick={() => setSearch('')}
                  aria-label={t('weeklyGrid.clear')}
                >
                  <HiOutlineX />
                </button>
              )}
            </div>
          )}
          {query && (
            <span className={`weekly-grid__match-count ${matchCount === 0 ? 'is-empty' : ''}`} role="status">
              {t('weeklyGrid.matches', { n: matchCount })}
            </span>
          )}
          {showLegend && legend.length > 0 && (
            <ul className="weekly-grid__legend" aria-label={t('weeklyGrid.legend')}>
              {legend.map((course) => {
                const active = lower(course.code) === query;
                return (
                  <li key={course.code}>
                    <button
                      type="button"
                      className={`weekly-grid__legend-item ${active ? 'is-active' : ''}`}
                      style={{ '--entry-color': colorMap.get(course.code) }}
                      onClick={() => setSearch(active ? '' : course.code)}
                      aria-pressed={active}
                      title={`${course.code} — ${course.name} · ${t('weeklyGrid.sessionsPerWeek', { n: course.count })}`}
                    >
                      <span className="weekly-grid__legend-swatch" aria-hidden="true" />
                      <span className="weekly-grid__legend-code">{course.code}</span>
                      <span className="weekly-grid__legend-name">{course.name}</span>
                    </button>
                  </li>
                );
              })}
            </ul>
          )}
        </div>
      )}

      <div className="weekly-grid-scroll">
        <table className="weekly-grid">
          <thead>
            <tr>
              <th className="weekly-grid__time-header" scope="col">
                <span className="sr-only">{t('pages.scheduleView.time')}</span>
              </th>
              {DAYS.map((day) => (
                <th key={day} className="weekly-grid__day-header" scope="col">
                  <span className="weekly-grid__day-name">{translateDay ? translateDay(day) : day}</span>
                  {hasItems && (
                    <span className="weekly-grid__day-count">
                      {t('weeklyGrid.dayCount', { n: dayCounts[day] || 0 })}
                    </span>
                  )}
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {uniqueTimeRanges.map((slot) => {
              const rowHasEntries = DAYS.some((day) => (cellMap[`${day}__${slot.label}`] || []).length > 0);
              return (
                <tr key={slot.label} className={rowHasEntries ? '' : 'weekly-grid__row--empty'}>
                  <th className="weekly-grid__time-cell" scope="row">
                    <span className="weekly-grid__time-start">{slot.start || slot.label}</span>
                    {slot.end && <span className="weekly-grid__time-end">{slot.end}</span>}
                  </th>
                  {DAYS.map((day) => {
                    const key = `${day}__${slot.label}`;
                    const entries = cellMap[key] || [];
                    const isDragOver = dragOverKey === key;
                    return (
                      <td
                        key={key}
                        className={[
                          'weekly-grid__cell',
                          entries.length ? 'weekly-grid__cell--filled' : '',
                          editable ? 'weekly-grid__cell--editable' : '',
                          isDragOver ? 'weekly-grid__cell--drag-over' : '',
                        ].join(' ')}
                        onDragOver={editable ? (e) => handleDragOver(e, key) : undefined}
                        onDragLeave={editable ? handleDragLeave : undefined}
                        onDrop={editable ? (e) => handleDrop(e, day, slot.label) : undefined}
                      >
                        {entries.map((entry, idx) => {
                          const hit = query && entryMatches(entry, query);
                          const dim = query && !hit;
                          const interactive = editable && Boolean(onCellClick);
                          return (
                            <div
                              key={entry.entryId ?? idx}
                              className={[
                                'weekly-grid__entry',
                                hit ? 'weekly-grid__entry--hit' : '',
                                dim ? 'weekly-grid__entry--dim' : '',
                                interactive ? 'weekly-grid__entry--interactive' : '',
                              ].join(' ')}
                              style={{ '--entry-color': colorMap.get(entry.courseCode) }}
                              title={[
                                `${entry.courseCode} — ${entry.courseName}`,
                                entry.instructorName,
                                entry.studentGroupCode,
                                entry.roomCode,
                              ].filter(Boolean).join('\n')}
                              draggable={editable}
                              onDragStart={editable ? (e) => handleDragStart(e, entry) : undefined}
                              onClick={interactive ? () => openEntry(entry) : undefined}
                              onKeyDown={interactive ? (e) => {
                                if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); openEntry(entry); }
                              } : undefined}
                              role={interactive ? 'button' : undefined}
                              tabIndex={interactive ? 0 : undefined}
                            >
                              <div className="weekly-grid__entry-head">
                                <span className="weekly-grid__entry-code">{entry.courseCode}</span>
                                {showGroup && entry.studentGroupCode && (
                                  <span className="weekly-grid__entry-group">{entry.studentGroupCode}</span>
                                )}
                                {entry.isManualEdit && (
                                  <HiOutlinePencil className="weekly-grid__entry-manual" title={t('weeklyGrid.manualEdit')} aria-label={t('weeklyGrid.manualEdit')} />
                                )}
                              </div>
                              {entry.courseName && (
                                <span className="weekly-grid__entry-name">{entry.courseName}</span>
                              )}
                              {entry.roomCode && (
                                <span className="weekly-grid__entry-meta">
                                  <HiOutlineLocationMarker aria-hidden="true" />
                                  <span>{entry.roomCode}</span>
                                </span>
                              )}
                              {entry.instructorName && (
                                <span className="weekly-grid__entry-meta">
                                  <HiOutlineUser aria-hidden="true" />
                                  <span>{entry.instructorName}</span>
                                </span>
                              )}
                            </div>
                          );
                        })}
                      </td>
                    );
                  })}
                </tr>
              );
            })}
          </tbody>
        </table>
      </div>
    </div>
  );
}
