import { useEffect, useMemo, useRef, useState } from 'react';
import { HiOutlineLightningBolt, HiOutlineCheckCircle, HiOutlineUserGroup, HiOutlineViewGrid, HiOutlineViewList, HiOutlineDownload, HiOutlineTrash, HiOutlinePencilAlt, HiOutlineTable } from 'react-icons/hi';
import examsApi from '../api/examsApi';
import academicTermsApi from '../api/academicTermsApi';
import groupsApi from '../api/groupsApi';
import instructorsApi from '../api/instructorsApi';
import roomsApi from '../api/roomsApi';
import departmentsApi from '../api/departmentsApi';
import timeSlotsApi from '../api/timeSlotsApi';
import DataTable from '../components/common/DataTable';
import WeeklyGrid from '../components/common/WeeklyGrid';
import Modal from '../components/common/Modal';
import OfferingPicker from '../components/common/OfferingPicker';
import SelectionPresets from '../components/common/SelectionPresets';
import { useToast } from '../components/common/Toast';
import { useLanguage } from '../context/LanguageContext';
import { downloadBlob } from '../utils/download';
import { downloadScheduleGrid } from '../utils/scheduleGridExport';
import { confirmDelete } from '../utils/confirm';
import useTableSort from '../utils/useTableSort';

const EMPTY_ROWS = []; // stable reference so useTableSort's memo doesn't churn on idle renders

export default function ExamSchedulePage() {
  const toast = useToast();
  const { t, translateDayOfWeek } = useLanguage();
  const [semesters, setSemesters] = useState([]);
  const [semesterId, setSemesterId] = useState('');
  const [departmentId, setDepartmentId] = useState(''); // ders seçici için bölüm filtresi ('' → tümü)
  const [selectedOfferingIds, setSelectedOfferingIds] = useState([]);
  const [preflight, setPreflight] = useState(null);
  const [checkingPreflight, setCheckingPreflight] = useState(false);
  const [solving, setSolving] = useState(false);
  const [result, setResult] = useState(null);
  const [scheduleName, setScheduleName] = useState('');       // yeni sınav programı adı
  const [scenarios, setScenarios] = useState([]);             // kayıtlı senaryolar (isimden seçim)
  const [view, setView] = useState(null);
  const [viewType, setViewType] = useState('all');
  const [filterId, setFilterId] = useState('');
  const [groupBy, setGroupBy] = useState('none');
  const [groups, setGroups] = useState([]);
  const [instructors, setInstructors] = useState([]);
  const [rooms, setRooms] = useState([]);
  const [departments, setDepartments] = useState([]);
  const [timeSlots, setTimeSlots] = useState([]);
  const [displayMode, setDisplayMode] = useState('list'); // 'grid' (haftalık çizelge) | 'list' (alt alta)
  const [moveModalOpen, setMoveModalOpen] = useState(false);
  const [moveTarget, setMoveTarget] = useState(null);
  const [moveForm, setMoveForm] = useState({ newDate: '', newTimeSlotId: '' });
  const [assigning, setAssigning] = useState(false);
  const [proctorResult, setProctorResult] = useState(null);
  const previewTimer = useRef(null);
  const preflightSeq = useRef(0); // monotonic token to drop stale out-of-order preflight responses

  const today = new Date();
  const twoWeeksLater = new Date(today);
  twoWeeksLater.setDate(twoWeeksLater.getDate() + 14);

  const [startDate, setStartDate] = useState(today.toISOString().split('T')[0]);
  const [endDate, setEndDate] = useState(twoWeeksLater.toISOString().split('T')[0]);
  const [minGapDays, setMinGapDays] = useState(1);
  const [examType, setExamType] = useState('Final'); // sınav türü filtresi: tek seferde tek tür planlanır

  useEffect(() => {
    Promise.all([
      academicTermsApi.getAll().catch(() => ({ data: [] })),
      academicTermsApi.getActive().catch(() => ({ data: null })),
      groupsApi.getAll().catch(() => ({ data: [] })),
      instructorsApi.getAll().catch(() => ({ data: [] })),
      roomsApi.getAll().catch(() => ({ data: [] })),
      departmentsApi.getAll().catch(() => ({ data: [] })),
      timeSlotsApi.getAll().catch(() => ({ data: [] })),
    ]).then(([terms, activeTerm, g, i, r, d, ts]) => {
      setSemesters(terms.data || []);
      setSemesterId(String(activeTerm.data?.id || ''));
      setGroups(g.data || []);
      setInstructors(i.data || []);
      setRooms(r.data || []);
      setDepartments(d.data || []);
      setTimeSlots(ts.data || []);
    });
  }, []);

  // Dönem değişince seçim ve ön kontrol sıfırlanır.
  useEffect(() => {
    setSelectedOfferingIds([]);
    setPreflight(null);
    preflightSeq.current += 1; // önceki döneme ait uçuştaki ön kontrolü geçersiz kıl
  }, [semesterId]);

  // Kayıtlı sınav senaryolarını yükle (isimden seçim için). Dönem değişince yenilenir.
  const loadScenarios = (sid) => {
    const id = sid ?? semesterId;
    if (!id) { setScenarios([]); return; }
    examsApi.listScenarios({ semesterId: Number(id) })
      .then((res) => setScenarios(res.data || []))
      .catch(() => setScenarios([]));
  };
  useEffect(() => {
    loadScenarios();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [semesterId]);

  // Kayıtlı bir senaryoyu görüntülemek için seç: result'ı o senaryoya ayarla, görünümü sıfırla.
  const selectScenario = (scenarioId) => {
    const s = scenarios.find((x) => String(x.scenarioId) === String(scenarioId));
    if (!s) { return; }
    setResult({ scenarioId: s.scenarioId, name: s.name, totalExams: s.examCount, assignedExams: s.examCount, isFeasible: s.isFeasible });
    setProctorResult(null);
    setView(null);
    setFilterId('');
    setViewType('all'); // seçilen senaryonun TÜM programını otomatik göster
  };

  // Seçili sınav programını (senaryo) sil.
  const removeSelectedScenario = async () => {
    if (!result?.scenarioId) return;
    const ok = await confirmDelete({
      title: t('pages.examSchedule.deleteScenarioTitle', {}, 'Sınav Programını Sil'),
      text: t('pages.examSchedule.deleteScenarioConfirm', {}, 'Bu sınav programını silmek istediğinize emin misiniz?'),
      confirmButtonText: t('common.delete'),
      cancelButtonText: t('common.cancel'),
    });
    if (!ok) return;
    try {
      await examsApi.deleteScenario(result.scenarioId);
      toast.success(t('pages.examSchedule.scenarioDeleted', {}, 'Sınav programı silindi.'));
      setResult(null); setView(null); setFilterId('');
      loadScenarios();
    } catch (error) {
      toast.error(error.friendlyMessage || t('pages.examSchedule.viewError'));
    }
  };

  // Sınav oturumunu taşı: modal aç (yeni tarih + zaman dilimi).
  const openMove = (exam) => {
    if (!exam?.examSessionId) return;
    setMoveTarget(exam);
    setMoveForm({ newDate: exam.examDate || '', newTimeSlotId: String(exam.timeSlotId || '') });
    setMoveModalOpen(true);
  };
  const submitMove = async () => {
    if (!moveTarget?.examSessionId || !moveForm.newDate || !moveForm.newTimeSlotId) return;
    try {
      await examsApi.moveSession({ examSessionId: moveTarget.examSessionId, newDate: moveForm.newDate, newTimeSlotId: Number(moveForm.newTimeSlotId) });
      toast.success(t('pages.examSchedule.examMoved', {}, 'Sınav taşındı.'));
      setMoveModalOpen(false);
      await loadView();
    } catch (error) {
      toast.error(error.friendlyMessage || t('pages.examSchedule.moveError', {}, 'Taşıma başarısız.'));
    }
  };

  const scenarioLabel = (s) => {
    const st = t(`pages.examSchedule.status.${s.status}`, {}, s.status);
    let dt = s.createdAt; try { dt = new Date(s.createdAt).toLocaleString(); } catch { /* ham bırak */ }
    return `${s.name} · ${st} · ${s.examCount} ${t('pages.examSchedule.examsShort', {}, 'sınav')} · ${dt}`;
  };

  const buildPreflightParams = () => ({ semesterId: Number(semesterId), offeringIds: selectedOfferingIds, examType });

  const handlePreflight = async ({ silent = false } = {}) => {
    if (!semesterId) return;
    if (selectedOfferingIds.length === 0) {
      if (!silent) toast.error(t('pages.examSchedule.noExamsSelected'));
      preflightSeq.current += 1;
      setPreflight(null);
      return;
    }
    const seq = (preflightSeq.current += 1);
    try {
      if (silent) setCheckingPreflight(true);
      const res = await examsApi.preflight(buildPreflightParams());
      if (seq !== preflightSeq.current) return; // daha yeni bir istek bunu geçersiz kıldı
      setPreflight(res.data);
    } catch (error) {
      if (seq !== preflightSeq.current) return;
      if (!silent) toast.error(error.friendlyMessage || t('pages.examSchedule.preflightError'));
    } finally {
      if (silent && seq === preflightSeq.current) setCheckingPreflight(false);
    }
  };

  // Canlı ön izleme: seçim değiştikçe (debounce) seçilen alt küme için ön kontrol.
  useEffect(() => {
    if (previewTimer.current) clearTimeout(previewTimer.current);
    if (!semesterId || selectedOfferingIds.length === 0) {
      preflightSeq.current += 1;
      setPreflight(null);
      return undefined;
    }
    previewTimer.current = setTimeout(() => handlePreflight({ silent: true }), 700);
    return () => { if (previewTimer.current) clearTimeout(previewTimer.current); };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [selectedOfferingIds, semesterId]);

  const handleSolve = async () => {
    if (!semesterId) return;
    if (selectedOfferingIds.length === 0) {
      toast.error(t('pages.examSchedule.noExamsSelected'));
      return;
    }
    setSolving(true);
    try {
      const res = await examsApi.solve({
        semesterId: Number(semesterId),
        startDate,
        endDate,
        minGapDays: Number(minGapDays),
        solveTimeoutSeconds: 120,
        offeringIds: selectedOfferingIds,
        examType,
        name: scheduleName.trim() || undefined,
      });
      setResult(res.data);
      loadScenarios(); // yeni isimli senaryo seçim listesine düşsün
      setProctorResult(null);
      // Yeni senaryo üretildi: TÜM programı (genel görünüm) otomatik göster.
      setView(null);
      setFilterId('');
      setViewType('all');
      toast.success(t('pages.examSchedule.solveSuccess'));
    } catch (error) {
      toast.error(error.friendlyMessage || t('pages.examSchedule.solveError'));
    } finally {
      setSolving(false);
    }
  };

  const handleAssignProctors = async () => {
    if (!result?.scenarioId) return;
    setAssigning(true);
    try {
      const res = await examsApi.autoAssignProctors(result.scenarioId);
      setProctorResult(res.data);
      toast.success(t('pages.examSchedule.proctorSuccess'));
    } catch (error) {
      toast.error(error.friendlyMessage || t('pages.examSchedule.proctorError'));
    } finally {
      setAssigning(false);
    }
  };

  const loadView = async () => {
    if (!result?.scenarioId) return;
    if (viewType !== 'all' && !filterId) return; // 'all' (genel) filtre gerektirmez
    try {
      const request =
        viewType === 'all' ? examsApi.getFull(result.scenarioId) :
        viewType === 'department' ? examsApi.getByDepartment(filterId, result.scenarioId) :
        viewType === 'group' ? examsApi.getByGroup(filterId, result.scenarioId) :
        viewType === 'room' ? examsApi.getByRoom(filterId, result.scenarioId) :
        examsApi.getByInstructor(filterId, result.scenarioId);
      const res = await request;
      setView(res.data);
    } catch (error) {
      toast.error(error.friendlyMessage || t('pages.examSchedule.viewError'));
    }
  };

  // Senaryo seçilince/üretilince TÜM programı otomatik göster ('all'); filtreli görünümlerde seçim beklenir.
  useEffect(() => {
    if (result?.scenarioId && (viewType === 'all' || filterId)) {
      loadView();
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [filterId, viewType, result?.scenarioId]);

  const currentOptions = useMemo(() => {
    if (viewType === 'group') return groups.map((item) => ({ value: item.id, label: `${item.code} - ${item.name}` }));
    if (viewType === 'room') return rooms.map((item) => ({ value: item.id, label: `${item.code} - ${item.name}` }));
    if (viewType === 'department') return departments.map((item) => ({ value: item.id, label: item.name }));
    return instructors.map((item) => ({ value: item.id, label: item.fullName }));
  }, [viewType, groups, instructors, rooms, departments]);

  const columns = [
    { key: 'examDate', label: t('pages.examSchedule.date'), sortable: true },
    { key: 'examType', label: t('pages.examSchedule.examType'), sortable: true },
    { key: 'courseCode', label: t('pages.examSchedule.course'), sortable: true, render: (_, row) => `${row.courseCode} - ${row.courseName}` },
    { key: 'instructorName', label: t('pages.examSchedule.instructor'), sortable: true },
    { key: 'studentGroupCode', label: t('pages.examSchedule.group'), sortable: true },
    { key: 'startTime', label: t('pages.examSchedule.time'), sortable: true, render: (_, row) => `${row.startTime?.slice(0, 5)} - ${row.endTime?.slice(0, 5)}` },
    { key: 'rooms', label: t('pages.examSchedule.rooms'), render: (_, row) => (row.rooms || []).map((r) => r.roomCode).join(', ') },
    // Atanan gözetmenler (başgözetmen "(B)" ile). Önceden hiçbir sınav görünümünde görünmüyordu. (Denetim: EXAM-01)
    { key: '_proctors', label: t('pages.examSchedule.proctors') || 'Gözetmenler', render: (_, row) => {
        const all = (row.rooms || []).flatMap((r) => r.proctors || []);
        if (all.length === 0) return '—';
        return all.map((p) => `${p.instructorName}${p.role === 'Basgozetmen' ? ' (B)' : ''}`).join(', ');
      } },
    { key: 'durationMinutes', label: t('pages.examSchedule.duration'), sortable: true, render: (v) => `${v} ${t('common.minutesShort') || 'dk'}` },
    { key: '_move', label: t('common.actions') || 'İşlem', render: (_, row) => (
      <button className="btn btn-ghost btn-sm" onClick={(e) => { e.stopPropagation(); openMove(row); }} title={t('pages.scheduleView.moveSession', {}, 'Taşı')}>
        <HiOutlinePencilAlt />
      </button>
    ) },
  ];

  // Sıralama: examDate sütunu gün+saat olarak sıralanır; diğerleri kendi değerleriyle.
  const sortAccessors = useMemo(() => ({
    examDate: (row) => `${row.examDate || ''} ${row.startTime || ''}`,
  }), []);
  const rows = view?.items || EMPTY_ROWS;
  const { sorted, sortBy, sortDir, onSort } = useTableSort(rows, 'examDate', 'asc', sortAccessors);

  // Gruplama: seçili görünüm satırlarını tarihe / gruba / öğretim elemanına göre öbekle.
  const groupedBlocks = useMemo(() => {
    if (groupBy === 'none') return [{ key: '__all', label: null, rows: sorted }];
    const map = new Map();
    sorted.forEach((r) => {
      const raw = groupBy === 'date' ? r.examDate : groupBy === 'group' ? r.studentGroupCode : r.instructorName;
      const key = raw || '—';
      if (!map.has(key)) map.set(key, []);
      map.get(key).push(r);
    });
    return Array.from(map.entries()).map(([label, blockRows]) => ({ key: label, label, rows: blockRows }));
  }, [sorted, groupBy]);

  // Haftalık grid için sınav kayıtlarını WeeklyGrid biçimine eşle (gün + saat + ders + derslik + tarih).
  const gridItems = useMemo(() => (view?.items || []).map((it) => ({
    entryId: it.examSessionId,
    examSessionId: it.examSessionId,
    examDate: it.examDate,
    timeSlotId: it.timeSlotId,
    day: it.dayOfWeek,
    timeRange: `${String(it.startTime || '').slice(0, 5)}-${String(it.endTime || '').slice(0, 5)}`,
    courseCode: it.courseCode,
    courseName: `${it.courseName}${it.examDate ? ' · ' + it.examDate : ''}`,
    instructorName: it.instructorName,
    studentGroupCode: it.studentGroupCode,
    roomCode: (it.rooms || []).map((r) => r.roomCode).join(', '),
  })), [view]);

  const handleExport = async (type) => {
    if (!result?.scenarioId) return;
    try {
      const params = { scenarioId: result.scenarioId, viewType };
      if (viewType !== 'all' && filterId) params.filterId = filterId;
      const res = type === 'pdf' ? await examsApi.exportPdf(params) : await examsApi.exportExcel(params);
      downloadBlob(res.data, `sinav-programi-${result.scenarioId}.${type === 'pdf' ? 'pdf' : 'xlsx'}`);
    } catch (error) {
      toast.error(error.friendlyMessage || t('pages.scheduleView.exportError'));
    }
  };

  // Ekrandaki haftalık ızgaranın aynısını yazdırılabilir HTML tablo olarak indir.
  const handleDownloadGrid = () => {
    if (!view) return;
    downloadScheduleGrid({
      title: result?.name || t('pages.examSchedule.title'),
      subtitle: `${t('pages.examSchedule.scenarioId')}: ${result?.scenarioId ?? ''}`,
      items: gridItems,
      timeSlots,
      translateDay: translateDayOfWeek,
      fileName: `sinav-programi-${result?.scenarioId || 'view'}.html`,
    });
  };

  const noSelection = selectedOfferingIds.length === 0;

  return (
    <div className="page-container animate-fade-in">
      <div className="page-header">
        <div>
          <h1 className="page-title">{t('pages.examSchedule.title')}</h1>
          <p className="page-subtitle">{t('pages.examSchedule.subtitle')}</p>
        </div>
        <div className="page-actions">
          <button className="btn btn-secondary" disabled={!semesterId || noSelection} onClick={() => handlePreflight()}>
            <HiOutlineCheckCircle /> {t('pages.examSchedule.preflight')}
          </button>
          <button className="btn btn-primary" onClick={handleSolve} disabled={solving || !semesterId || noSelection}>
            <HiOutlineLightningBolt /> {solving ? t('pages.examSchedule.solving') : t('pages.examSchedule.solve')}
          </button>
          {result && (
            <button className="btn btn-secondary" onClick={handleAssignProctors} disabled={assigning}>
              <HiOutlineUserGroup /> {assigning ? t('pages.examSchedule.assigningProctors') : t('pages.examSchedule.assignProctors')}
            </button>
          )}
        </div>
      </div>

      {/* Kayıtlı sınav programını isminden seç ve görüntüle — formu kaydırmadan erişilsin diye en üstte */}
      {scenarios.length > 0 && (
        <div className="filter-bar">
          <div className="filter-bar__field filter-bar__field--wide">
            <label className="filter-bar__label" htmlFor="es-scenario">{t('pages.examSchedule.selectScenario')}</label>
            <div style={{ display: 'flex', gap: 'var(--space-2)' }}>
              <select id="es-scenario" className="form-select" style={{ flex: 1, minWidth: 0 }} value={result?.scenarioId ?? ''} onChange={(e) => selectScenario(e.target.value)}>
                <option value="">{t('pages.examSchedule.selectScenarioPlaceholder')}</option>
                {scenarios.map((s) => (
                  <option key={s.scenarioId} value={s.scenarioId}>{scenarioLabel(s)}</option>
                ))}
              </select>
              {result?.scenarioId && (
                <button
                  className="btn btn-ghost btn-icon"
                  style={{ color: 'var(--error-500)' }}
                  onClick={removeSelectedScenario}
                  title={t('common.delete')}
                  aria-label={t('common.delete')}
                >
                  <HiOutlineTrash />
                </button>
              )}
            </div>
          </div>
        </div>
      )}

      {/* Dönem + Sınav (ders) seçimi */}
      <div className="card" style={{ marginBottom: 'var(--space-4)', display: 'grid', gap: 'var(--space-4)' }}>
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(220px, 1fr))', gap: 'var(--space-4)' }}>
          <div className="form-group">
            <label className="form-label" htmlFor="es-semester">{t('common.semester')}</label>
            <select id="es-semester" className="form-select" value={semesterId} onChange={(e) => setSemesterId(e.target.value)}>
              <option value="">{t('pages.examSchedule.selectSemester')}</option>
              {semesters.map((semester) => (
                <option key={semester.id} value={semester.id}>{semester.name}</option>
              ))}
            </select>
          </div>

          <div className="form-group">
            <label className="form-label" htmlFor="es-department">{t('common.department', {}, 'Bölüm')}</label>
            <select
              id="es-department"
              className="form-select"
              value={departmentId}
              onChange={(e) => { setDepartmentId(e.target.value); setSelectedOfferingIds([]); }}
            >
              <option value="">{t('common.allDepartments', {}, 'Tüm Bölümler')}</option>
              {departments.map((dept) => (
                <option key={dept.id} value={dept.id}>{[dept.code, dept.name].filter(Boolean).join(' - ')}</option>
              ))}
            </select>
          </div>

          <div className="form-group">
            <label className="form-label" htmlFor="es-name">{t('pages.examSchedule.scheduleName')}</label>
            <input
              id="es-name"
              className="form-input"
              type="text"
              value={scheduleName}
              onChange={(e) => setScheduleName(e.target.value)}
              placeholder={t('pages.examSchedule.scheduleNamePlaceholder')}
              maxLength={200}
            />
          </div>
        </div>

        <div className="form-group">
          <label className="form-label">{t('pages.examSchedule.selectExams')}</label>
          <p className="form-hint" style={{ marginBottom: 'var(--space-2)' }}>{t('pages.examSchedule.selectExamsHint')}</p>
          <SelectionPresets
            storageScope="exam"
            termId={semesterId}
            value={selectedOfferingIds}
            onApply={setSelectedOfferingIds}
          />
          <div style={{ marginTop: 'var(--space-3)' }}>
            <OfferingPicker termId={semesterId} departmentId={departmentId} value={selectedOfferingIds} onChange={setSelectedOfferingIds} />
          </div>
        </div>
      </div>

      {/* Solve Parameters */}
      <div className="card" style={{ marginBottom: 'var(--space-4)', display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(200px, 1fr))', gap: 'var(--space-4)' }}>
        <div className="form-group">
          <label className="form-label">{t('pages.examSchedule.startDate')}</label>
          <input type="date" className="form-input" value={startDate} onChange={(e) => setStartDate(e.target.value)} />
        </div>
        <div className="form-group">
          <label className="form-label">{t('pages.examSchedule.endDate')}</label>
          <input type="date" className="form-input" value={endDate} onChange={(e) => setEndDate(e.target.value)} />
        </div>
        <div className="form-group">
          <label className="form-label">{t('pages.examSchedule.minGap')}</label>
          <input type="number" className="form-input" min="0" max="7" value={minGapDays} onChange={(e) => setMinGapDays(e.target.value)} />
        </div>
        <div className="form-group">
          <label className="form-label">{t('pages.examSchedule.examTypeLabel', {}, 'Sınav Türü')}</label>
          <select className="form-select" value={examType} onChange={(e) => setExamType(e.target.value)}>
            <option value="Vize">{t('pages.examSchedule.examTypeVize', {}, 'Vize')}</option>
            <option value="Final">{t('pages.examSchedule.examTypeFinal', {}, 'Final')}</option>
            <option value="Butunleme">{t('pages.examSchedule.examTypeButunleme', {}, 'Bütünleme')}</option>
          </select>
        </div>
      </div>

      {/* Preflight Result */}
      {(preflight || checkingPreflight) && (
        <div className="card" style={{ marginBottom: 'var(--space-4)' }}>
          <h3 style={{ marginBottom: 'var(--space-3)', display: 'flex', alignItems: 'center', gap: 'var(--space-2)' }}>
            {t('pages.examSchedule.preflightResult')}
            {checkingPreflight && <span className="form-hint" style={{ fontWeight: 400 }}>· {t('pages.examSchedule.checkingPreflight')}</span>}
          </h3>
          {preflight && (preflight.canSolve ? (
            <div style={{ color: 'var(--success-600)', fontWeight: 600 }}>{t('pages.examSchedule.ready')}</div>
          ) : (
            <ul style={{ color: 'var(--error-600)', paddingLeft: 'var(--space-4)' }}>
              {preflight.issues?.map((issue, idx) => (
                <li key={idx}>{issue.message}</li>
              ))}
            </ul>
          ))}
        </div>
      )}

      {/* Solve Result */}
      {result && (
        <div className="summary-strip">
          {result.name && <span className="summary-strip__item"><strong>{result.name}</strong></span>}
          <span className={`badge ${result.isFeasible ? 'badge-success' : 'badge-error'}`}>
            {t('pages.examSchedule.feasible')}: {result.isFeasible ? t('common.yes') : t('common.no')}
          </span>
          <span className="summary-strip__item">{t('pages.examSchedule.scenarioId')}: <strong>#{result.scenarioId}</strong></span>
          <span className="summary-strip__item">{t('pages.examSchedule.totalExams')}: <strong>{result.totalExams}</strong></span>
          <span className="summary-strip__item">{t('pages.examSchedule.assigned')}: <strong>{result.assignedExams}</strong></span>
          {result.totalRoomAllocations != null && (
            <span className="summary-strip__item">{t('pages.examSchedule.roomAllocations')}: <strong>{result.totalRoomAllocations}</strong></span>
          )}
          {result.solveDuration != null && (
            <span className="summary-strip__item">{t('pages.examSchedule.solveDuration')}: <strong>{Number(result.solveDuration).toFixed(2)} sn</strong></span>
          )}
        </div>
      )}

      {/* Proctor Assignment Result */}
      {proctorResult && (
        <div className="card" style={{ marginBottom: 'var(--space-4)' }}>
          <h3 style={{ marginBottom: 'var(--space-3)' }}>{t('pages.examSchedule.proctorResultTitle')}</h3>
          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(160px, 1fr))', gap: 'var(--space-3)' }}>
            <div><strong>{t('pages.examSchedule.totalRooms')}:</strong> {proctorResult.totalRooms}</div>
            <div><strong>{t('pages.examSchedule.totalProctors')}:</strong> {proctorResult.assignedProctors}</div>
            <div><strong>{t('pages.examSchedule.chiefProctors')}:</strong> {proctorResult.chiefProctors}</div>
            <div><strong>{t('pages.examSchedule.regularProctors')}:</strong> {proctorResult.regularProctors}</div>
          </div>
          {proctorResult.warnings?.length > 0 && (
            <ul style={{ color: 'var(--warning-600)', paddingLeft: 'var(--space-4)', marginTop: 'var(--space-3)' }}>
              {proctorResult.warnings.map((w, idx) => <li key={idx}>{w}</li>)}
            </ul>
          )}
        </div>
      )}

      {/* View Filter + Grouping */}
      {result && (
        <div className="card" style={{ marginBottom: 'var(--space-4)', display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(200px, 1fr))', gap: 'var(--space-4)' }}>
          <div className="form-group">
            <label className="form-label">{t('pages.scheduleView.viewType')}</label>
            <select className="form-select" value={viewType} onChange={(e) => { setViewType(e.target.value); setFilterId(''); }}>
              <option value="all">{t('pages.scheduleView.all')}</option>
              <option value="department">{t('pages.scheduleView.department')}</option>
              <option value="group">{t('pages.scheduleView.group')}</option>
              <option value="instructor">{t('pages.scheduleView.instructor')}</option>
              <option value="room">{t('pages.scheduleView.room')}</option>
            </select>
          </div>
          {viewType !== 'all' && (
            <div className="form-group">
              <label className="form-label">{t('common.filter')}</label>
              <select className="form-select" value={filterId} onChange={(e) => setFilterId(e.target.value)}>
                <option value="">{t('pages.scheduleView.selectItem')}</option>
                {currentOptions.map((item) => (
                  <option key={item.value} value={item.value}>{item.label}</option>
                ))}
              </select>
            </div>
          )}
          <div className="form-group">
            <label className="form-label">{t('pages.examSchedule.groupBy')}</label>
            <select className="form-select" value={groupBy} onChange={(e) => setGroupBy(e.target.value)}>
              <option value="none">{t('pages.examSchedule.groupByNone')}</option>
              <option value="date">{t('pages.examSchedule.groupByDate')}</option>
              <option value="group">{t('pages.examSchedule.groupByGroup')}</option>
              <option value="instructor">{t('pages.examSchedule.groupByInstructor')}</option>
            </select>
          </div>
        </div>
      )}

      {/* Görünüm geçişi (haftalık çizelge / liste) + dışa aktarma */}
      {view && (
        <div style={{ display: 'flex', justifyContent: 'flex-end', gap: 'var(--space-2)', marginBottom: 'var(--space-3)' }}>
          <div style={{ display: 'flex', border: '1px solid var(--border-color)', borderRadius: 'var(--radius-md)', overflow: 'hidden' }}>
            <button className={`btn btn-sm ${displayMode === 'grid' ? 'btn-primary' : 'btn-ghost'}`} onClick={() => setDisplayMode('grid')} title={t('pages.scheduleView.gridView')} style={{ borderRadius: 0 }}><HiOutlineViewGrid /></button>
            <button className={`btn btn-sm ${displayMode === 'list' ? 'btn-primary' : 'btn-ghost'}`} onClick={() => setDisplayMode('list')} title={t('pages.scheduleView.tableView')} style={{ borderRadius: 0 }}><HiOutlineViewList /></button>
          </div>
          <button className="btn btn-secondary btn-sm" onClick={handleDownloadGrid}><HiOutlineTable /> {t('pages.scheduleView.downloadTable', {}, 'Tablo')}</button>
          <button className="btn btn-secondary btn-sm" onClick={() => handleExport('pdf')}><HiOutlineDownload /> {t('common.pdf')}</button>
          <button className="btn btn-primary btn-sm" onClick={() => handleExport('excel')}><HiOutlineDownload /> {t('common.excel')}</button>
        </div>
      )}

      {/* Sonuç: haftalık grid veya alt alta liste */}
      {view && displayMode === 'grid' && (
        <WeeklyGrid items={gridItems} timeSlots={timeSlots} translateDay={translateDayOfWeek} onCellClick={openMove} editable />
      )}
      {view && displayMode === 'list' && groupedBlocks.map((block) => (
        <div key={block.key} style={{ marginBottom: 'var(--space-4)' }}>
          {block.label && (
            <h4 style={{ margin: 'var(--space-2) 0', color: 'var(--text-secondary)' }}>
              {block.label} <span className="form-hint">({block.rows.length})</span>
            </h4>
          )}
          <DataTable
            columns={columns}
            data={block.rows}
            totalCount={block.rows.length}
            pageSize={9999}
            sortBy={sortBy}
            sortDir={sortDir}
            onSort={onSort}
          />
        </div>
      ))}

      {/* Sınav oturumu taşıma penceresi */}
      <Modal
        isOpen={moveModalOpen}
        onClose={() => setMoveModalOpen(false)}
        title={t('pages.examSchedule.moveExam', {}, 'Sınavı Taşı')}
        footer={(
          <>
            <button className="btn btn-secondary" onClick={() => setMoveModalOpen(false)}>{t('common.cancel')}</button>
            <button className="btn btn-primary" onClick={submitMove}>{t('pages.scheduleView.validateAndSave', {}, 'Kaydet')}</button>
          </>
        )}
      >
        {moveTarget && (
          <div style={{ marginBottom: 'var(--space-4)', padding: 'var(--space-3)', background: 'var(--bg-secondary)', borderRadius: 'var(--radius-md)' }}>
            <strong>{moveTarget.courseCode}</strong> — {moveTarget.courseName}
            <div style={{ fontSize: 'var(--font-xs)', color: 'var(--text-secondary)', marginTop: 'var(--space-1)' }}>
              {moveTarget.studentGroupCode} | {moveTarget.examType} | {moveTarget.examDate}
            </div>
          </div>
        )}
        <div style={{ display: 'grid', gap: 'var(--space-4)' }}>
          <div className="form-group">
            <label className="form-label">{t('pages.examSchedule.date')}</label>
            <input type="date" className="form-input" value={moveForm.newDate} onChange={(e) => setMoveForm((p) => ({ ...p, newDate: e.target.value }))} />
          </div>
          <div className="form-group">
            <label className="form-label">{t('pages.examSchedule.time')}</label>
            <select className="form-select" value={moveForm.newTimeSlotId} onChange={(e) => setMoveForm((p) => ({ ...p, newTimeSlotId: e.target.value }))}>
              <option value="">{t('pages.scheduleView.selectSlot', {}, 'Zaman dilimi seçin')}</option>
              {timeSlots.map((slot) => (
                <option key={slot.id} value={slot.id}>{translateDayOfWeek(slot.dayOfWeek)} - {String(slot.startTime).slice(0, 5)} / {String(slot.endTime).slice(0, 5)}</option>
              ))}
            </select>
          </div>
        </div>
      </Modal>
    </div>
  );
}
