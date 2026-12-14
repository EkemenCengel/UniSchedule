import EntityCrudPage from '../../components/common/EntityCrudPage';
import coursesApi from '../../api/coursesApi';
import departmentsApi from '../../api/departmentsApi';
import { useLanguage } from '../../context/LanguageContext';

export default function CoursesPage() {
  const { t } = useLanguage();

  return (
    <EntityCrudPage
      title={t('pages.data.courses.title')}
      subtitle={t('pages.data.courses.subtitle')}
      fetchItems={async () => (await coursesApi.getAll()).data}
      createItem={(payload) => coursesApi.create(payload)}
      updateItem={(id, payload) => coursesApi.update(id, payload)}
      deleteItem={(id) => coursesApi.delete(id)}
      dependenciesLoader={async () => ({ departments: (await departmentsApi.getAll()).data || [] })}
      columns={[
        { key: 'code', label: t('pages.data.courses.code'), sortable: true },
        { key: 'name', label: t('pages.data.courses.name'), sortable: true },
        { key: 'hoursTheory', label: t('pages.data.courses.theory'), sortable: true },
        { key: 'hoursLab', label: t('pages.data.courses.lab'), sortable: true },
        { key: 'requiresLab', label: t('pages.data.courses.requiresLab'), sortable: true, render: (value) => (value ? t('common.yes') : t('common.no')) },
        { key: 'departmentName', label: t('pages.data.courses.department'), sortable: true },
      ]}
      fields={[
        { name: 'code', label: t('pages.data.courses.code'), required: true },
        { name: 'name', label: t('pages.data.courses.name'), required: true },
        { name: 'hoursTheory', label: t('pages.data.courses.theoryHours'), type: 'number', min: 0, max: 10 },
        { name: 'hoursLab', label: t('pages.data.courses.labHours'), type: 'number', min: 0, max: 10 },
        { name: 'requiresLab', label: t('pages.data.courses.requiresLab'), type: 'checkbox' },
        { name: 'departmentId', label: t('pages.data.courses.department'), type: 'select', required: true, options: (deps) => (deps.departments || []).map((item) => ({ value: item.id, label: item.name })) },
      ]}
      emptyForm={{ code: '', name: '', hoursTheory: 3, hoursLab: 0, requiresLab: false, departmentId: '' }}
      filterKeys={['code', 'name', 'departmentName']}
      toPayload={(form) => ({ ...form, departmentId: Number(form.departmentId) })}
      fromItem={(item) => ({ ...item, departmentId: String(item.departmentId), requiresLab: !!item.requiresLab })}
    />
  );
}
