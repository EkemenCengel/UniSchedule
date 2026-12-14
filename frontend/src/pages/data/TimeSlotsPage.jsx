import { useEffect, useMemo, useState } from 'react';
import {
  HiOutlineCheck,
  HiOutlinePencil,
  HiOutlinePlus,
  HiOutlineSearch,
  HiOutlineTrash,
  HiOutlineX,
} from 'react-icons/hi';
import timeSlotsApi from '../../api/timeSlotsApi';
import ConfirmDialog from '../../components/common/ConfirmDialog';
import { useToast } from '../../components/common/Toast';
import { useAuth } from '../../context/AuthContext';
import { useLanguage } from '../../context/LanguageContext';

const DAY_OPTIONS = [
  { value: 1, label: 'Monday' },
  { value: 2, label: 'Tuesday' },
  { value: 3, label: 'Wednesday' },
  { value: 4, label: 'Thursday' },
  { value: 5, label: 'Friday' },
  { value: 6, label: 'Saturday' },
  { value: 0, label: 'Sunday' },
];

const DAY_LOOKUP = DAY_OPTIONS.reduce((acc, item) => {
  acc[item.value] = item.label;
  return acc;
}, {});

// Yeni satır varsayılanı: tohumlanan 08:00–16:00 dilimleriyle ÇAKIŞMAYAN bir saat seç
// (16:00–17:00). Böylece "+ Yeni"ye basıp kaydeden kullanıcı doğrudan "çakışma" hatası almaz.
const DEFAULT_ROW = {
  dayOfWeek: 1,
  startTime: '16:00',
  endTime: '17:00',
  slotOrder: 9,
};

function normalizeDayValue(value) {
  if (typeof value === 'number') {
    return value;
  }

  const found = DAY_OPTIONS.find((item) => item.label.toLowerCase() === String(value || '').toLowerCase());
  return found ? found.value : 1;
}

function normalizeTimeValue(value) {
  if (!value) {
    return '';
  }

  const text = String(value);
  if (text.length >= 5) {
    return text.slice(0, 5);
  }

  return text;
}

function toDraft(row) {
  return {
    dayOfWeek: normalizeDayValue(row.dayOfWeek),
    startTime: normalizeTimeValue(row.startTime),
    endTime: normalizeTimeValue(row.endTime),
    slotOrder: Number(row.slotOrder) || 1,
  };
}

function toPayload(draft) {
  return {
    dayOfWeek: Number(draft.dayOfWeek),
    startTime: draft.startTime,
    endTime: draft.endTime,
    slotOrder: Number(draft.slotOrder),
  };
}

function sortRows(rows) {
  return [...rows].sort((left, right) => {
    const dayDiff = normalizeDayValue(left.dayOfWeek) - normalizeDayValue(right.dayOfWeek);
    if (dayDiff !== 0) {
      return dayDiff;
    }

    const orderDiff = Number(left.slotOrder) - Number(right.slotOrder);
    if (orderDiff !== 0) {
      return orderDiff;
    }

    return normalizeTimeValue(left.startTime).localeCompare(normalizeTimeValue(right.startTime));
  });
}

export default function TimeSlotsPage() {
  const toast = useToast();
  const { user } = useAuth();
  const { t, translateDayOfWeek } = useLanguage();
  const [timeSlots, setTimeSlots] = useState([]);
  const [loading, setLoading] = useState(true);
  const [search, setSearch] = useState('');
  const [editingId, setEditingId] = useState(null);
  const [editDraft, setEditDraft] = useState(DEFAULT_ROW);
  const [createDraft, setCreateDraft] = useState(DEFAULT_ROW);
  const [createMode, setCreateMode] = useState(false);
  const [deleteTarget, setDeleteTarget] = useState(null);
  const [confirmOpen, setConfirmOpen] = useState(false);

  const isAdmin = user?.role === 'Root' || user?.role === 'SuperAdmin';

  const load = async () => {
    try {
      setLoading(true);
      const response = await timeSlotsApi.getAll();
      setTimeSlots(sortRows(response.data || []));
    } catch (error) {
      toast.error(error.friendlyMessage || t('pages.data.timeSlots.loadError'));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    load();
  }, []);

  const filteredRows = useMemo(() => {
    const rows = sortRows(timeSlots);
    if (!search.trim()) {
      return rows;
    }

    const needle = search.trim().toLowerCase();
    return rows.filter((row) => {
      const haystack = [
        DAY_LOOKUP[normalizeDayValue(row.dayOfWeek)],
        normalizeTimeValue(row.startTime),
        normalizeTimeValue(row.endTime),
        String(row.slotOrder),
      ].join(' ').toLowerCase();

      return haystack.includes(needle);
    });
  }, [search, timeSlots]);

  const beginCreate = () => {
    setCreateMode(true);
    setEditingId(null);
    setEditDraft(DEFAULT_ROW);
    setCreateDraft(DEFAULT_ROW);
  };

  const cancelCreate = () => {
    setCreateMode(false);
    setCreateDraft(DEFAULT_ROW);
  };

  const beginEdit = (row) => {
    setCreateMode(false);
    setEditingId(row.id);
    setEditDraft(toDraft(row));
  };

  const cancelEdit = () => {
    setEditingId(null);
    setEditDraft(DEFAULT_ROW);
  };

  const handleCreate = async () => {
    try {
      await timeSlotsApi.create(toPayload(createDraft));
      toast.success(t('pages.data.timeSlots.createSuccess'));
      cancelCreate();
      await load();
    } catch (error) {
      toast.error(error.friendlyMessage || t('pages.data.timeSlots.createError'));
    }
  };

  const handleUpdate = async (id) => {
    try {
      await timeSlotsApi.update(id, toPayload(editDraft));
      toast.success(t('pages.data.timeSlots.updateSuccess'));
      cancelEdit();
      await load();
    } catch (error) {
      toast.error(error.friendlyMessage || t('pages.data.timeSlots.updateError'));
    }
  };

  const handleDelete = async () => {
    try {
      await timeSlotsApi.delete(deleteTarget.id);
      toast.success(t('pages.data.timeSlots.deleteSuccess'));
      setConfirmOpen(false);
      setDeleteTarget(null);
      await load();
    } catch (error) {
      toast.error(error.friendlyMessage || t('pages.data.timeSlots.deleteError'));
    }
  };

  const renderDayCell = (draft, setDraft) => (
    <select
      className="form-select"
      value={draft.dayOfWeek}
      onChange={(event) => setDraft((prev) => ({ ...prev, dayOfWeek: Number(event.target.value) }))}
    >
      {DAY_OPTIONS.map((item) => (
        <option key={item.value} value={item.value}>
          {translateDayOfWeek(item.value)}
        </option>
      ))}
    </select>
  );

  const renderTimeInput = (field, draft, setDraft) => (
    <input
      className="form-input"
      type="time"
      step="60"
      value={draft[field]}
      onChange={(event) => setDraft((prev) => ({ ...prev, [field]: event.target.value }))}
    />
  );

  const renderOrderInput = (draft, setDraft) => (
    <input
      className="form-input"
      type="number"
      min="1"
      max="20"
      value={draft.slotOrder}
      onChange={(event) => setDraft((prev) => ({ ...prev, slotOrder: Number(event.target.value) || 1 }))}
    />
  );

  return (
    <div className="page-container animate-fade-in">
      <div className="page-header">
        <div>
          <h1 className="page-title">{t('pages.data.timeSlots.title')}</h1>
          <p className="page-subtitle">{t('pages.data.timeSlots.subtitle')}</p>
        </div>
        {isAdmin && (
          <div className="page-actions">
            {!createMode && (
              <button className="btn btn-primary" onClick={beginCreate}>
                <HiOutlinePlus /> {t('common.newRow')}
              </button>
            )}
          </div>
        )}
      </div>

      <div className="toolbar">
        <div className="toolbar-search">
          <HiOutlineSearch className="search-icon" />
          <input
            placeholder={t('pages.data.timeSlots.searchPlaceholder')}
            value={search}
            onChange={(event) => setSearch(event.target.value)}
          />
        </div>
      </div>

      <div className="datatable-wrapper">
        <div className="datatable-scroll">
          <table className="datatable">
            <thead>
              <tr>
                <th>{t('common.day')}</th>
                <th>{t('common.start')}</th>
                <th>{t('common.end')}</th>
                <th>{t('common.order')}</th>
                {isAdmin && <th>{t('common.actions')}</th>}
              </tr>
            </thead>
            <tbody>
              {isAdmin && createMode && (
                <tr>
                  <td>{renderDayCell(createDraft, setCreateDraft)}</td>
                  <td>{renderTimeInput('startTime', createDraft, setCreateDraft)}</td>
                  <td>{renderTimeInput('endTime', createDraft, setCreateDraft)}</td>
                  <td>{renderOrderInput(createDraft, setCreateDraft)}</td>
                  <td>
                    <div style={{ display: 'flex', gap: 'var(--space-2)' }}>
                      <button className="btn btn-primary btn-sm" onClick={handleCreate}>
                        <HiOutlineCheck />
                      </button>
                      <button className="btn btn-secondary btn-sm" onClick={cancelCreate}>
                        <HiOutlineX />
                      </button>
                    </div>
                  </td>
                </tr>
              )}

              {loading ? (
                <tr>
                  <td colSpan={isAdmin ? 5 : 4} className="datatable-empty">
                    {t('pages.data.timeSlots.loading')}
                  </td>
                </tr>
              ) : filteredRows.length === 0 ? (
                <tr>
                  <td colSpan={isAdmin ? 5 : 4} className="datatable-empty">
                    {t('pages.data.timeSlots.noRecords')}
                  </td>
                </tr>
              ) : (
                filteredRows.map((row) => {
                  const isEditing = editingId === row.id;
                  return (
                    <tr key={row.id}>
                      <td>
                        {isEditing
                          ? renderDayCell(editDraft, setEditDraft)
                          : translateDayOfWeek(DAY_LOOKUP[normalizeDayValue(row.dayOfWeek)])}
                      </td>
                      <td>
                        {isEditing
                          ? renderTimeInput('startTime', editDraft, setEditDraft)
                          : normalizeTimeValue(row.startTime)}
                      </td>
                      <td>
                        {isEditing
                          ? renderTimeInput('endTime', editDraft, setEditDraft)
                          : normalizeTimeValue(row.endTime)}
                      </td>
                      <td>
                        {isEditing
                          ? renderOrderInput(editDraft, setEditDraft)
                          : row.slotOrder}
                      </td>
                      {isAdmin && (
                        <td>
                          <div style={{ display: 'flex', gap: 'var(--space-2)' }}>
                            {isEditing ? (
                              <>
                                <button className="btn btn-primary btn-sm" onClick={() => handleUpdate(row.id)}>
                                  <HiOutlineCheck />
                                </button>
                                <button className="btn btn-secondary btn-sm" onClick={cancelEdit}>
                                  <HiOutlineX />
                                </button>
                              </>
                            ) : (
                              <>
                                <button className="btn btn-ghost btn-sm" onClick={() => beginEdit(row)}>
                                  <HiOutlinePencil />
                                </button>
                                <button
                                  className="btn btn-ghost btn-sm"
                                  style={{ color: 'var(--error-500)' }}
                                  onClick={() => {
                                    setDeleteTarget(row);
                                    setConfirmOpen(true);
                                  }}
                                >
                                  <HiOutlineTrash />
                                </button>
                              </>
                            )}
                          </div>
                        </td>
                      )}
                    </tr>
                  );
                })
              )}
            </tbody>
          </table>
        </div>
      </div>

      <ConfirmDialog
        isOpen={confirmOpen}
        onClose={() => setConfirmOpen(false)}
        onConfirm={handleDelete}
        message={t('pages.data.timeSlots.deletePrompt', {
          day: translateDayOfWeek(DAY_LOOKUP[normalizeDayValue(deleteTarget?.dayOfWeek)] || ''),
          start: normalizeTimeValue(deleteTarget?.startTime),
          end: normalizeTimeValue(deleteTarget?.endTime),
        })}
      />
    </div>
  );
}
