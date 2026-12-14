# UniSchedule — Uçtan Uca (E2E) Manuel Test Planı

> Hedef: Bir test mühendisinin uygulamayı **sıfırdan açıp** (MySQL → backend → frontend) sağlık doğrulamasından başlayarak, **veri bağımlılığı sırasına** sadık kalarak tüm rol-bazlı senaryoları ve güvenlik kontrollerini çalıştırması.
> Ortam: Windows 11 / PowerShell. Backend `http://localhost:5024` (Swagger: `http://localhost:5024/swagger`), Frontend `http://localhost:5173`, MySQL `localhost:3306` / DB `unischedule_db`. Frontend doğrudan `http://localhost:5024/api`'ye konuşur (Vite proxy YOK).
> Tüm personel şifresi: `P@ssw0rd!`. Öğrenci girişi şifresizdir (numara + bölüm + sınıf).

---

## 0) ORTAK SÖZLÜK ve KRİTİK KURALLAR (teste başlamadan oku)

- **6 rol (hiyerarşi/rank):** Root(0) > SuperAdmin(1) > DepartmentCoordinator/DC(2) > Instructor(3) > Assistant(4) > Student(5).
- **Demo hesaplar** (hepsi `P@ssw0rd!`):
  - `root` / `root@unischedule.local` — Root (bölümsüz, cross-dept)
  - `admin` / `admin@unischedule.local` — SuperAdmin (cross-dept)
  - `ceng.coordinator` / `coord.ceng@unischedule.local` — DepartmentCoordinator (CENG)
  - `ayse.yilmaz` / `ayse.yilmaz@unischedule.local` — Instructor (CENG)
  - `mehmet.demir` / `mehmet.demir@unischedule.local` — Assistant (CENG)
- **Demo öğrenciler** (numara + bölüm CENG + sınıf 3): `20210001` (Ali, CENG3A), `20210002` (Zeynep, CENG3A), `20210003` (Burak, CENG3A), `20210010` (Elif, CENG3B). Öğrenci kaydı yalnızca CENG'de var; EE/INS/ARCH + sınıf kombinasyonu **401** döner.
- **Cross-dept kuralı (EZBERLE):** Bölüm-scoped roller (DC/Instructor/Assistant/Student) için başka bölümün verisinde **OKUMA ihlali → 404** (varlık gizleme), **YAZMA/taşıma ihlali → 403 Forbid** (+ audit log). Bu ayrım senaryolarda en sık karıştırılan noktadır.
- **Rate limiter tuzağı:** `login`, `student-login`, `forgot-password`, `reset-password` **DÖRDÜ aynı per-IP `login` partition'ını paylaşır → toplam 5 istek/dk**. 6. istek **429**. Ardışık negatif giriş testlerinde beklenmedik 429 görürsen 1 dk bekle.
- **Token süresi 120 dk**, ClockSkew 1 dk. Saat kayması varsa token erken/geç geçersiz olur.
- **İki ayrı "dönem" kavramı:** `Semester` (Offering/Availability/Solve için) ≠ `AcademicTerm` (Kısıt Örneği / Senaryo için). Karıştırmak yanlış dropdown seçimine yol açar.
- **`Course` (katalog) ≠ `Offering` (açılan ders).** Çizelgelemenin birimi Offering'tir; Course olmadan Offering açılmaz.

---

## 1) ÖN KOŞULLAR ve AÇILIŞ SIRASI (zorunlu sıra)

> Bu adımların her biri başarılı olmadan bir sonrakine geçme. Komutları proje kök dizininden (`...\DPC_projesi_bitirme`) çalıştır.

### 1.1 — Adım A: MySQL ayakta mı?
1. PowerShell aç.
2. MySQL servisini kontrol et:
   ```powershell
   Get-Service -Name *mysql* | Select-Object Name, Status
   ```
   - **Beklenen:** En az bir servis `Running`. Değilse: `Start-Service -Name "MySQL80"`.
3. Port 3306 dinleniyor mu:
   ```powershell
   Test-NetConnection -ComputerName localhost -Port 3306 | Select-Object TcpTestSucceeded
   ```
   - **Beklenen:** `TcpTestSucceeded : True`.
4. (Opsiyonel) DB var mı: `unischedule_db`. Yoksa backend ilk açılışta migration + seeder ile oluşturur.

### 1.2 — Adım B: Backend (port 5024 + Swagger)
> NOT: Bu makinede backend genelde **Visual Studio'dan** (Ctrl+F5) çalışıyor. VS açıkken CLI'dan `dotnet run` deneme → `Services.dll` kilitli olur (**CS2012**). Durdurmak için VS'de **Shift+F5**.
1. CLI'dan çalıştıracaksan ayrı terminalde:
   ```powershell
   dotnet run --project API\API.csproj --launch-profile http
   ```
2. `Now listening on: http://localhost:5024` + migration/seeder log'ları akmalı.
   - **DEV uyarısı:** Jwt:Key placeholder ve MySQL şifresi DEV'de kabul (fail-fast yalnız Production).
3. Swagger: `http://localhost:5024/swagger` yüklenir, tüm controller'lar listelenir.
4. Anonim sağlık ucu (rate limiter'a takılmaz):
   ```powershell
   Invoke-RestMethod -Uri "http://localhost:5024/api/auth/student-login/options" -Method Get
   ```
   - **Beklenen:** Bölüm listesi (CENG, EE, INS, ARCH). 200.

### 1.3 — Adım C: Frontend (port 5173)
1. `node_modules` zaten var; gerekirse `npm install` (klasör: `frontend`).
2. `npm --prefix frontend run dev` → `Local: http://localhost:5173/`.
3. `http://localhost:5173` → `/login`'e yönlenir.

### 1.4 — Adım D: Uçtan uca sağlık doğrulaması
1. `/login` **Personel Girişi** → `admin` / `P@ssw0rd!`.
   - **Beklenen:** 200, Dashboard (`/`); sağ üstte kullanıcı/rol; localStorage'da `token`.
2. DevTools → Network'te bir API çağrısının `Authorization: Bearer ...` taşıdığını doğrula.
3. Çıkış yap. Sağlık doğrulaması tamam.

> **Açılış sırası kırılırsa:** MySQL kapalıysa backend patlar; backend kapalıyken frontend açılır ama her istek `ERR_CONNECTION_REFUSED`/401 → `/login`.

---

## 2) HIZLI DUMAN TESTİ (SMOKE — 5–10 dk)

| # | Adım | Beklenen |
|---|------|----------|
| S1 | Backend `http://localhost:5024/swagger` açılır | Swagger UI yüklenir |
| S2 | `admin` / `P@ssw0rd!` personel girişi | 200, Dashboard açılır |
| S3 | Dashboard 5 sayım kartı (Bölüm/Ders/Öğretim El./Derslik/Offering) | Sayılar dolu (seed verisi) |
| S4 | Sol menüde Ana Veri > Dersler (`/data/courses`) aç | Liste yüklenir, en az 1 ders |
| S5 | Çıkış yap, `ceng.coordinator` / `P@ssw0rd!` ile gir | 200, Dashboard açılır |
| S6 | DC ile Dersler listesi | Sadece CENG dersleri görünür |
| S7 | Çıkış, **Öğrenci Girişi** sekmesi: `20210001` + CENG + sınıf `3` | 200, `/student/schedule`'a yönlenir |
| S8 | Öğrenci başka route'a gitmeyi dene (URL'e `/` yaz) | `/student/schedule`'a geri atılır |
| S9 | Hatalı giriş: `admin` + yanlış şifre | 401, generic "Kullanıcı adı veya şifre hatalı." |
| S10 | Swagger'dan `GET /api/schedule/status?semesterId=1` | 200 (özet) veya 404 ("Çizelge durumu bulunamadı.") |

> Smoke'ta bir adım kırılırsa tam senaryolara geçme; önce kök nedeni (DB/seed/port) çöz.

---

## 3) ROL-BAZLI TAM SENARYOLAR (veri bağımlılığı sırasıyla)

> **FK zinciri (ezber):** Üniversite → Fakülte → Bölüm → Program → Müfredat; ve Üniversite → Akademik Dönem; Bölüm → Ders + Öğretim Elemanı + Öğrenci Grubu; Semester + TimeSlot + Room; en son Offering = (Ders+Hoca+Grup+Semester); Kısıt Tanımı → Kısıt Örneği = (Tanım+Akademik Dönem).

### BLOK A — MASTER-DATA CRUD (Root/SuperAdmin)

**A1 — Üniversite CRUD** — `/beu/universities`. Yeni > kod+ad > Kaydet > Düzenle > Sil. Beklenen 201. Risk: aynı kod → soft-delete revive veya 400; bağlı Fakülte/Dönem varken silme 500.
**A2 — Fakülte CRUD** — `/beu/faculties`. Üniversite seç (async) + kod + ad. Risk: üniversite yoksa dropdown boş.
**A3 — Bölüm CRUD (ROL TUZAĞI)** — `/data/departments` (yazma RequireAdmin). `faculty` serbest metin (FK değil). DC açabilse de POST/PUT/DELETE 403.
**A4 — Program CRUD** — `/beu/programs`. Bölüm + ad + derece (`Lisans`/`YL`/`DR`).
**A5 — Müfredat CRUD** — `/beu/curricula`. Program + ad + başlangıç yılı + aktif.
**A6 — Akademik Dönem CRUD + Klonlama (BİLİNEN BUG)** — `/beu/academic-terms`. Üniversite + ad + tip (`Guz`/`Bahar`/`Yaz`) + tarihler + aktif. **BUG:** Klon butonu gövdesiz → backend `NewName` ister → **400**. `/active` birden çok aktif varsa belirsiz → tek aktif tut.
**A7 — Ders (Course) CRUD** — `/data/courses` (Root/SuperAdmin/DC). kod + ad + teori + lab saati + lab gerekir + Bölüm. Code MaxLength(20), saat Range(0,10). Uniqueness (CurriculumId=0, Code) → farklı bölümde aynı kod beklenmedik 400/revive.
**A8 — Öğretim Elemanı CRUD + Uygunluk** — `/data/instructors`. unvan+ad+soyad+e-posta+Bölüm. **Takvim ikonu > Uygunluk modalı: Semester seç**, slotları Available/Unavailable/Preferred. E-posta UNIQUE+revive. **Uygunlukta SemesterId şart** — yanlış dönemde kayıt sessizce kaybolur. **Bu uygunluk solver/ihlal müsaitliğinin TEK kaynağıdır.**
**A9 — Derslik (Room) CRUD (ROL TUZAĞI)** — `/data/rooms` (yazma RequireAdmin). kod+ad+kapasite+tip (`Classroom`/`Lab`/`Amphitheater`)+bina. Kapasite Range(1,500). Sınav için ayrıca **CapacityExam>0** gerekir. DC yazınca 403.
**A10 — Öğrenci Grubu CRUD** — `/data/student-groups`. kod+ad+sınıf(1-4)+öğrenci sayısı+Bölüm. **studentCount sınav oda-kapasite hesabını etkiler.** Tek-bölümlü DC için departmentId otomatik+disabled.
**A11 — Zaman Dilimi CRUD + Çakışma** — `/data/time-slots` (yazma RequireAdmin, inline edit). gün(0=Pazar..6=Cmt)+başlangıç(HH:mm)+bitiş+sıra. Aynı gün+çakışan aralık → 400. **Sınav için gün hafta-içi olmalı.**
**A12 — Açılan Ders (Offering) CRUD (master-data SON HALKASI)** — `/data/offerings`. Ders+Öğretim üyesi+Öğrenci grubu+**Dönem (Semester)**+haftalık oturum+oturum süresi(slot)+gereken derslik tipi+ardışık. Burada **Semester** seçilir (AcademicTerm değil). DC listesi `Course.DepartmentId`'ye göre filtreli.
**A13 — Kısıt Tanımı CRUD** — `/beu/constraint-definitions` (yazma RequireAdmin). kod+ad+açıklama+tip(`Hard`/`Soft`)+ağırlık+kapsam+kategori(`Schedule`/`Exam`/`Proctor`)+paramSchema. Enum birebir eşleşmeli.
**A14 — Kısıt Örneği CRUD + Toggle** — `/beu/constraint-instances`. Kısıt tanımı + **Akademik dönem (termId)** + scopeEntityId + override + aktif. `termId` = **AcademicTerm** (Semester değil!). **Kısıt IsActive değilse ilgili ihlal hiç üretilmez.**

### BLOK B — MASTER-DATA GÜVENLİK / CROSS-DEPT (DC ile)
> Ön koşul: İki bölümde de veri (CENG seed'de var; EE için Root/SuperAdmin ile birkaç EE Ders/Grup/Hoca oluştur). DC = `ceng.coordinator`.

- **B1 — DC kendi bölümünü görür, yabancıyı görmez:** `/data/courses` sadece CENG. Yabancı id ile `GET /api/courses/{eeId}` → **404**.
- **B2 — DC yabancı bölüme yazamaz:** `POST /api/courses` departmentId=EE → **403** + audit. Mevcut yabancı PUT/DELETE → **404**.
- **B3 — DC, RequireAdmin uçlarında 403:** Bölüm/Derslik/Zaman Dilimi/Üniversite/Fakülte/Program/Müfredat/Akademik Dönem yazma = 403. DC yalnız Ders/Hoca/Grup/Offering/Kısıt Örneği yazabilir.
- **B4 — Kullanıcı/Rol hiyerarşi guard'ı:** SuperAdmin başka SuperAdmin/Root atayamaz → 403. Self-escalation → 403. DC+altı için departmentId yoksa 400.

### BLOK C — DERS ÇİZELGELEME (Solve / Manuel / İhlal)
> Ön koşul: aktif Semester, ≥1 Room, ≥1 TimeSlot, seçili Offering'ler ve hocaların **InstructorAvailabilities** (Semester scoped). Rol: Root/SuperAdmin/DC.

- **C1 — Ön Kontrol (Preflight)** — `/schedule/solve` > Dönem + OfferingPicker'dan ≥1 ders > Ön Kontrol (700ms debounce). Sorun yoksa "Ön kontrol geçti". Sorun: `no-offerings`/`no-rooms`/`no-time-slots`/`no-placement`. Preflight **yalnız seçili alt kümeyi** denetler.
- **C2 — Çözüm Üretme (Solve)** — Dönem + dersleri seç (+ "Çözümden sonra yayınla") > **Çöz**. Özet: status/scheduleId/entryCount/hardViolations/softScore/solveDuration. **IsFeasible = HardViolations==0**. **Risk:** 30sn idempotency yalnız `offeringIds` BOŞKEN devrede → son 30sn draft AYNEN döner (OR-Tools çalışmaz). CP-SAT infeasible → sessizce greedy fallback. Büyük girdide timeout (120sn).
- **C3 — Durum (Status)** — `GET /api/schedule/status?semesterId=`. En güncel özet (Published > PublishedAt > CreatedAt). Yoksa 404.
- **C4 — Taslak Kaydet** — Dönem seç > **Taslak Kaydet**. Draft yoksa son Published'tan klon. İkisi de yoksa 400.
- **C5 — Yayınla + tek-aktif** — **Yayınla** > Status=Published; aynı dönemdeki diğer Published → Archived. Draft yoksa 404.
- **C6 — Görüntüleme + Export** — `/schedule/view` > görünüm + filtre > Izgara/Tablo > PDF/Excel. Cross-dept: DC yabancı grup/hoca → 404+audit; Instructor başka id → 403, görünüm instructor'a kilitli. Grid saat `HH:MM-HH:MM` (boşluksuz) uyumsuzsa hücreler boş.
- **C7 — Taşıma Doğrulama (Validate Move)** — Draft'ta sürükle/Taşı > yeni oda+saat > Doğrula. IsValid + ihlal listesi. Published/Archived → "Only draft schedules can be edited."
- **C8 — Taşıma (Move)** — Draft sürükle-bırak (önce validate). TimeSlotId/RoomId güncellenir, IsManualEdit=true. **Manuel düzenlemeden sonra tekrar Solve manuel değişiklikleri kaybettirir.**
- **C9 — İhlaller** — `/violations` > dönem + Hard/Soft filtre > özet kartları > CSV. Liste Type+Penalty azalan. Cross-dept: DC yalnız kendi offering'leri; OfferingId=null herkese. **Kısıt IsActive değilse o ihlal hiç üretilmez.** softScore negatif (normal).
- **C10 — Senaryo (ScheduleScenarios) CRUD** — `/beu/schedule-scenarios` > termId (**AcademicTerm**) + isim. Update yalnız Name. Cross-dept: DC yabancıya 404. Kilitli senaryo düzenlenemez.
- **C11 — Senaryo Onay/Ret/Sil (BİLİNEN TUZAK)** — Root/SuperAdmin (RequireAdmin). **KRİTİK:** Approve yalnız Status=Completed senaryolarda çalışır, ama UI'dan Completed'e geçiren yol YOK → "Sadece tamamlanmış senaryolar onaylanabilir." DC ikonları görse de 403.

### BLOK D — SINAV ÇİZELGELEME + ODA + GÖZETMEN (ManageExamData)
> Rol: Root/SuperAdmin/DC/**Assistant** (Instructor/Student → 403). Giriş: `/beu/exams` ve `/exam-schedule`.
> Ön koşul: aktif Semester; **Room.CapacityExam>0**; ≥1 hafta-içi TimeSlot; StudentGroup.StudentCount>0; gözetmen için **Instructor.CanProctor=true & IsActive=true** bölüm hocaları.

- **D1 — Sınav tanımla/listele/güncelle/sil** — `/beu/exams` > offering + tür (`Vize`/`Final`/`Butunleme`) + süre(30-300) + slot(1-5) + (ops.) Özel Salon. Aynı offering+tür ikinci kez → "zaten mevcut". examType **case-sensitive**.
- **D2 — Sınav Preflight** — `/exam-schedule` > Dönem + ders > Ön Kontrol. canSolve=true → "Hazır". Değilse `no-exams`/`no-rooms`/`no-time-slots`/`insufficient-capacity`.
- **D3 — Sınav Çözümü (Solve)** — tarih aralığı + min gün(0-7) > **Çöz**. Yeni ScheduleScenario(Draft)+ExamSession+ExamRoom atomik. **30sn idempotency.** **Hafta sonu otomatik atlanır.** minGapDays SOFT, grup/eğitmen çakışması HARD.
- **D4 — Görüntüleme** — görünüm türü + filtre > tablo. Cross-dept: by-group/by-instructor yabancı → 404+audit.
- **D5 — Otomatik Gözetmen Atama** — **Gözetmen Ata** > totalRooms/totalProctors/chief/regular + uyarılar. Oda başına 1 Başgözetmen (=Offering.InstructorId) + ek `max(0,(AllocatedStudents-1)/50)`. **30sn idempotency.** **Bölüm havuzu küçükse eksik atama uyarısı (yine 200).**
- **D6 — Manuel Session/Oda/Gözetmen (ExamDetailModal)** — göz ikonu > Oturum/Salon/Gözetmen ekle-sil. Role `Gozetmen`/`Basgozetmen` (Türkçe-ASCII). **AllocatedStudents oda kapasitesini aşabilir — backend kontrol etmez.**

### BLOK E — RAPORLAR / DASHBOARD / DENETİM KAYDI
> Ön koşul: Çoğu rapor **çözülmüş program** ister; yoksa grafikler sessizce boş. Önce Blok C'de Solve yap.

- **E1 — Dashboard** — `/` > 5 sayım + Son Program + Son Aktiviteler. **Sayımlar GLOBAL** — DC bile tüm üniversite sayılarını görür (bu beklenen).
- **E2 — Derslik Kullanımı** — `/reports` > BarChart. Parametresiz → her zaman AKTİF dönem. DC için GLOBAL.
- **E3 — İş Yükü (TEK bölüm-filtreli rapor)** — BarChart. **DC için yalnız kendi bölümü hocaları.**
- **E4 — Yoğunluk** — LineChart. GLOBAL.
- **E5 — Denetim Kaydı (Audit Log)** — **yalnız Root/SuperAdmin**. `/audit-logs` > filtre > tablo. Son 200, pagination yok. DC/Instructor/Assistant → 403.
- **E6 — Audit CSV Export** — UTF-8 BOM. Liste max 1000, export max 50000.

### BLOK F — İÇE/DIŞA AKTARMA (RequireAdmin: yalnız Root/SuperAdmin)
> **DİKKAT:** DC dahil DEĞİL. Frontend dropdown `curricula`/`programs` listeler ama backend desteklemez → **500**.
> Yükleme sırası (FK): departments → (rooms, time-slots, instructors, courses, student-groups) → semesters → offerings.

- **F1 — Şablon İndir** — `/import-export` > Varlık + Format > Şablon. `curricula`/`programs` → 500.
- **F2 — Doğrula (Validate)** — Varlık + dosya > Doğrula (`test_data/test_courses.csv` vb.). `{entity,rowCount,errorCount,errors,preview}`. DB'ye YAZMAZ. **Tip/enum/bool/TimeSpan doğrulaması validate'te YOK.**
- **F3 — İçe Aktar (Confirm)** — **UPSERT DEĞİL, salt INSERT** — aynı kodu 2. kez → **500**. Geçersiz tip → 500.
- **F4 — Dışa Aktar** — iş-anahtarlarıyla (re-import'a uygun). `curricula`/`programs` → 500. **Cross-dept izolasyon YOK.**
- **F5 — Yetki** — DC token `GET /api/export/courses` → **403**; token'sız → **401**.

### BLOK G — ÖĞRENCİ PORTALI (en son)
- **G1 — Şifresiz giriş** — `/login` > Öğrenci sekmesi > `20210001` + CENG + sınıf `3`. Üçlü birlikte eşleşmeli, biri yanlışsa 401.
- **G2 — Kendi programı (read-only)** — `/student/schedule`. Yalnız kendi grubu. Grup yoksa 400; çizelge yoksa "Henüz size atanmış bir ders programı yok." **Drag-drop/edit/export YOK.** IDOR koruması (grup yalnız token claim'inden).
- **G3 — Kısıtlamalar** — Öğrenci `/`, `/reports`, `/schedule/solve` → `/student/schedule`'a geri atılır.

### BLOK H — KİMLİK / ŞİFRE / RATE-LIMIT (bağımsız)
- **H1 — Giriş (kullanıcı adı VEYA e-posta)** — ikisi de 200. Landing: Assistant→`/assistant/portal`, Instructor→`/instructor/portal`, diğer→`/`.
- **H2 — Hatalı giriş** — yanlış kullanıcı VE doğru kullanıcı+yanlış şifre → aynı generic 401.
- **H3 — Şifre değiştirme** — `/change-password` (>=8, a-z, A-Z, rakam). Test sonrası şifreyi geri al!
- **H4 — Şifremi unuttum + sıfırlama (DEV, SMTP yok)** — token **backend konsol log'unda** `[DEV]` satırı. 30 dk, tek kullanımlık.
- **H5 — Rate limit** — aynı IP'den 5 deneme, 6. → 429. 4 auth endpoint ortak havuz.

---

## 4) GÜVENLİK KONTROL MATRİSİ (DC=`ceng.coordinator`)

| Kontrol | Aktör | Eylem | Beklenen |
|---|---|---|---|
| Cross-dept OKUMA (liste) | DC | `GET /api/courses` | Yalnız CENG |
| Cross-dept OKUMA (by-id) | DC | `GET /api/courses/{EE-id}` | **404** |
| Cross-dept YAZMA | DC | `POST /api/courses` departmentId=EE | **403** + audit |
| Cross-dept TAŞIMA | DC | CENG dersini EE'ye PUT | **403** + audit |
| RequireAdmin yazma | DC | Bölüm/Derslik/Zaman Dilimi/Üniv. POST | **403** |
| ManageAcademicData | DC | Ders/Hoca/Grup/Offering/Kısıt Örneği POST | **200/201** |
| Rol hiyerarşi | SuperAdmin | başka SuperAdmin/Root ata | **403** |
| Sınav uçları | Instructor | `GET /api/exams` | **403** |
| Sınav uçları | Assistant | Exam CRUD/solve | **200** |
| Çizelge view | Instructor | by-instructor başka id | **403** |
| Çizelge view | DC | yabancı by-group | **404** + audit |
| Senaryo onay | DC | approve | **403** |
| Import/Export | DC | `GET /api/export/courses` | **403** |
| Audit log | DC/Instructor | `GET /api/audit-logs` | **403** |
| Dashboard sayımları | DC | sayım kartları | **GLOBAL** (beklenen) |
| Anonim | — | korumalı uç token'sız | **401** |

**Hatırlatma:** OKUMA ihlali → **404**, YAZMA/TAŞIMA ihlali → **403**.

---

## 5) SIK KIRILAN NOKTALAR (bug raporlamadan önce oku)

1. **30sn idempotency (Solve & Gözetmen Ata):** `offeringIds` boşken/30sn içinde tekrar → OR-Tools çalışmaz, eski sonuç döner (SolveDuration=0). "Çalışmıyor" diye raporlama — subset gönder veya 30sn+ bekle.
2. **Cross-dept 404 vs 403:** OKUMA=404, YAZMA=403.
3. **Rate limiter ortak havuzu:** 4 auth endpoint per-IP 5/dk paylaşır.
4. **AcademicTerm "Klonla" BUG'ı:** Gövdesiz çağrı → 400 (`NewName` zorunlu).
5. **Senaryo Approve çıkmazı:** UI senaryosu Draft → Completed yolu yok → approve hep hata.
6. **Semester ≠ AcademicTerm:** Offering/Availability/Solve → Semester; Kısıt Örneği/Senaryo → AcademicTerm.
7. **Import salt INSERT (upsert değil):** Aynı dosya 2. kez → 500. Validate tip/enum/bool/duplicate yakalamaz.
8. **Import dropdown `curricula`/`programs`:** Backend desteklemez → 500.
9. **Soft-delete revive:** Silineni aynı anahtarla ekleyince eski kayıt dirilir (beklenen).
10. **Course uniqueness (CurriculumId=0, Code):** Farklı bölümde aynı kod beklenmedik 400.
11. **Kısıt IsActive=false → ilgili ihlal HİÇ üretilmez.**
12. **Manuel düzenleme sonrası Solve:** draft arşivlenir, manuel değişiklikler kaybolur.
13. **Published çizelge düzenlenemez:** ValidateMove/Move yalnız Draft.
14. **Raporlar parametresiz → aktif dönem:** çözülmemiş program → grafikler sessizce boş.
15. **Reports/Violations/Dashboard çözülmüş program ister.**
16. **Grid saat formatı:** Backend `HH:MM-HH:MM` (boşluksuz) vs grid → uyumsuzlukta boş hücre.
17. **Sınav hafta sonu atlama:** yalnız Cmt/Pzr aralığı → "uygun sınav günü yok".
18. **Gözetmen bölüm havuzu yetersizliği:** eksik atama uyarısı ama işlem 200.
19. **examType/role/enum case-sensitivity:** `Vize`/`Final`/`Butunleme`, `Gozetmen`/`Basgozetmen`, `Classroom`/`Lab`.
20. **Token süresi & saat kayması:** 120 dk token, ClockSkew 1 dk.
21. **Forgot/Reset token yalnız backend konsol log'unda** (SMTP yok). 30 dk, tek kullanımlık.
22. **Öğrenci JWT'sinde ApplicationUser yok:** `/auth/me`+change-password Student için ApplicationUser yolundan çalışmaz.
23. **Audit liste(≤1000) vs export(≤50000); from/to filtresi UI'da yok (yalnız API).**
24. **AllocatedStudents oda kapasitesini aşabilir** (manuel sınav oda ataması — backend kontrol etmez).

---

## Seed Veri Envanteri (canlı doğrulandı — 2026-06-02)

| Varlık | Adet | Varlık | Adet |
|---|---|---|---|
| Üniversite | 2 | Öğretim elemanı | 6 |
| Fakülte | 2 | Derslik | 3 |
| Bölüm | 6 | Öğrenci grubu | 4 |
| Program | 4 | Akademik dönem | 1 (2026-2027 Güz) |
| Müfredat | 4 | Kısıt tanımı | 22 (12 hard + 10 soft) |
| Ders (Course) | 26 | Kısıt örneği | 0 |
| Açılan ders (Offering) | 30 | | |

---

## Yapılan Düzeltmeler / Notlar (2026-06-02)

- **Bölüm → Fakülte artık seçmeli (FK):** Form serbest-metin yerine fakülte dropdown'ı kullanır.
  - **Gizli bug düzeltmesi:** Eski `DepartmentCreateDto.Faculty` (string) → `Department.Faculty` setter'ı **no-op** (`set { }`) olduğundan yazılan fakülte adı **sessizce yok sayılıyordu**; hiçbir bölüm gerçekte fakülteye bağlanamıyordu. Artık `FacultyId` FK'sı set edilir. (DepartmentDto/CreateDto, DepartmentService.UpdateAsync, DepartmentRepository `Include(FacultyEntity)`.)
- **Derslik → Bina artık fakülteden seçilir:** "Bina kaynağı fakülte." Form `FacultyId` gönderir; backend `Building` string'ini fakülte adından türetir (solver `BUILDING_CHANGE`, benzersizlik indeksi, import/export korunur). Benzersizlik `(FacultyId, Building, RoomNumber)` olduğundan ve Building fakültede sabit olduğundan ayırt edici alan olarak **`RoomNumber = Code`** kullanılır (aksi halde aynı fakültede 2. derslik eklenemezdi).
- **Migration YOK** — `Department.FacultyId` ve `Room.Building`/`FacultyId` kolonları zaten mevcuttu; yalnız kod (DTO/servis/repo + 2 frontend sayfası) değişti. Uygulamak için backend yeniden derlenip başlatılmalı.
