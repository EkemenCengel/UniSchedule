import EntityCrudPage from '../../components/common/EntityCrudPage';
import programsApi from '../../api/programsApi';
import departmentsApi from '../../api/departmentsApi';
import { useLanguage } from '../../context/LanguageContext';

export default function ProgramsPage() {
  const { t } = useLanguage();
  return (
    <EntityCrudPage
      title={t('pages.beu.programs.title')}
      subtitle={t('pages.beu.programs.subtitle')}
      fetchItems={async () => (await programsApi.getAll()).data}
      createItem={(payload) => programsApi.create(payload)}
      updateItem={(id, payload) => programsApi.update(id, payload)}
      deleteItem={(id) => programsApi.delete(id)}
      columns={[
        { key: 'name', label: t('pages.beu.programs.name'), sortable: true },
        { key: 'degreeLevel', label: t('pages.beu.programs.degreeLevel'), sortable: true },
        { key: 'departmentName', label: t('pages.beu.programs.department'), sortable: true },
        { key: 'curriculumCount', label: t('pages.beu.programs.curriculumCount'), sortable: true },
      ]}
      fields={[
        {
          name: 'departmentId',
          label: t('pages.beu.programs.departmentId'),
          type: 'select',
          required: true,
          loadOptions: async () => {
            const res = await departmentsApi.getAll();
            return (res.data || []).map((d) => ({ value: d.id, label: d.code + ' - ' + d.name }));
          },
        },
        { name: 'name', label: t('pages.beu.programs.name'), required: true, minLength: 5 },
        {
          name: 'degreeLevel',
          label: t('pages.beu.programs.degreeLevel'),
          type: 'select',
          options: [
            { value: 'Lisans', label: t('pages.beu.programs.bachelors') },
            { value: 'YL', label: t('pages.beu.programs.masters') },
            { value: 'DR', label: t('pages.beu.programs.doctorate') },
          ],
        },
      ]}
      emptyForm={{ departmentId: '', name: '', degreeLevel: 'Lisans' }}
      toPayload={(form) => ({ ...form, departmentId: Number(form.departmentId) })}
      fromItem={(item) => ({ ...item, departmentId: Number(item.departmentId) ? String(item.departmentId) : '' })}
      filterKeys={['name', 'departmentName', 'degreeLevel']}
    />
  );
}
