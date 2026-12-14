import { useMemo, useCallback } from 'react';
import './AvailabilityGrid.css';
import { useLanguage } from '../../context/LanguageContext';

const STATUS_ORDER = ['Available', 'Unavailable', 'Preferred'];
const STATUS_CLASSES = {
  Available: 'availability-grid__cell--available',
  Unavailable: 'availability-grid__cell--unavailable',
  Preferred: 'availability-grid__cell--preferred',
};

// Backend enum'u numeric (0,1,2) döndürür; string'e çevir.
const normalizeStatus = (s) => {
  if (typeof s === 'string') return s;
  if (typeof s === 'number') return STATUS_ORDER[s] || 'Available';
  return 'Available';
};

export default function AvailabilityGrid({ timeSlots, availability, semesterId, onChange, translateDay, translateStatus, readOnly }) {
  const { t } = useLanguage();
  const DAYS = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday'];
  const DAY_MAP = { Monday: 1, Tuesday: 2, Wednesday: 3, Thursday: 4, Friday: 5 };

  const slotsByDay = useMemo(() => {
    const map = {};
    DAYS.forEach((d) => { map[d] = []; });
    (timeSlots || []).forEach((ts) => {
      const dayName = typeof ts.dayOfWeek === 'number'
        ? ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'][ts.dayOfWeek]
        : ts.dayOfWeek;
      if (map[dayName]) {
        map[dayName].push(ts);
      }
    });
    Object.keys(map).forEach((d) => {
      map[d].sort((a, b) => (a.startTime || '').localeCompare(b.startTime || ''));
    });
    return map;
  }, [timeSlots]);

  // Unique time ranges (row headers)
  const uniqueTimeRanges = useMemo(() => {
    const ranges = new Map();
    (timeSlots || [])
      .sort((a, b) => (a.startTime || '').localeCompare(b.startTime || ''))
      .forEach((ts) => {
        const key = `${ts.startTime?.slice(0, 5)}-${ts.endTime?.slice(0, 5)}`;
        if (!ranges.has(key)) {
          ranges.set(key, { label: `${ts.startTime?.slice(0, 5)} - ${ts.endTime?.slice(0, 5)}`, startTime: ts.startTime });
        }
      });
    return [...ranges.values()];
  }, [timeSlots]);

  // Build lookup: "dayOfWeek:startTime" -> timeSlotId
  const slotIdMap = useMemo(() => {
    const map = {};
    (timeSlots || []).forEach((ts) => {
      const dayName = typeof ts.dayOfWeek === 'number'
        ? ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'][ts.dayOfWeek]
        : ts.dayOfWeek;
      const timeKey = `${ts.startTime?.slice(0, 5)}-${ts.endTime?.slice(0, 5)}`;
      map[`${dayName}:${timeKey}`] = ts.id;
    });
    return map;
  }, [timeSlots]);

  // Build status map: timeSlotId -> status (normalized to string)
  const statusMap = useMemo(() => {
    const map = {};
    (availability || []).forEach((item) => {
      if (String(item.semesterId) === String(semesterId)) {
        map[item.timeSlotId] = normalizeStatus(item.status);
      }
    });
    return map;
  }, [availability, semesterId]);

  const handleCellClick = useCallback((day, timeLabel) => {
    if (readOnly || !onChange) return;
    const key = `${day}:${timeLabel}`;
    const slotId = slotIdMap[key];
    if (!slotId) return;

    const currentStatus = statusMap[slotId] || 'Available';
    const nextIndex = (STATUS_ORDER.indexOf(currentStatus) + 1) % STATUS_ORDER.length;
    const nextStatus = STATUS_ORDER[nextIndex];

    // Update availability array
    const filtered = availability.filter(
      (item) => !(String(item.semesterId) === String(semesterId) && item.timeSlotId === slotId)
    );

    if (nextStatus !== 'Available') {
      filtered.push({ timeSlotId: slotId, semesterId: Number(semesterId), status: nextStatus });
    }

    onChange(filtered);
  }, [readOnly, onChange, slotIdMap, statusMap, availability, semesterId]);

  if (!uniqueTimeRanges.length || !semesterId) {
    return null;
  }

  return (
    <div className="availability-grid-wrapper">
      <div className="availability-grid-legend">
        {STATUS_ORDER.map((status) => (
          <span key={status} className={`availability-grid-legend__item ${STATUS_CLASSES[status]}`}>
            {translateStatus ? translateStatus(status) : status}
          </span>
        ))}
        <span className="availability-grid-legend__hint">
          {readOnly ? '' : (t('availabilityGrid.clickToChange') || '(Tıklayarak değiştir)')}
        </span>
      </div>
      <div className="availability-grid-scroll">
        <table className="availability-grid">
          <thead>
            <tr>
              <th className="availability-grid__corner"></th>
              {DAYS.map((day) => (
                <th key={day} className="availability-grid__day-header">
                  {translateDay ? translateDay(day) : day}
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {uniqueTimeRanges.map((slot) => (
              <tr key={slot.label}>
                <td className="availability-grid__time-cell">{slot.label}</td>
                {DAYS.map((day) => {
                  const timeKey = slot.label.replace(' - ', '-');
                  const slotId = slotIdMap[`${day}:${timeKey}`];
                  const status = slotId ? (statusMap[slotId] || 'Available') : null;
                  const className = status ? STATUS_CLASSES[status] : '';

                  return (
                    <td
                      key={`${day}-${slot.label}`}
                      className={`availability-grid__cell ${className} ${!readOnly ? 'availability-grid__cell--interactive' : ''}`}
                      onClick={() => handleCellClick(day, timeKey)}
                      title={status ? `${translateDay?.(day) || day} ${slot.label}: ${translateStatus?.(status) || status}` : ''}
                    >
                      {status === 'Unavailable' && <span className="availability-grid__icon">&#10005;</span>}
                      {status === 'Preferred' && <span className="availability-grid__icon">&#9733;</span>}
                    </td>
                  );
                })}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}
