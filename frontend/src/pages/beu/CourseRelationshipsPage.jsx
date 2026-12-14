import { useState, useEffect } from 'react';
import { HiOutlinePlus, HiOutlineTrash } from 'react-icons/hi';
import courseRelationshipsApi from '../../api/courseRelationshipsApi';
import coursesApi from '../../api/coursesApi';
import departmentsApi from '../../api/departmentsApi';
import { useToast } from '../../components/common/Toast';
import { useLanguage } from '../../context/LanguageContext';

function CourseDepartmentsTab() {
  const toast = useToast();
  const { t } = useLanguage();
  const [items, setItems] = useState([]);
  const [loading, setLoading] = useState(true);
  const [form, setForm] = useState({ courseId: '', departmentId: '' });
  const [adding, setAdding] = useState(false);
  const [courses, setCourses] = useState([]);
  const [departments, setDepartments] = useState([]);

  const load = async () => {
    setLoading(true);
    try {
      const res = await courseRelationshipsApi.getDepartments();
      setItems(res.data || []);
    } catch {
      toast.error(t('pages.beu.courseRelationships.loadDeptError'));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => { load(); }, []);

  useEffect(() => {
    (async () => {
      try {
        const [coursesRes, departmentsRes] = await Promise.all([
          coursesApi.getAll(),
          departmentsApi.getAll(),
        ]);
        setCourses(coursesRes.data || []);
        setDepartments(departmentsRes.data || []);
      } catch {
        setCourses([]);
        setDepartments([]);
      }
    })();
  }, []);

  const handleAdd = async (e) => {
    e.preventDefault();
    setAdding(true);
    try {
      await courseRelationshipsApi.addDepartment({
        courseId: Number(form.courseId),
        departmentId: Number(form.departmentId),
      });
      setForm({ courseId: '', departmentId: '' });
      toast.success(t('pages.beu.courseRelationships.addSuccess'));
      load();
    } catch {
      toast.error(t('pages.beu.courseRelationships.addError'));
    } finally {
      setAdding(false);
    }
  };

  const handleDelete = async (id) => {
    try {
      await courseRelationshipsApi.removeDepartment(id);
      toast.success(t('pages.beu.courseRelationships.deleteSuccess'));
      load();
    } catch {
      toast.error(t('pages.beu.courseRelationships.deleteError'));
    }
  };

  return (
    <div>
      <form onSubmit={handleAdd} style={{ display: 'flex', gap: 'var(--space-3)', flexWrap: 'wrap', marginBottom: 'var(--space-4)' }}>
        <select
          className="form-input"
          value={form.courseId}
          onChange={(e) => setForm((f) => ({ ...f, courseId: e.target.value }))}
          required
          style={{ width: 200 }}
        >
          <option value="">{t('common.select')}</option>
          {courses.map((c) => (
            <option key={c.id} value={c.id}>{c.code + ' - ' + c.name}</option>
          ))}
        </select>
        <select
          className="form-input"
          value={form.departmentId}
          onChange={(e) => setForm((f) => ({ ...f, departmentId: e.target.value }))}
          required
          style={{ width: 200 }}
        >
          <option value="">{t('common.select')}</option>
          {departments.map((d) => (
            <option key={d.id} value={d.id}>{d.code + ' - ' + d.name}</option>
          ))}
        </select>
        <button className="btn btn-primary" type="submit" disabled={adding}>
          <HiOutlinePlus style={{ marginRight: 4 }} /> {t('common.add')}
        </button>
      </form>

      {loading ? (
        <p>{t('common.loading')}</p>
      ) : (
        <table className="data-table">
          <thead>
            <tr>
              <th>{t('pages.beu.courseRelationships.courseCode')}</th>
              <th>{t('pages.beu.courseRelationships.courseName')}</th>
              <th>{t('pages.beu.courseRelationships.department')}</th>
              <th style={{ width: 80 }}></th>
            </tr>
          </thead>
          <tbody>
            {items.length === 0 ? (
              <tr><td colSpan={4} style={{ textAlign: 'center', color: 'var(--text-secondary)' }}>{t('common.noRecords')}</td></tr>
            ) : items.map((item) => (
              <tr key={item.id}>
                <td>{item.courseCode}</td>
                <td>{item.courseName}</td>
                <td>{item.departmentName}</td>
                <td>
                  <button
                    className="btn btn-danger btn-sm"
                    onClick={() => handleDelete(item.id)}
                    title={t('common.delete')}
                  >
                    <HiOutlineTrash />
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </div>
  );
}

function CourseEquivalencesTab() {
  const toast = useToast();
  const { t } = useLanguage();
  const [items, setItems] = useState([]);
  const [loading, setLoading] = useState(true);
  const [form, setForm] = useState({ courseId1: '', courseId2: '', equivalenceType: 'Intibak' });
  const [adding, setAdding] = useState(false);
  const [courses, setCourses] = useState([]);

  const load = async () => {
    setLoading(true);
    try {
      const res = await courseRelationshipsApi.getEquivalences();
      setItems(res.data || []);
    } catch {
      toast.error(t('pages.beu.courseRelationships.loadEquivError'));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => { load(); }, []);

  useEffect(() => {
    (async () => {
      try {
        const res = await coursesApi.getAll();
        setCourses(res.data || []);
      } catch {
        setCourses([]);
      }
    })();
  }, []);

  const handleAdd = async (e) => {
    e.preventDefault();
    setAdding(true);
    try {
      await courseRelationshipsApi.addEquivalence({
        courseId1: Number(form.courseId1),
        courseId2: Number(form.courseId2),
        equivalenceType: form.equivalenceType,
      });
      setForm({ courseId1: '', courseId2: '', equivalenceType: 'Intibak' });
      toast.success(t('pages.beu.courseRelationships.addSuccess'));
      load();
    } catch {
      toast.error(t('pages.beu.courseRelationships.addError'));
    } finally {
      setAdding(false);
    }
  };

  const handleDelete = async (id) => {
    try {
      await courseRelationshipsApi.removeEquivalence(id);
      toast.success(t('pages.beu.courseRelationships.deleteSuccess'));
      load();
    } catch {
      toast.error(t('pages.beu.courseRelationships.deleteError'));
    }
  };

  return (
    <div>
      <form onSubmit={handleAdd} style={{ display: 'flex', gap: 'var(--space-3)', flexWrap: 'wrap', marginBottom: 'var(--space-4)' }}>
        <select
          className="form-input"
          value={form.courseId1}
          onChange={(e) => setForm((f) => ({ ...f, courseId1: e.target.value }))}
          required
          style={{ width: 200 }}
        >
          <option value="">{t('common.select')}</option>
          {courses.map((c) => (
            <option key={c.id} value={c.id}>{c.code + ' - ' + c.name}</option>
          ))}
        </select>
        <select
          className="form-input"
          value={form.courseId2}
          onChange={(e) => setForm((f) => ({ ...f, courseId2: e.target.value }))}
          required
          style={{ width: 200 }}
        >
          <option value="">{t('common.select')}</option>
          {courses.map((c) => (
            <option key={c.id} value={c.id}>{c.code + ' - ' + c.name}</option>
          ))}
        </select>
        <select
          className="form-input"
          value={form.equivalenceType}
          onChange={(e) => setForm((f) => ({ ...f, equivalenceType: e.target.value }))}
          style={{ width: 150 }}
        >
          <option value="Intibak">{t('pages.beu.courseRelationships.intibak')}</option>
          <option value="Eslik">{t('pages.beu.courseRelationships.eslik')}</option>
        </select>
        <button className="btn btn-primary" type="submit" disabled={adding}>
          <HiOutlinePlus style={{ marginRight: 4 }} /> {t('common.add')}
        </button>
      </form>

      {loading ? (
        <p>{t('common.loading')}</p>
      ) : (
        <table className="data-table">
          <thead>
            <tr>
              <th>{t('pages.beu.courseRelationships.courseCode1')}</th>
              <th>{t('pages.beu.courseRelationships.courseName1')}</th>
              <th>{t('pages.beu.courseRelationships.courseCode2')}</th>
              <th>{t('pages.beu.courseRelationships.courseName2')}</th>
              <th>{t('pages.beu.courseRelationships.type')}</th>
              <th style={{ width: 80 }}></th>
            </tr>
          </thead>
          <tbody>
            {items.length === 0 ? (
              <tr><td colSpan={6} style={{ textAlign: 'center', color: 'var(--text-secondary)' }}>{t('common.noRecords')}</td></tr>
            ) : items.map((item) => (
              <tr key={item.id}>
                <td>{item.courseCode1}</td>
                <td>{item.courseName1}</td>
                <td>{item.courseCode2}</td>
                <td>{item.courseName2}</td>
                <td>{item.equivalenceType}</td>
                <td>
                  <button
                    className="btn btn-danger btn-sm"
                    onClick={() => handleDelete(item.id)}
                    title={t('common.delete')}
                  >
                    <HiOutlineTrash />
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </div>
  );
}

export default function CourseRelationshipsPage() {
  const { t } = useLanguage();
  const [activeTab, setActiveTab] = useState('departments');

  const TABS = [
    { id: 'departments', label: t('pages.beu.courseRelationships.departmentShares') },
    { id: 'equivalences', label: t('pages.beu.courseRelationships.courseEquivalences') },
  ];

  return (
    <div className="page-container animate-fade-in">
      <div className="card" style={{ marginBottom: 'var(--space-6)' }}>
        <h1 className="page-title" style={{ margin: 0 }}>{t('pages.beu.courseRelationships.title')}</h1>
        <p className="page-subtitle" style={{ margin: '4px 0 0' }}>
          {t('pages.beu.courseRelationships.subtitle')}
        </p>
      </div>

      <div className="card" style={{ padding: 0, overflow: 'hidden' }}>
        <div style={{ display: 'flex', borderBottom: '1px solid var(--border-color)' }}>
          {TABS.map((tab) => (
            <button
              key={tab.id}
              onClick={() => setActiveTab(tab.id)}
              style={{
                padding: 'var(--space-3) var(--space-4)',
                background: 'none',
                border: 'none',
                borderBottom: activeTab === tab.id ? '2px solid var(--color-primary)' : '2px solid transparent',
                color: activeTab === tab.id ? 'var(--color-primary)' : 'var(--text-secondary)',
                fontWeight: activeTab === tab.id ? 600 : 400,
                cursor: 'pointer',
                fontSize: 14,
              }}
            >
              {tab.label}
            </button>
          ))}
        </div>
        <div style={{ padding: 'var(--space-5)' }}>
          {activeTab === 'departments' ? <CourseDepartmentsTab /> : <CourseEquivalencesTab />}
        </div>
      </div>
    </div>
  );
}
