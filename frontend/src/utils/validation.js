// Ortak istemci-tarafı doğrulama yardımcıları.
// Tek kaynak: kurallar burada tutulur, formlar buradan beslenir; böylece kod tekrarı ve
// backend ile sapma riski önlenir. (Kalite denetimi: VAL-HELPER-DUP, AUTH-02, VAL-EMAIL)

const EMAIL_RE = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

/** Boş/yalnız-boşluk değilse true. */
export function isNonEmpty(value) {
  return value !== null && value !== undefined && String(value).trim().length > 0;
}

/** Geçerli e-posta formatı mı. */
export function isValidEmail(value) {
  return typeof value === 'string' && EMAIL_RE.test(value.trim());
}

/** Backend ASP.NET Identity politikasıyla aynı: min 8, en az bir küçük, bir büyük harf ve bir rakam. */
export function isStrongPassword(value) {
  return (
    typeof value === 'string' &&
    value.length >= 8 &&
    /[a-z]/.test(value) &&
    /[A-Z]/.test(value) &&
    /\d/.test(value)
  );
}

/** Sayısal değer [min, max] aralığında mı (min/max opsiyonel). */
export function isInRange(value, min, max) {
  const n = Number(value);
  if (Number.isNaN(n)) return false;
  if (min !== undefined && min !== null && n < min) return false;
  if (max !== undefined && max !== null && n > max) return false;
  return true;
}

/** Başlangıç < bitiş mi (saat "HH:mm" veya karşılaştırılabilir değerler). */
export function isBefore(start, end) {
  if (!isNonEmpty(start) || !isNonEmpty(end)) return true; // boşsa burada kontrol etme
  return String(start) < String(end);
}
