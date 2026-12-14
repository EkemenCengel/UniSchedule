import { HiOutlineChevronLeft, HiOutlineChevronRight } from 'react-icons/hi';
import './DataTable.css';
import { useLanguage } from '../../context/LanguageContext';

export default function DataTable({
  columns = [],
  data = [],
  loading = false,
  emptyMessage,
  page = 1,
  pageSize = 10,
  totalCount = 0,
  onPageChange,
  sortBy,
  sortDir,
  onSort,
  onRowClick,
}) {
  const { t } = useLanguage();
  const totalPages = Math.ceil(totalCount / pageSize) || 1;
  const resolvedEmptyMessage = emptyMessage || t('common.noRecords');

  const handleSort = (column) => {
    if (!column.sortable) return;
    const key = column.key;
    if (sortBy === key) {
      onSort?.(key, sortDir === 'asc' ? 'desc' : 'asc');
    } else {
      onSort?.(key, 'asc');
    }
  };

  const renderSortIndicator = (column) => {
    if (!column.sortable) return null;
    if (sortBy !== column.key) return <span className="sort-indicator">|</span>;
    return <span className="sort-indicator active">{sortDir === 'asc' ? '^' : 'v'}</span>;
  };

  if (loading) {
    return (
      <div className="datatable-skeleton">
        {[...Array(5)].map((_, i) => (
          <div key={i} className="datatable-skeleton__row animate-pulse" />
        ))}
      </div>
    );
  }

  return (
    <div className="datatable-wrapper">
      <div className="datatable-scroll">
        <table className="datatable">
          <thead>
            <tr>
              {columns.map((col) => (
                <th
                  key={col.key}
                  className={col.sortable ? 'sortable' : ''}
                  onClick={() => handleSort(col)}
                  style={{ width: col.width }}
                >
                  <div className="th-content">
                    <span>{col.label}</span>
                    {renderSortIndicator(col)}
                  </div>
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {data.length === 0 ? (
              <tr>
                <td colSpan={columns.length} className="datatable-empty">
                  {resolvedEmptyMessage}
                </td>
              </tr>
            ) : (
              data.map((row, rowIndex) => (
                <tr
                  key={row.id || rowIndex}
                  className={onRowClick ? 'clickable' : ''}
                  onClick={() => onRowClick?.(row)}
                >
                  {columns.map((col) => (
                    <td key={col.key}>
                      {col.render ? col.render(row[col.key], row) : row[col.key]}
                    </td>
                  ))}
                </tr>
              ))
            )}
          </tbody>
        </table>
      </div>

      {totalCount > pageSize && (
        <div className="datatable-pagination">
          <span className="datatable-pagination__info">
            {t('dataTable.pagination', {
              start: (page - 1) * pageSize + 1,
              end: Math.min(page * pageSize, totalCount),
              total: totalCount,
            })}
          </span>
          <div className="datatable-pagination__controls">
            <button
              className="btn btn-ghost btn-sm"
              disabled={page <= 1}
              onClick={() => onPageChange?.(page - 1)}
            >
              <HiOutlineChevronLeft />
            </button>
            {[...Array(Math.min(totalPages, 5))].map((_, i) => {
              const p = i + 1;
              return (
                <button
                  key={p}
                  className={`btn btn-sm ${page === p ? 'btn-primary' : 'btn-ghost'}`}
                  onClick={() => onPageChange?.(p)}
                >
                  {p}
                </button>
              );
            })}
            <button
              className="btn btn-ghost btn-sm"
              disabled={page >= totalPages}
              onClick={() => onPageChange?.(page + 1)}
            >
              <HiOutlineChevronRight />
            </button>
          </div>
        </div>
      )}
    </div>
  );
}

