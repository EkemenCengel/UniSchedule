import { useState } from 'react';
import { HiOutlineDuplicate } from 'react-icons/hi';
import EntityCrudPage from '../../components/common/EntityCrudPage';
import academicTermsApi from '../../api/academicTermsApi';
import universitiesApi from '../../api/universitiesApi';
import { useToast } from '../../components/common/Toast';
import { useLanguage } from '../../context/LanguageContext';

export default function AcademicTermsPage() {
  const { t } = useLanguage();
  const toast = useToast();
  const [refreshKey, setRefreshKey] = useState(0);

  // Ham gösterim yerine kullanıcı-dostu biçim (Kalite denetimi: UX-02)
  const fmtDate = (v) => (v ? new Date(v).toLocaleDateString('tr-TR') : '—');
  const semesterTypeLabel = (v) => ({
    Guz: t('pages.beu.academicTerms.fall'),
    Bahar: t('pages.beu.academicTerms.spring'),
    Yaz: t('pages.beu.academicTerms.summer'),
  }[v] || v);

  const handleClone = async (item) => {
    try {
      await academicTermsApi.clone(item.id);
      toast.success(t('pages.beu.academicTerms.cloneSuccess'));
      setRefreshKey((k) => k + 1);
    } catch {
      toast.error(t('pages.beu.academicTerms.cloneError'));
    }
  };

  return (
    <EntityCrudPage
      key={refreshKey}
      title={t('pages.beu.academicTerms.title')}
      subtitle={t('pages.beu.academicTerms.subtitle')}
      fetchItems={async () => (await academicTermsApi.getAll()).data}
      createItem={(payload) => academicTermsApi.create(payload)}
      updateItem={(id, payload) => academicTermsApi.update(id, payload)}
      deleteItem={(id) => academicTermsApi.delete(id)}
      columns={[
        { key: 'name', label: t('pages.beu.academicTerms.name'), sortable: true },
        { key: 'semesterType', label: t('pages.beu.academicTerms.semesterType'), sortable: true, render: (v) => semesterTypeLabel(v) },
        { key: 'startDate', label: t('pages.beu.academicTerms.startDate'), sortable: true, render: (v) => fmtDate(v) },
        { key: 'endDate', label: t('pages.beu.academicTerms.endDate'), sortable: true, render: (v) => fmtDate(v) },
        { key: 'universityName', label: t('pages.beu.academicTerms.university'), sortable: true },
        { key: 'isActive', label: t('common.active'), sortable: true, render: (v) => (v ? t('common.yes') : t('common.no')) },
        { key: 'scenarioCount', label: t('pages.beu.academicTerms.scenarioCount'), sortable: true },
        {
          key: '_clone',
          label: '',
          render: (_, row) => (
            <button className="btn btn-ghost btn-sm" onClick={(e) => { e.stopPropagation(); handleClone(row); }} title={t('pages.beu.academicTerms.clone')}>
              <HiOutlineDuplicate />
            </button>
          ),
        },
      ]}
      fields={[
        {
          name: 'universityId',
          label: t('pages.beu.academicTerms.universityId'),
          type: 'select',
          required: true,
          loadOptions: async () => {
            const res = await universitiesApi.getAll();
            return (res.data || []).map((u) => ({ value: u.id, label: u.code + ' - ' + u.name }));
          },
        },
        { name: 'name', label: t('pages.beu.academicTerms.name'), required: true },
        {
          name: 'semesterType',
          label: t('pages.beu.academicTerms.semesterType'),
          type: 'select',
          options: [
            { value: 'Guz', label: t('pages.beu.academicTerms.fall') },
            { value: 'Bahar', label: t('pages.beu.academicTerms.spring') },
            { value: 'Yaz', label: t('pages.beu.academicTerms.summer') },
          ],
        },
        { name: 'startDate', label: t('pages.beu.academicTerms.startDateLabel'), type: 'date', required: true },
        { name: 'endDate', label: t('pages.beu.academicTerms.endDateLabel'), type: 'date', required: true },
        { name: 'isActive', label: t('common.active'), type: 'checkbox' },
      ]}
      emptyForm={{
        universityId: '',
        name: '',
        semesterType: 'Guz',
        startDate: '',
        endDate: '',
        isActive: false,
      }}
      toPayload={(form) => ({ ...form, universityId: Number(form.universityId) })}
      fromItem={(item) => ({ ...item, universityId: String(item.universityId) })}
      filterKeys={['name', 'semesterType', 'universityName']}
    />
  );
}
