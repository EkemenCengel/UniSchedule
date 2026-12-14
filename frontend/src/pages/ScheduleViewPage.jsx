import { useEffect, useMemo, useRef, useState } from 'react';
import { HiOutlineAcademicCap, HiOutlineDownload, HiOutlinePencilAlt, HiOutlineRefresh, HiOutlineViewGrid, HiOutlineViewList, HiOutlineTrash, HiOutlineTable } from 'react-icons/hi';
import scheduleApi from '../api/scheduleApi';
import groupsApi from '../api/groupsApi';
import instructorsApi from '../api/instructorsApi';
import roomsApi from '../api/roomsApi';
import departmentsApi from '../api/departmentsApi';
import coursesApi from '../api/coursesApi';
import timeSlotsApi from '../api/timeSlotsApi';
import DataTable from '../components/common/DataTable';
import WeeklyGrid from '../components/common/WeeklyGrid';
import Modal from '../components/common/Modal';
import { useToast } from '../components/common/Toast';
import { useAuth } from '../context/AuthContext';
import { useLanguage } from '../context/LanguageContext';
import { downloadBlob } from '../utils/download';
import { downloadScheduleGrid } from '../utils/scheduleGridExport';
import { confirmDelete } from '../utils/confirm';
import useTableSort from '../utils/useTableSort';
import { scheduleStatusBadge, scheduleStatusLabel } from '../utils/format';

const EMPTY_ROWS = []; // stable reference so useTableSort's memo doesn't churn on idle renders

// Backend taşıma doğrulama mesajları sabit İngilizce metinlerdir; burada i18n anahtarına eşlenir
// (translations: pages.scheduleView.moveMsg.<key>). Eşleşmeyen mesaj ham haliyle gösterilir (fallback).
const MOVE_MSG_KEY = {
  'Only draft schedules can be edited.': 'draftOnly',
  'Target room was not found.': 'roomNotFound',
  'Room type does not match offering requirement.': 'roomType',
  'Room capacity is lower than student group size.': 'roomCapacity',
  'Instructor is unavailable for one or more selected time slots.': 'instructorUnavailable',
  'Room conflict detected.': 'roomConflict',
  'Instructor conflict detected.': 'instructorConflict',
  'Student group conflict detected.': 'groupConflict',
  'Special conflict request would be violated.': 'specialConflict',
  'Selected move overlaps configured lunch break.': 'lunchOverlap',
};

export default function ScheduleViewPage() {
  const toast = useToast();
  const { user } = useAuth();
  const { t, translateDayOfWeek, language } = useLanguage();
  // Varsayılan görünüm "Sınıf Programı": kullanıcı Bölüm → Sınıf → Şube seçerek
  // yalnız o sınıfın haftalık programını görür. Öğretim elemanı kendi programıyla açılır.
  const [viewType, setViewType] = useState(user?.role === 'Instructor' ? 'instructor' : 'group');
  const [filterId, setFilterId] = useState('');
  const [view, setView] = useState(null);
  const [groups, setGroups] = useState([]);
  const [instructors, setInstructors] = useState([]);
  const [rooms, setRooms] = useState([]);
  const [departments, setDepartments] = useState([]);
  const [courseCodes, setCourseCodes] = useState(EMPTY_ROWS);
  const [timeSlots, setTimeSlots] = useState([]);
  const [schedules, setSchedules] = useState([]);          // kayıtlı çizelgeler (isimden seçim)
  const [selectedScheduleId, setSelectedScheduleId] = useState(''); // '' → en son çizelge
  const [selectedEntry, setSelectedEntry] = useState(null);
  const [moveForm, setMoveForm] = useState({ newRoomId: '', newTimeSlotId: '' });
  const [moveModalOpen, setMoveModalOpen] = useState(false);
  const [displayMode, setDisplayMode] = useState('grid');
  const [loading, setLoading] = useState(false);
  const [moving, setMoving] = useState(false);
  const movingRef = useRef(false);

  useEffect(() => {
    if (user?.role === 'Instructor') {
      setViewType('instructor');
    }
  }, [user]);

  const VIEW_OPTIONS = [
    { value: 'group', label: t('pages.scheduleView.classProgram') },
    { value: 'all', label: t('pages.scheduleView.all') },
    { value: 'department', label: t('pages.scheduleView.department') },
    { value: 'instructor', label: t('pages.scheduleView.instructor') },
    { value: 'room', label: t('pages.scheduleView.room') },
  ];

  useEffect(() => {
    const loadLookups = async () => {
      try {
        const [groupsRes, instructorsRes, roomsRes, timeSlotsRes, schedulesRes, departmentsRes, coursesRes] = await Promise.all([
          groupsApi.getAll().catch(() => ({ data: [] })),
          instructorsApi.getAll().catch(() => ({ data: [] })),
          roomsApi.getAll().catch(() => ({ data: [] })),
          timeSlotsApi.getAll().catch(() => ({ data: [] })),
          scheduleApi.list().catch(() => ({ data: [] })), // öğretim elemanında 403 → boş liste, seçici gizli
          departmentsApi.getAll().catch(() => ({ data: [] })),
          // Ders renklerinin tüm görünümlerde sabit kalması için; yetkisi olmayan rolde 403 → boş.
          coursesApi.getAll().catch(() => ({ data: [] })),
        ]);
        setCourseCodes((coursesRes.data || []).map((c) => c.code).filter(Boolean));
        setGroups(groupsRes.data || []);
        setInstructors(instructorsRes.data || []);
        setRooms(roomsRes.data || []);
        setTimeSlots(timeSlotsRes.data || []);
        setSchedules(schedulesRes.data || []);
        setDepartments(departmentsRes.data || []);

        if (user?.role === 'Instructor' && user.instructorId) {
          setFilterId(String(user.instructorId));
        }
      } catch (error) {
        toast.error(error.friendlyMessage || t('pages.scheduleView.lookupError'));
      }
    };
    loadLookups();
  }, [user]);

  const currentOptions = useMemo(() => {
    if (viewType === 'group') return groups.map((item) => ({ value: item.id, label: `${item.code} - ${item.name}` }));
    if (viewType === 'room') return rooms.map((item) => ({ value: item.id, label: `${item.code} - ${item.name}` }));
    if (viewType === 'department') return departments.map((item) => ({ value: item.id, label: item.name }));
    return instructors.map((item) => ({ value: item.id, label: item.fullName }));
  }, [viewType, groups, instructors, rooms, departments]);

  // ─── Sınıf Programı: öğrenci grupları Bölüm → Sınıf (year) → Şube hiyerarşisinde gezilir ───
  const classTree = useMemo(() => {
    const byDept = new Map();
    groups.forEach((g) => {
      if (!byDept.has(g.departmentId)) {
        const dept = departments.find((d) => d.id === g.departmentId);
        byDept.set(g.departmentId, { id: g.departmentId, name: dept?.name || g.departmentName || `#${g.departmentId}`, groups: [] });
      }
      byDept.get(g.departmentId).groups.push(g);
    });
    return [...byDept.values()]
      .map((d) => ({
        ...d,
        groups: [...d.groups].sort((a, b) => (a.year - b.year) || String(a.code).localeCompare(String(b.code), 'tr')),
      }))
      .sort((a, b) => a.name.localeCompare(b.name, 'tr'));
  }, [groups, departments]);

  const selectedGroup = viewType === 'group' ? groups.find((g) => String(g.id) === String(filterId)) : null;
  const activeDept = classTree.find((d) => d.id === selectedGroup?.departmentId) || null;
  const activeYears = activeDept ? [...new Set(activeDept.groups.map((g) => g.year))] : [];
  const activeYear = selectedGroup?.year;
  const activeSections = activeDept ? activeDept.groups.filter((g) => g.year === activeYear) : [];
  const classTitle = selectedGroup && activeDept
    ? t('pages.scheduleView.classTitle', { department: activeDept.name, year: activeYear })
    : '';

  const pickDepartment = (deptId) => {
    const dept = classTree.find((d) => String(d.id) === String(deptId));
    if (dept?.groups[0]) setFilterId(String(dept.groups[0].id));
  };

  const pickYear = (year) => {
    const group = activeDept?.groups.find((g) => g.year === year);
    if (group) setFilterId(String(group.id));
  };

  // Sınıf Programı açıkken henüz seçim yoksa: önce kullanıcının kendi bölümü, yoksa ilk bölümün
  // en alt sınıfının ilk şubesi seçilir → sayfa boş açılmaz.
  useEffect(() => {
    if (viewType !== 'group' || filterId || classTree.length === 0) return;
    const ownDept = classTree.find((d) => d.id === user?.departmentId);
    const first = (ownDept || classTree[0]).groups[0];
    if (first) setFilterId(String(first.id));
  }, [viewType, filterId, classTree, user]);

  const loadView = async () => {
    // 'all' (genel görünüm) filtre gerektirmez; diğerleri için seçim şart.
    if (viewType !== 'all' && !filterId) return;
    setLoading(true);
    try {
      // Bir çizelge isimden seçildiyse onu, yoksa en son çizelgeyi getir.
      const sp = selectedScheduleId ? { scheduleId: selectedScheduleId } : undefined;
      const request =
        viewType === 'all' ? scheduleApi.getFull(sp) :
        viewType === 'department' ? scheduleApi.getByDepartment(filterId, sp) :
        viewType === 'group' ? scheduleApi.getByGroup(filterId, sp) :
        viewType === 'room' ? scheduleApi.getByRoom(filterId, sp) :
        scheduleApi.getByInstructor(filterId, sp);
      const res = await request;
      setView(res.data);
    } catch (error) {
      toast.error(error.friendlyMessage || t('pages.scheduleView.loadError'));
    } finally {
      setLoading(false);
    }
  };

  // Açılışta / görünüm değişince çizelgeyi otomatik yükle. 'all' görünümü hiçbir seçim
  // beklemeden üretilen çizelgenin tamamını gösterir → "çizelge üretildi ama görünmüyor" çözülür.
  // Öğretim elemanı için 'all' yetkisi yok; yalnızca kendi programı (filterId atanınca) yüklenir.
  useEffect(() => {
    if (!user) return; // rol bilinene kadar bekle (yanlış rolle erken 403 olmasın)
    if (user.role === 'Instructor') {
      if (filterId) loadView();
      return;
    }
    if (viewType === 'all' || filterId) {
      loadView();
    } else {
      setView(null); // filtreli görünüme geçildi ama seçim yok → eski veriyi temizle
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [user, filterId, viewType, selectedScheduleId]);

  const handleExport = async (type) => {
    try {
      const sp = selectedScheduleId ? { scheduleId: selectedScheduleId } : {};
      const res = type === 'pdf'
        ? await scheduleApi.exportPdf({ viewType, filterId, ...sp })
        : await scheduleApi.exportExcel({ viewType, filterId, ...sp });
      downloadBlob(res.data, `schedule-${viewType}.${type === 'pdf' ? 'pdf' : 'xlsx'}`);
    } catch (error) {
      toast.error(error.friendlyMessage || t('pages.scheduleView.exportError'));
    }
  };

  // Ekrandaki haftalık ızgaranın aynısını yazdırılabilir HTML tablo olarak indir.
  const handleDownloadGrid = () => {
    if (!view) return;
    downloadScheduleGrid({
      title: classTitle ? `${classTitle} — ${selectedGroup.code}` : (view.name || t('pages.scheduleView.title')),
      subtitle: [view.name, `${t('pages.scheduleView.scheduleId')}: ${view.scheduleId}`].filter(Boolean).join(' · '),
      items: view.items || [],
      timeSlots,
      colorKeys: courseCodes,
      translateDay: translateDayOfWeek,
      fileName: `cizelge-${view.scheduleId || 'view'}.html`,
    });
  };

  // Seçili (ya da görüntülenen) çizelgeyi sil.
  const removeSelectedSchedule = async () => {
    const id = selectedScheduleId || view?.scheduleId;
    if (!id) return;
    const ok = await confirmDelete({
      title: t('pages.scheduleView.deleteScheduleTitle', {}, 'Çizelgeyi Sil'),
      text: t('pages.scheduleView.deleteScheduleConfirm', {}, 'Bu çizelgeyi silmek istediğinize emin misiniz?'),
      confirmButtonText: t('common.delete'),
      cancelButtonText: t('common.cancel'),
    });
    if (!ok) return;
    try {
      await scheduleApi.removeSchedule(id);
      toast.success(t('pages.scheduleView.scheduleDeleted', {}, 'Çizelge silindi.'));
      setSelectedScheduleId('');
      setView(null);
      const res = await scheduleApi.list().catch(() => ({ data: [] }));
      setSchedules(res.data || []);
    } catch (error) {
      toast.error(error.friendlyMessage || t('pages.scheduleView.loadError'));
    }
  };

  // Backend taşıma mesajlarını (violations/warnings) yerelleştirip tek satıra birleştirir.
  const translateMoveMsgs = (arr) => (arr || [])
    .map((m) => {
      const key = MOVE_MSG_KEY[m];
      return key ? t(`pages.scheduleView.moveMsg.${key}`) : m;
    })
    .join(' ');

  const openMoveModal = (entry) => {
    setSelectedEntry(entry);
    setMoveForm({ newRoomId: entry.roomId || '', newTimeSlotId: entry.timeSlotId || '' });
    setMoveModalOpen(true);
  };

  const validateAndMove = async () => {
    if (movingRef.current) return;
    movingRef.current = true;
    setMoving(true);
    try {
      const payload = {
        scheduleId: view.scheduleId,
        entryId: selectedEntry.entryId,
        newRoomId: Number(moveForm.newRoomId),
        newTimeSlotId: Number(moveForm.newTimeSlotId),
      };
      const validation = await scheduleApi.validateMove(payload);
      if (!validation.data.isValid) {
        toast.error(translateMoveMsgs(validation.data.violations) || t('pages.scheduleView.moveError'));
        return;
      }
      await scheduleApi.move(payload);
      setMoveModalOpen(false);
      const warn = translateMoveMsgs(validation.data.warnings);
      if (warn) toast.warning(`${t('pages.scheduleView.moved')} ${warn}`);
      else toast.success(t('pages.scheduleView.moved'));
      await loadView();
    } catch (error) {
      toast.error(error.friendlyMessage || t('pages.scheduleView.moveError'));
    } finally {
      movingRef.current = false;
      setMoving(false);
    }
  };

  const handleGridDrop = async ({ entryId, newTimeSlotId, newRoomId }) => {
    if (!view?.scheduleId) return;
    if (movingRef.current) return;
    movingRef.current = true;
    setMoving(true);
    try {
      const payload = { scheduleId: view.scheduleId, entryId, newRoomId: Number(newRoomId), newTimeSlotId: Number(newTimeSlotId) };
      const validation = await scheduleApi.validateMove(payload);
      if (!validation.data.isValid) {
        toast.error(translateMoveMsgs(validation.data.violations) || t('pages.scheduleView.moveError'));
        return;
      }
      await scheduleApi.move(payload);
      const warn = translateMoveMsgs(validation.data.warnings);
      if (warn) toast.warning(`${t('pages.scheduleView.moved')} ${warn}`);
      else toast.success(t('pages.scheduleView.moved'));
      await loadView();
    } catch (error) {
      toast.error(error.friendlyMessage || t('pages.scheduleView.moveError'));
    } finally {
      movingRef.current = false;
      setMoving(false);
    }
  };

  const columns = [
    { key: 'day', label: t('common.day'), sortable: true, render: (value) => translateDayOfWeek(value) },
    { key: 'timeRange', label: t('pages.scheduleView.time'), sortable: true },
    { key: 'courseCode', label: t('pages.scheduleView.course'), sortable: true, render: (_, row) => `${row.courseCode} - ${row.courseName}` },
    { key: 'instructorName', label: t('pages.scheduleView.instructor'), sortable: true },
    { key: 'studentGroupCode', label: t('pages.scheduleView.groupColumn'), sortable: true },
    { key: 'roomCode', label: t('pages.scheduleView.room'), sortable: true },
    { key: 'sessionNumber', label: t('pages.scheduleView.session'), sortable: true },
    {
      key: 'actions',
      label: t('pages.scheduleView.actions'),
      render: (_, row) => user?.role === 'Instructor' ? null : (
        <button className="btn btn-ghost btn-sm" onClick={(event) => { event.stopPropagation(); openMoveModal(row); }}>
          <HiOutlinePencilAlt />
        </button>
      ),
    },
  ];

  // Yalnızca TASLAK çizelgeler düzenlenebilir; arşivlenmiş/yayınlanmış çizelgede taşıma kapalı.
  const isEditable = user?.role !== 'Instructor' && view?.status === 'draft';

  // Çizelge seçici açılır liste etiketi: "İsim · durum · X kayıt · tarih".
  const scheduleLabel = (s) => {
    const name = s.name || `${t('pages.scheduleView.scheduleId')} #${s.scheduleId}`;
    const st = t(`pages.scheduleView.status.${s.status}`, {}, s.status);
    let dt = s.createdAt;
    try { dt = new Date(s.createdAt).toLocaleString(); } catch { /* ham bırak */ }
    return `${name} · ${st} · ${s.entryCount} ${t('pages.scheduleView.items')} · ${dt}`;
  };

  // Tablo görünümünde sütun sıralamasını aktif et (kolonlar sortable işaretliydi
  // ama onSort bağlı değildi → tıklama bir şey yapmıyordu).
  const { sorted, sortBy, sortDir, onSort } = useTableSort(view?.items || EMPTY_ROWS, null, 'asc');

  return (
    <div className="page-container animate-fade-in">
      <div className="page-header">
        <div>
          <h1 className="page-title">{t('pages.scheduleView.title')}</h1>
          <p className="page-subtitle">{t('pages.scheduleView.subtitle')}</p>
        </div>
        <div className="page-actions">
          <div className="segmented" role="group" aria-label={t('pages.scheduleView.viewType')}>
            <button
              className={`btn btn-sm ${displayMode === 'grid' ? 'btn-primary' : 'btn-ghost'}`}
              onClick={() => setDisplayMode('grid')}
              title={t('pages.scheduleView.gridView')}
              aria-label={t('pages.scheduleView.gridView')}
              aria-pressed={displayMode === 'grid'}
            >
              <HiOutlineViewGrid />
            </button>
            <button
              className={`btn btn-sm ${displayMode === 'table' ? 'btn-primary' : 'btn-ghost'}`}
              onClick={() => setDisplayMode('table')}
              title={t('pages.scheduleView.tableView')}
              aria-label={t('pages.scheduleView.tableView')}
              aria-pressed={displayMode === 'table'}
            >
              <HiOutlineViewList />
            </button>
          </div>
          <button className="btn btn-secondary" onClick={loadView}><HiOutlineRefresh /> {t('common.refresh')}</button>
          <button className="btn btn-secondary" onClick={handleDownloadGrid} disabled={!view}><HiOutlineTable /> {t('pages.scheduleView.downloadTable', {}, 'Tablo')}</button>
          <button className="btn btn-secondary" onClick={() => handleExport('pdf')} disabled={!view}><HiOutlineDownload /> {t('common.pdf')}</button>
          <button className="btn btn-primary" onClick={() => handleExport('excel')} disabled={!view}><HiOutlineDownload /> {t('common.excel')}</button>
        </div>
      </div>

      {/* Tüm seçimler tek filtre satırında: çizelge → görünüm türü → filtre */}
      <div className="filter-bar">
        {user?.role !== 'Instructor' && schedules.length > 0 && (
          <div className="filter-bar__field filter-bar__field--wide">
            <label className="filter-bar__label" htmlFor="sv-schedule">{t('pages.scheduleView.selectSchedule')}</label>
            <div style={{ display: 'flex', gap: 'var(--space-2)' }}>
              <select
                id="sv-schedule"
                className="form-select"
                style={{ flex: 1, minWidth: 0 }}
                value={selectedScheduleId || (view?.scheduleId ?? '')}
                onChange={(e) => setSelectedScheduleId(e.target.value)}
              >
                {schedules.map((s) => (
                  <option key={s.scheduleId} value={s.scheduleId}>{scheduleLabel(s)}</option>
                ))}
              </select>
              <button
                className="btn btn-ghost btn-icon"
                style={{ color: 'var(--error-500)' }}
                onClick={removeSelectedSchedule}
                title={t('common.delete')}
                aria-label={t('common.delete')}
              >
                <HiOutlineTrash />
              </button>
            </div>
          </div>
        )}
        <div className="filter-bar__field">
          <label className="filter-bar__label" htmlFor="sv-view-type">{t('pages.scheduleView.viewType')}</label>
          <select id="sv-view-type" className="form-select" value={viewType} onChange={(e) => { setViewType(e.target.value); setFilterId(''); }} disabled={user?.role === 'Instructor'}>
            {VIEW_OPTIONS.filter((item) => user?.role !== 'Instructor' || item.value === 'instructor').map((item) => (
              <option key={item.value} value={item.value}>{item.label}</option>
            ))}
          </select>
        </div>
        {viewType !== 'all' && viewType !== 'group' && (
          <div className="filter-bar__field">
            <label className="filter-bar__label" htmlFor="sv-filter">{t('common.filter')}</label>
            <select id="sv-filter" className="form-select" value={filterId} onChange={(e) => setFilterId(e.target.value)} disabled={user?.role === 'Instructor'}>
              <option value="">{t('pages.scheduleView.selectItem')}</option>
              {currentOptions.map((item) => (
                <option key={item.value} value={item.value}>{item.label}</option>
              ))}
            </select>
          </div>
        )}
      </div>

      {viewType === 'group' && (
        classTree.length === 0 ? (
          <div className="card datatable-empty" style={{ textAlign: 'center', marginBottom: 'var(--space-4)' }}>
            {t('pages.scheduleView.noGroups')}
          </div>
        ) : (
          <section className="class-picker" aria-label={t('pages.scheduleView.classProgram')}>
            {selectedGroup && (
              <div className="class-picker__heading">
                <div className="class-picker__icon" aria-hidden="true"><HiOutlineAcademicCap /></div>
                <div>
                  <h2 className="class-picker__title">{classTitle}</h2>
                  <p className="class-picker__meta">
                    {selectedGroup.code}
                    {selectedGroup.studentCount ? ` · ${t('pages.scheduleView.studentCount', { n: selectedGroup.studentCount })}` : ''}
                  </p>
                </div>
              </div>
            )}

            <div className="class-picker__rows">
              <div className="class-picker__row">
                <span className="class-picker__label" id="cp-dept">{t('pages.scheduleView.pickDepartment')}</span>
                {classTree.length > 6 ? (
                  <select
                    className="form-select class-picker__select"
                    aria-labelledby="cp-dept"
                    value={activeDept?.id ?? ''}
                    onChange={(e) => pickDepartment(e.target.value)}
                  >
                    {classTree.map((d) => <option key={d.id} value={d.id}>{d.name}</option>)}
                  </select>
                ) : (
                  <div className="chip-group" role="group" aria-labelledby="cp-dept">
                    {classTree.map((d) => (
                      <button
                        key={d.id}
                        type="button"
                        className={`chip ${d.id === activeDept?.id ? 'chip--active' : ''}`}
                        aria-pressed={d.id === activeDept?.id}
                        onClick={() => pickDepartment(d.id)}
                      >
                        {d.name}
                      </button>
                    ))}
                  </div>
                )}
              </div>

              <div className="class-picker__row">
                <span className="class-picker__label" id="cp-year">{t('pages.scheduleView.pickYear')}</span>
                <div className="chip-group" role="group" aria-labelledby="cp-year">
                  {activeYears.map((year) => (
                    <button
                      key={year}
                      type="button"
                      className={`chip ${year === activeYear ? 'chip--active' : ''}`}
                      aria-pressed={year === activeYear}
                      onClick={() => pickYear(year)}
                    >
                      {t('pages.scheduleView.yearChip', { year })}
                    </button>
                  ))}
                </div>

                {activeSections.length > 1 && (
                  <>
                    <span className="class-picker__label class-picker__label--inline" id="cp-section">{t('pages.scheduleView.pickSection')}</span>
                    <div className="chip-group" role="group" aria-labelledby="cp-section">
                      {activeSections.map((g) => (
                        <button
                          key={g.id}
                          type="button"
                          className={`chip chip--sm ${g.id === selectedGroup?.id ? 'chip--active' : ''}`}
                          aria-pressed={g.id === selectedGroup?.id}
                          onClick={() => setFilterId(String(g.id))}
                          title={g.studentCount ? t('pages.scheduleView.studentCount', { n: g.studentCount }) : undefined}
                        >
                          {g.code}
                        </button>
                      ))}
                    </div>
                  </>
                )}
              </div>
            </div>
          </section>
        )
      )}

      {view && (
        <div className="summary-strip">
          {view.name && (
            <span className="summary-strip__item"><strong>{view.name}</strong></span>
          )}
          <span className={`badge ${scheduleStatusBadge(view.status)}`}>{scheduleStatusLabel(view.status, language)}</span>
          <span className="summary-strip__item">
            {t('pages.scheduleView.scheduleId')}: <strong>#{view.scheduleId}</strong>
          </span>
          <span className="summary-strip__item">
            {t('pages.scheduleView.feasible')}: <strong>{view.isFeasible ? t('common.yes') : t('common.no')}</strong>
          </span>
          <span className="summary-strip__item">
            {t('pages.scheduleView.items')}: <strong>{view.items?.length || 0}</strong>
          </span>
        </div>
      )}

      {viewType === 'group' && classTree.length === 0 ? null : viewType !== 'all' && !filterId ? (
        <div className="card datatable-empty" style={{ textAlign: 'center', padding: 'var(--space-6)' }}>
          {t('pages.scheduleView.selectItem')}
        </div>
      ) : !loading && view && (view.items?.length || 0) === 0 ? (
        <div className="card datatable-empty" style={{ textAlign: 'center', padding: 'var(--space-6)' }}>
          {t('pages.scheduleView.noEntries') || t('common.noRecords') || 'Bu seçim için çizelge kaydı bulunamadı.'}
        </div>
      ) : displayMode === 'grid' ? (
        <WeeklyGrid
          items={view?.items || []}
          timeSlots={timeSlots}
          colorKeys={courseCodes}
          translateDay={translateDayOfWeek}
          onCellClick={openMoveModal}
          onDrop={handleGridDrop}
          editable={isEditable}
        />
      ) : (
        <DataTable columns={columns} data={sorted} totalCount={sorted.length} pageSize={9999} loading={loading} sortBy={sortBy} sortDir={sortDir} onSort={onSort} />
      )}

      <Modal
        isOpen={moveModalOpen}
        onClose={() => setMoveModalOpen(false)}
        title={t('pages.scheduleView.moveSession')}
        footer={(
          <>
            <button className="btn btn-secondary" onClick={() => setMoveModalOpen(false)}>{t('common.cancel')}</button>
            <button className="btn btn-primary" onClick={validateAndMove} disabled={moving}>{t('pages.scheduleView.validateAndSave')}</button>
          </>
        )}
      >
        {selectedEntry && (
          <div style={{ marginBottom: 'var(--space-4)', padding: 'var(--space-3)', background: 'var(--bg-secondary)', borderRadius: 'var(--radius-md)' }}>
            <strong>{selectedEntry.courseCode}</strong> — {selectedEntry.courseName}
            <div style={{ fontSize: 'var(--font-xs)', color: 'var(--text-secondary)', marginTop: 'var(--space-1)' }}>
              {selectedEntry.instructorName} | {selectedEntry.studentGroupCode} | {translateDayOfWeek(selectedEntry.day)} {selectedEntry.timeRange}
            </div>
          </div>
        )}
        <div style={{ display: 'grid', gap: 'var(--space-4)' }}>
          <div className="form-group">
            <label className="form-label">{t('common.room')}</label>
            <select className="form-select" value={moveForm.newRoomId} onChange={(e) => setMoveForm((prev) => ({ ...prev, newRoomId: e.target.value }))}>
              <option value="">{t('pages.scheduleView.selectRoom')}</option>
              {rooms.map((room) => <option key={room.id} value={room.id}>{room.code} - {room.name}</option>)}
            </select>
          </div>
          <div className="form-group">
            <label className="form-label">{t('pages.scheduleView.time')}</label>
            <select className="form-select" value={moveForm.newTimeSlotId} onChange={(e) => setMoveForm((prev) => ({ ...prev, newTimeSlotId: e.target.value }))}>
              <option value="">{t('pages.scheduleView.selectSlot')}</option>
              {timeSlots.map((slot) => <option key={slot.id} value={slot.id}>{translateDayOfWeek(slot.dayOfWeek)} - {slot.startTime} / {slot.endTime}</option>)}
            </select>
          </div>
        </div>
      </Modal>
    </div>
  );
}
