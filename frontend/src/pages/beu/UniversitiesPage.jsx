import EntityCrudPage from '../../components/common/EntityCrudPage';
import universitiesApi from '../../api/universitiesApi';
import { useLanguage } from '../../context/LanguageContext';

export default function UniversitiesPage() {
  const { t } = useLanguage();
  return (
    <EntityCrudPage
      title={t('pages.beu.universities.title')}
      subtitle={t('pages.beu.universities.subtitle')}
      fetchItems={async () => (await universitiesApi.getAll()).data}
      createItem={(payload) => universitiesApi.create(payload)}
      updateItem={(id, payload) => universitiesApi.update(id, payload)}
      deleteItem={(id) => universitiesApi.delete(id)}
      columns={[
        { key: 'code', label: t('pages.beu.universities.code'), sortable: true },
        { key: 'name', label: t('pages.beu.universities.name'), sortable: true },
        { key: 'facultyCount', label: t('pages.beu.universities.facultyCount'), sortable: true },
      ]}
      fields={[
        { name: 'code', label: t('pages.beu.universities.codeHint'), required: true },
        { name: 'name', label: t('pages.beu.universities.name'), required: true },
      ]}
      emptyForm={{ code: '', name: '' }}
      filterKeys={['code', 'name']}
    />
  );
}
