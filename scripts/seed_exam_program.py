"""
Sweep #20 — Resimdeki sinav programi simulasyonu icin ders+offering+exam yarat.

14 temsili ders (1.-4. sinif, CENG/EE/Genel), CENG4A grubu (yeni), 2026-2027 Guz semester.
Sonra ExamScheduleService'in solver'i bunlari otomatik tarih/saat/salon'a atayacak.
"""
import json
import urllib.request
import urllib.error

BASE = "http://localhost:5024"
ADMIN_USER = "admin"
ADMIN_PASS = "P@ssw0rd!"

# Resimdeki 14 secili ders — kod / ad / sinif gostergesi koddan turetilir
COURSES = [
    # (code, name, dept_id, theory, lab)
    ("PHY102",  "Fizik II",                          1, 3, 0),  # 1. sinif (CENG)
    ("MAT203",  "Lineer Cebir",                      1, 3, 0),  # 2. sinif
    ("ENG102",  "Ingilizce II",                      1, 2, 0),  # 1. sinif - YDI
    ("AIT202",  "Ataturk Ilkeleri ve Inkilap Tarihi", 1, 2, 0), # 2. sinif
    ("MAT301X", "Olasilik ve Istatistik",            1, 3, 0),  # 3. sinif (MAT301 sistemde olmadigi icin X)
    ("CENG401", "Bitirme Projesi",                   1, 3, 1),  # 4. sinif
    ("CENG403", "Nesneye Dayali Analiz Tasarim",     1, 3, 0),  # 4. sinif
    ("CENG409", "Derin Ogrenme",                     1, 3, 0),  # 4. sinif
    ("CENG411", "Pekistirmeli Ogrenme",              1, 3, 0),  # 4. sinif
    ("CENG413", "Veri Madenciligi",                  1, 3, 0),  # 4. sinif
    ("CENG415", "Dogal Dil Isleme",                  1, 3, 0),  # 4. sinif
    ("CENG419", "Robotik",                           1, 3, 0),  # 4. sinif
    ("EE401",   "Sayisal Iletisim",                  2, 3, 0),  # 4. sinif EE
    ("EE403",   "Mikroislemciler",                   2, 3, 1),  # 4. sinif EE
]

GROUP_CODE = "CENG4A"   # Sweep oncesi yaratildi (id taranacak)
SEMESTER_ID = 1         # 2026-2027 Guz
ROUND_ROBIN_INSTRUCTORS_CENG = [1, 2, 3, 4, 5]  # 5 CENG hocasi
EE_INSTRUCTOR = 6                                # EE Hoca

def req(method, path, token, body=None):
    url = f"{BASE}{path}"
    data = json.dumps(body).encode("utf-8") if body is not None else None
    r = urllib.request.Request(url, data=data, method=method)
    r.add_header("Content-Type", "application/json")
    r.add_header("Authorization", f"Bearer {token}")
    try:
        with urllib.request.urlopen(r, timeout=30) as resp:
            raw = resp.read().decode("utf-8")
            return resp.getcode(), (json.loads(raw) if raw else None)
    except urllib.error.HTTPError as e:
        return e.code, e.read().decode("utf-8", errors="replace")

# 1) Admin login
code, j = req("POST", "/api/auth/login", "", {"username": ADMIN_USER, "password": ADMIN_PASS})
TOKEN = j["accessToken"]
print(f"login: {code}")

# 2) GROUP_CODE'a uyan group id'sini bul (zaten yaratilmis olmali)
code, groups = req("GET", "/api/student-groups", TOKEN)
GROUP_ID = next((g["id"] for g in groups if g["code"] == GROUP_CODE), None)
print(f"group {GROUP_CODE} id={GROUP_ID}")

# 3) Mevcut Course code -> id haritasi
code, existing = req("GET", "/api/courses", TOKEN)
existing_codes = {c["code"]: c["id"] for c in existing}
print(f"existing course count: {len(existing_codes)}")

# 4) Her dersi yarat (yoksa)
created_courses = []
for i, (ccode, cname, dept, hT, hL) in enumerate(COURSES):
    if ccode in existing_codes:
        cid = existing_codes[ccode]
        print(f"  skip {ccode} (zaten var, id={cid})")
    else:
        body = {"code": ccode, "name": cname, "hoursTheory": hT, "hoursLab": hL,
                "requiresLab": (hL > 0), "departmentId": dept}
        sc, j = req("POST", "/api/courses", TOKEN, body)
        if sc not in (200, 201):
            print(f"  FAIL course {ccode}: {sc} {j}")
            continue
        cid = j["id"]
        print(f"  + {ccode} #{cid}")
    created_courses.append((cid, ccode, cname, dept))

# 5) Her ders icin Offering yarat (CENG4A grubu, semester 1)
created_offerings = []
for idx, (cid, ccode, cname, dept) in enumerate(created_courses):
    inst = EE_INSTRUCTOR if dept == 2 else ROUND_ROBIN_INSTRUCTORS_CENG[idx % len(ROUND_ROBIN_INSTRUCTORS_CENG)]
    body = {"courseId": cid, "instructorId": inst, "studentGroupId": GROUP_ID,
            "semesterId": SEMESTER_ID, "weeklySessionCount": 1, "sessionDurationSlots": 1,
            "requiredRoomType": "Classroom"}
    sc, j = req("POST", "/api/offerings", TOKEN, body)
    if sc not in (200, 201):
        print(f"  FAIL offering {ccode}: {sc} {j}")
        continue
    oid = j["id"]
    print(f"  offering {ccode} #{oid} inst={inst}")
    created_offerings.append((oid, ccode, dept))

# 6) Her offering icin Final sinavi yarat
created_exams = []
for oid, ccode, dept in created_offerings:
    body = {"offeringId": oid, "examType": "Final", "durationMinutes": 90,
            "requiredSlots": 1, "specialRoomReq": False}
    sc, j = req("POST", "/api/exams", TOKEN, body)
    if sc not in (200, 201):
        print(f"  FAIL exam {ccode}: {sc} {j}")
        continue
    eid = j["id"]
    print(f"  exam {ccode} #{eid}")
    created_exams.append((eid, ccode))

print()
print(f"Toplam: {len(created_courses)} ders, {len(created_offerings)} offering, {len(created_exams)} sinav")
