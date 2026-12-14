import EntityCrudPage from '../../components/common/EntityCrudPage';
import facultiesApi from '../../api/facultiesApi';
import universitiesApi from '../../api/universitiesApi';
import { useLanguage } from '../../context/LanguageContext';

export default function FacultiesPage() {
  const { t } = useLanguage();
  return (
    <EntityCrudPage
      title={t('pages.beu.faculties.title')}
      subtitle={t('pages.beu.faculties.subtitle')}
      fetchItems={async () => (await facultiesApi.getAll()).data}
      createItem={(payload) => facultiesApi.create(payload)}
      updateItem={(id, payload) => facultiesApi.update(id, payload)}
      deleteItem={(id) => facultiesApi.delete(id)}
      columns={[
        { key: 'code', label: t('pages.beu.faculties.code'), sortable: true },
        { key: 'name', label: t('pages.beu.faculties.name'), sortable: true },
        { key: 'universityName', label: t('pages.beu.faculties.university'), sortable: true },
        { key: 'departmentCount', label: t('pages.beu.faculties.departmentCount'), sortable: true },
        { key: 'roomCount', label: t('pages.beu.faculties.roomCount'), sortable: true },
      ]}
      fields={[
        {
          name: 'universityId',
          label: t('pages.beu.faculties.universityId'),
          type: 'select',
          required: true,
          loadOptions: async () => {
            const res = await universitiesApi.getAll();
            return (res.data || []).map((u) => ({ value: u.id, label: u.code + ' - ' + u.name }));
          },
        },
        { name: 'code', label: t('pages.beu.faculties.code'), required: true },
        { name: 'name', label: t('pages.beu.faculties.name'), required: true },
      ]}
      emptyForm={{ universityId: '', code: '', name: '' }}
      toPayload={(form) => ({ ...form, universityId: Number(form.universityId) })}
      fromItem={(item) => ({ ...item, universityId: String(item.universityId) })}
      filterKeys={['code', 'name', 'universityName']}
    />
  );
}
