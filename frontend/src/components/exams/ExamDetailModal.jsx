import { useEffect, useState } from 'react';
import {
  HiOutlineCalendar,
  HiOutlineOfficeBuilding,
  HiOutlineUserGroup,
  HiOutlinePlus,
  HiOutlineTrash,
  HiOutlineX,
  HiOutlineShieldCheck,
  HiOutlineLightningBolt,
} from 'react-icons/hi';
import Modal from '../common/Modal';
import ConfirmDialog from '../common/ConfirmDialog';
import { useToast } from '../common/Toast';
import { useLanguage } from '../../context/LanguageContext';
import examsApi from '../../api/examsApi';
import instructorsApi from '../../api/instructorsApi';
import roomsApi from '../../api/roomsApi';
import timeSlotsApi from '../../api/timeSlotsApi';

/**
 * Sweep #16 — Sınav detay modal'ı.
 *
 * Tek bir Exam için session/room/proctor CRUD akışını kapsar:
 * - Sessions listele/ekle/sil (oturum: tarih + slot)
 * - Her session için rooms listele/ekle/sil (salon + kapasite)
 * - Her room için proctors listele/ekle/sil (gözetmen + rol)
 *
 * Backend endpoint'leri zaten Sweep #2'de yazıldı; bu modal sadece UI köprüsü.
 * Cross-dept koruma backend tarafında (Mehmet başka bölümün sınavına eklemeye çalışırsa 403).
 */
export default function ExamDetailModal({ examId, isOpen, onClose }) {
  const toast = useToast();
  const { t } = useLanguage();
  const [exam, setExam] = useState(null);
  const [loading, setLoading] = useState(false);
  const [confirm, setConfirm] = useState(null); // { message, onConfirm }

  // Lookups
  const [instructors, setInstructors] = useState([]);
  const [rooms, setRooms] = useState([]);
  const [timeSlots, setTimeSlots] = useState([]);

  // Inline mini-form state
  const [newSession, setNewSession] = useState({ examDate: '', timeSlotId: '' });
  const [newRoomBySession, setNewRoomBySession] = useState({}); // { [sessionId]: { roomId, allocatedStudents } }
  const [newProctorByRoom, setNewProctorByRoom] = useState({}); // { [roomId]: { instructorId, role } }

  // Sınav detayını ve lookup'ları her açılışta çek
  useEffect(() => {
    if (!isOpen || !examId) return;
    const load = async () => {
      setLoading(true);
      try {
        const [examRes, instRes, roomRes, tsRes] = await Promise.all([
          examsApi.getById(examId),
          instructorsApi.getAll().catch(() => ({ data: [] })),
          roomsApi.getAll().catch(() => ({ data: [] })),
          timeSlotsApi.getAll().catch(() => ({ data: [] })),
        ]);
        setExam(examRes.data);
        setInstructors(instRes.data || []);
        setRooms(roomRes.data || []);
        setTimeSlots(tsRes.data || []);
      } catch (error) {
        toast.error(error.friendlyMessage || t('examDetail.loadError') || 'Sınav detayı yüklenemedi.');
      } finally {
        setLoading(false);
      }
    };
    load();
  }, [examId, isOpen]);

  const refreshExam = async () => {
    if (!examId) return;
    try {
      const res = await examsApi.getById(examId);
      setExam(res.data);
    } catch (error) {
      toast.error(error.friendlyMessage || t('examDetail.loadError') || 'Sınav detayı yüklenemedi.');
    }
  };

  // ─── Session CRUD ──────────────────────────────────────────────────
  const handleAddSession = async () => {
    if (!newSession.examDate || !newSession.timeSlotId) {
      toast.error(t('examDetail.sessionFieldsRequired') || 'Tarih ve saat gereklidir.');
      return;
    }
    try {
      await examsApi.createSession({
        examId: exam.id,
        scenarioId: 0, // manuel; solver tarafından doldurulmadığı için 0
        examDate: newSession.examDate,
        timeSlotId: Number(newSession.timeSlotId),
      });
      toast.success(t('examDetail.sessionAdded') || 'Oturum eklendi.');
      setNewSession({ examDate: '', timeSlotId: '' });
      await refreshExam();
    } catch (error) {
      toast.error(error.friendlyMessage || t('examDetail.sessionAddError') || 'Oturum eklenemedi.');
    }
  };

  const doDeleteSession = async (sessionId) => {
    try {
      await examsApi.deleteSession(sessionId);
      toast.success(t('examDetail.sessionDeleted') || 'Oturum silindi.');
      await refreshExam();
    } catch (error) {
      toast.error(error.friendlyMessage || t('examDetail.sessionDeleteError') || 'Oturum silinemedi.');
    }
  };

  const handleDeleteSession = (sessionId) => setConfirm({
    message: t('examDetail.confirmDeleteSession') || 'Bu oturumu silmek istiyor musunuz? Bağlı salonlar ve gözetmenler de silinebilir.',
    onConfirm: () => doDeleteSession(sessionId),
  });

  // ─── Room CRUD ─────────────────────────────────────────────────────
  const handleAddRoom = async (sessionId) => {
    const draft = newRoomBySession[sessionId] || {};
    if (!draft.roomId || !draft.allocatedStudents) {
      toast.error(t('examDetail.roomFieldsRequired') || 'Salon ve kapasite gereklidir.');
      return;
    }
    try {
      await examsApi.addRoom({
        examSessionId: sessionId,
        roomId: Number(draft.roomId),
        allocatedStudents: Number(draft.allocatedStudents),
      });
      toast.success(t('examDetail.roomAdded') || 'Salon eklendi.');
      setNewRoomBySession((prev) => ({ ...prev, [sessionId]: { roomId: '', allocatedStudents: '' } }));
      await refreshExam();
    } catch (error) {
      toast.error(error.friendlyMessage || t('examDetail.roomAddError') || 'Salon eklenemedi.');
    }
  };

  const doDeleteRoom = async (examRoomId) => {
    try {
      await examsApi.deleteRoom(examRoomId);
      toast.success(t('examDetail.roomDeleted') || 'Salon kaldırıldı.');
      await refreshExam();
    } catch (error) {
      toast.error(error.friendlyMessage || t('examDetail.roomDeleteError') || 'Salon kaldırılamadı.');
    }
  };

  const handleDeleteRoom = (examRoomId) => setConfirm({
    message: t('examDetail.confirmDeleteRoom') || 'Bu salon atamasını silmek istiyor musunuz?',
    onConfirm: () => doDeleteRoom(examRoomId),
  });

  // ─── Proctor CRUD ──────────────────────────────────────────────────
  const handleAddProctor = async (examRoomId) => {
    const draft = newProctorByRoom[examRoomId] || {};
    if (!draft.instructorId) {
      toast.error(t('examDetail.proctorFieldsRequired') || 'Gözetmen seçimi gereklidir.');
      return;
    }
    try {
      await examsApi.assignProctor({
        examRoomId,
        instructorId: Number(draft.instructorId),
        role: draft.role || 'Gozetmen',
        isAutoAssigned: false,
      });
      toast.success(t('examDetail.proctorAdded') || 'Gözetmen atandı.');
      setNewProctorByRoom((prev) => ({ ...prev, [examRoomId]: { instructorId: '', role: 'Gozetmen' } }));
      await refreshExam();
    } catch (error) {
      toast.error(error.friendlyMessage || t('examDetail.proctorAddError') || 'Gözetmen atanamadı.');
    }
  };

  const doRemoveProctor = async (proctorId) => {
    try {
      await examsApi.removeProctor(proctorId);
      toast.success(t('examDetail.proctorRemoved') || 'Gözetmen kaldırıldı.');
      await refreshExam();
    } catch (error) {
      toast.error(error.friendlyMessage || t('examDetail.proctorRemoveError') || 'Gözetmen kaldırılamadı.');
    }
  };

  const handleRemoveProctor = (proctorId) => setConfirm({
    message: t('examDetail.confirmDeleteProctor') || 'Bu gözetmen atamasını kaldırmak istiyor musunuz?',
    onConfirm: () => doRemoveProctor(proctorId),
  });

  // ─── Helpers ───────────────────────────────────────────────────────
  const findTimeSlotLabel = (id) => {
    const ts = timeSlots.find((s) => s.id === id);
    if (!ts) return '—';
    const day = typeof ts.dayOfWeek === 'number'
      ? ['Pzr', 'Pzt', 'Sal', 'Çar', 'Per', 'Cum', 'Cmt'][ts.dayOfWeek]
      : (ts.dayOfWeek || '').slice(0, 3);
    return `${day} ${ts.startTime?.slice(0, 5)}-${ts.endTime?.slice(0, 5)}`;
  };

  if (!isOpen) return null;

  return (
    <>
    <Modal
      isOpen={isOpen}
      onClose={onClose}
      title={exam
        ? `${t('examDetail.title') || 'Sınav Detayı'} — ${exam.courseCode || ''} ${exam.examType}`
        : (t('examDetail.title') || 'Sınav Detayı')}
      size="lg"
      footer={(
        <button className="btn btn-secondary" onClick={onClose}>
          {t('common.close') || 'Kapat'}
        </button>
      )}
    >
      {loading && <div style={{ padding: 'var(--space-4)' }}>{t('common.loading') || 'Yükleniyor...'}</div>}
      {!loading && exam && (
        <div style={{ display: 'flex', flexDirection: 'column', gap: 'var(--space-4)' }}>
          {/* Üst özet */}
          <div className="card" style={{ display: 'flex', gap: 'var(--space-3)', flexWrap: 'wrap', background: 'var(--surface-muted)', padding: 'var(--space-3)' }}>
            <span><strong>{t('pages.beu.exams.courseCode') || 'Ders'}:</strong> {exam.courseCode} — {exam.courseName}</span>
            <span><strong>{t('pages.beu.exams.examType') || 'Tür'}:</strong> {exam.examType}</span>
            <span><strong>{t('pages.beu.exams.duration') || 'Süre'}:</strong> {exam.durationMinutes} {t('common.minutesShort') || 'dk'}</span>
            <span><strong>{t('pages.beu.exams.slots') || 'Slot'}:</strong> {exam.requiredSlots}</span>
          </div>

          {/* Oturum listesi */}
          <div>
            <h3 style={{ fontSize: 16, margin: '0 0 var(--space-2)' }}>
              <HiOutlineCalendar style={{ verticalAlign: 'middle', marginRight: 4 }} />
              {t('examDetail.sessions') || 'Oturumlar'} ({exam.sessions?.length || 0})
            </h3>

            {/* Mevcut oturumlar */}
            {(exam.sessions || []).map((session) => (
              <div key={session.id} className="card" style={{ marginBottom: 'var(--space-3)', borderLeft: '3px solid var(--primary-500)', padding: 'var(--space-3)' }}>
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 'var(--space-2)' }}>
                  <strong>
                    {session.examDate} · {findTimeSlotLabel(session.timeSlotId)}
                    {session.scenarioId > 0 && (
                      <span style={{ marginLeft: 8, fontSize: 11, color: 'var(--primary-500)' }}>
                        <HiOutlineLightningBolt style={{ verticalAlign: 'middle' }} /> {t('examDetail.autoGenerated') || 'Otomatik'}
                      </span>
                    )}
                  </strong>
                  <button
                    className="btn btn-ghost btn-sm"
                    style={{ color: 'var(--error-500)' }}
                    onClick={() => handleDeleteSession(session.id)}
                    title={t('common.delete') || 'Sil'}
                  >
                    <HiOutlineTrash />
                  </button>
                </div>

                {/* Salonlar */}
                <div style={{ marginLeft: 'var(--space-3)', paddingLeft: 'var(--space-2)', borderLeft: '2px dashed var(--border)' }}>
                  <div style={{ fontSize: 13, color: 'var(--text-muted)', marginBottom: 4 }}>
                    <HiOutlineOfficeBuilding style={{ verticalAlign: 'middle' }} />{' '}
                    {t('examDetail.rooms') || 'Salonlar'} ({session.rooms?.length || 0})
                  </div>
                  {(session.rooms || []).map((room) => (
                    <div key={room.id} style={{ marginBottom: 'var(--space-2)', padding: 'var(--space-2)', background: 'var(--surface-muted)', borderRadius: 4 }}>
                      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                        <span>
                          <strong>{room.roomCode || '—'}</strong>{' '}
                          <span style={{ color: 'var(--text-muted)', fontSize: 12 }}>({room.allocatedStudents} {t('examDetail.students') || 'öğrenci'})</span>
                        </span>
                        <button
                          className="btn btn-ghost btn-sm"
                          style={{ color: 'var(--error-500)' }}
                          onClick={() => handleDeleteRoom(room.id)}
                          title={t('common.delete') || 'Sil'}
                        >
                          <HiOutlineTrash />
                        </button>
                      </div>

                      {/* Gözetmenler */}
                      <div style={{ marginTop: 'var(--space-2)', marginLeft: 'var(--space-3)', fontSize: 13 }}>
                        <div style={{ color: 'var(--text-muted)', marginBottom: 4 }}>
                          <HiOutlineShieldCheck style={{ verticalAlign: 'middle' }} />{' '}
                          {t('examDetail.proctors') || 'Gözetmenler'} ({room.proctors?.length || 0})
                        </div>
                        {(room.proctors || []).length === 0 && (
                          <div style={{ color: 'var(--text-muted)', fontStyle: 'italic', fontSize: 12 }}>
                            {t('examDetail.noProctors') || 'Henüz gözetmen atanmamış.'}
                          </div>
                        )}
                        {(room.proctors || []).map((p) => (
                          <div key={p.id} style={{ display: 'flex', alignItems: 'center', gap: 'var(--space-2)', marginBottom: 4 }}>
                            <span style={{
                              padding: '2px 6px',
                              borderRadius: 4,
                              background: p.role === 'Basgozetmen' ? '#fef3c7' : '#dbeafe',
                              color: p.role === 'Basgozetmen' ? '#92400e' : '#1e40af',
                              fontSize: 11,
                              fontWeight: 600,
                            }}>
                              {p.role === 'Basgozetmen' ? (t('examDetail.chief') || 'Başgözetmen') : (t('examDetail.regular') || 'Gözetmen')}
                            </span>
                            <span>{p.instructorName || '—'}</span>
                            {p.isAutoAssigned && (
                              <span style={{ fontSize: 10, color: 'var(--text-muted)' }}>(auto)</span>
                            )}
                            <button
                              className="btn btn-ghost btn-sm"
                              style={{ color: 'var(--error-500)', marginLeft: 'auto' }}
                              onClick={() => handleRemoveProctor(p.id)}
                              title={t('common.delete') || 'Sil'}
                            >
                              <HiOutlineX />
                            </button>
                          </div>
                        ))}

                        {/* + Gözetmen Ekle inline form */}
                        <div style={{ display: 'flex', gap: 4, marginTop: 'var(--space-2)', flexWrap: 'wrap' }}>
                          <select
                            className="form-select"
                            style={{ flex: 2, minWidth: 140, padding: '4px 8px', fontSize: 12 }}
                            value={newProctorByRoom[room.id]?.instructorId || ''}
                            onChange={(e) => setNewProctorByRoom((prev) => ({
                              ...prev,
                              [room.id]: { ...prev[room.id], instructorId: e.target.value },
                            }))}
                          >
                            <option value="">{t('examDetail.selectInstructor') || 'Hoca seç...'}</option>
                            {instructors.map((i) => (
                              <option key={i.id} value={i.id}>{i.fullName || `${i.firstName} ${i.lastName}`}</option>
                            ))}
                          </select>
                          <select
                            className="form-select"
                            style={{ flex: 1, minWidth: 100, padding: '4px 8px', fontSize: 12 }}
                            value={newProctorByRoom[room.id]?.role || 'Gozetmen'}
                            onChange={(e) => setNewProctorByRoom((prev) => ({
                              ...prev,
                              [room.id]: { ...prev[room.id], role: e.target.value },
                            }))}
                          >
                            <option value="Gozetmen">{t('examDetail.regular') || 'Gözetmen'}</option>
                            <option value="Basgozetmen">{t('examDetail.chief') || 'Başgözetmen'}</option>
                          </select>
                          <button
                            className="btn btn-primary btn-sm"
                            onClick={() => handleAddProctor(room.id)}
                            title={t('examDetail.addProctor') || 'Gözetmen ekle'}
                          >
                            <HiOutlinePlus />
                          </button>
                        </div>
                      </div>
                    </div>
                  ))}

                  {/* + Salon Ekle inline form */}
                  <div style={{ display: 'flex', gap: 4, marginTop: 'var(--space-2)', flexWrap: 'wrap' }}>
                    <select
                      className="form-select"
                      style={{ flex: 2, minWidth: 140, padding: '4px 8px', fontSize: 12 }}
                      value={newRoomBySession[session.id]?.roomId || ''}
                      onChange={(e) => setNewRoomBySession((prev) => ({
                        ...prev,
                        [session.id]: { ...prev[session.id], roomId: e.target.value },
                      }))}
                    >
                      <option value="">{t('examDetail.selectRoom') || 'Salon seç...'}</option>
                      {rooms.map((r) => (
                        <option key={r.id} value={r.id}>{r.code || `${r.building}-${r.roomNumber}`} (cap {r.capacityExam ?? r.capacity})</option>
                      ))}
                    </select>
                    <input
                      type="number"
                      className="form-input"
                      style={{ flex: 1, minWidth: 80, padding: '4px 8px', fontSize: 12 }}
                      placeholder={t('examDetail.studentCount') || 'Öğrenci'}
                      min="1"
                      max="500"
                      value={newRoomBySession[session.id]?.allocatedStudents || ''}
                      onChange={(e) => setNewRoomBySession((prev) => ({
                        ...prev,
                        [session.id]: { ...prev[session.id], allocatedStudents: e.target.value },
                      }))}
                    />
                    <button
                      className="btn btn-primary btn-sm"
                      onClick={() => handleAddRoom(session.id)}
                      title={t('examDetail.addRoom') || 'Salon ekle'}
                    >
                      <HiOutlinePlus />
                    </button>
                  </div>
                </div>
              </div>
            ))}

            {(exam.sessions || []).length === 0 && (
              <div style={{ padding: 'var(--space-3)', color: 'var(--text-muted)', fontStyle: 'italic', fontSize: 13 }}>
                {t('examDetail.noSessions') || 'Henüz oturum eklenmemiş.'}
              </div>
            )}

            {/* + Oturum Ekle inline form */}
            <div style={{ display: 'flex', gap: 4, marginTop: 'var(--space-2)', flexWrap: 'wrap', padding: 'var(--space-2)', background: 'var(--surface-muted)', borderRadius: 4 }}>
              <input
                type="date"
                className="form-input"
                style={{ flex: 1, minWidth: 140, padding: '4px 8px', fontSize: 13 }}
                value={newSession.examDate}
                onChange={(e) => setNewSession({ ...newSession, examDate: e.target.value })}
              />
              <select
                className="form-select"
                style={{ flex: 2, minWidth: 160, padding: '4px 8px', fontSize: 13 }}
                value={newSession.timeSlotId}
                onChange={(e) => setNewSession({ ...newSession, timeSlotId: e.target.value })}
              >
                <option value="">{t('examDetail.selectTimeSlot') || 'Saat seç...'}</option>
                {timeSlots.map((ts) => (
                  <option key={ts.id} value={ts.id}>{findTimeSlotLabel(ts.id)}</option>
                ))}
              </select>
              <button className="btn btn-primary btn-sm" onClick={handleAddSession}>
                <HiOutlinePlus /> {t('examDetail.addSession') || 'Oturum Ekle'}
              </button>
            </div>
          </div>
        </div>
      )}
    </Modal>
    <ConfirmDialog
      isOpen={!!confirm}
      onClose={() => setConfirm(null)}
      onConfirm={async () => { const c = confirm; setConfirm(null); await c?.onConfirm?.(); }}
      title={t('common.confirmDelete') || 'Silme Onayı'}
      message={confirm?.message}
      confirmText={t('common.delete') || 'Sil'}
      cancelText={t('common.cancel') || 'İptal'}
    />
    </>
  );
}
