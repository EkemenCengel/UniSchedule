export const beuModules = {
  universities: {
    accent: '#0f766e',
    tr: {
      badge: 'Kurumsal Hiyerarşi',
      title: 'Üniversiteler',
      subtitle: 'BEU şemasındaki en üst kurumsal kökü tanımlar ve bütün hiyerarşiyi buradan başlatır.',
      overview:
        'Bu sayfa ileride university tablosu, kod eşleşmesi ve fakülte ağacının bağlandığı başlangıç noktası olacak. Hedef şema birebir uygulandığında tüm alt katmanlar bu kök yapıdan türeyecek.',
      status: 'İskelet hazır, veri katmanı bekleniyor.',
      scope: 'Admin / Root',
      nextStep: 'Backend tarafında university tablosu ve seed verisi bağlanınca CRUD akışı burada aktive edilecek.',
      modelItems: [
        { label: 'Hedef tablo', value: 'university', description: 'BEU kurum kaydı ve kısa kodu.' },
        { label: 'Bağlantı', value: 'faculty -> university', description: 'Fakülte kayıtları bu köke bağlanır.' },
        { label: 'Kapsam', value: 'Kurumsal üst seviye', description: 'Tüm akademik modelin referans noktası.' },
      ],
    },
    en: {
      badge: 'Institutional Hierarchy',
      title: 'Universities',
      subtitle: 'Defines the top-level institutional root that anchors the full BEU schema.',
      overview:
        'This page will host the university table, code mapping, and the origin point for the faculty tree. Once the target schema is wired in, every downstream layer will resolve from this root.',
      status: 'Skeleton ready, data layer pending.',
      scope: 'Admin / Root',
      nextStep: 'When the backend university table and seed data arrive, CRUD flows will be activated here.',
      modelItems: [
        { label: 'Target table', value: 'university', description: 'BEU institution record and short code.' },
        { label: 'Link', value: 'faculty -> university', description: 'Faculty rows attach to this root.' },
        { label: 'Boundary', value: 'Top-level institution', description: 'Reference point for the academic tree.' },
      ],
    },
  },
  faculties: {
    accent: '#2563eb',
    tr: {
      badge: 'Kurumsal Hiyerarşi',
      title: 'Fakülteler',
      subtitle: 'Üniversite köküne bağlı fakülte katmanı; ortak kaynakların ve bölüm kümelerinin ana kapsayıcısı.',
      overview:
        'Hedef şemada fakülte, bölüm ve ortak ders/derslik yönetiminin üzerinde yer alır. Bu sayfa daha sonra university_id ile çalışan gerçek yönetim ekranına dönüşecek.',
      status: 'İskelet hazır, ilişki modeli bekleniyor.',
      scope: 'Admin / Root',
      nextStep: 'University bağlantısı ve fakülte seed verileri geldiğinde bu ekran CRUD ve filtreleme desteği alacak.',
      modelItems: [
        { label: 'Hedef tablo', value: 'faculty', description: 'University altında toplu yönetim katmanı.' },
        { label: 'Bağlantı', value: 'department -> faculty', description: 'Bölüm kayıtları bu seviyeye bağlanır.' },
        { label: 'Yüzey', value: 'Ortak kaynak havuzu', description: 'Bina ve kaynak paylaşımı burada başlar.' },
      ],
    },
    en: {
      badge: 'Institutional Hierarchy',
      title: 'Faculties',
      subtitle: 'Faculty layer under the university root; main container for shared resources and department groups.',
      overview:
        'In the target schema, faculty sits above department and shared room/course management. This page will later become the real management surface backed by university_id.',
      status: 'Skeleton ready, relationship model pending.',
      scope: 'Admin / Root',
      nextStep: 'Once the university link and faculty seed data land, this screen will gain CRUD and filtering support.',
      modelItems: [
        { label: 'Target table', value: 'faculty', description: 'Management layer under the university.' },
        { label: 'Link', value: 'department -> faculty', description: 'Department rows attach here.' },
        { label: 'Surface', value: 'Shared resource pool', description: 'Building and room sharing starts here.' },
      ],
    },
  },
  programs: {
    accent: '#7c3aed',
    tr: {
      badge: 'Kurumsal Hiyerarşi',
      title: 'Programlar',
      subtitle: 'Bölüm altında çalışan program katmanı; lisans, yüksek lisans ve doktora ayrımlarını taşır.',
      overview:
        'Programlar, department ile curriculum arasındaki geçiş katmanıdır. Şema burada degree-level ve akademik kapsamı ayrıştırır; farklı öğretim kademeleri aynı yönetim yüzeyinde tutulur.',
      status: 'İskelet hazır, program hiyerarşisi bekleniyor.',
      scope: 'Admin / DepartmentCoordinator',
      nextStep: 'Department ve curriculum ilişkileri bağlanınca program bazlı kayıtlar gerçek filtrelerle çalışacak.',
      modelItems: [
        { label: 'Hedef tablo', value: 'program', description: 'Department altındaki akademik program.' },
        { label: 'Bağlantı', value: 'department -> program', description: 'Programlar ilgili bölümden türetilir.' },
        { label: 'Ayrım', value: 'Derece düzeyi', description: 'Lisans / YL / DR seviyeleri burada ayrılır.' },
      ],
    },
    en: {
      badge: 'Institutional Hierarchy',
      title: 'Programs',
      subtitle: 'Program layer under the department; carries undergraduate, master’s, and doctoral separation.',
      overview:
        'Programs sit between department and curriculum. The schema uses this layer to separate degree scope and academic ownership while keeping one management surface.',
      status: 'Skeleton ready, program hierarchy pending.',
      scope: 'Admin / DepartmentCoordinator',
      nextStep: 'Once the department and curriculum links are wired, program records will work with real filters.',
      modelItems: [
        { label: 'Target table', value: 'program', description: 'Academic program under a department.' },
        { label: 'Link', value: 'department -> program', description: 'Programs derive from the related department.' },
        { label: 'Split', value: 'Degree level', description: 'BSc / MSc / PhD levels are separated here.' },
      ],
    },
  },
  curricula: {
    accent: '#ea580c',
    tr: {
      badge: 'Kurumsal Hiyerarşi',
      title: 'Müfredatlar',
      subtitle: 'Ders kümelerini versiyonlayan ve intibak izlerini taşıyan müfredat katmanı.',
      overview:
        'Curriculum, derslerin hangi program versiyonuna ait olduğunu ve hangi dönemde geçerli olduklarını ayırır. Bu sayfa daha sonra course, student group ve equivalence ilişkilerinin omurgası olacak.',
      status: 'İskelet hazır, versiyonlama modeli bekleniyor.',
      scope: 'Admin / DepartmentCoordinator',
      nextStep: 'Program ve course ilişkileri bağlanınca müfredat bazlı ders kümesi yönetimi açılacak.',
      modelItems: [
        { label: 'Hedef tablo', value: 'curriculum', description: 'Programın sürümlenmiş ders planı.' },
        { label: 'Bağlantı', value: 'program -> curriculum', description: 'Müfredat program üzerinden bağlanır.' },
        { label: 'İhtiyaç', value: 'Intibak izi', description: 'Eski/yeni ders eşleştirmeleri burada takip edilir.' },
      ],
    },
    en: {
      badge: 'Institutional Hierarchy',
      title: 'Curricula',
      subtitle: 'Versioned course plans that carry equivalence and transition history.',
      overview:
        'A curriculum tells the system which course set belongs to which program version and when it is valid. This page will later back the course, student group, and equivalence backbone.',
      status: 'Skeleton ready, versioning model pending.',
      scope: 'Admin / DepartmentCoordinator',
      nextStep: 'When program and course relations are connected, curriculum-based course set management becomes available.',
      modelItems: [
        { label: 'Target table', value: 'curriculum', description: 'Versioned course plan for a program.' },
        { label: 'Link', value: 'program -> curriculum', description: 'Curricula attach through the program.' },
        { label: 'Need', value: 'Equivalence trace', description: 'Old/new course mappings are tracked here.' },
      ],
    },
  },
  academicTerms: {
    accent: '#14b8a6',
    tr: {
      badge: 'Dönem Yönetimi',
      title: 'Akademik Dönemler',
      subtitle: 'Aktif dönem, kopyalama ve zaman dilimi omurgasını yöneten merkez ekran.',
      overview:
        'Hedef şemada akademik dönem, offering, constraint ve scenario kayıtlarının bağlandığı ana bağlamdır. Dönem kopyalama akışı ile yeni dönem hazırlığı hızlandırılır.',
      status: 'İskelet hazır, dönem kopyalama bekleniyor.',
      scope: 'Admin',
      nextStep: 'Aktif dönem ve cloned_from_term ilişki alanları geldikten sonra bu ekran yönetim merkezine dönüşecek.',
      modelItems: [
        { label: 'Hedef tablo', value: 'academic_term', description: 'Dönem ve tarih aralığı kaydı.' },
        { label: 'Bağlantı', value: 'timeslot.term_id', description: 'Tüm slotlar döneme bağlıdır.' },
        { label: 'Akış', value: 'Kopyala / Etkinleştir', description: 'Yeni dönem önceki yapıdan kopyalanır.' },
      ],
    },
    en: {
      badge: 'Term Management',
      title: 'Academic Terms',
      subtitle: 'Central screen for active term control, cloning, and time-slot backbone.',
      overview:
        'In the target schema, the academic term is the context that offering, constraint, and scenario records all attach to. The cloning flow accelerates new-term preparation.',
      status: 'Skeleton ready, term cloning pending.',
      scope: 'Admin',
      nextStep: 'When active-term and cloned_from_term links land, this screen becomes the management hub.',
      modelItems: [
        { label: 'Target table', value: 'academic_term', description: 'Term and date-range record.' },
        { label: 'Link', value: 'timeslot.term_id', description: 'Every slot belongs to a term.' },
        { label: 'Flow', value: 'Clone / Activate', description: 'New terms are cloned from prior structure.' },
      ],
    },
  },
  courseRelationships: {
    accent: '#f59e0b',
    tr: {
      badge: 'Ders İlişkileri',
      title: 'Ders İlişkileri',
      subtitle: 'Ortak ders paylaşımı ve intibak eşleşmelerini tek yüzeyde toplar.',
      overview:
        'Bu modül course_department ve course_equivalence tablolarının yönetim ekranı olacak. Ortak derslerin hangi bölümlerle paylaşıldığı ve hangi derslerin eşdeğer sayıldığı burada düzenlenecek.',
      status: 'İskelet hazır, ilişki alt tabloları bekleniyor.',
      scope: 'Admin / DepartmentCoordinator',
      nextStep: 'Course, department ve equivalence API sözleşmeleri oturduğunda bu ekran nested ilişki editörüne dönüşecek.',
      modelItems: [
        { label: 'Hedef tablolar', value: 'course_department / course_equivalence', description: 'Paylaşım ve eşdeğerlik katmanı.' },
        { label: 'Kullanım', value: 'Ortak dersler', description: 'Hangi bölümlerin aynı dersi aldığı tanımlanır.' },
        { label: 'Kullanım', value: 'İntibak', description: 'Eski/yeni müfredat dersleri eşleştirilir.' },
      ],
    },
    en: {
      badge: 'Course Relations',
      title: 'Course Relationships',
      subtitle: 'Brings shared-course distribution and equivalence mappings into one surface.',
      overview:
        'This module will manage course_department and course_equivalence. Shared courses, their department coverage, and equivalence pairs will be edited here.',
      status: 'Skeleton ready, relation subtables pending.',
      scope: 'Admin / DepartmentCoordinator',
      nextStep: 'Once the course, department, and equivalence API contracts settle, this screen becomes a nested relation editor.',
      modelItems: [
        { label: 'Target tables', value: 'course_department / course_equivalence', description: 'Sharing and equivalence layer.' },
        { label: 'Use case', value: 'Shared courses', description: 'Defines which departments take the same course.' },
        { label: 'Use case', value: 'Equivalence', description: 'Maps legacy and new curriculum courses.' },
      ],
    },
  },
  constraintInstances: {
    accent: '#dc2626',
    tr: {
      badge: 'Kısıt Motoru',
      title: 'Kısıt Örnekleri',
      subtitle: 'Kısıt tanımı, dönem örneği ve parametre üçlüsünü yönetir.',
      overview:
        'Hedef şemada kısıtlar artık tek bir toggle ekranı değil; definition, instance ve param katmanına ayrılmış durumda. Bu sayfa, veri güdümlü kural motorunun yönetim merkezi olacak.',
      status: 'İskelet hazır, EAV model bekleniyor.',
      scope: 'Admin / DepartmentCoordinator',
      nextStep: 'Definition, instance ve param uçları geldiğinde bu ekran dinamik kural editörüne dönüşecek.',
      modelItems: [
        { label: 'Hedef tablolar', value: 'constraint_definition / instance / param', description: 'Dinamik kural modelinin omurgası.' },
        { label: 'Kontrol', value: 'Hard / Soft', description: 'İstisna ve ağırlık yönetimi burada yapılır.' },
        { label: 'Kapsam', value: 'Üniversite / Fakülte / Bölüm / Açılan Ders', description: 'Kural kapsamı seviyeye göre ayrılır.' },
      ],
    },
    en: {
      badge: 'Constraint Engine',
      title: 'Constraint Instances',
      subtitle: 'Manages the definition, instance, and parameter trio for rules.',
      overview:
        'In the target schema, constraints are no longer a single toggle screen; they are split into definition, instance, and parameter layers. This page will become the control center for the data-driven rule engine.',
      status: 'Skeleton ready, EAV model pending.',
      scope: 'Admin / DepartmentCoordinator',
      nextStep: 'Once definition, instance, and param endpoints arrive, this screen becomes a dynamic rule editor.',
      modelItems: [
        { label: 'Target tables', value: 'constraint_definition / instance / param', description: 'Core of the dynamic rule model.' },
        { label: 'Control', value: 'Hard / Soft', description: 'Overrides and weights are managed here.' },
        { label: 'Scope', value: 'University / Faculty / Department / Offering', description: 'Rule scope is separated by level.' },
      ],
    },
  },
  scheduleScenarios: {
    accent: '#4f46e5',
    tr: {
      badge: 'Planlama',
      title: 'Senaryolar',
      subtitle: 'Aynı dönem için farklı çizelge versiyonlarını karşılaştırır ve kilitleme akışını yönetir.',
      overview:
        'Senaryo modeli, draft/compute/approved akışını ve soft penalty karşılaştırmalarını taşır. Bu ekran ileride schedule_scenario tablosunun asıl yönetim yüzeyi olacak.',
      status: 'İskelet hazır, senaryo karşılaştırması bekleniyor.',
      scope: 'Admin / DepartmentCoordinator',
      nextStep: 'Scenario listesi ve approval API’leri bağlandığında buradan versiyon seçimi ve kilitleme yapılacak.',
      modelItems: [
        { label: 'Hedef tablo', value: 'schedule_scenario', description: 'Dönem bazlı çizelge versiyonu.' },
        { label: 'Durum', value: 'TASLAK / HESAPLANIYOR / ONAYLI', description: 'Üretim ve onay adımları burada izlenir.' },
        { label: 'Ölçütler', value: 'Ceza / Katı ihlal', description: 'Senaryolar sayısal olarak kıyaslanır.' },
      ],
    },
    en: {
      badge: 'Planning',
      title: 'Schedule Scenarios',
      subtitle: 'Compares multiple timetable versions for the same term and manages locking flow.',
      overview:
        'The scenario model carries draft/compute/approved flows and soft-penalty comparisons. This screen will become the primary management surface for schedule_scenario.',
      status: 'Skeleton ready, scenario comparison pending.',
      scope: 'Admin / DepartmentCoordinator',
      nextStep: 'When the scenario list and approval APIs land, version selection and locking will happen here.',
      modelItems: [
        { label: 'Target table', value: 'schedule_scenario', description: 'Term-based timetable version.' },
        { label: 'State', value: 'DRAFT / COMPUTING / APPROVED', description: 'Production and approval are tracked here.' },
        { label: 'Metrics', value: 'Penalty / Hard violations', description: 'Scenarios are compared numerically.' },
      ],
    },
  },
  exams: {
    accent: '#be185d',
    tr: {
      badge: 'Sınav Modülü',
      title: 'Sınavlar',
      subtitle: 'Sınav, oturum, salon ve gözetmen katmanlarını ayrı ayrı görünür kılar.',
      overview:
        'Hedef şemada exam katmanı çizelgeden ayrıdır; bir sınav birden çok salona dağıtılabilir ve her salon için ayrı gözetmen atanabilir. Bu ekran sınav planlamasının temel yönetim noktası olacak.',
      status: 'İskelet hazır, sınav alt modeli bekleniyor.',
      scope: 'Admin / DepartmentCoordinator',
      nextStep: 'Exam, exam_session, exam_room ve proctor uçları bağlandığında burada çoklu salon yönetimi açılacak.',
      modelItems: [
        { label: 'Hedef tablolar', value: 'exam / session / room / proctor', description: 'Çoklu salon sınav modeli.' },
        { label: 'Dağılım', value: 'allocated_students', description: 'Salon bazlı öğrenci dağıtımı.' },
        { label: 'Kontrol', value: 'Salon kapasitesi + gözetmen uygunluğu', description: 'Kapasite ve gözetmen uygunluğu birlikte izlenir.' },
      ],
    },
    en: {
      badge: 'Exam Module',
      title: 'Exams',
      subtitle: 'Separates exam, session, room, and proctor layers for visibility.',
      overview:
        'In the target schema, the exam layer is separate from the timetable; one exam can distribute across multiple rooms, and each room gets its own proctor. This screen becomes the primary control point for exam planning.',
      status: 'Skeleton ready, exam submodel pending.',
      scope: 'Admin / DepartmentCoordinator',
      nextStep: 'When the exam, session, room, and proctor endpoints connect, multi-room control opens here.',
      modelItems: [
        { label: 'Target tables', value: 'exam / session / room / proctor', description: 'Multi-room exam model.' },
        { label: 'Allocation', value: 'allocated_students', description: 'Room-level student allocation.' },
        { label: 'Control', value: 'Room capacity + proctor fit', description: 'Capacity and proctor fit are checked together.' },
      ],
    },
  },
  notifications: {
    accent: '#0ea5e9',
    tr: {
      badge: 'Operasyonlar',
      title: 'Bildirimler',
      subtitle: 'Program değişikliği, sınav ataması ve sistem olayları için okunmamış akış.',
      overview:
        'Bildirim yüzeyi, çizelge değişikliklerinin ilgili kullanıcılara zamanında aktarılmasını sağlar. Bu ekran, topbar içindeki kısa görünümün yanında tam listeleme ve okundu işaretleme akışı sunacak.',
      status: 'İskelet hazır, bildirim akışı bekleniyor.',
      scope: 'Admin / DepartmentCoordinator / Instructor',
      nextStep: 'Notification endpointi bağlanınca burada filtreleme, okundu işaretleme ve ilişkili kayıt navigasyonu açılacak.',
      modelItems: [
        { label: 'Hedef tablo', value: 'notification', description: 'Sistem ve operasyon mesajları.' },
        { label: 'Tetikleyiciler', value: 'Çizelge / Sınav / Gözetmen değişiklikleri', description: 'Değişiklik olayları buradan iletilir.' },
        { label: 'Arayüz', value: 'Okunmamış listesi + okundu işareti', description: 'Topbar ve sayfa ayrıntı görünümü destekler.' },
      ],
    },
    en: {
      badge: 'Operations',
      title: 'Notifications',
      subtitle: 'Unread stream for schedule changes, exam assignments, and system events.',
      overview:
        'The notification surface ensures timetable changes are delivered to the right users on time. This screen will provide a full list and read-state flow in addition to the compact topbar view.',
      status: 'Skeleton ready, notification flow pending.',
      scope: 'Admin / DepartmentCoordinator / Instructor',
      nextStep: 'When the notification endpoint connects, filtering, read-state updates, and record navigation will open here.',
      modelItems: [
        { label: 'Target table', value: 'notification', description: 'System and operational messages.' },
        { label: 'Triggers', value: 'Schedule / Exam / Proctor changes', description: 'Change events are delivered here.' },
        { label: 'UI', value: 'Unread list + mark as read', description: 'Supports the topbar and detailed page view.' },
      ],
    },
  },
};
