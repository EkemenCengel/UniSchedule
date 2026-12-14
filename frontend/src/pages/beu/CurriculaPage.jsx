import EntityCrudPage from '../../components/common/EntityCrudPage';
import curriculaApi from '../../api/curriculaApi';
import programsApi from '../../api/programsApi';
import { useLanguage } from '../../context/LanguageContext';

export default function CurriculaPage() {
  const { t } = useLanguage();
  return (
    <EntityCrudPage
      title={t('pages.beu.curricula.title')}
      subtitle={t('pages.beu.curricula.subtitle')}
      fetchItems={async () => (await curriculaApi.getAll()).data}
      createItem={(payload) => curriculaApi.create(payload)}
      updateItem={(id, payload) => curriculaApi.update(id, payload)}
      deleteItem={(id) => curriculaApi.delete(id)}
      columns={[
        { key: 'name', label: t('pages.beu.curricula.name'), sortable: true },
        { key: 'startYear', label: t('pages.beu.curricula.startYear'), sortable: true },
        { key: 'programName', label: t('pages.beu.curricula.program'), sortable: true },
        { key: 'departmentName', label: t('pages.beu.curricula.department'), sortable: true },
        { key: 'isActive', label: t('common.active'), sortable: true, render: (v) => (v ? t('common.yes') : t('common.no')) },
        { key: 'courseCount', label: t('pages.beu.curricula.courseCount'), sortable: true },
        { key: 'studentGroupCount', label: t('pages.beu.curricula.groupCount'), sortable: true },
      ]}
      fields={[
        {
          name: 'programId',
          label: t('pages.beu.curricula.programId'),
          type: 'select',
          required: true,
          loadOptions: async () => {
            const res = await programsApi.getAll();
            return (res.data || []).map((p) => ({ value: p.id, label: p.name }));
          },
        },
        { name: 'name', label: t('pages.beu.curricula.name'), required: true },
        { name: 'startYear', label: t('pages.beu.curricula.startYear'), type: 'number' },
        { name: 'isActive', label: t('common.active'), type: 'checkbox' },
      ]}
      emptyForm={{ programId: '', name: '', startYear: new Date().getFullYear(), isActive: true }}
      toPayload={(form) => ({ ...form, programId: Number(form.programId) })}
      fromItem={(item) => ({ ...item, programId: String(item.programId) })}
      filterKeys={['name', 'programName', 'departmentName']}
    />
  );
}
