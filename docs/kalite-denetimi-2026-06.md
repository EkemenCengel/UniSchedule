# UniSchedule — Kalite Denetimi ve Düzeltmeler (Haziran 2026)

Mezuniyet jürisinde puan kaybettirebilecek eksikler için 6 boyutta (auth/login, backend doğrulama, frontend formlar, fonksiyonel boşluklar, güvenlik/erişim, hata yönetimi/UX) çok-ajanlı denetim yapıldı; bulgular koda karşı çekişmeli doğrulandı. Aşağıdaki düzeltmelerin tamamı uygulandı ve **backend `dotnet build` (0 hata) + Backend.Tests (39/39) + frontend `npm run build` (tsc+vite, 0 hata)** ile doğrulandı.

## ✅ Uygulanan düzeltmeler (TERM-01 hariç tümü)

### Kimlik / Giriş
- **AUTH-01** — Login'de yanlış şifrede 401 interceptor tam-sayfa reload yapıp hata mesajını siliyordu; artık auth sayfalarında reload yapılmıyor (`http.js`).
- **AUTH-02** — Personel giriş formuna boş-alan kontrolü (öğrenci formuyla simetrik) (`LoginPage.jsx`).
- **AUTH-04** — ChangePassword/ResetPassword/ForgotPassword/StudentLogin için FluentValidation validatorları + ortak güçlü-parola kuralı (`AuthValidators.cs`).
- **AUTH-06** — Reset sayfası token eksikken formu engelliyor + ortak `isStrongPassword` (`ResetPasswordPage.jsx`).
- **FORGOT-EMAIL / SEC-02** — Sıfırlama token'ı artık log'a yazılmıyor (güvenlik); demo için bağlantı yalnızca Development'ta yanıt gövdesinde (`AuthController.cs`, `ForgotPasswordPage.jsx`).

### Doğrulama
- **VAL-EMAIL** — Instructor e-postası backend `[Required, EmailAddress]` + frontend format kontrolü + EntityCrudPage'e generic e-posta/aralık/`validate` katmanı + ortak `utils/validation.js`.
- **VAL-NUMRANGE** — Config-driven formlarda boş sayı sessizce 0 olmuyor; aralık kontrolü (`EntityCrudPage.jsx`).
- **VAL-CROSSFIELD** — TimeSlot başlangıç<bitiş validator'ı (`TimeSlotValidators.cs`).

### Güvenlik / Erişim
- **SEC-03** — 7 controller'da okuma uçları Student'a kapatıldı (Rooms/TimeSlots/Semesters/Constraints/Instructors/Reports → InstructorPortal; Violations → ManageAcademicData).
- **SEC-04** — Hesap kilitleme (5 hatalı denemede 5 dk) Identity + Login akışı (`Program.cs`, `AuthController.cs`).
- **SEC-05** — Schedule PDF/Excel export uçlarında kapsam/IDOR denetimi (`ScheduleController.cs`).
- **SEC-06** — JWT `RequireHttpsMetadata` production'da zorunlu (`Program.cs`).

### Fonksiyonel
- **Çizelge görüntüleme bug'ı** — Oluşturulan çizelge /schedule/view'da görünmüyordu (sıralama + dönem ikiliği okuma tarafı) (`ScheduleService.GetLatestScheduleAsync` + 3 regresyon testi).
- **SCEN-01** — Senaryo "Onayla" butonu artık çalışıyor (Draft kabul) (`ScheduleScenarioService.cs`).
- **SCEN-02** — Sınav senaryolarında "Atama Sayısı" artık doğru (Assignments + ExamSessions) (`ScheduleScenarioService.cs`, `ScheduleScenarioDtos.cs`).
- **EXAM-01** — Atanan gözetmenler sınav görünümünde "Gözetmenler" sütununda görünüyor (`ExamScheduleModels.cs`, `ExamScheduleService.cs`, `ExamSchedulePage.jsx`).
- **PORTAL-01** — Asistan portalı gözetmenlik kartı `/exams/proctors/me` ucundan canlı veri gösteriyor (`ExamsController.cs`, `AssistantPortalPage.jsx`).
- **CINST-01** — ConstraintInstances sayfasına "henüz çözücüye bağlı değil" uyarı şeridi (`EntityCrudPage notice`, `ConstraintInstancesPage.jsx`).
- **CON-02** — FIXED_TIME/PRECEDENCE kısıtları varsayılan pasif seed'lenir (aktif ama etkisiz yanılgısı yok) (`ApplicationSeeder.cs`).

### UX
- **UX-01** — Şifremi-unuttum/sıfırla sayfaları doğru stilli (`auth-container`).
- **UX-02** — Akademik Dönemler'de "Güz/Bahar/Yaz" + biçimli tarih (`AcademicTermsPage.jsx`).
- **UX-03** — Çizelge görüntülemede boş-durum mesajı (`ScheduleViewPage.jsx`).
- **UX-DATETIME-ENUM** — Ortak `utils/format.js` (tarih/enum) + Dashboard'a uygulama.

### Dönem ikiliği (çekirdek)
- **TERM-01** — Schedule→legacy Semester, Offering/TimeSlot→AcademicTerm dönem ikiliği. Frontend AcademicTerm id'sini "semesterId" diye gönderiyordu; `SolveAsync/PreflightAsync` bunu legacy Semester tablosunda PK olarak arıyor, ikinci dönemde "Semester not found" ile çizelge HİÇ oluşmuyordu. **Çözüldü:** dönem-id'leri ayrıştırıldı — offering/preflight AcademicTerm id (`ResolveTermIdAsync`), Schedule/ayar/müsaitlik/conflict legacy Semester (`ResolveOrCreateLegacySemesterAsync` find-or-create) kullanıyor. Tek dönemli seed'de davranış birebir aynı (termId==legacyId). **2 regresyon testi** eklendi (ayrışmış dönemde çökme yok + offering bulunuyor); toplam **41/41 test** geçiyor.

## Doğrulama (final)
`dotnet build` (API + Services) **0 hata** · **Backend.Tests 41/41** (mevcut 39 + 2 TERM-01 regresyon + 3 çizelge-görüntüleme regresyon dahil) · frontend `npm run build` (tsc+vite) **0 hata**. TERM-01'in tek dönemli demo akışını bozmadığı, ayrışmış dönemde çizelge ürettiği otomatik testlerle kanıtlandı.
