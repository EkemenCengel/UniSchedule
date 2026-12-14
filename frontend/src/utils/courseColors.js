// Haftalık çizelgede derslere renk atama — ekrandaki WeeklyGrid ile indirilen HTML tablo
// (scheduleGridExport) AYNI fonksiyonu kullanır, böylece iki görünüm birebir aynı renktedir.
//
// Palet, Lacivert + Turkuaz temasıyla uyumlu orta doygunlukta 12 tondan oluşur; komşu
// indeksler birbirinden belirgin biçimde farklı tonlardır (turkuaz → kehribar → mavi ...).
export const COURSE_PALETTE = [
  '#0d9488', // turkuaz
  '#d97706', // kehribar
  '#2563eb', // mavi
  '#db2777', // pembe
  '#059669', // zümrüt
  '#7c3aed', // mor
  '#ea580c', // turuncu
  '#0891b2', // camgöbeği
  '#dc2626', // kırmızı
  '#65a30d', // yeşil-sarı
  '#4f46e5', // çivit
  '#64748b', // arduvaz
];

/**
 * Ders kodlarını alfabetik sıralayıp paletten sırayla renk verir.
 * `allCourseCodes` (sistemdeki tüm dersler) verilirse renk o listeye göre atanır → aynı ders
 * sınıf, bölüm, hoca ve genel görünümde HEP aynı renkte olur. Verilmezse (ör. ders listesine
 * yetkisi olmayan rol) yalnız görünümdeki dersler kullanılır.
 * @returns {Map<string, string>} ders kodu → renk
 */
export function buildCourseColorMap(items, allCourseCodes = []) {
  const codes = [...new Set([
    ...(allCourseCodes || []),
    ...(items || []).map((item) => item.courseCode),
  ].filter(Boolean))]
    .sort((a, b) => String(a).localeCompare(String(b), 'tr'));
  const map = new Map();
  codes.forEach((code, index) => map.set(code, COURSE_PALETTE[index % COURSE_PALETTE.length]));
  return map;
}

/** Saat aralığını "08:00-09:00" → "08:00 - 09:00" biçimine getirir (slot etiketleriyle eşleşsin). */
export function normalizeTimeRange(range) {
  return range?.replace(/(\d{2}:\d{2})-(\d{2}:\d{2})/, '$1 - $2') || range;
}

/** Sınav görünümünde ders adına eklenen " · tarih" ekini atarak yalın ders adını döndürür. */
export function plainCourseName(name) {
  return String(name || '').split(' · ')[0];
}
