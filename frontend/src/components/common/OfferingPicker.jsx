import { useEffect, useMemo, useRef, useState } from 'react';
import { useLanguage } from '../../context/LanguageContext';
import offeringsApi from '../../api/offeringsApi';
import './OfferingPicker.css';

/**
 * Shared course (offering) selection component.
 *
 * Props (contract — pages rely on this exactly):
 *   termId   : number | ''                 selected term; offerings are filtered by it
 *   value    : number[]                     selected offering ids (controlled)
 *   onChange : (ids: number[]) => void      called with the new selected id list
 *
 * Behaviour:
 *   - Loads offerings on mount and whenever termId changes (offeringsApi.getAll()).
 *   - Filters by termId (offering.semesterId === termId — see note below).
 *   - Empty termId -> "select term first" message.
 *   - Groups offerings by studentGroupCode (empty -> "ungrouped").
 *   - Search box + global select-all / clear + per-group select-all (indeterminate).
 *   - Fully controlled: keeps no selection state of its own, reports via onChange.
 *
 * NOTE on term field: OfferingDto exposes `semesterId` (there is no `termId` on the
 * offering payload). The schedule/exam solver's "termId" maps to this `semesterId`.
 * If your API later renames this, update GROUP_TERM_FIELD below.
 */
const TERM_FIELD = 'semesterId';
const GROUP_FIELD = 'studentGroupCode';

export default function OfferingPicker({ termId, value, onChange, departmentId }) {
  const { t } = useLanguage();
  const [offerings, setOfferings] = useState([]);
  const [loading, setLoading] = useState(false);
  const [search, setSearch] = useState('');
  const [groupFilter, setGroupFilter] = useState('');
  const [selectedOnly, setSelectedOnly] = useState(false);

  const selected = Array.isArray(value) ? value : [];
  const selectedSet = useMemo(() => new Set(selected), [selected]);

  // Reset the section filter when the term changes (offerings differ per term).
  useEffect(() => {
    setGroupFilter('');
    setSelectedOnly(false);
    setSearch('');
  }, [termId]);

  useEffect(() => {
    let cancelled = false;
    if (termId === '' || termId == null) {
      setOfferings([]);
      return undefined;
    }
    setLoading(true);
    offeringsApi
      .getAll()
      .then((res) => {
        if (cancelled) return;
        const data = Array.isArray(res?.data) ? res.data : [];
        const tid = Number(termId);
        setOfferings(data.filter((o) => Number(o[TERM_FIELD]) === tid));
      })
      .catch(() => {
        if (!cancelled) setOfferings([]);
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });
    return () => {
      cancelled = true;
    };
  }, [termId]);

  // Distinct student-group (section) codes — used for the quick "filter by section" dropdown.
  const groupOptions = useMemo(() => {
    const set = new Set();
    offerings.forEach((o) => { if (o[GROUP_FIELD]) set.add(o[GROUP_FIELD]); });
    return Array.from(set).sort((a, b) =>
      String(a).localeCompare(String(b), undefined, { numeric: true }));
  }, [offerings]);

  // Search + section filter (NOT the "selected only" toggle). This is the set
  // "Select all" acts on, so it stays meaningful even while "selected only" is on.
  const searchGroupFiltered = useMemo(() => {
    const q = search.trim().toLowerCase();
    return offerings.filter((o) => {
      // Bölüm seçiliyse yalnızca o bölümün dersleri (OfferingDto.courseDepartmentId).
      if (departmentId && Number(o.courseDepartmentId) !== Number(departmentId)) return false;
      if (groupFilter && (o[GROUP_FIELD] || '') !== groupFilter) return false;
      if (!q) return true;
      const haystack = [o.courseCode, o.courseName, o[GROUP_FIELD], o.instructorName]
        .filter(Boolean)
        .join(' ')
        .toLowerCase();
      return haystack.includes(q);
    });
  }, [offerings, search, groupFilter, departmentId]);

  // Display list additionally honors the "selected only" toggle.
  const filtered = useMemo(
    () => (selectedOnly ? searchGroupFiltered.filter((o) => selectedSet.has(o.id)) : searchGroupFiltered),
    [searchGroupFiltered, selectedOnly, selectedSet],
  );

  // Group filtered offerings by student group.
  const groups = useMemo(() => {
    const map = new Map();
    filtered.forEach((o) => {
      const key = o[GROUP_FIELD] || t('offeringPicker.ungrouped');
      if (!map.has(key)) map.set(key, []);
      map.get(key).push(o);
    });
    return Array.from(map.entries()).map(([name, items]) => ({ name, items }));
  }, [filtered, t]);

  const emit = (ids) => {
    if (onChange) onChange(ids);
  };

  const toggleOne = (id) => {
    if (selectedSet.has(id)) {
      emit(selected.filter((x) => x !== id));
    } else {
      emit([...selected, id]);
    }
  };

  const selectAllVisible = () => {
    const ids = new Set(selected);
    searchGroupFiltered.forEach((o) => ids.add(o.id));
    emit(Array.from(ids));
  };

  const clearAll = () => emit([]);

  const setGroupSelected = (items, on) => {
    const ids = new Set(selected);
    if (on) items.forEach((o) => ids.add(o.id));
    else items.forEach((o) => ids.delete(o.id));
    emit(Array.from(ids));
  };

  if (termId === '' || termId == null) {
    return (
      <div className="offering-picker">
        <p className="form-hint">{t('offeringPicker.selectTermFirst')}</p>
      </div>
    );
  }

  return (
    <div className="offering-picker">
      <div className="offering-picker-header">
        <span className="form-label">{t('offeringPicker.title')}</span>
        <span className="offering-picker-count">
          {t('offeringPicker.selectedCount', { count: selected.length, total: offerings.length })}
        </span>
      </div>

      <div className="offering-picker-toolbar">
        <input
          type="text"
          className="form-input"
          placeholder={t('offeringPicker.search')}
          value={search}
          onChange={(e) => setSearch(e.target.value)}
        />
        <button type="button" className="btn btn-sm btn-secondary" onClick={selectAllVisible}>
          {t('offeringPicker.selectAll')}
        </button>
        <button type="button" className="btn btn-sm btn-secondary" onClick={clearAll}>
          {t('offeringPicker.clearAll')}
        </button>
      </div>

      <div className="offering-picker-filters">
        <select
          className="form-select"
          value={groupFilter}
          onChange={(e) => setGroupFilter(e.target.value)}
          aria-label={t('offeringPicker.filterByGroup')}
        >
          <option value="">{t('offeringPicker.allGroups')}</option>
          {groupOptions.map((code) => (
            <option key={code} value={code}>{code}</option>
          ))}
        </select>
        <label className="offering-picker-selected-only">
          <input
            type="checkbox"
            checked={selectedOnly}
            onChange={(e) => setSelectedOnly(e.target.checked)}
          />
          {t('offeringPicker.showSelectedOnly')}
        </label>
      </div>

      {loading ? (
        <p className="form-hint">{t('common.loading')}</p>
      ) : groups.length === 0 ? (
        <p className="form-hint">{t('offeringPicker.noOfferings')}</p>
      ) : (
        <div className="offering-picker-groups">
          {groups.map((g) => (
            <OfferingGroup
              key={g.name}
              group={g}
              selectedSet={selectedSet}
              onToggleOne={toggleOne}
              onSetGroup={setGroupSelected}
            />
          ))}
        </div>
      )}
    </div>
  );
}

function OfferingGroup({ group, selectedSet, onToggleOne, onSetGroup }) {
  const headRef = useRef(null);
  const selectedCount = group.items.filter((o) => selectedSet.has(o.id)).length;
  const allSelected = selectedCount === group.items.length && group.items.length > 0;
  const someSelected = selectedCount > 0 && !allSelected;

  useEffect(() => {
    if (headRef.current) headRef.current.indeterminate = someSelected;
  }, [someSelected]);

  return (
    <div className="offering-picker-group">
      <label className="checkbox offering-picker-group-head">
        <input
          ref={headRef}
          type="checkbox"
          checked={allSelected}
          onChange={(e) => onSetGroup(group.items, e.target.checked)}
        />
        <span>{group.name}</span>
      </label>
      <div className="offering-picker-items">
        {group.items.map((o) => (
          <label key={o.id} className="checkbox offering-picker-item">
            <input
              type="checkbox"
              checked={selectedSet.has(o.id)}
              onChange={() => onToggleOne(o.id)}
            />
            <span>
              {o.courseCode} - {o.courseName}
              {o.instructorName ? ` · ${o.instructorName}` : ''}
            </span>
          </label>
        ))}
      </div>
    </div>
  );
}
