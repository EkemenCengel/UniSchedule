# UniSchedule Kullanım Kılavuzu

Bu kılavuz UniSchedule'ın ekranlarını ve bir dönem programının baştan sona nasıl hazırlanacağını anlatır. Kurulum için [README](../README.md#kurulum-ve-çalıştırma) dosyasına bakın.

## İçindekiler

1. [Giriş ve hesaplar](#1-giriş-ve-hesaplar)
2. [Arayüzü tanıyalım](#2-arayüzü-tanıyalım)
3. [Panel ve planlama akışı](#3-panel-ve-planlama-akışı)
4. [Adım 1 — Verileri hazırlamak](#4-adım-1--verileri-hazırlamak)
5. [Kurallar ve kısıtlar](#5-kurallar-ve-kısıtlar)
6. [Adım 2 — Ders programını oluşturmak](#6-adım-2--ders-programını-oluşturmak)
7. [Adım 3 — Programı incelemek, düzenlemek, yayınlamak](#7-adım-3--programı-incelemek-düzenlemek-yayınlamak)
8. [Adım 4 — Sınav programı ve gözetmenler](#8-adım-4--sınav-programı-ve-gözetmenler)
9. [Rollere göre kullanım](#9-rollere-göre-kullanım)
10. [Raporlar, bildirimler ve denetim kaydı](#10-raporlar-bildirimler-ve-denetim-kaydı)
11. [Sık sorulan sorular ve sorun giderme](#11-sık-sorulan-sorular-ve-sorun-giderme)

---

## 1. Giriş ve hesaplar

![Giriş ekranı](images/giris.jpg)

Giriş ekranında iki sekme vardır:

- **Personel Girişi** — Kullanıcı adı ve şifre ile. Yöneticiler, bölüm koordinatörleri, öğretim elemanları ve asistanlar bu sekmeyi kullanır.
- **Öğrenci Girişi** — Şifre gerekmez: **öğrenci numarası**, **bölüm** ve **sınıf** seçilir. Öğrenci yalnız kendi grubunun programını görür.

Sağ üstteki açılır listeden arayüz dili (Türkçe / English) değiştirilebilir. Şifresini unutan personel **Şifremi unuttum** bağlantısını kullanır.

Girişten sonra herkes rolüne uygun ekrana yönlendirilir: yöneticiler **Panel**'e, öğretim elemanları **Öğretim Elemanı Portalı**'na, asistanlar **Asistan Portalı**'na, öğrenciler **Ders Programım** ekranına.

> **Güvenlik:** Aynı IP'den dakikada en fazla 5 giriş denemesi yapılabilir. Bir hesapla 5 kez hatalı şifre girilirse hesap 5 dakika kilitlenir. Oturum 120 dakika sonra sona erer.

Demo hesapları için [README → Demo Hesapları](../README.md#demo-hesapları) bölümüne bakın.

---

## 2. Arayüzü tanıyalım

![Panel](images/panel.jpg)

### Üst çubuk
- **Dönem** — Aktif akademik dönem (ör. *2026-2027 Güz*).
- **Dil** — Türkçe / English.
- **Tema** (ay/güneş simgesi) — Açık ve koyu tema arasında geçiş. Tercih hatırlanır.
- **Bildirimler** (zil simgesi).
- **Kullanıcı menüsü** — *Şifre Değiştir*, *Çıkış Yap*.

### Yan menü
Menü, işlerin yapılış sırasına göre gruplanmıştır. Yalnız açık olan sayfanın grubu ve *Ders Programı* grubu açık gelir; kapalı grupların yanında kaç sayfa içerdiği yazar. Hangi grupları açık bıraktığınız tarayıcıda hatırlanır. Alttaki **Daralt** düğmesi menüyü simgelere indirir.

| Grup | Sayfalar | Ne için? |
|---|---|---|
| **Ders Programı** | Çizelge Oluştur, Çizelgeyi Görüntüle, Senaryolar, İhlaller | Haftalık ders programını üretmek, incelemek ve yayınlamak |
| **Sınav Programı** | Sınavlar, Sınav Programı | Sınav tanımları, sınav takvimi ve gözetmen ataması |
| **Veriler** | Bölümler, Dersler, Açılan Dersler, Öğretim Elemanları, Derslikler, Öğrenci Grupları, Zaman Dilimleri, İçe / Dışa Aktar | Çözücünün kullandığı temel veriler |
| **Kurallar ve Kısıtlar** | Kısıt Ağırlıkları, Kısıt Tanımları, Kısıt Örnekleri, Ders İlişkileri | Çözücünün uyacağı kurallar ve tercihlerin önemi |
| **Akademik Yapı** | Akademik Dönemler, Üniversiteler, Fakülteler, Programlar, Müfredatlar | Nadiren değişen kurumsal tanımlar |
| **Raporlar ve Sistem** | Raporlar, Bildirimler, Denetim Kayıtları | Analiz grafikleri ve sistem hareketleri |

Gördüğünüz gruplar rolünüze göre değişir (bkz. [Rollere göre kullanım](#9-rollere-göre-kullanım)).

---

## 3. Panel ve planlama akışı

Panelin en üstündeki **Planlama Akışı**, bir dönem programının dört adımını gösterir:

| Adım | Tamamlandı sayılır, eğer… |
|---|---|
| 1. Verileri hazırla | Ders, açılan ders, öğretim elemanı ve derslik sayılarının hepsi sıfırdan büyükse |
| 2. Ders programını oluştur | Dönem için en az bir çizelge üretilmişse |
| 3. Kontrol et ve yayınla | En son çizelge yayınlanmışsa |
| 4. Sınav programını hazırla | En az bir sınav programı kaydedilmişse |

Sıradaki adım turkuaz çerçeveyle vurgulanır; her kartın altındaki düğme sizi ilgili ekrana götürür. Sağ üstteki çubuk kaç adımın bittiğini gösterir.

Panelin geri kalanında:
- **Özet kartları** — bölüm, ders, öğretim elemanı, derslik ve açılan ders sayıları.
- **Son Çizelge** — adı, durumu (Taslak / Yayımlandı), yerleşen oturum sayısı, katı ihlal sayısı (0 olmalı), yumuşak puan (tercih cezalarının toplamı; sıfıra ne kadar yakınsa o kadar iyi) ve çözüm süresi.
- **Son Aktiviteler** — oturum açma, program oluşturma, veri değişikliği gibi son sistem hareketleri.

---

## 4. Adım 1 — Verileri hazırlamak

![Açılan dersler](images/acilan-dersler.jpg)

Çözücünün doğru bir program üretmesi için veriler aşağıdaki sırayla tanımlanmalıdır. Her veri ekranı aynı düzendedir: üstte arama kutusu ve **+ Yeni** düğmesi, tabloda sütun başlığına tıklayarak sıralama, her satırda düzenle (kalem) ve sil (çöp kutusu) düğmeleri.

| Sıra | Ekran | Ne girilir? | İpucu |
|---|---|---|---|
| 1 | **Akademik Dönemler** (Akademik Yapı) | Dönem adı, türü (Güz/Bahar/Yaz), başlangıç-bitiş tarihi | **Klonla**, seçilen dönemin tür ve tarih bilgileriyle yeni (pasif) bir dönem oluşturur; dersler kopyalanmaz. |
| 2 | **Bölümler** | Kod ve ad (ör. `CENG` — Bilgisayar Mühendisliği) | Kod, grup kodlarının başında kullanılır. |
| 3 | **Derslikler** | Kod, ad, kapasite, tür (sınıf / laboratuvar / amfi / toplantı), fakülte | Kapasitesi grubun öğrenci sayısından küçük olan derslik o gruba verilmez; laboratuvar gerektiren dersler laboratuvara yerleşir. |
| 4 | **Zaman Dilimleri** | Gün, başlangıç-bitiş saati, sıra | Başlangıç, bitişten önce olmalıdır. |
| 5 | **Öğretim Elemanları** | Unvan, ad, soyad, e-posta, bölüm | Her öğretim elemanının **müsaitlik takvimi** buradan veya kendi portalından düzenlenir. |
| 6 | **Öğrenci Grupları** | Kod (ör. `CENG3A`), ad, bölüm, sınıf, öğrenci sayısı | Aynı sınıfın birden fazla şubesi olabilir (`CENG3A`, `CENG3B`). |
| 7 | **Dersler** | Kod, ad, teorik/uygulama saati, laboratuvar gerekli mi, bölüm | Ders, katalogdaki tanımdır; tek başına programa girmez. |
| 8 | **Açılan Dersler** | Ders + öğretim elemanı + öğrenci grubu + dönem, haftalık oturum sayısı, oturum süresi (dilim), gerekli derslik türü | **Çözücü yalnız açılan dersleri yerleştirir.** Aynı ders iki şubeye açılıyorsa iki kayıt girilir. |

### Toplu yükleme — İçe / Dışa Aktar
Bölümler, dersler, derslikler, öğrenci grupları, zaman dilimleri, öğretim elemanları, açılan dersler, müfredatlar ve programlar CSV veya Excel ile toplu yüklenebilir:

1. **Varlık** (ör. Dersler) ve **Biçim** (CSV/Excel) seçin, gerekirse **Şablon** indirin.
2. Doldurduğunuz dosyayı seçip **Doğrula** deyin; **Doğrulama Önizlemesi** hatalı satırları gösterir.
3. Hata yoksa **İçe Aktar** ile kaydedin. Doğrulama hatası varsa içe aktarma durur ve hatalı satırlar listelenir.

Örnek dosyalar: [`test_data/`](../test_data).

---

## 5. Kurallar ve kısıtlar

- **Kısıt Ağırlıkları** — Çözücünün kurallarının listesi. Her kural *Hard* (zorunlu, asla ihlal edilmez) veya *Soft* (tercih, ihlali ceza puanı doğurur) türündedir. Soft kuralların **ağırlığı** değiştirilip Enter'a basılarak kaydedilir; ağırlık arttıkça çözücü o tercihe daha çok uyar. Kurallar etkin/devre dışı yapılabilir (yerleşik zorunlu kurallar kapatılamaz). Aynı ekranda dönem ayarları da vardır: **günlük en fazla ders saati**, **öğle arası başlangıç/bitiş** ve **çözüm zaman aşımı** (*Ayarları Kaydet*).
- **Kısıt Tanımları / Kısıt Örnekleri** — Dinamik kural modeli (kapsam: üniversite/fakülte/bölüm/ders). *Kısıt örnekleri şu an kayıt amaçlıdır; çözücü henüz bunları kullanmaz (ekranda uyarı gösterilir).*
- **Ders İlişkileri** — İki sekme: **Bölüm paylaşımları** (bir dersin birden fazla bölüme açılması) ve **Eşdeğerlikler** (birbirinin yerine sayılan dersler).

---

## 6. Adım 2 — Ders programını oluşturmak

![Çizelge oluştur](images/cizelge-olustur.jpg)

**Ders Programı → Çizelge Oluştur** ekranında:

1. **Dönem** ve isteğe bağlı olarak **Bölüm** seçin. *Tüm Bölümler* tüm üniversitenin programını tek seferde üretir (önerilen).
2. İsterseniz bir **Çizelge Adı** verin (ör. *2026-2027 Güz Ders Programı*). Ad, sonradan çizelge listelerinde görünür.
3. **Ders Seçimi** bölümünde programa girecek açılan dersleri işaretleyin. *Tümünü Seç* / *Temizle*, gruba göre süzme, arama ve *Sadece seçilenler* seçenekleri vardır. Sık kullandığınız seçimi bir adla **Kayıtlı Seçimler**'e kaydedip sonra *Uygula* ile geri yükleyebilirsiniz.
4. **Ön Kontrol** — Çözmeden önce eksikleri listeler (ör. "uygun derslik yok", "uygun yerleşim adayı yok"). Sorun yoksa *Ön kontrol başarılı* mesajı görünür.
5. **Çöz** — Çözücü çalışır (demo verisinde ~10 sn). Sonuç bir **taslak** olarak kaydedilir ve *Güncel Özet* bölümünde oturum sayısı, katı ihlal (0 olmalı) ve yumuşak puan gösterilir. *Çözümden sonra hemen yayınla* işaretliyse taslak beklemeden yayınlanır.
6. **Yayınla** — En son taslağı yayınlar; önceki yayın arşive düşer.

> **Not:** Aynı düğmeye 30 saniye içinde tekrar basılırsa çözücü yeniden çalışmaz, az önceki sonuç döner (yanlışlıkla çift tıklamaya karşı koruma).

**Taslağı Kaydet** — Düzenleme yapmak istediğiniz yayınlanmış bir program varsa, ondan yeni bir taslak kopyası oluşturur (yalnız taslaklar düzenlenebilir).

---

## 7. Adım 3 — Programı incelemek, düzenlemek, yayınlamak

### Sınıf programı

![Sınıf programı](images/sinif-programi.jpg)

**Ders Programı → Çizelgeyi Görüntüle** ekranı varsayılan olarak **Sınıf Programı** görünümüyle açılır:

1. Üstteki **Görüntülenecek Çizelge** listesinden çizelgeyi seçin (varsayılan: en son çizelge). Yanındaki çöp kutusu seçili çizelgeyi siler.
2. **Bölüm** çiplerinden bölümü, **Sınıf** çiplerinden sınıfı seçin. Sınıfın birden fazla şubesi varsa **Şube** çipleri de görünür (ör. `CENG3A` / `CENG3B`).
3. Başlıkta seçilen sınıf (ör. *Computer Engineering · 3. Sınıf*), grup kodu ve öğrenci sayısı yazar; altında yalnız o sınıfın haftalık programı görünür.

Bölüm koordinatörleri sayfayı kendi bölümleriyle açar.

### Haftalık ızgarayı okumak
- Her **kart** bir ders oturumudur: ders kodu ve adı, derslik (📍) ve öğretim elemanı (👤). Birden fazla grubun bulunduğu görünümlerde kartın sağ üstünde grup kodu da yazar.
- Her ders **kendine özgü bir renkle** gösterilir; aynı ders tüm görünümlerde aynı renktedir. Izgaranın üstündeki **renk açıklamasında** (lejant) dersin kodu ve adı yazar; bir derse tıklamak o dersi vurgular.
- **Gün başlıkları** o gün kaç ders olduğunu, **saat sütunu** dersin başlangıç ve bitiş saatini gösterir. Hiç ders olmayan saatler taralı ve alçak çizilir.

### Görünüm türleri ve arama

![Genel görünüm ve arama](images/genel-gorunum-arama.jpg)

**Görünüm Türü** listesinden başka görünümler seçilebilir:

| Görünüm | Ne gösterir? |
|---|---|
| **Sınıf Programı** | Seçilen sınıfın (öğrenci grubunun) programı |
| **Tümü (Genel)** | Tüm üniversitenin programı tek ızgarada |
| **Bölüm** | Bir bölümün tüm sınıfları |
| **Öğretim Elemanı** | Bir hocanın haftalık ders yükü |
| **Derslik** | Bir dersliğin doluluğu |

Izgaranın üstündeki **arama kutusuna** ders kodu/adı, hoca adı, derslik veya grup yazıldığında eşleşen kartlar çerçeveyle öne çıkar, diğerleri soluklaşır ve eşleşme sayısı gösterilir. Örneğin genel görünümde bir hocanın adını yazmak, o hocanın haftadaki tüm derslerini bir bakışta gösterir.

Sağ üstteki düğmeler: **ızgara / tablo** görünümü geçişi, **Yenile**, **Tablo** (ekrandaki ızgaranın yazdırılabilir HTML kopyası), **PDF** ve **Excel**.

### Elle düzenleme (yalnız taslakta)
- Bir ders kartını **sürükleyip** başka bir saate **bırakın**. Taşıma kaydedilmeden önce kontrol edilir: derslik, hoca veya grup çakışması, derslik kapasitesi/türü, hoca müsaitliği ve öğle arası. Kurala aykırıysa nedeni ekranda yazar ve taşıma yapılmaz.
- Ya da karta **tıklayıp** açılan *Oturumu Taşı* penceresinde yeni **derslik** ve **saat** seçip **Doğrula ve Kaydet** deyin.
- Elle taşınan kartlarda küçük bir kalem simgesi görünür.
- Yayınlanmış bir programı düzenlemek için önce *Çizelge Oluştur → Taslağı Kaydet* ile taslak kopyası oluşturun, düzenleyip yeniden **Yayınla**yın.

### İhlaller ve senaryolar
- **İhlaller** — Çizelgedeki kural ihlallerinin listesi. *Hard* ihlal bulunmamalıdır; *Soft* ihlaller hangi tercihin neden karşılanamadığını açıklar (ör. "hoca tercih ettiği saatin dışına atanmış"). CSV olarak dışa aktarılabilir.
- **Senaryolar** — Kaydedilmiş çizelge sürümleri. Bir senaryo **Onayla** veya **Reddet** ile işaretlenebilir.

---

## 8. Adım 4 — Sınav programı ve gözetmenler

![Sınav programı — haftalık](images/sinav-programi-grid.jpg)

### Sınavları tanımlamak (isteğe bağlı)
**Sınav Programı → Sınavlar** ekranında her açılan ders için sınav tanımlanabilir: **sınav türü** (Vize / Final / Bütünleme), **süre** (dk), **gereken dilim sayısı** ve **özel derslik** işareti (*şu an bilgi amaçlıdır*).

Bu adım zorunlu değildir: sınav programı çözülürken seçilen derslerden o türde sınavı olmayanlar için **60 dakikalık sınav otomatik oluşturulur**.

### Sınav programı oluşturmak
**Sınav Programı → Sınav Programı** ekranında:

1. **Dönem**, isteğe bağlı **Bölüm** ve **Sınav Programı Adı** (ör. *2026-2027 Güz Vize Programı*) girin.
2. **Sınav (Ders) Seçimi** bölümünden programa girecek dersleri seçin (*Tümünü Seç* kullanılabilir).
3. **Başlangıç / Bitiş Tarihi**, **Min. Gün Aralığı** (aynı grubun iki sınavı arasında bırakılmaya çalışılan gün sayısı) ve **Sınav Türü**'nü seçin.
4. **Ön Kontrol** ile eksikleri görün, **Çöz** ile programı üretin. Aynı dersin farklı şubeleri **tek sınavda** birleşir; bir grubun sınavları mümkün olduğunca farklı günlere yayılır.
5. **Gözetmen Ata** — Her salona gözetmen atanır:
   - Dersin hocası **başgözetmen (B)** olur.
   - Salondaki öğrenci sayısına göre (~50 öğrenciye 1, 30'dan kalabalık salonda en az 1) **ek gözetmen** eklenir.
   - Ek gözetmenler, aynı saatte başka görevi olmayanlar arasından, en az görev almış olandan başlayarak seçilir.
   - Bir gözetmen atanamazsa nedeni uyarı olarak listelenir.

### Sonuçları görmek

![Sınav programı — tablo](images/sinav-programi-tablo.jpg)

- Üstteki **Kayıtlı Sınav Programı** listesinden daha önce üretilmiş bir programı seçip doğrudan görüntüleyebilirsiniz.
- **Tablo** görünümü tarih, ders, hoca, grup, saat, **derslikler** ve **gözetmenler** sütunlarını gösterir (B = başgözetmen). **Gruplama** ile tarihe, öğrenci grubuna veya öğretim elemanına göre gruplanabilir.
- **Haftalık ızgara** görünümü ders programıyla aynı düzendedir; kartta sınavın tarihi de yazar.
- Bir sınavı taşımak için karta (veya tablodaki kalem simgesine) tıklayın, *Sınavı Taşı* penceresinde yeni **tarih** ve **saat** seçin.
- **Tablo**, **PDF** ve **Excel** ile dışa aktarılır.

---

## 9. Rollere göre kullanım

### Yönetici (Root / SuperAdmin)
Tüm menülere erişir. Önerilen akış: verileri hazırla → **Tüm Bölümler** ile ders programını çöz → incele → yayınla → sınav programı → gözetmen ata. İçe/dışa aktarma ve denetim kayıtları yalnız yöneticilere açıktır.

### Bölüm koordinatörü
Yalnız kendi bölümünün derslerini, açılan derslerini, öğretim elemanlarını ve gruplarını yönetir; çizelge ve sınav ekranlarında yalnız kendi bölümünü görür. Başka bölümün verisine erişmeye çalışmak engellenir ve denetim kaydına yazılır.

> Koordinatör kendi bölümü için program ürettiğinde dönemin önceki taslakları arşivlenir ve diğer bölümlerin derslik kullanımı hesaba katılmaz. Programı tüm üniversite için tek seferde yönetici hesabıyla üretmek önerilir (bkz. [Bilinen Sınırlamalar](../README.md#bilinen-sınırlamalar)).

### Öğretim elemanı

![Öğretim elemanı portalı](images/hoca-portali.jpg)

- **Müsaitlik Takvimim** — Haftalık tabloda bir hücreye her tıklama durumu sırayla değiştirir: **Uygun** (yeşil) → **Uygun Değil** (kırmızı) → **Tercihli** (sarı, ★). Dönemi seçip **Müsaitliği Kaydet** deyin; kaydedilmeyen değişiklikler geçerli olmaz. Çözücü *Uygun Değil* saatlere asla ders koymaz, *Tercihli* saatleri öncelikli kullanmaya çalışır.
- **Ders Programım** — Kendi haftalık dersleri (salt okunur).
- **Bildirimler**.

### Asistan
- **Asistan Portalı** — Profil, müsaitlik takvimi ve **gözetmenlik görevleri** (hangi sınavda, hangi salonda, hangi rolde).
- **Gözetmenlik Görevlerim**, **Ders Programım**.
- **Sınavlar** ve **Sınav Programı** — Kendi bölümünde sınav tanımlayabilir, sınav programı çözebilir ve gözetmen atayabilir. Ders verisini değiştiremez.

### Öğrenci

![Öğrenci portalı](images/ogrenci-portali.jpg)

Öğrenci girişinden sonra yalnız kendi grubunun haftalık programı görünür. Arama ve renk açıklaması burada da kullanılabilir; sağ üstte tablo görünümü, **Yenile** ve **Çıkış Yap** düğmeleri vardır.

---

## 10. Raporlar, bildirimler ve denetim kaydı

![Raporlar](images/raporlar.jpg)

- **Raporlar** — **Derslik Kullanımı** (dersliklerin haftalık doluluğu), **Öğretim Elemanı İş Yükü** (hoca başına ders saati) ve saatlere göre **yoğunluk** grafikleri. Az kullanılan derslikleri ve yükü dengesiz hocaları görmek için kullanılır.
- **Bildirimler** — Size gönderilen sistem bildirimleri; okundu olarak işaretlenebilir.
- **Denetim Kayıtları** (yalnız yöneticiler) — Giriş denemeleri, veri ekleme/güncelleme/silme ve engellenen bölüm dışı erişimler; kullanıcı adı, önem derecesi ve başarı durumuna göre süzülür, CSV olarak dışa aktarılır.

---

## 11. Sık sorulan sorular ve sorun giderme

**Program ürettim ama Çizelgeyi Görüntüle'de göremiyorum.**
Üstteki *Görüntülenecek Çizelge* listesinden doğru çizelgeyi seçtiğinizden ve Sınıf Programı'nda programı olan bir sınıf seçtiğinizden emin olun. *Tümü (Genel)* görünümü üretilen her şeyi gösterir.

**Ön kontrol başarısız diyor.**
Listelenen her madde bir eksiği anlatır: çoğunlukla gerekli türde (ör. laboratuvar) veya yeterli kapasitede derslik yoktur, ya da hocanın müsait saati kalmamıştır. İlgili veri ekranından eksiği giderip tekrar deneyin.

**Kartı sürükleyemiyorum / taşıma reddedildi.**
Yalnız **taslak** çizelgeler düzenlenebilir. Yayınlanmış programı düzenlemek için *Çizelge Oluştur → Taslağı Kaydet*. Taşıma reddedildiyse ekrandaki mesaj nedeni söyler (derslik/hoca/grup çakışması, kapasite, müsaitlik, öğle arası).

**Yumuşak puan negatif, bu bir hata mı?**
Hayır. Yumuşak puan, karşılanamayan tercihlerin ceza toplamıdır (ör. -480). Sıfıra yaklaştıkça program tercihlere daha iyi uyar. Asıl önemli olan **katı ihlal = 0** olmasıdır.

**"Çok fazla deneme" hatası alıyorum.**
Aynı IP'den dakikada 5'ten fazla giriş denemesi yapıldı; bir dakika bekleyin. 5 hatalı şifreden sonra hesap 5 dakika kilitlenir.

**Bir derse sınav tanımlamayı unuttum.**
Sorun değil: sınav programı ekranında o dersi seçip çözdüğünüzde seçilen türde 60 dakikalık sınav otomatik oluşturulur.

**Bir sınavda başgözetmen yok.**
Dersin hocası aynı saatte başka bir sınavda görevliyse başgözetmen atanamaz ve *Gözetmen Ata* sonucunda uyarı listelenir. Sınavı başka bir saate taşıyıp *Gözetmen Ata*'yı yeniden çalıştırın.
