import EntityCrudPage from '../../components/common/EntityCrudPage';
import departmentsApi from '../../api/departmentsApi';
import facultiesApi from '../../api/facultiesApi';
import { useLanguage } from '../../context/LanguageContext';

export default function DepartmentsPage() {
  const { t } = useLanguage();

  return (
    <EntityCrudPage
      title={t('pages.data.departments.title')}
      subtitle={t('pages.data.departments.subtitle')}
      fetchItems={async () => (await departmentsApi.getAll()).data}
      createItem={(payload) => departmentsApi.create(payload)}
      updateItem={(id, payload) => departmentsApi.update(id, payload)}
      deleteItem={(id) => departmentsApi.delete(id)}
      columns={[
        { key: 'code', label: t('pages.data.departments.code'), sortable: true },
        { key: 'name', label: t('pages.data.departments.name'), sortable: true },
        { key: 'faculty', label: t('pages.data.departments.faculty'), sortable: true },
        { key: 'courseCount', label: t('pages.data.departments.courses'), sortable: true },
        { key: 'instructorCount', label: t('pages.data.departments.instructors'), sortable: true },
        { key: 'studentGroupCount', label: t('pages.data.departments.groups'), sortable: true },
      ]}
      fields={[
        { name: 'code', label: t('pages.data.departments.code'), required: true },
        { name: 'name', label: t('pages.data.departments.name'), required: true },
        {
          // Bölümün bağlı olduğu fakülte: serbest metin yerine fakülte listesinden seçilir.
          name: 'facultyId',
          label: t('pages.data.departments.faculty'),
          type: 'select',
          required: true,
          loadOptions: async () => {
            const res = await facultiesApi.getAll();
            return (res.data || []).map((f) => ({ value: f.id, label: f.code + ' - ' + f.name }));
          },
        },
      ]}
      emptyForm={{ code: '', name: '', facultyId: '' }}
      toPayload={(form) => ({
        code: form.code,
        name: form.name,
        facultyId: form.facultyId ? Number(form.facultyId) : null,
      })}
      fromItem={(item) => ({ ...item, facultyId: item.facultyId ? String(item.facultyId) : '' })}
      filterKeys={['code', 'name', 'faculty']}
    />
  );
}
