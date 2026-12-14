import Swal from 'sweetalert2';

// SweetAlert2 tabanlı onay penceresi.
// Uygulamanın CSS değişkenlerini (light/dark tema) çalışma anında okuyup popup'ı
// mevcut temayla uyumlu hale getirir; böylece tarayıcının çıplak confirm()'i yerine
// uygulamayla bütünleşik, ikon/animasyonlu bir onay diyaloğu gösterilir.
function themeVar(name, fallback) {
  try {
    const value = getComputedStyle(document.documentElement).getPropertyValue(name).trim();
    return value || fallback;
  } catch {
    return fallback;
  }
}

// Genel onay diyaloğu — kullanıcı onaylarsa true, iptal/kapatırsa false döner.
export async function confirmAction({
  title = 'Emin misiniz?',
  text = '',
  icon = 'warning',
  confirmButtonText = 'Evet',
  cancelButtonText = 'İptal',
  confirmButtonColor,
  danger = false,
} = {}) {
  const result = await Swal.fire({
    title,
    text,
    icon,
    showCancelButton: true,
    confirmButtonText,
    cancelButtonText,
    confirmButtonColor:
      confirmButtonColor || (danger ? themeVar('--error-500', '#ef4444') : themeVar('--primary-600', '#0b7a70')),
    cancelButtonColor: themeVar('--gray-500', '#64748b'),
    background: themeVar('--bg-primary', '#ffffff'),
    color: themeVar('--text-primary', '#111827'),
    reverseButtons: true,
    focusCancel: danger, // tehlikeli işlemde varsayılan odak İptal'de → yanlışlıkla onay azalır
  });
  return result.isConfirmed;
}

// Silme onayı kısayolu — tehlikeli (kırmızı) renk + uyarı ikonu.
export function confirmDelete({
  title = 'Silme Onayı',
  text = 'Bu kayıt kalıcı olarak silinecek. Devam edilsin mi?',
  confirmButtonText = 'Sil',
  cancelButtonText = 'İptal',
} = {}) {
  return confirmAction({ title, text, icon: 'warning', confirmButtonText, cancelButtonText, danger: true });
}

export default confirmAction;
