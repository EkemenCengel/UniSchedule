import { useEffect, useRef, useState } from 'react';
import { HiOutlineLightningBolt, HiOutlineRefresh, HiOutlineSave, HiOutlineCheckCircle } from 'react-icons/hi';
import scheduleApi from '../api/scheduleApi';
import academicTermsApi from '../api/academicTermsApi';
import departmentsApi from '../api/departmentsApi';
import OfferingPicker from '../components/common/OfferingPicker';
import SelectionPresets from '../components/common/SelectionPresets';
import { useToast } from '../components/common/Toast';
import { useLanguage } from '../context/LanguageContext';

export default function ScheduleSolvePage() {
  const toast = useToast();
  const { t } = useLanguage();
  const [semesterId, setSemesterId] = useState('');
  const [scheduleName, setScheduleName] = useState('');
  const [semesters, setSemesters] = useState([]);
  const [departments, setDepartments] = useState([]);
  const [departmentId, setDepartmentId] = useState(''); // '' → tüm bölümler
  const [selectedOfferingIds, setSelectedOfferingIds] = useState([]);
  const [preflight, setPreflight] = useState([]);
  const [checkingPreflight, setCheckingPreflight] = useState(false);
  const [summary, setSummary] = useState(null);
  const [loading, setLoading] = useState(false);
  const [publishAfterSolve, setPublishAfterSolve] = useState(false);
  const previewTimer = useRef(null);
  const preflightSeq = useRef(0); // monotonic token to drop stale out-of-order preflight responses

  useEffect(() => {
    const load = async () => {
      try {
        const [allTerms, activeTerm, status, depts] = await Promise.all([
          academicTermsApi.getAll(),
          academicTermsApi.getActive().catch(() => ({ data: null })),
          scheduleApi.getStatus().catch(() => ({ data: null })),
          departmentsApi.getAll().catch(() => ({ data: [] })),
        ]);
        setSemesters(allTerms.data || []);
        setSemesterId(String(activeTerm.data?.id || ''));
        setSummary(status.data || null);
        setDepartments(depts.data || []);
      } catch (error) {
        toast.error(error.friendlyMessage || t('common.loadError'));
      }
    };
    load();
  }, []);

  // Term değişince seçim ve ön kontrol sıfırlanır (dersler döneme özgüdür).
  // Ayrıca seçili döneme ait çizelge durumu (özet) yenilenir; böylece "Taslağı Kaydet"
  // guard'ı ("çözüm/taslak yoksa uyar") doğru dönem üzerinden çalışır, bayat özet kalmaz.
  useEffect(() => {
    setSelectedOfferingIds([]);
    setPreflight([]);
    preflightSeq.current += 1; // önceki döneme ait uçuştaki ön kontrolü geçersiz kıl
    if (!semesterId) { setSummary(null); return undefined; }
    let cancelled = false;
    scheduleApi.getStatus({ semesterId: Number(semesterId) })
      .then((res) => { if (!cancelled) setSummary(res.data || null); })
      .catch(() => { if (!cancelled) setSummary(null); });
    return () => { cancelled = true; };
  }, [semesterId]);

  const runPreflight = async ({ silent = false } = {}) => {
    if (!semesterId) return;
    if (selectedOfferingIds.length === 0) {
      if (!silent) toast.error(t('pages.scheduleSolve.noCoursesSelected'));
      preflightSeq.current += 1;
      setPreflight([]);
      return;
    }
    const seq = (preflightSeq.current += 1);
    try {
      if (silent) setCheckingPreflight(true);
      const res = await scheduleApi.preflight({ semesterId, offeringIds: selectedOfferingIds });
      if (seq !== preflightSeq.current) return; // daha yeni bir istek bunu geçersiz kıldı
      setPreflight(res.data || []);
      if (!silent && (res.data || []).length === 0) {
        toast.success(t('pages.scheduleSolve.preflightPassed'));
      }
    } catch (error) {
      if (seq !== preflightSeq.current) return;
      if (!silent) toast.error(error.friendlyMessage || t('pages.scheduleSolve.preflightFailed'));
    } finally {
      if (silent && seq === preflightSeq.current) setCheckingPreflight(false);
    }
  };

  // Canlı ön izleme: seçim değiştikçe (debounce) seçilen alt küme için ön kontrol çalıştır.
  useEffect(() => {
    if (previewTimer.current) clearTimeout(previewTimer.current);
    if (!semesterId || selectedOfferingIds.length === 0) {
      preflightSeq.current += 1;
      setPreflight([]);
      return undefined;
    }
    previewTimer.current = setTimeout(() => runPreflight({ silent: true }), 700);
    return () => { if (previewTimer.current) clearTimeout(previewTimer.current); };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [selectedOfferingIds, semesterId]);

  const solve = async () => {
    if (!semesterId) return;
    if (selectedOfferingIds.length === 0) {
      toast.error(t('pages.scheduleSolve.noCoursesSelected'));
      return;
    }
    try {
      setLoading(true);
      const res = await scheduleApi.solve({
        semesterId: Number(semesterId),
        offeringIds: selectedOfferingIds,
        publishAfterSolve,
        overwriteExistingDraft: true,
        name: scheduleName.trim() || undefined,
      });
      setSummary(res.data);
      await runPreflight({ silent: true });
      toast.success(t('pages.scheduleSolve.generated'));
    } catch (error) {
      toast.error(error.friendlyMessage || t('pages.scheduleSolve.generateError'));
    } finally {
      setLoading(false);
    }
  };

  const saveDraft = async () => {
    if (!semesterId) {
      toast.error(t('pages.scheduleSolve.selectSemester'));
      return;
    }
    // Kaydedilecek bir çözüm/çizelge yoksa (özet boş) backend'e gitmeden net uyar:
    // "taslak yok". Önceden buton her zaman aktifti ve boşken genel bir hata dönüyordu.
    if (!summary) {
      toast.warning(t('pages.scheduleSolve.noDraftToSave', {}, 'Kaydedilecek bir çözüm/taslak yok. Önce bir çizelge üretin veya seçin.'));
      return;
    }
    try {
      const res = await scheduleApi.saveDraft({ semesterId: Number(semesterId) });
      setSummary(res.data);
      toast.success(t('pages.scheduleSolve.draftReady'));
    } catch (error) {
      toast.error(error.friendlyMessage || t('pages.scheduleSolve.draftError'));
    }
  };

  const publish = async () => {
    try {
      const res = await scheduleApi.publish(summary?.scheduleId ? { scheduleId: summary.scheduleId } : { semesterId: Number(semesterId) });
      setSummary(res.data);
      toast.success(t('pages.scheduleSolve.publishSuccess'));
    } catch (error) {
      toast.error(error.friendlyMessage || t('pages.scheduleSolve.publishError'));
    }
  };

  const noSelection = selectedOfferingIds.length === 0;

  return (
    <div className="page-container animate-fade-in">
      <div className="page-header">
        <div>
          <h1 className="page-title">{t('pages.scheduleSolve.title')}</h1>
          <p className="page-subtitle">{t('pages.scheduleSolve.subtitle')}</p>
        </div>
        <div className="page-actions">
          <button className="btn btn-secondary" disabled={!semesterId || noSelection} onClick={() => runPreflight()}><HiOutlineRefresh /> {t('pages.scheduleSolve.preflight')}</button>
          <button className="btn btn-secondary" onClick={saveDraft}><HiOutlineSave /> {t('pages.scheduleSolve.saveDraft')}</button>
          <button className="btn btn-primary" disabled={loading || !semesterId || noSelection} onClick={solve}><HiOutlineLightningBolt /> {loading ? t('pages.scheduleSolve.solving') : t('pages.scheduleSolve.solve')}</button>
          <button className="btn btn-primary" disabled={!summary} onClick={publish}><HiOutlineCheckCircle /> {t('pages.scheduleSolve.publish')}</button>
        </div>
      </div>

      <div className="card" style={{ marginBottom: 'var(--space-6)', display: 'grid', gap: 'var(--space-4)' }}>
        <div className="form-group">
          <label className="form-label">{t('common.semester')}</label>
          <select className="form-select" value={semesterId} onChange={(e) => setSemesterId(e.target.value)}>
            <option value="">{t('pages.scheduleSolve.selectSemester')}</option>
            {semesters.map((semester) => (
              <option key={semester.id} value={semester.id}>{semester.name}</option>
            ))}
          </select>
        </div>

        <div className="form-group">
          <label className="form-label">{t('common.department', {}, 'Bölüm')}</label>
          <select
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
          <label className="form-label">{t('pages.scheduleSolve.scheduleName')}</label>
          <input
            className="form-input"
            type="text"
            value={scheduleName}
            onChange={(e) => setScheduleName(e.target.value)}
            placeholder={t('pages.scheduleSolve.scheduleNamePlaceholder')}
            maxLength={200}
          />
        </div>

        <div className="form-group">
          <label className="form-label">{t('pages.scheduleSolve.selectCourses')}</label>
          <p className="form-hint" style={{ marginBottom: 'var(--space-2)' }}>{t('pages.scheduleSolve.selectCoursesHint')}</p>
          <SelectionPresets
            storageScope="schedule"
            termId={semesterId}
            value={selectedOfferingIds}
            onApply={setSelectedOfferingIds}
          />
          <div style={{ marginTop: 'var(--space-3)' }}>
            <OfferingPicker termId={semesterId} departmentId={departmentId} value={selectedOfferingIds} onChange={setSelectedOfferingIds} />
          </div>
        </div>

        <div className="form-group" style={{ flexDirection: 'row', alignItems: 'center', gap: 'var(--space-2)' }}>
          <input type="checkbox" id="publishAfterSolve" checked={publishAfterSolve} onChange={(e) => setPublishAfterSolve(e.target.checked)} />
          <label htmlFor="publishAfterSolve" className="form-label" style={{ margin: 0 }}>{t('pages.scheduleSolve.publishAfterSolve')}</label>
        </div>
      </div>

      <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: 'var(--space-6)' }}>
        <div className="card">
          <h2 className="page-title" style={{ fontSize: 22, display: 'flex', alignItems: 'center', gap: 'var(--space-2)' }}>
            {t('pages.scheduleSolve.preflight')}
            {checkingPreflight && <span className="form-hint" style={{ fontWeight: 400 }}>· {t('pages.scheduleSolve.checkingPreflight')}</span>}
          </h2>
          {(preflight || []).length === 0 ? (
            <div className="datatable-empty">{noSelection ? t('pages.scheduleSolve.noCoursesSelected') : t('pages.scheduleSolve.noIssues')}</div>
          ) : (
            <div style={{ display: 'grid', gap: 'var(--space-3)' }}>
              {preflight.map((item) => (
                <div key={item.key} style={{ padding: 'var(--space-3)', border: '1px solid var(--border-color)', borderRadius: 'var(--radius-lg)' }}>
                  <strong>{item.label}</strong>
                  <div style={{ color: 'var(--text-secondary)' }}>{item.message}</div>
                </div>
              ))}
            </div>
          )}
        </div>

        <div className="card">
          <h2 className="page-title" style={{ fontSize: 22 }}>{t('pages.scheduleSolve.currentSummary')}</h2>
          {!summary ? (
            <div className="datatable-empty">{t('pages.scheduleSolve.noSummary')}</div>
          ) : (
            <div style={{ display: 'grid', gap: 'var(--space-3)' }}>
              {summary.name && <div><strong>{t('pages.scheduleSolve.scheduleName')}:</strong> {summary.name}</div>}
              <div><strong>{t('common.status')}:</strong> {summary.status}</div>
              <div><strong>{t('pages.scheduleSolve.scheduleId')}:</strong> {summary.scheduleId}</div>
              <div><strong>{t('pages.scheduleSolve.entries')}:</strong> {summary.entryCount}</div>
              <div><strong>{t('pages.scheduleSolve.hardViolations')}:</strong> {summary.hardViolations}</div>
              <div><strong>{t('pages.scheduleSolve.softScore')}:</strong> {summary.softScore}</div>
              <div><strong>{t('pages.scheduleSolve.solveTime')}:</strong> {summary.solveDuration}</div>
              <div><strong>{t('pages.scheduleSolve.publishedAt')}:</strong> {summary.publishedAt || t('pages.scheduleSolve.notPublished')}</div>
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
