# UniSchedule — Üniversite Ders ve Sınav Çizelgeleme Sistemi

> 🙏 Bitirme projemde danışmanım olan **Dr. Öğr. Üyesi Davut Arı**'ya katkılarından ve desteklerinden dolayı teşekkür etmekteyim.

[![CI](https://github.com/EkemenCengel/UniSchedule/actions/workflows/ci.yml/badge.svg)](https://github.com/EkemenCengel/UniSchedule/actions/workflows/ci.yml)
![.NET 8](https://img.shields.io/badge/.NET-8-512BD4?logo=dotnet&logoColor=white)
![React 19](https://img.shields.io/badge/React-19-61DAFB?logo=react&logoColor=black)
![MySQL 8](https://img.shields.io/badge/MySQL-8-4479A1?logo=mysql&logoColor=white)
![OR-Tools](https://img.shields.io/badge/Solver-OR--Tools%20CP--SAT-0d9488)

UniSchedule, bir üniversitenin **haftalık ders programını** ve **sınav programını** otomatik olarak hazırlayan web tabanlı bir çizelgeleme sistemidir. Derslik, öğretim elemanı ve öğrenci grubu çakışmalarını kısıt-tabanlı bir çözücüyle (Google OR-Tools CP-SAT) engeller; üretilen programı sınıf sınıf görüntülemeye, sürükle-bırak ile düzenlemeye ve PDF/Excel olarak dışa aktarmaya izin verir. Bitlis Eren Üniversitesi (BEU) senaryosu için geliştirilmiş bir bitirme projesidir.

![Sınıf programı](docs/images/sinif-programi.jpg)

> 📘 Uygulamanın ekran ekran nasıl kullanılacağı: **[Kullanım Kılavuzu](docs/KULLANIM_KILAVUZU.md)**

---

## İçindekiler

- [Ne İşe Yarar?](#ne-işe-yarar)
- [Ekran Görüntüleri](#ekran-görüntüleri)
- [Nasıl Çalışır? — 4 Adımda Dönem Programı](#nasıl-çalışır--4-adımda-dönem-programı)
- [Özellikler](#özellikler)
- [Temel Kavramlar](#temel-kavramlar)
- [Kurulum ve Çalıştırma](#kurulum-ve-çalıştırma)
- [Demo Hesapları](#demo-hesapları)
- [Roller ve Yetkiler](#roller-ve-yetkiler)
- [Teknoloji ve Mimari](#teknoloji-ve-mimari)
- [Proje Yapısı](#proje-yapısı)
- [Testler ve Sürekli Entegrasyon](#testler-ve-sürekli-entegrasyon)
- [Yapılandırma](#yapılandırma)
- [Güvenlik ve Veri Bütünlüğü](#güvenlik-ve-veri-bütünlüğü)
- [Bilinen Sınırlamalar](#bilinen-sınırlamalar)
- [Belgeler](#belgeler)

---

## Ne İşe Yarar?

Bir fakültede her dönem onlarca dersin; uygun derslik, uygun saat ve müsait öğretim elemanıyla, hiçbir öğrenci grubunun iki dersi çakışmayacak şekilde yerleştirilmesi gerekir. Bu iş elle yapıldığında haftalar sürer ve hata yapmak kolaydır. Sınav döneminde ise aynı problem tarih, salon kapasitesi ve gözetmen ataması eklenerek tekrar çözülür.

UniSchedule bu süreci üç adıma indirir:

1. **Veriyi tanımla** — Bölüm, ders, açılan ders, öğretim elemanı, derslik, öğrenci grubu ve zaman dilimleri ekrandan girilir veya CSV/Excel ile toplu yüklenir. Öğretim elemanları kendi haftalık müsaitliklerini portaldan işaretler.
2. **Çöz** — Çözücü tüm zorunlu kuralları (çakışma yok, kapasite yeterli, hoca müsait…) sağlayan bir program üretir; tercihleri (öğle arası, ders yayılımı, adil iş yükü…) mümkün olduğunca gözetir. Demo verisinde 22 ders oturumu ~10 saniyede, 14 sınav 1 saniyenin altında yerleşir.
3. **İncele, düzenle, yayınla** — Program sınıf sınıf incelenir, gerekirse sürükle-bırak ile taşınır (her taşıma kurallara göre doğrulanır) ve yayınlanır. Öğrenciler ve hocalar kendi programlarını görür.

---

## Ekran Görüntüleri

| | |
|---|---|
| **Giriş** — personel (kullanıcı adı + şifre) ve öğrenci (numara + bölüm + sınıf) girişi<br>![Giriş](docs/images/giris.jpg) | **Panel** — 4 adımlı planlama akışı, özet sayılar, son çizelge ve son aktiviteler<br>![Panel](docs/images/panel.jpg) |
| **Sınıf programı** — Bölüm → Sınıf → Şube seçerek her sınıfın kendi haftalık programı<br>![Sınıf programı](docs/images/sinif-programi.jpg) | **Genel görünüm + arama** — tüm üniversite; aranan hoca/ders öne çıkar, diğerleri soluklaşır<br>![Genel görünüm](docs/images/genel-gorunum-arama.jpg) |
| **Çizelge oluşturma** — dönem/bölüm/ders seçimi, ön kontrol, çöz, yayınla<br>![Çizelge oluştur](docs/images/cizelge-olustur.jpg) | **Sınav programı (haftalık)** — tarihli sınav kartları, ders lejantı<br>![Sınav programı grid](docs/images/sinav-programi-grid.jpg) |
| **Sınav programı (tablo)** — salonlar ve otomatik atanan gözetmenler (B = başgözetmen)<br>![Sınav programı tablo](docs/images/sinav-programi-tablo.jpg) | **Veri yönetimi** — açılan dersler (ders + hoca + grup + haftalık oturum)<br>![Açılan dersler](docs/images/acilan-dersler.jpg) |
| **Raporlar** — derslik kullanımı, öğretim elemanı iş yükü, saat yoğunluğu<br>![Raporlar](docs/images/raporlar.jpg) | **Öğretim elemanı portalı** — tıklayarak haftalık müsaitlik girişi<br>![Hoca portalı](docs/images/hoca-portali.jpg) |
| **Öğrenci portalı** — şifresiz giriş, yalnız kendi sınıfının programı<br>![Öğrenci portalı](docs/images/ogrenci-portali.jpg) | **Koyu tema** — tüm ekranlar açık/koyu tema destekler<br>![Koyu tema](docs/images/koyu-tema.jpg) |

---

## Nasıl Çalışır? — 4 Adımda Dönem Programı

Yönetici rolleri panelde bu adımları, her birinin durumuyla (✓ tamamlandı / sıradaki / bekliyor) görür:

| Adım | Ne yapılır? | Nerede? |
|---|---|---|
| **1. Verileri hazırla** | Dersler, açılan dersler (hangi grup hangi dersi hangi hocadan alıyor), hocalar, derslikler, gruplar ve zaman dilimleri tanımlanır. Hocalar müsaitliklerini girer. | *Veriler* menüsü, *İçe / Dışa Aktar* |
| **2. Ders programını oluştur** | Dönem ve dersler seçilir, **Ön Kontrol** eksikleri listeler, **Çöz** programı üretir (taslak). | *Ders Programı → Çizelge Oluştur* |
| **3. Kontrol et ve yayınla** | Program sınıf sınıf incelenir, gerekirse sürükle-bırak ile düzenlenir, ihlaller kontrol edilir ve **Yayınla** ile kesinleştirilir. | *Çizelgeyi Görüntüle*, *İhlaller* |
| **4. Sınav programını hazırla** | Dersler ve sınav türü (vize/final/bütünleme) seçilip tarih aralığı verilir ve çözülür; sınavı tanımlı olmayan dersler için sınav otomatik oluşturulur. **Gözetmen Ata** ile salonlara gözetmen atanır. | *Sınav Programı* menüsü |

Ayrıntılı anlatım ve her ekranın açıklaması: **[docs/KULLANIM_KILAVUZU.md](docs/KULLANIM_KILAVUZU.md)**

---

## Özellikler

### Çizelgeleme
- **Ders programı çözücüsü** — OR-Tools CP-SAT modeli, çözüm bulunamazsa açgözlü (greedy) yedek algoritma.
  - *Zorunlu (hard) kurallar:* derslik / öğretim elemanı / öğrenci grubu çakışması yok, derslik kapasitesi ve türü (sınıf/laboratuvar) uygun, hoca müsait, özel çakışma kuralları.
  - *Tercih (soft) kuralları:* hocanın tercih ettiği saatler, öğle arası, dersin haftaya yayılması, ardışık ders sınırı, bina değişimi, adil iş yükü. Ağırlıkları *Kısıt Ağırlıkları* ekranından ayarlanır.
- **Sınav programı çözücüsü** — Tarih + saat ataması, salon kapasitesine göre derslik tahsisi, grup/hoca çakışma engeli; aynı grubun sınavlarını farklı günlere yayar ve aralarında istenen gün aralığını gözetir. Aynı dersin şubeleri tek sınavda birleşir; seçilen derslerden sınavı tanımlı olmayanlar için sınav otomatik oluşturulur.
- **Otomatik gözetmen ataması** — Dersin hocası başgözetmen olur; ~50 öğrenciye 1 ek gözetmen, iş yükü dengeli ve bölüm havuzundan atanır. Aynı saatteki sınavlarda önce tüm ders hocaları kendi sınavlarına ayrılır, sonra ek gözetmenler atanır.
- **Doğrulamalı elle düzenleme** — Taslak programda ders kartı sürüklenip bırakılır; taşıma, derslik/hoca/grup çakışması, kapasite, müsaitlik ve öğle arası kurallarına göre kontrol edilir.
- **Senaryolar** — Aynı dönem için birden fazla çizelge (isimli) saklanır, karşılaştırılır, onaylanır/reddedilir.

### Görüntüleme ve kullanım
- **Sınıf programı görünümü** — Bölüm → Sınıf → Şube çipleriyle her sınıfın kendi programı (ör. *Bilgisayar Mühendisliği · 3. Sınıf · CENG3A*). Ayrıca genel, bölüm, öğretim elemanı ve derslik görünümleri.
- **Okunaklı haftalık ızgara** — Derse göre sabit renkler ve renk açıklaması (lejant), ders adı / derslik / hocanın tam adı içeren kartlar, ders-hoca-derslik-grup araması ve vurgulama, gün başına ders sayısı.
- **Dışa aktarma** — PDF, Excel ve ekrandakiyle birebir aynı, yazdırılabilir HTML tablo.
- **Planlama akışı paneli** — Sıradaki adımı ve her adımın durumunu gösterir, tek tıkla ilgili ekrana götürür.
- **İş akışına göre menü** — Ders Programı → Sınav Programı → Veriler → Kurallar → Akademik Yapı → Raporlar; açık/kapalı grup tercihi hatırlanır.
- **Portallar** — Öğretim elemanı (müsaitlik takvimi, kendi programı), asistan (gözetmenlik görevleri, sınav işlemleri), öğrenci (şifresiz giriş, kendi programı).
- **Raporlar** — Derslik kullanımı, öğretim elemanı iş yükü, saat yoğunluğu grafikleri.
- **İçe / dışa aktarma** — 9 veri türü için CSV/Excel şablonları; yüklemeden önce doğrulama önizlemesi.
- **İki dil, iki tema** — Türkçe (varsayılan) / İngilizce arayüz; açık / koyu tema.

### Güvenlik
- JWT + ASP.NET Identity, 6 rol ve 7 yetki politikası, bölüm bazlı veri kapsamı, denetim kaydı, giriş hız sınırı ve hesap kilitleme (ayrıntılar aşağıda).

---

## Temel Kavramlar

| Kavram | Açıklama |
|---|---|
| **Ders** (Course) | Katalogdaki ders tanımı: kod, ad, teorik/uygulama saati, laboratuvar gerekip gerekmediği. Ör. *CENG301 Algorithms*. |
| **Açılan ders** (Offering) | Bir dersin belirli bir dönemde, belirli bir **öğrenci grubuna**, belirli bir **hocayla** açılması. Haftalık oturum sayısı, oturum süresi ve gerekli derslik türü burada tanımlanır. Çözücü açılan dersleri yerleştirir. |
| **Öğrenci grubu / şube** | Aynı programı izleyen öğrenciler. Kod biçimi *Bölüm + Sınıf + Şube*: `CENG3A` = Bilgisayar Mühendisliği 3. sınıf A şubesi. |
| **Zaman dilimi** | Haftanın bir günündeki bir ders saati (ör. Pazartesi 08:00–09:00). |
| **Zorunlu / tercih kuralı** | *Hard* kural asla ihlal edilmez (çakışma gibi). *Soft* kural ihlal edilebilir ama ceza puanı doğurur; çözücü toplam cezayı en aza indirir. |
| **Ön kontrol** (Preflight) | Çözmeden önce eksikleri (derslik yok, uygun yerleşim adayı yok…) listeleyen kontrol. |
| **Taslak / Yayın / Arşiv** | Çözücü **taslak** üretir; yalnız taslak düzenlenebilir. **Yayınlanan** program kesinleşir, öncekiler **arşive** düşer. |
| **Senaryo** | İsim verilmiş bir çizelge sürümü (ör. "Final taslağı"); sınav programları da senaryo olarak saklanır. |
| **Başgözetmen / Gözetmen** | Başgözetmen sınavın sorumlusudur (dersin hocası). Gözetmenler salon kalabalığına göre eklenir. |

---

## Kurulum ve Çalıştırma

### Gereksinimler

- **.NET 8 SDK**
- **Node.js 20.19+ veya 22+** (npm) — Vite 7 gereksinimi
- **MySQL 8** (yerel sunucu)

### 0) Depoyu klonlayın

```bash
git clone https://github.com/EkemenCengel/UniSchedule.git
cd UniSchedule
```

### 1) Veritabanı bağlantısı

MySQL sunucusunu çalıştırın. Depodaki `API/appsettings.json` gerçek şifre içermez (`YOUR_MYSQL_PASSWORD`). Yerel şifrenizi git'e girmeyen bir dosyada tanımlayın:

```bash
cd API
cp appsettings.Development.example.json appsettings.Development.json   # Windows: copy
# appsettings.Development.json içindeki YOUR_MYSQL_PASSWORD'ü kendi MySQL şifrenizle değiştirin
```

`appsettings.Development.json` `.gitignore` ile hariç tutulur; şifreniz commit edilmez. Alternatif olarak `ConnectionStrings__DefaultConnection` ortam değişkeni kullanılabilir.

Veritabanı (`unischedule_db`) ve şema, uygulama ilk açıldığında **otomatik oluşturulur** ve demo verisi yüklenir (migrate + seed).

### 2) Backend (API)

```bash
cd API
dotnet run
```

- API: **http://localhost:5024**
- Swagger arayüzü: **http://localhost:5024/swagger**

### 3) Frontend

```bash
cd frontend
npm install
npm run dev
```

- Arayüz: **http://localhost:5173**
- API adresi varsayılan olarak `http://localhost:5024/api`'dir. Değiştirmek için `frontend/.env.example` dosyasını `frontend/.env` olarak kopyalayıp `VITE_API_BASE_URL` değerini düzenleyin.

### 4) İlk deneme

1. `admin` / `P@ssw0rd!` ile giriş yapın — panel, planlama akışını gösterir.
2. **Çizelge Oluştur** → *Tümünü Seç* → **Ön Kontrol** → **Çöz**.
3. **Çizelgeyi Görüntüle** → bir bölüm ve sınıf seçin; beğenirseniz **Çizelge Oluştur → Yayınla**.
4. **Sınav Programı** → *Tümünü Seç*, tarih aralığı ve *Sınav Türü: Vize* → **Çöz** → **Gözetmen Ata**.
5. Öğrenci girişi: *Öğrenci Girişi* sekmesi → `20210001`, *Computer Engineering*, *3. Sınıf*.

---

## Demo Hesapları

Tüm personel hesaplarının şifresi: **`P@ssw0rd!`** (yalnız yerel demo verisi içindir)

| Kullanıcı adı | Rol | Kapsam |
|---------------|-----|--------|
| `root` | Root | Tüm platform |
| `admin` | SuperAdmin | Tüm üniversite |
| `ceng.coordinator` | DepartmentCoordinator | CENG bölümü |
| `ayse.yilmaz` | Instructor | CENG (öğretim elemanı) |
| `mehmet.demir` | Assistant | CENG (asistan, sınav yetkili) |

**Öğrenci girişi** (şifresiz — numara + bölüm + sınıf):

| Öğrenci no | Bölüm | Sınıf | Grup |
|------------|-------|-------|------|
| `20210001` | CENG | 3 | CENG3A |
| `20210002` | CENG | 3 | CENG3A |
| `20210003` | CENG | 3 | CENG3A |
| `20210010` | CENG | 3 | CENG3B |

---

## Roller ve Yetkiler

| Rol | Ne yapabilir? | Girişte açılan ekran |
|-----|---------------|----------------------|
| **Root** | Her şey; platform süper kullanıcısı. | Panel |
| **SuperAdmin** | Tüm üniversitenin verisi, çizelgeleri, içe/dışa aktarma, denetim kaydı. | Panel |
| **DepartmentCoordinator** | Yalnız kendi bölümünün dersleri, açılan dersleri, hocaları, grupları; kendi bölümü için ders ve sınav programı. | Panel |
| **Instructor** | Kendi müsaitliğini girer, kendi ders programını ve bildirimlerini görür. | Öğretim Elemanı Portalı |
| **Assistant** | Kendi bölümünde sınav tanımı, sınav programı ve gözetmen ataması; kendi gözetmenlik görevleri. Ders verisini değiştiremez. | Asistan Portalı |
| **Student** | Yalnız kendi grubunun haftalık programını görür. | Ders Programım |

Yetkilendirme 7 politika ile uygulanır (`RequireRoot`, `RequireAdmin`, `ManageAcademicData`, `ManageExamData`, `InstructorPortal`, `AssistantPortal`, `StudentPortal`). Bölüm rolleri başka bölümün verisine eriştiğinde okuma için **404**, yazma için **403 + denetim kaydı** döner. Bir yönetici kendisine eşit/üstün bir rolü atayamaz veya silemez.

---

## Teknoloji ve Mimari

| Katman | Teknoloji |
|---|---|
| Backend | .NET 8, ASP.NET Core Web API, Entity Framework Core (Pomelo MySQL), FluentValidation |
| Çözücü | Google OR-Tools (CP-SAT) + greedy yedek |
| Kimlik | ASP.NET Core Identity + JWT Bearer |
| Dışa aktarma | QuestPDF (PDF), ClosedXML (Excel), CsvHelper |
| Frontend | React 19, Vite 7, React Router 7, Axios, Recharts, react-icons |
| Test | xUnit + EF Core InMemory (backend), Vitest + Testing Library (frontend) |

Backend katmanlı bir mimari kullanır:

```
API          (Controller'lar, güvenlik, DTO/Contract, doğrulama, middleware)
 └── Services     (iş mantığı + OR-Tools çözücüleri: ScheduleService, ExamScheduleService)
      └── Repositories (EF Core DbContext, generic + özel repolar)
           └── Entities     (domain modeli + enum'lar)
```

- **Controller'lar** ince bir "HTTP + yetki + bölüm kapsamı" kabuğudur; iş mantığını servislere devreder.
- **Çözücü yazmaları** tek bir transaction içinde yapılır (yarım kalmış çizelge oluşmaz); art arda gelen aynı istekler için 30 sn'lik tekrar koruması (idempotency) vardır.
- **Frontend**, `ErrorBoundary → Language → Toast → Auth` sağlayıcı zinciri altında çalışır; veri yönetimi ekranlarının çoğu tek bir konfigürasyon tabanlı `EntityCrudPage` bileşeniyle üretilir. Haftalık ızgara (`WeeklyGrid`) ders, sınav ve öğrenci ekranlarında ortak kullanılır.
- Uygulama her açılışta veritabanını **migrate eder ve seed eder** (`ApplicationSeeder`).

---

## Proje Yapısı

```
UniSchedule/
├── API/                 # ASP.NET Core Web API (controller, güvenlik, DTO, seed, Program.cs)
├── Services/            # İş mantığı + OR-Tools çözücüleri + servis modelleri
├── Repositories/        # EF Core DbContext + generic/özel repolar
├── Entities/            # Domain entity'leri ve enum'lar
├── Backend.Tests/       # xUnit testleri (EF Core InMemory)
├── frontend/            # React 19 + Vite SPA
│   └── src/             # pages, components, context, api, i18n, routes, utils
├── docs/                # Kullanım kılavuzu, teknik raporlar, test planı, ekran görüntüleri
├── scripts/             # Yardımcı betikler (örn. seed_exam_program.py)
├── test_data/           # Örnek CSV içe-aktarma verileri
├── .github/workflows/   # GitHub Actions: backend + frontend derleme ve testleri
└── DPC_projesi_bitirme.sln
```

---

## Testler ve Sürekli Entegrasyon

**Backend** — 45 test (xUnit + EF Core InMemory; servis ve repo seviyesinde regresyon odaklı, MySQL gerektirmez):

```bash
dotnet test   # depo kök dizininde
```

**Frontend** — 6 test (Vitest + Testing Library):

```bash
cd frontend
npm test
```

Her `push` ve `pull request`'te `.github/workflows/ci.yml` backend'i (derleme + test) ve frontend'i (test + `tsc` + `vite build`) GitHub Actions üzerinde otomatik çalıştırır.

---

## Yapılandırma

`API/appsettings.json` (depoda, gizli bilgi içermez) + `API/appsettings.Development.json` (yerel, git dışı):

- **`ConnectionStrings:DefaultConnection`** — MySQL bağlantı dizesi. Gerçek şifre yalnız yerel `appsettings.Development.json` dosyasında veya ortam değişkeninde tutulur.
- **`Jwt:Key`** — JWT imza anahtarı. Geliştirmede yer tutucu kullanılır; **production'da** anahtar 32 karakterden kısa ya da yer tutucuysa veya bağlantı dizesi bilinen zayıf bir şifre içeriyorsa uygulama başlamayı reddeder (fail-fast). Production'da `Jwt__Key` ortam değişkeniyle verin.
- **`Jwt:AccessTokenMinutes`** — Oturum (erişim token'ı) süresi, varsayılan 120 dk.

CORS yalnızca `http://localhost:5173` (ve 5174) adreslerine izin verir. HTTPS yönlendirmesi yalnızca production'da etkindir.

---

## Güvenlik ve Veri Bütünlüğü

- **JWT + ASP.NET Identity** (PBKDF2 ile şifre saklama), şifre değiştirme / sıfırlama akışları, kullanıcı adı tahmin etmeye karşı koruma.
- **Giriş hız sınırı** — IP başına dakikada 5 deneme; **hesap kilitleme** — 5 hatalı denemede 5 dakika.
- **Bölüm bazlı kapsam** — Çizelgeler, raporlar, ihlaller ve denetim kaydı dahil bölüm rolleri yalnız kendi bölümünü görür.
- **Denetim kaydı** — Giriş olayları, ekleme/güncelleme/silme işlemleri ve engellenen bölüm dışı erişimler (önem derecesi, IP, kullanıcı, başarı durumu ile).
- **Soft-delete + tekrarlanabilir seed** — Yerleşik kısıtlar ve referans veriler tutarlı biçimde yeniden yüklenir.
- **Atomik çözücü yazmaları** — Çözüm üretimi transaction ile korunur; kısmi yazma bırakmaz.

---

## Bilinen Sınırlamalar

- **Bölüm bazlı çözüm:** Bir bölüm koordinatörü yalnız kendi bölümü için program ürettiğinde, dönemin önceki taslakları arşivlenir ve diğer bölümlerin derslik kullanımı hesaba katılmaz. Tüm üniversitenin programını tek seferde `admin` hesabıyla üretmeniz önerilir.
- **Kısıt örnekleri** (*Kurallar → Kısıt Örnekleri*) şu an kayıt amaçlıdır; çözücü henüz bunları kullanmaz (ekranda uyarı gösterilir).
- Sınav tanımındaki **özel derslik** işareti bilgi amaçlıdır; sınav çözücüsü henüz dikkate almaz.
- Demo verisindeki bölüm adları İngilizcedir (*Computer Engineering* vb.); *Veriler → Bölümler* ekranından değiştirilebilir. Bazı denetim kaydı açıklamaları backend'den İngilizce gelir.

---

## Belgeler

| Belge | İçerik |
|---|---|
| [docs/KULLANIM_KILAVUZU.md](docs/KULLANIM_KILAVUZU.md) | Ekran ekran kullanım kılavuzu, rol bazlı iş akışları, sık sorulan sorular |
| [docs/kullanim-kilavuzu.docx](docs/kullanim-kilavuzu.docx) | Kullanım kılavuzunun Word sürümü (önceki sürüm) |
| [docs/PIPELINE_ANALIZ_RAPORU.md](docs/PIPELINE_ANALIZ_RAPORU.md) | Çizelgeleme hattının (veri → çözücü → görünüm) teknik analizi |
| [docs/E2E_TEST_PLANI.md](docs/E2E_TEST_PLANI.md) | Uçtan uca test planı |
| [docs/kalite-denetimi-2026-06.md](docs/kalite-denetimi-2026-06.md) | Kalite denetimi bulguları ve düzeltmeleri |
| [docs/beu-schema-v4-alignment.md](docs/beu-schema-v4-alignment.md) | Veritabanı şeması (BEU v4) uyum notları |
