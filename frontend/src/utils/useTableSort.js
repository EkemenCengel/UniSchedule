import { useMemo, useState } from 'react';

// Stable default so the memo below doesn't recompute every render when no
// custom accessors are passed (a fresh {} default would change identity each call).
const EMPTY_ACCESSORS = {};

/**
 * Client-side sorting helper for DataTable.
 *
 * DataTable is a controlled component: it renders sort indicators and calls
 * onSort(key, dir) but does NOT sort the data itself. Several pages declared
 * `sortable: true` columns yet never wired onSort, so clicking a header did
 * nothing. This hook closes that gap.
 *
 * Usage:
 *   const { sorted, sortBy, sortDir, onSort } = useTableSort(rows, 'examDate', 'asc');
 *   <DataTable columns={cols} data={sorted} sortBy={sortBy} sortDir={sortDir} onSort={onSort} ... />
 *
 * @param {Array<object>} data        rows to sort
 * @param {string|null}   defaultKey  initial sort column key
 * @param {'asc'|'desc'}  defaultDir  initial sort direction
 * @param {object}        accessors   optional { [key]: (row) => comparableValue } overrides
 */
export default function useTableSort(data, defaultKey = null, defaultDir = 'asc', accessors = EMPTY_ACCESSORS) {
  const [sortBy, setSortBy] = useState(defaultKey);
  const [sortDir, setSortDir] = useState(defaultDir);

  const onSort = (key, dir) => {
    setSortBy(key);
    setSortDir(dir);
  };

  const sorted = useMemo(() => {
    const rows = Array.isArray(data) ? data : [];
    if (!sortBy) return rows;
    const accessor = accessors[sortBy] || ((row) => row?.[sortBy]);
    const dir = sortDir === 'desc' ? -1 : 1;
    // Copy before sort — never mutate the source array (would desync React state).
    return [...rows].sort((a, b) => {
      const av = accessor(a);
      const bv = accessor(b);
      if (av === bv) return 0;
      if (av === null || av === undefined) return 1; // nulls last
      if (bv === null || bv === undefined) return -1;
      if (typeof av === 'number' && typeof bv === 'number') return (av - bv) * dir;
      return String(av).localeCompare(String(bv), undefined, { numeric: true, sensitivity: 'base' }) * dir;
    });
  }, [data, sortBy, sortDir, accessors]);

  return { sorted, sortBy, sortDir, onSort };
}
