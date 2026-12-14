import EntityCrudPage from '../../components/common/EntityCrudPage';
import constraintDefinitionsApi from '../../api/constraintDefinitionsApi';
import { useLanguage } from '../../context/LanguageContext';

export default function ConstraintDefinitionsPage() {
  const { t } = useLanguage();
  return (
    <EntityCrudPage
      title={t('pages.beu.constraintDefinitions.title')}
      subtitle={t('pages.beu.constraintDefinitions.subtitle')}
      fetchItems={async () => (await constraintDefinitionsApi.getAll()).data}
      createItem={(payload) => constraintDefinitionsApi.create(payload)}
      updateItem={(id, payload) => constraintDefinitionsApi.update(id, payload)}
      deleteItem={(id) => constraintDefinitionsApi.delete(id)}
      columns={[
        { key: 'code', label: t('pages.beu.constraintDefinitions.code'), sortable: true },
        { key: 'name', label: t('pages.beu.constraintDefinitions.name'), sortable: true },
        { key: 'defaultType', label: t('pages.beu.constraintDefinitions.defaultType'), sortable: true },
        { key: 'defaultWeight', label: t('pages.beu.constraintDefinitions.defaultWeight'), sortable: true },
        { key: 'scope', label: t('pages.beu.constraintDefinitions.scope'), sortable: true },
        { key: 'category', label: t('pages.beu.constraintDefinitions.category'), sortable: true },
        { key: 'canToggle', label: t('pages.beu.constraintDefinitions.canToggle'), sortable: true, render: (v) => (v ? t('common.yes') : t('common.no')) },
      ]}
      fields={[
        { name: 'code', label: t('pages.beu.constraintDefinitions.codeHint'), required: true },
        { name: 'name', label: t('pages.beu.constraintDefinitions.name'), required: true },
        { name: 'description', label: t('pages.beu.constraintDefinitions.description') },
        {
          name: 'defaultType',
          label: t('pages.beu.constraintDefinitions.defaultType'),
          type: 'select',
          options: [
            { value: 'Hard', label: 'Katı (Zorunlu)' },
            { value: 'Soft', label: 'Esnek (Tercih)' },
          ],
        },
        { name: 'defaultWeight', label: t('pages.beu.constraintDefinitions.defaultWeight'), type: 'number' },
        {
          name: 'scope',
          label: t('pages.beu.constraintDefinitions.scope'),
          type: 'select',
          options: [
            { value: 'University', label: t('pages.beu.constraintDefinitions.scopeUniversity') },
            { value: 'Faculty', label: t('pages.beu.constraintDefinitions.scopeFaculty') },
            { value: 'Department', label: t('pages.beu.constraintDefinitions.scopeDepartment') },
            { value: 'Offering', label: t('pages.beu.constraintDefinitions.scopeOffering') },
          ],
        },
        {
          name: 'category',
          label: t('pages.beu.constraintDefinitions.category'),
          type: 'select',
          options: [
            { value: 'Schedule', label: t('pages.beu.constraintDefinitions.catSchedule') },
            { value: 'Exam', label: t('pages.beu.constraintDefinitions.catExam') },
            { value: 'Proctor', label: t('pages.beu.constraintDefinitions.catProctor') },
          ],
        },
        { name: 'canToggle', label: t('pages.beu.constraintDefinitions.canToggle'), type: 'checkbox' },
        { name: 'paramSchema', label: t('pages.beu.constraintDefinitions.paramSchema') },
      ]}
      emptyForm={{
        code: '',
        name: '',
        description: '',
        defaultType: 'Hard',
        defaultWeight: '',
        scope: 'University',
        category: 'Schedule',
        canToggle: false,
        paramSchema: '',
      }}
      filterKeys={['code', 'name', 'defaultType', 'scope', 'category']}
    />
  );
}
