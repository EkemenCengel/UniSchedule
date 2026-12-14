// Ortak gösterim biçimleyicileri: ham ISO tarih / ham enum yerine kullanıcı-dostu metin.
// (Kalite denetimi: UX-DATETIME-ENUM)

export function formatDateTime(value) {
  if (!value) return '—';
  const d = new Date(value);
  if (Number.isNaN(d.getTime())) return String(value);
  return d.toLocaleString('tr-TR', { dateStyle: 'medium', timeStyle: 'short' });
}

export function formatDate(value) {
  if (!value) return '—';
  const d = new Date(value);
  if (Number.isNaN(d.getTime())) return String(value);
  return d.toLocaleDateString('tr-TR');
}

const SCHEDULE_STATUS_TR = {
  draft: 'Taslak',
  computing: 'Hesaplanıyor',
  completed: 'Tamamlandı',
  approved: 'Onaylandı',
  rejected: 'Reddedildi',
  published: 'Yayımlandı',
  archived: 'Arşivlendi',
};

const SCHEDULE_STATUS_EN = {
  draft: 'Draft',
  computing: 'Computing',
  completed: 'Completed',
  approved: 'Approved',
  rejected: 'Rejected',
  published: 'Published',
  archived: 'Archived',
};

/** Çizelge/senaryo durum enum'unu (published, draft...) seçili dilde etikete çevirir. */
export function scheduleStatusLabel(value, language = 'tr') {
  if (value == null || value === '') return '—';
  const map = language === 'en' ? SCHEDULE_STATUS_EN : SCHEDULE_STATUS_TR;
  return map[String(value).toLowerCase()] || String(value);
}

/** Durum değerine karşılık gelen rozet sınıfı (badge-success vb.). */
export function scheduleStatusBadge(value) {
  switch (String(value ?? '').toLowerCase()) {
    case 'published':
    case 'approved':
    case 'completed':
      return 'badge-success';
    case 'draft':
    case 'computing':
      return 'badge-warning';
    case 'rejected':
      return 'badge-error';
    default:
      return 'badge-info';
  }
}

// Denetim kaydı / son aktiviteler: backend'in ürettiği ham tür kodları
// (auth-login, schedule-solved, course-create ...) yerine okunur etiket.
const ACTIVITY_TR = {
  'auth-login': 'Oturum açıldı',
  'auth-login-failed': 'Başarısız giriş denemesi',
  'auth-login-lockout': 'Hesap geçici olarak kilitlendi',
  'auth-student-login': 'Öğrenci girişi',
  'auth-student-login-failed': 'Başarısız öğrenci girişi',
  'auth-change-password': 'Şifre değiştirildi',
  'auth-change-password-failed': 'Şifre değiştirilemedi',
  'auth-forgot-password': 'Şifre sıfırlama istendi',
  'auth-forgot-password-unknown': 'Bilinmeyen hesap için sıfırlama isteği',
  'auth-reset-password': 'Şifre sıfırlandı',
  'auth-reset-password-failed': 'Şifre sıfırlanamadı',
  'schedule-solved': 'Ders programı oluşturuldu',
  'schedule-published': 'Ders programı yayımlandı',
  'schedule-draft': 'Taslak çizelge kaydedildi',
  'schedule-deleted': 'Çizelge silindi',
  'schedule-move': 'Ders elle taşındı',
  'exam-schedule-solved': 'Sınav programı oluşturuldu',
  'exam-session-moved': 'Sınav oturumu taşındı',
  'proctor-auto-assign': 'Gözetmenler otomatik atandı',
  'examschedule-auto-assign-proctors': 'Gözetmen ataması çalıştırıldı',
  'cross-dept-blocked': 'Bölüm dışı erişim engellendi',
};

const ENTITY_TR = {
  course: 'Ders',
  department: 'Bölüm',
  exam: 'Sınav',
  examproctor: 'Gözetmen',
  examroom: 'Sınav salonu',
  examsession: 'Sınav oturumu',
  faculty: 'Fakülte',
  instructor: 'Öğretim elemanı',
  offering: 'Açılan ders',
  room: 'Derslik',
  studentgroup: 'Öğrenci grubu',
};

const ACTION_TR = { create: 'eklendi', update: 'güncellendi', delete: 'silindi' };

function humanize(code) {
  const text = String(code).replace(/[-_]+/g, ' ').trim();
  return text.charAt(0).toUpperCase() + text.slice(1);
}

/** Aktivite tür kodunu seçili dilde okunur etikete çevirir. */
export function activityTypeLabel(type, language = 'tr') {
  if (!type) return '—';
  const code = String(type).toLowerCase();
  if (language === 'en') return humanize(code);
  if (ACTIVITY_TR[code]) return ACTIVITY_TR[code];
  // CRUD denetim kayıtları "<varlık>-<işlem>" biçimindedir (AuditLogAttribute).
  const match = code.match(/^([a-z]+)-(create|update|delete)$/);
  if (match && ENTITY_TR[match[1]]) return `${ENTITY_TR[match[1]]} ${ACTION_TR[match[2]]}`;
  return humanize(code);
}
