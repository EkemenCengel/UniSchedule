import EntityCrudPage from '../../components/common/EntityCrudPage';
import groupsApi from '../../api/groupsApi';
import departmentsApi from '../../api/departmentsApi';
import { useLanguage } from '../../context/LanguageContext';

export default function StudentGroupsPage() {
  const { t } = useLanguage();

  return (
    <EntityCrudPage
      title={t('pages.data.studentGroups.title')}
      subtitle={t('pages.data.studentGroups.subtitle')}
      fetchItems={async () => (await groupsApi.getAll()).data}
      createItem={(payload) => groupsApi.create(payload)}
      updateItem={(id, payload) => groupsApi.update(id, payload)}
      deleteItem={(id) => groupsApi.delete(id)}
      dependenciesLoader={async () => ({ departments: (await departmentsApi.getAll()).data || [] })}
      columns={[
        { key: 'code', label: t('pages.data.studentGroups.code'), sortable: true },
        { key: 'name', label: t('pages.data.studentGroups.name'), sortable: true },
        { key: 'year', label: t('pages.data.studentGroups.year'), sortable: true },
        { key: 'studentCount', label: t('pages.data.studentGroups.students'), sortable: true },
        { key: 'departmentName', label: t('pages.data.studentGroups.department'), sortable: true },
      ]}
      fields={[
        { name: 'code', label: t('pages.data.studentGroups.code'), required: true },
        { name: 'name', label: t('pages.data.studentGroups.name'), required: true },
        { name: 'year', label: t('pages.data.studentGroups.year'), type: 'number', min: 1, max: 4 },
        { name: 'studentCount', label: t('pages.data.studentGroups.studentCount'), type: 'number', min: 1, max: 500 },
        {
          name: 'departmentId',
          label: t('pages.data.studentGroups.department'),
          type: 'select',
          required: true,
          placeholder: t('pages.data.studentGroups.chooseDepartment'),
          options: (deps) => (deps.departments || []).map((item) => ({ value: String(item.id), label: item.name })),
          autoSelectSingleOption: true,
          disabled: (deps) => (deps.departments || []).length === 1,
        },
      ]}
      emptyForm={{ code: '', name: '', year: 1, studentCount: 30, departmentId: '' }}
      filterKeys={['code', 'name', 'departmentName']}
      toPayload={(form) => ({ ...form, departmentId: Number(form.departmentId) })}
      fromItem={(item) => ({ ...item, departmentId: String(item.departmentId) })}
    />
  );
}
