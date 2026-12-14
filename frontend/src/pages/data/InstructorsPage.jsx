import { useEffect, useMemo, useRef, useState } from 'react';
import { HiOutlineCalendar, HiOutlinePlus, HiOutlineTrash, HiOutlineViewGrid, HiOutlineViewList } from 'react-icons/hi';
import instructorsApi from '../../api/instructorsApi';
import departmentsApi from '../../api/departmentsApi';
import timeSlotsApi from '../../api/timeSlotsApi';
import semestersApi from '../../api/semestersApi';
import DataTable from '../../components/common/DataTable';
import Modal from '../../components/common/Modal';
import ConfirmDialog from '../../components/common/ConfirmDialog';
import AvailabilityGrid from '../../components/common/AvailabilityGrid';
import { useToast } from '../../components/common/Toast';
import { useAuth } from '../../context/AuthContext';
import { useLanguage } from '../../context/LanguageContext';
import { isValidEmail } from '../../utils/validation';

const emptyForm = { title: '', firstName: '', lastName: '', email: '', departmentId: '' };
const emptyAvailability = { timeSlotId: '', semesterId: '', status: 'Available' };
const STATUS_LABELS = { Available: 'available', Unavailable: 'unavailable', Preferred: 'preferred' };

export default function InstructorsPage() {
  const toast = useToast();
  const { user } = useAuth();
  const { t, translateDayOfWeek } = useLanguage();
  const [instructors, setInstructors] = useState([]);
  const [departments, setDepartments] = useState([]);
  const [timeSlots, setTimeSlots] = useState([]);
  const [semesters, setSemesters] = useState([]);
  const [selectedInstructor, setSelectedInstructor] = useState(null);
  const [availability, setAvailability] = useState([]);
  const [availabilityForm, setAvailabilityForm] = useState(emptyAvailability);
  const [availabilityModalOpen, setAvailabilityModalOpen] = useState(false);
  const [modalOpen, setModalOpen] = useState(false);
  const [confirmOpen, setConfirmOpen] = useState(false);
  const [editItem, setEditItem] = useState(null);
  const [deleteItem, setDeleteItem] = useState(null);
  const [form, setForm] = useState(emptyForm);
  const [availDisplayMode, setAvailDisplayMode] = useState('grid');
  const [gridSemesterId, setGridSemesterId] = useState('');
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const savingRef = useRef(false);
  const [deleting, setDeleting] = useState(false);
  const deletingRef = useRef(false);

  const load = async () => {
    try {
      setLoading(true);
      const [departmentsRes, timeSlotsRes, semestersRes] = await Promise.all([
        departmentsApi.getAll().catch(() => ({ data: [] })),
        timeSlotsApi.getAll().catch(() => ({ data: [] })),
        semestersApi.getAll().catch(() => ({ data: [] })),
      ]);
      setDepartments(departmentsRes.data || []);
      setTimeSlots(timeSlotsRes.data || []);
      setSemesters(semestersRes.data || []);

      if (user?.role === 'Instructor' && user.instructorId) {
        const [instructorRes, availabilityRes] = await Promise.all([
          instructorsApi.getById(user.instructorId),
          instructorsApi.getMyAvailability(),
        ]);
        setInstructors([instructorRes.data]);
        setSelectedInstructor(instructorRes.data);
        setAvailability(availabilityRes.data || []);
      } else {
        const instructorsRes = await instructorsApi.getAll();
        setInstructors(instructorsRes.data || []);
      }
    } catch (error) {
      toast.error(error.friendlyMessage || t('common.loadError'));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    load();
  }, [user]);

  const columns = useMemo(() => [
    { key: 'fullName', label: t('pages.data.instructors.name'), sortable: true },
    { key: 'title', label: t('pages.data.instructors.titleLabel'), sortable: true },
    { key: 'email', label: t('pages.data.instructors.email'), sortable: true },
    { key: 'departmentName', label: t('pages.data.instructors.department'), sortable: true },
    {
      key: 'availability',
      label: t('pages.data.instructors.availability'),
      render: (_, row) => (
        <button className="btn btn-ghost btn-sm" onClick={(event) => { event.stopPropagation(); openAvailability(row); }}>
          <HiOutlineCalendar />
        </button>
      ),
    },
  ], [availability, t]);

  const openAvailability = async (row) => {
    try {
      setSelectedInstructor(row);
      const res = user?.role === 'Instructor' ? await instructorsApi.getMyAvailability() : await instructorsApi.getAvailability(row.id);
      setAvailability(res.data || []);
      const activeSem = semesters.find((s) => s.isActive);
      if (activeSem) setGridSemesterId(String(activeSem.id));
      setAvailabilityModalOpen(true);
    } catch (error) {
      toast.error(error.friendlyMessage || t('pages.data.instructors.availabilityLoadError'));
    }
  };

  const saveInstructor = async () => {
    if (savingRef.current) return; // çift-submit guard (EntityCrudPage deseni)
    // Zorunlu alan kontrolü: ad/soyad/bölüm boşsa backend 400'üne güvenmek yerine erken uyar.
    if (!form.firstName || !form.lastName || !form.departmentId) {
      const names = [
        !form.firstName ? t('pages.data.instructors.firstName') : null,
        !form.lastName ? t('pages.data.instructors.lastName') : null,
        !form.departmentId ? t('pages.data.instructors.department') : null,
      ].filter(Boolean).join(', ');
      toast.error(t('common.requiredFields', { fields: names }, `Zorunlu alanlar: ${names}`));
      return;
    }
    // E-posta zorunlu ve geçerli formatta olmalı (backend [Required, EmailAddress] ile tutarlı). (Denetim: VAL-EMAIL)
    if (!isValidEmail(form.email)) {
      toast.error(t('pages.data.instructors.invalidEmail', {}, 'Geçerli bir e-posta adresi girin.'));
      return;
    }
    savingRef.current = true;
    setSaving(true);
    try {
      const payload = { ...form, departmentId: Number(form.departmentId) };
      if (editItem) {
        await instructorsApi.update(editItem.id, payload);
      } else {
        await instructorsApi.create(payload);
      }
      setModalOpen(false);
      setEditItem(null);
      setForm(emptyForm);
      await load();
      toast.success(t('pages.data.instructors.saveSuccess'));
    } catch (error) {
      toast.error(error.friendlyMessage || t('pages.data.instructors.saveError'));
    } finally {
      savingRef.current = false;
      setSaving(false);
    }
  };

  const removeInstructor = async () => {
    if (deletingRef.current) return; // çift-submit guard
    deletingRef.current = true;
    setDeleting(true);
    try {
      await instructorsApi.delete(deleteItem.id);
      setConfirmOpen(false);
      setDeleteItem(null);
      await load();
      toast.success(t('pages.data.instructors.deleteSuccess'));
    } catch (error) {
      toast.error(error.friendlyMessage || t('pages.data.instructors.deleteError'));
    } finally {
      deletingRef.current = false;
      setDeleting(false);
    }
  };

  const addAvailabilityItem = () => {
    const semId = availabilityForm.semesterId || gridSemesterId;
    if (!availabilityForm.timeSlotId || !semId) {
      toast.warning(t('pages.data.instructors.selectSemesterAndSlot'));
      return;
    }
    setAvailability((prev) => [...prev, { ...availabilityForm, timeSlotId: Number(availabilityForm.timeSlotId), semesterId: Number(semId) }]);
    setAvailabilityForm(emptyAvailability);
  };

  const saveAvailability = async () => {
    try {
      if (user?.role === 'Instructor') {
        await instructorsApi.updateMyAvailability(availability);
      } else {
        await instructorsApi.updateAvailability(selectedInstructor.id, availability);
      }
      setAvailabilityModalOpen(false);
      toast.success(t('pages.data.instructors.availabilityUpdated'));
    } catch (error) {
      toast.error(error.friendlyMessage || t('pages.data.instructors.availabilityUpdateError'));
    }
  };

  return (
    <div className="page-container animate-fade-in">
      <div className="page-header">
        <div>
          <h1 className="page-title">{t('pages.data.instructors.title')}</h1>
          <p className="page-subtitle">{t('pages.data.instructors.subtitle')}</p>
        </div>
        {user?.role !== 'Instructor' && (
          <div className="page-actions">
            <button className="btn btn-primary" onClick={() => { setEditItem(null); setForm(emptyForm); setModalOpen(true); }}>
              <HiOutlinePlus /> {t('pages.data.instructors.newInstructor')}
            </button>
          </div>
        )}
      </div>

      <DataTable
        columns={[
          ...columns,
          ...(user?.role === 'Instructor' ? [] : [{
            key: 'rowActions',
            label: t('common.actions') || 'İşlemler',
            render: (_, row) => (
              <div style={{ display: 'flex', gap: 4 }}>
                <button className="btn btn-ghost btn-sm" onClick={(event) => { event.stopPropagation(); setEditItem(row); setForm({ ...row, departmentId: String(row.departmentId) }); setModalOpen(true); }}>
                  {t('common.edit')}
                </button>
                <button className="btn btn-ghost btn-sm" style={{ color: 'var(--error-500)' }} onClick={(event) => { event.stopPropagation(); setDeleteItem(row); setConfirmOpen(true); }}>
                  {t('common.delete')}
                </button>
              </div>
            ),
          }]),
        ]}
        data={instructors}
        totalCount={instructors.length}
        loading={loading}
      />

      <Modal
        isOpen={modalOpen}
        onClose={() => setModalOpen(false)}
        title={editItem ? t('pages.data.instructors.editInstructor') : t('pages.data.instructors.newInstructor')}
        footer={(
          <>
            <button className="btn btn-secondary" onClick={() => setModalOpen(false)} disabled={saving}>{t('common.cancel')}</button>
            <button className="btn btn-primary" onClick={saveInstructor} disabled={saving}>{t('common.save')}</button>
          </>
        )}
      >
        <div style={{ display: 'grid', gap: 'var(--space-4)' }}>
          <div className="form-group"><label className="form-label">{t('pages.data.instructors.titleLabel')}</label><input className="form-input" value={form.title} onChange={(e) => setForm((prev) => ({ ...prev, title: e.target.value }))} /></div>
          <div className="form-group"><label className="form-label">{t('pages.data.instructors.firstName')}</label><input className="form-input" value={form.firstName} onChange={(e) => setForm((prev) => ({ ...prev, firstName: e.target.value }))} /></div>
          <div className="form-group"><label className="form-label">{t('pages.data.instructors.lastName')}</label><input className="form-input" value={form.lastName} onChange={(e) => setForm((prev) => ({ ...prev, lastName: e.target.value }))} /></div>
          <div className="form-group"><label className="form-label">{t('pages.data.instructors.email')}</label><input type="email" className="form-input" value={form.email} onChange={(e) => setForm((prev) => ({ ...prev, email: e.target.value }))} required /></div>
          <div className="form-group">
            <label className="form-label">{t('pages.data.instructors.department')}</label>
            <select className="form-select" value={form.departmentId} onChange={(e) => setForm((prev) => ({ ...prev, departmentId: e.target.value }))}>
              <option value="">{t('common.select')}</option>
              {departments.map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}
            </select>
          </div>
        </div>
      </Modal>

      <Modal
        isOpen={availabilityModalOpen}
        onClose={() => setAvailabilityModalOpen(false)}
        title={t('pages.data.instructors.availabilityTitle', { name: selectedInstructor?.fullName || '' })}
        footer={(
          <>
            <button className="btn btn-secondary" onClick={() => setAvailabilityModalOpen(false)}>{t('common.cancel')}</button>
            <button className="btn btn-primary" onClick={saveAvailability}>{t('pages.data.instructors.saveAvailability')}</button>
          </>
        )}
      >
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 'var(--space-4)' }}>
          <select className="form-select" style={{ maxWidth: 220 }} value={gridSemesterId} onChange={(e) => setGridSemesterId(e.target.value)}>
            <option value="">{t('pages.data.instructors.semester')}</option>
            {semesters.map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}
          </select>
          <div style={{ display: 'flex', border: '1px solid var(--border-color)', borderRadius: 'var(--radius-md)', overflow: 'hidden' }}>
            <button className={`btn btn-sm ${availDisplayMode === 'grid' ? 'btn-primary' : 'btn-ghost'}`} onClick={() => setAvailDisplayMode('grid')} style={{ borderRadius: 0 }}><HiOutlineViewGrid /></button>
            <button className={`btn btn-sm ${availDisplayMode === 'list' ? 'btn-primary' : 'btn-ghost'}`} onClick={() => setAvailDisplayMode('list')} style={{ borderRadius: 0 }}><HiOutlineViewList /></button>
          </div>
        </div>

        {availDisplayMode === 'grid' ? (
          <AvailabilityGrid
            timeSlots={timeSlots}
            availability={availability}
            semesterId={gridSemesterId}
            onChange={setAvailability}
            translateDay={translateDayOfWeek}
            translateStatus={(s) => t(`common.${STATUS_LABELS[s] || s.toLowerCase()}`, {}, s)}
          />
        ) : (
          <div style={{ display: 'grid', gap: 'var(--space-4)' }}>
            <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr auto', gap: 'var(--space-3)' }}>
              <select className="form-select" value={availabilityForm.timeSlotId} onChange={(e) => setAvailabilityForm((prev) => ({ ...prev, timeSlotId: e.target.value }))}>
                <option value="">{t('pages.data.instructors.timeSlot')}</option>
                {timeSlots.map((item) => <option key={item.id} value={item.id}>{translateDayOfWeek(item.dayOfWeek)} {item.startTime} - {item.endTime}</option>)}
              </select>
              <select className="form-select" value={availabilityForm.status} onChange={(e) => setAvailabilityForm((prev) => ({ ...prev, status: e.target.value }))}>
                <option value="Available">{t('common.available')}</option>
                <option value="Unavailable">{t('common.unavailable')}</option>
                <option value="Preferred">{t('common.preferred')}</option>
              </select>
              <button className="btn btn-primary" onClick={() => { setAvailabilityForm((prev) => ({ ...prev, semesterId: gridSemesterId })); addAvailabilityItem(); }}>{t('common.add')}</button>
            </div>

            <div style={{ display: 'grid', gap: 'var(--space-3)' }}>
              {availability.filter((item) => !gridSemesterId || String(item.semesterId) === String(gridSemesterId)).map((item, index) => (
                <div key={`${item.timeSlotId}-${item.semesterId}-${index}`} style={{ display: 'grid', gridTemplateColumns: '1fr 1fr auto', gap: 'var(--space-3)', alignItems: 'center', border: '1px solid var(--border-color)', borderRadius: 'var(--radius-lg)', padding: 'var(--space-3)' }}>
                  <div>{(() => {
                    const sem = semesters.find((s) => String(s.id) === String(item.semesterId));
                    const ts = timeSlots.find((x) => String(x.id) === String(item.timeSlotId));
                    const semLabel = sem ? sem.name : t('pages.data.instructors.semester');
                    const tsLabel = ts ? `${translateDayOfWeek(ts.dayOfWeek)} ${ts.startTime} - ${ts.endTime}` : t('pages.data.instructors.timeSlot');
                    return `${semLabel} — ${tsLabel}`;
                  })()}</div>
                  <div>{t(`common.${String(item.status || '').toLowerCase()}`, {}, item.status)}</div>
                  <button className="btn btn-ghost btn-sm" onClick={() => setAvailability((prev) => prev.filter((_, currentIndex) => currentIndex !== index))}>
                    <HiOutlineTrash />
                  </button>
                </div>
              ))}
              {availability.length === 0 && <div className="datatable-empty">{t('pages.data.instructors.noAvailability')}</div>}
            </div>
          </div>
        )}
      </Modal>

      <ConfirmDialog isOpen={confirmOpen} onClose={() => setConfirmOpen(false)} onConfirm={removeInstructor} message={t('entityCrud.deleteSelected')} loading={deleting} />
    </div>
  );
}
