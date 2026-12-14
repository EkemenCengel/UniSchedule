from docx import Document
from docx.shared import Pt, Inches, Cm, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT

doc = Document()

# Styles
style = doc.styles['Normal']
style.font.name = 'Calibri'
style.font.size = Pt(11)
style.paragraph_format.space_after = Pt(6)

for level in range(1, 4):
    hs = doc.styles[f'Heading {level}']
    hs.font.name = 'Calibri'
    hs.font.color.rgb = RGBColor(0x1a, 0x56, 0xdb)

# ─── KAPAK ───
doc.add_paragraph()
title = doc.add_paragraph()
title.alignment = WD_ALIGN_PARAGRAPH.CENTER
run = title.add_run('UniSchedule\nManuel Test Rehberi')
run.font.size = Pt(28)
run.bold = True
run.font.color.rgb = RGBColor(0x1a, 0x56, 0xdb)

subtitle = doc.add_paragraph()
subtitle.alignment = WD_ALIGN_PARAGRAPH.CENTER
run2 = subtitle.add_run('BEU Ders Çizelgeleme Sistemi — v1.0\n27 Nisan 2026')
run2.font.size = Pt(14)
run2.font.color.rgb = RGBColor(0x6b, 0x72, 0x80)

doc.add_page_break()

# ─── İÇİNDEKİLER ───
doc.add_heading('İçindekiler', level=1)
toc_items = [
    '1. Ortam Hazırlığı',
    '2. Kullanıcı Girişi (Login)',
    '3. Temel Veri Girişi',
    '4. Ders Programı Oluşturma',
    '5. Ders Programı Görüntüleme ve Düzenleme',
    '6. Sınav Yönetimi',
    '7. Sınav Programı Oluşturma',
    '8. Gözetmen Atama',
    '9. Dışa Aktarım (Export)',
    '10. Asistan Rolü Testi',
    '11. Hata Senaryoları',
]
for item in toc_items:
    p = doc.add_paragraph(item)
    p.paragraph_format.space_after = Pt(2)

doc.add_page_break()

# ─── HELPER ───
def add_step_table(doc, steps):
    table = doc.add_table(rows=1, cols=4)
    table.style = 'Light Grid Accent 1'
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    headers = ['#', 'Adım', 'Beklenen Sonuç', 'Durum']
    for i, h in enumerate(headers):
        cell = table.rows[0].cells[i]
        cell.text = h
        for p in cell.paragraphs:
            p.runs[0].bold = True
            p.runs[0].font.size = Pt(10)
    for idx, (step, expected) in enumerate(steps, 1):
        row = table.add_row()
        row.cells[0].text = str(idx)
        row.cells[1].text = step
        row.cells[2].text = expected
        row.cells[3].text = '☐'
        for cell in row.cells:
            for p in cell.paragraphs:
                for r in p.runs:
                    r.font.size = Pt(10)
    doc.add_paragraph()

def add_note(doc, text):
    p = doc.add_paragraph()
    run = p.add_run(f'💡 NOT: {text}')
    run.font.size = Pt(10)
    run.italic = True
    run.font.color.rgb = RGBColor(0x92, 0x40, 0x0e)

def add_warning(doc, text):
    p = doc.add_paragraph()
    run = p.add_run(f'⚠️ DİKKAT: {text}')
    run.font.size = Pt(10)
    run.bold = True
    run.font.color.rgb = RGBColor(0xdc, 0x26, 0x26)

# ─── BÖLÜM 1: ORTAM ───
doc.add_heading('1. Ortam Hazırlığı', level=1)
doc.add_heading('1.1 Backend Başlatma', level=2)
add_step_table(doc, [
    ('Terminal açın, proje kök dizinine gidin', 'Dizin açıldı'),
    ('dotnet build DPC_projesi_bitirme.sln', '0 Hata, 0 Uyarı'),
    ('cd API && dotnet run', '"Now listening on: http://localhost:5024" mesajı'),
    ('Tarayıcıda http://localhost:5024/swagger açın', 'Swagger UI görünür'),
])
add_note(doc, 'MySQL servisinin çalıştığından emin olun. Connection string: appsettings.json')

doc.add_heading('1.2 Frontend Başlatma', level=2)
add_step_table(doc, [
    ('Yeni terminal açın, frontend/ dizinine gidin', 'Dizin açıldı'),
    ('npm install', 'Paketler yüklendi'),
    ('npm run dev', '"Local: http://localhost:5173" mesajı'),
    ('Tarayıcıda http://localhost:5173 açın', 'Login sayfası görünür'),
])

doc.add_page_break()

# ─── BÖLÜM 2: LOGIN ───
doc.add_heading('2. Kullanıcı Girişi (Login)', level=1)
doc.add_paragraph('Sistem 5 farklı rol destekler. Seed data ile oluşturulan varsayılan kullanıcıları test edin.')

doc.add_heading('2.1 Admin Girişi', level=2)
add_step_table(doc, [
    ('Kullanıcı adı: admin, Şifre: Admin123!', 'Giriş başarılı'),
    ('Dashboard sayfası yüklenir', 'İstatistik kartları görünür'),
    ('Sol menüde tüm bölümler (BEU Core, İlişkiler, Planlama, İşlemler) görünür', 'Tüm menüler erişilebilir'),
    ('Sağ üst köşede kullanıcı adı ve rolü görünür', '"admin — SuperAdmin"'),
])

doc.add_heading('2.2 Yanlış Giriş Denemesi', level=2)
add_step_table(doc, [
    ('Yanlış şifre ile giriş deneyin', '"Geçersiz kullanıcı adı veya şifre" hatası'),
    ('Boş alanlarla giriş deneyin', 'Validasyon hatası'),
])

doc.add_page_break()

# ─── BÖLÜM 3: VERİ GİRİŞİ ───
doc.add_heading('3. Temel Veri Girişi', level=1)
doc.add_paragraph('Ders programı oluşturmadan önce gerekli temel verilerin girilmesi gerekir.')

doc.add_heading('3.1 Bölümler', level=2)
add_step_table(doc, [
    ('Sol menü → Veri Yönetimi → Bölümler', 'Bölüm listesi açılır'),
    ('"Yeni Ekle" butonuna tıklayın', 'Ekleme formu açılır'),
    ('Bölüm adı: "Bilgisayar Mühendisliği", Kod: "BM" girin', 'Form dolar'),
    ('Kaydet butonuna tıklayın', 'Bölüm tabloya eklenir'),
])

doc.add_heading('3.2 Dersler', level=2)
add_step_table(doc, [
    ('Sol menü → Veri Yönetimi → Dersler', 'Ders listesi açılır'),
    ('"Yeni Ekle" → Ders adı, kodu, kredi ve bölüm seçin', 'Form dolar'),
    ('Kaydet', 'Ders tabloya eklenir'),
])

doc.add_heading('3.3 Öğretim Üyeleri', level=2)
add_step_table(doc, [
    ('Sol menü → Veri Yönetimi → Öğretim Üyeleri', 'Öğretim üyesi listesi'),
    ('Yeni öğretim üyesi ekleyin (Ad, Unvan, Bölüm, E-posta)', 'Kayıt oluşturulur'),
    ('"Gözetmen Olabilir" (CanProctor) kutucuğunu işaretleyin', 'Gözetmen adayı olarak işaretlenir'),
])
add_note(doc, 'CanProctor işaretli olmayan öğretim üyeleri gözetmen atamasında aday olmaz!')

doc.add_heading('3.4 Derslikler (Rooms)', level=2)
add_step_table(doc, [
    ('Sol menü → Veri Yönetimi → Derslikler', 'Derslik listesi'),
    ('Yeni derslik ekleyin (Kod, Ad, Kapasite, Tür, Sınav Kapasitesi)', 'Kayıt oluşturulur'),
    ('Sınav Kapasitesi (CapacityExam) alanını doldurun', 'Sınav kapasitesi ayarlanır'),
])
add_warning(doc, 'CapacityExam = 0 olan derslikler sınav programında kullanılmaz!')

doc.add_heading('3.5 Zaman Dilimleri (Time Slots)', level=2)
add_step_table(doc, [
    ('Sol menü → Veri Yönetimi → Zaman Dilimleri', 'Zaman dilimi listesi'),
    ('Toplu oluştur seçeneği ile haftalık slotları oluşturun', 'Slotlar oluşturulur'),
    ('Her gün için en az 4-5 slot olduğunu doğrulayın', 'Slotlar görünür'),
])

doc.add_heading('3.6 Öğrenci Grupları', level=2)
add_step_table(doc, [
    ('Sol menü → Veri Yönetimi → Öğrenci Grupları', 'Grup listesi'),
    ('Yeni grup ekleyin (Kod, Ad, Öğrenci Sayısı, Bölüm)', 'Kayıt oluşturulur'),
])

doc.add_heading('3.7 Dönem ve Offering (Ders Açma)', level=2)
add_step_table(doc, [
    ('Sol menü → BEU → Akademik Dönemler → Aktif dönem oluşturun', 'Aktif dönem var'),
    ('Sol menü → İlişkiler → Offerings', 'Offering listesi'),
    ('Yeni offering: Ders + Öğretim Üyesi + Dönem + Grup seçin', 'Kayıt oluşturulur'),
    ('Haftalık oturum sayısı ve süresini ayarlayın', 'Offering tamamlandı'),
])
add_warning(doc, 'Offering olmadan ders programı oluşturulamaz! En az 3-5 offering girin.')

doc.add_page_break()

# ─── BÖLÜM 4: DERS PROGRAMI OLUŞTURMA ───
doc.add_heading('4. Ders Programı Oluşturma', level=1)

doc.add_heading('4.1 Preflight Kontrolü', level=2)
add_step_table(doc, [
    ('Sol menü → Planlama → Programı Çöz', 'ScheduleSolvePage açılır'),
    ('Dönem seçin (dropdown)', 'Aktif dönem seçili'),
    ('"Preflight" butonuna tıklayın', 'Ön kontrol sonuçları görünür'),
    ('Eğer sorun yoksa "Ön kontrol başarılı" mesajı', 'Yeşil onay mesajı'),
    ('Sorun varsa (ör: offering yok, oda yok) hata listesi', 'Hata kartları görünür'),
])

doc.add_heading('4.2 Çözümleme (Solve)', level=2)
add_step_table(doc, [
    ('"Çöz" butonuna tıklayın', 'Yükleme animasyonu başlar'),
    ('OR-Tools solver çalışır (10-120 saniye)', 'Çözüm bulunur'),
    ('Çözüm özeti kartında: ScheduleId, EntryCount, HardViolations, SoftScore görünür', 'Tüm alanlar dolu'),
    ('HardViolations = 0 ise "Feasible" = true', 'Program uygulanabilir'),
])
add_note(doc, 'OR-Tools çözüm bulamazsa Greedy solver devreye girer. Her iki solver da başarısız olursa hata mesajı alırsınız.')

doc.add_heading('4.3 Yayınlama (Publish)', level=2)
add_step_table(doc, [
    ('"Yayınla" butonuna tıklayın', 'Status: draft → published'),
    ('Önceki published programlar archived olur', 'Tekil published program'),
])

doc.add_page_break()

# ─── BÖLÜM 5: GÖRÜNTÜLEME ───
doc.add_heading('5. Ders Programı Görüntüleme ve Düzenleme', level=1)

doc.add_heading('5.1 Haftalık Görünüm', level=2)
add_step_table(doc, [
    ('Sol menü → Planlama → Programı Görüntüle', 'ScheduleViewPage açılır'),
    ('Görünüm tipi: "Öğrenci Grubu" seçin', 'Grup dropdown aktif'),
    ('Bir öğrenci grubu seçin', 'Haftalık grid görünümü yüklenir'),
    ('Grid üzerinde dersler renkli kartlar olarak görünür', 'Kartlarda ders/hoca/oda bilgisi'),
    ('"Tablo" moduna geçin (üst sağ toggle)', 'Liste görünümü yüklenir'),
])

doc.add_heading('5.2 Manuel Taşıma (Move)', level=2)
add_step_table(doc, [
    ('Grid üzerinde bir ders kartına tıklayın', 'Taşıma modalı açılır'),
    ('Yeni oda ve zaman dilimi seçin', 'Form güncellenir'),
    ('"Doğrula ve Kaydet" butonuna tıklayın', 'Validasyon çalışır'),
    ('Çakışma yoksa taşıma başarılı', 'Grid güncellenir'),
    ('Çakışma varsa (oda/hoca/grup) hata mesajı', 'Kırmızı uyarı gösterilir'),
])

doc.add_heading('5.3 Farklı Filtreler', level=2)
add_step_table(doc, [
    ('Görünüm tipi: "Öğretim Üyesi" seçin', 'Öğretim üyesi dropdown aktif'),
    ('Bir öğretim üyesi seçin', 'O hocanın haftalık programı görünür'),
    ('Görünüm tipi: "Derslik" seçin', 'Derslik dropdown aktif'),
    ('Bir derslik seçin', 'O dersliğin doluluk programı görünür'),
])

doc.add_page_break()

# ─── BÖLÜM 6: SINAV YÖNETİMİ ───
doc.add_heading('6. Sınav Yönetimi', level=1)

doc.add_heading('6.1 Sınav Oluşturma', level=2)
add_step_table(doc, [
    ('Sol menü → İşlemler → Sınavlar', 'ExamsPage açılır'),
    ('"Yeni Ekle" butonuna tıklayın', 'Sınav ekleme formu'),
    ('Offering seçin (dropdown)', 'Ders-hoca-grup kombinasyonu'),
    ('Sınav Türü: Vize / Final / Bütünleme seçin', 'Tür seçilir'),
    ('Süre: 90 dakika, Gerekli Slot: 1 girin', 'Form tamamlanır'),
    ('Kaydet', 'Sınav tabloya eklenir'),
])
add_note(doc, 'Her offering için birden fazla sınav (vize + final) oluşturabilirsiniz.')

doc.add_heading('6.2 Sınav Düzenleme/Silme', level=2)
add_step_table(doc, [
    ('Tablodaki bir sınavın düzenle ikonuna tıklayın', 'Düzenleme formu açılır'),
    ('Süreyi 120 dakikaya değiştirip kaydedin', 'Güncelleme başarılı'),
    ('Bir sınavın sil ikonuna tıklayın', 'Onay dialogu açılır'),
    ('Onaylayın', 'Sınav tablodan kaldırılır'),
])

doc.add_page_break()

# ─── BÖLÜM 7: SINAV PROGRAMI ───
doc.add_heading('7. Sınav Programı Oluşturma', level=1)

doc.add_heading('7.1 Parametreler ve Preflight', level=2)
add_step_table(doc, [
    ('Sol menü → İşlemler → Sınav Programı', 'ExamSchedulePage açılır'),
    ('Başlangıç tarihi: bugün, Bitiş tarihi: +2 hafta ayarlayın', 'Tarih aralığı seçilir'),
    ('Minimum aralık (gün): 1 olarak bırakın', 'Aynı grup sınavları arası en az 1 gün'),
    ('"Ön Kontrol" butonuna tıklayın', 'Preflight sonuçları görünür'),
    ('"Çözülebilir" yeşil onay mesajı', 'Sınavlar çözüme hazır'),
])
add_warning(doc, 'CapacityExam > 0 olan en az 1 derslik gerekli! Yoksa "No rooms with exam capacity" hatası alırsınız.')

doc.add_heading('7.2 Çözümleme', level=2)
add_step_table(doc, [
    ('"Çöz" butonuna tıklayın', 'Solver çalışmaya başlar'),
    ('Çözüm özeti kartı: ScenarioId, Toplam Sınav, Atanan, Oda Tahsisi', 'Tüm alanlar dolu'),
    ('Feasible = true', 'Çözüm uygulanabilir'),
    ('Solver süresi gösterilir', 'Saniye cinsinden süre'),
])

doc.add_heading('7.3 Sonuçları Görüntüleme', level=2)
add_step_table(doc, [
    ('Görünüm tipi: "Öğrenci Grubu" seçin', 'Dropdown aktif'),
    ('Bir grup seçin', 'O grubun sınav programı tabloda görünür'),
    ('Tarih, sınav türü, ders, hoca, oda bilgileri kontrol edin', 'Tüm sütunlar dolu'),
    ('Aynı gün aynı gruba ait 2 sınav olmadığını doğrulayın', 'Çakışma yok'),
])

doc.add_page_break()

# ─── BÖLÜM 8: GÖZETMEN ATAMA ───
doc.add_heading('8. Gözetmen Atama', level=1)

doc.add_heading('8.1 Otomatik Atama', level=2)
add_step_table(doc, [
    ('Sınav programı çözüldükten sonra "Gözetmen Ata" butonu görünür', 'Buton aktif'),
    ('"Gözetmen Ata" butonuna tıklayın', 'Atama başlar'),
    ('Sonuç kartı: Toplam Oda, Atanan Gözetmen, Başgözetmen, Gözetmen sayıları', 'Sayılar > 0'),
    ('Uyarı varsa (yetersiz gözetmen) sarı uyarı listesi', 'Uyarılar görünür'),
])

doc.add_heading('8.2 Atama Kuralları Doğrulama', level=2)
doc.add_paragraph('Aşağıdaki kuralların doğru uygulandığını Swagger veya veritabanından kontrol edin:')
add_step_table(doc, [
    ('Her sınav odasına ders hocası Başgözetmen olarak atanır', 'Role = Basgozetmen'),
    ('30+ öğrenci olan odalara ek Gözetmen atanır', 'Role = Gozetmen'),
    ('Her 50 öğrenci için 1 ek gözetmen', 'Doğru oran'),
    ('Aynı slot\'ta bir gözetmen yalnızca 1 odada', 'Çakışma yok'),
    ('CanProctor = false olan öğretim üyeleri atanmaz', 'Filtre çalışıyor'),
    ('İş yükü dengeli dağıtılır (en az yüklü aday önce)', 'Balanced distribution'),
])

doc.add_heading('8.3 Manuel Gözetmen İşlemleri (Swagger)', level=2)
add_step_table(doc, [
    ('POST /api/exams/proctors ile manuel gözetmen atayın', '201 Created'),
    ('DELETE /api/exams/proctors/{id} ile gözetmen çıkarın', '204 NoContent'),
    ('Tekrar otomatik atama yapın', 'Manuel atamalar korunur, sadece auto-assigned güncellenir'),
])

doc.add_page_break()

# ─── BÖLÜM 9: EXPORT ───
doc.add_heading('9. Dışa Aktarım (Export)', level=1)
add_step_table(doc, [
    ('Ders programı görüntüleme sayfasında "PDF" butonuna tıklayın', 'PDF dosyası indirilir'),
    ('İndirilen PDF\'i açın — ders bilgileri doğru', 'PDF içeriği doğru'),
    ('"Excel" butonuna tıklayın', 'XLSX dosyası indirilir'),
    ('Excel dosyasını açın — sütunlar: Gün, Başlangıç, Bitiş, Ders, Hoca, Oda, Grup', 'Tüm sütunlar dolu'),
])

doc.add_page_break()

# ─── BÖLÜM 10: ASİSTAN ROLÜ ───
doc.add_heading('10. Asistan Rolü Testi', level=1)
doc.add_paragraph('Model B: Asistanlar sınav programı oluşturma ve gözetmen atama yetkisine sahiptir.')

doc.add_heading('10.1 Asistan Girişi', level=2)
add_step_table(doc, [
    ('Swagger üzerinden bir Assistant kullanıcısı oluşturun (veya seed data)', 'Kullanıcı mevcut'),
    ('Asistan hesabıyla login olun', 'Giriş başarılı, rol: Assistant'),
    ('Dashboard görünür', 'İstatistik kartları'),
    ('Sol menüde "Asistan Hub" grubu görünür', 'Sınavlar, Sınav Programı menüleri var'),
])

doc.add_heading('10.2 Asistan Yetki Kontrolü', level=2)
add_step_table(doc, [
    ('Sınavlar sayfasına gidin → sınav oluşturun', 'Başarılı — ManageExamData yetkisi'),
    ('Sınav Programı sayfasına gidin → çözün', 'Başarılı'),
    ('Gözetmen ata butonuna tıklayın', 'Başarılı'),
    ('URL\'den /beu/universities sayfasına gitmeyi deneyin', 'Erişim reddedilir (403 veya yönlendirme)'),
    ('URL\'den /data/offerings sayfasına gitmeyi deneyin', 'Erişim reddedilir'),
    ('Sadece kendi bölümünün sınavlarını görebildiğini doğrulayın', 'Cross-department sızıntı yok'),
])

doc.add_page_break()

# ─── BÖLÜM 11: HATA SENARYOLARI ───
doc.add_heading('11. Hata Senaryoları', level=1)

doc.add_heading('11.1 Boş Veri ile Çözümleme', level=2)
add_step_table(doc, [
    ('Offering olmadan ders programı çözmeyi deneyin', '"No offerings found" hatası'),
    ('Derslik olmadan çözmeyi deneyin', '"At least one room required" hatası'),
    ('Zaman dilimi olmadan çözmeyi deneyin', '"At least one time slot required" hatası'),
])

doc.add_heading('11.2 Çakışma Kontrolü', level=2)
add_step_table(doc, [
    ('Bir dersi aynı slotta zaten dolu olan bir odaya taşıyın', '"Room conflict detected" hatası'),
    ('Bir dersi hocanın zaten başka dersi olan slota taşıyın', '"Instructor conflict detected" hatası'),
    ('Bir dersi grubun zaten dersi olan slota taşıyın', '"Student group conflict detected" hatası'),
])

doc.add_heading('11.3 ErrorBoundary Testi', level=2)
add_step_table(doc, [
    ('React DevTools ile bir component\'te hata simüle edin', 'ErrorBoundary UI görünür (beyaz ekran değil)'),
    ('"Tekrar Dene" butonuna tıklayın', 'Uygulama normale döner'),
])

doc.add_heading('11.4 Oturum Süresi', level=2)
add_step_table(doc, [
    ('Giriş yapın ve JWT süresinin dolmasını bekleyin', 'Otomatik çıkış yapılır'),
    ('API isteği yapıldığında 401 döner', 'Login sayfasına yönlendirilir'),
])

# ─── SON NOTLAR ───
doc.add_page_break()
doc.add_heading('Ek Notlar', level=1)

notes = [
    ('Backend Port', 'http://localhost:5024'),
    ('Frontend Port', 'http://localhost:5173'),
    ('Swagger UI', 'http://localhost:5024/swagger'),
    ('Varsayılan Admin', 'admin / Admin123!'),
    ('Veritabanı', 'MySQL 8.0 — appsettings.json → ConnectionStrings'),
    ('JWT Süresi', 'appsettings.json → Jwt → ExpirationMinutes'),
]

table = doc.add_table(rows=1, cols=2)
table.style = 'Light Grid Accent 1'
table.rows[0].cells[0].text = 'Parametre'
table.rows[0].cells[1].text = 'Değer'
for p in table.rows[0].cells[0].paragraphs:
    p.runs[0].bold = True
for p in table.rows[0].cells[1].paragraphs:
    p.runs[0].bold = True
for key, val in notes:
    row = table.add_row()
    row.cells[0].text = key
    row.cells[1].text = val

doc.add_paragraph()
p = doc.add_paragraph()
run = p.add_run('Bu rehber UniSchedule projesinin manuel testi için hazırlanmıştır. '
                'Her adımı sırasıyla izleyerek sistemin tüm temel fonksiyonlarını test edebilirsiniz.')
run.italic = True

# KAYDET
output_path = r'c:\Users\ekeme\OneDrive\Documents\cloude\bitirme_0\DPC_projesi_bitirme\manuel_rehber.docx'
doc.save(output_path)
print(f'✅ Dosya oluşturuldu: {output_path}')
