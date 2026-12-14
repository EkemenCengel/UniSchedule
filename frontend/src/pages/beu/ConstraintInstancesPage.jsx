import EntityCrudPage from '../../components/common/EntityCrudPage';
import constraintInstancesApi from '../../api/constraintInstancesApi';
import constraintDefinitionsApi from '../../api/constraintDefinitionsApi';
import academicTermsApi from '../../api/academicTermsApi';
import universitiesApi from '../../api/universitiesApi';
import facultiesApi from '../../api/facultiesApi';
import departmentsApi from '../../api/departmentsApi';
import offeringsApi from '../../api/offeringsApi';
import { useLanguage } from '../../context/LanguageContext';

// Kısıt tanımının kapsamına (scope) göre scopeEntityId dropdown'unun hangi varlık
// listesinden besleneceğini belirler. Böylece kullanıcı asla ham ID YAZMAZ; ad/kod seçer.
const SCOPE_SOURCE = {
  University: { dep: 'universities', label: (x) => `${x.code} - ${x.name}` },
  Faculty: { dep: 'faculties', label: (x) => `${x.code} - ${x.name}` },
  Department: { dep: 'departments', label: (x) => `${x.code} - ${x.name}` },
  Offering: { dep: 'offerings', label: (x) => [x.courseCode, x.studentGroupCode].filter(Boolean).join(' - ') || x.courseName || '' },
};

export default function ConstraintInstancesPage() {
  const { t } = useLanguage();
  return (
    <EntityCrudPage
      title={t('pages.beu.constraintInstances.title')}
      subtitle={t('pages.beu.constraintInstances.subtitle')}
      notice={(
        <div className="card" style={{ marginBottom: 'var(--space-4)', borderLeft: '4px solid var(--warning-500)' }}>
          <strong>{t('common.note') || 'Bilgi'}:</strong>{' '}
          {t('pages.beu.constraintInstances.notSolverBound') || 'Bu döneme/kapsama özel kısıt geçersiz kılmaları kaydedilir; ancak şu an çözücü kısıtları ayrı bir tablodan okuduğundan çözüm sonucunu henüz ETKİLEMEZ (geliştirme aşamasında).'}
        </div>
      )}
      fetchItems={async () => (await constraintInstancesApi.getAll()).data}
      createItem={(payload) => constraintInstancesApi.create(payload)}
      updateItem={(id, payload) => constraintInstancesApi.update(id, payload)}
      deleteItem={(id) => constraintInstancesApi.delete(id)}
      // Scope'a bağlı scopeEntityId dropdown'u için tüm kapsam listelerini önceden yükle.
      // options:(deps,form)=>... form'a erişebildiğinden seçili tanımın scope'una göre filtreler.
      dependenciesLoader={async () => {
        const [definitions, terms, universities, faculties, departments, offerings] = await Promise.all([
          constraintDefinitionsApi.getAll(),
          academicTermsApi.getAll(),
          universitiesApi.getAll(),
          facultiesApi.getAll(),
          departmentsApi.getAll(),
          offeringsApi.getAll(),
        ]);
        return {
          definitions: definitions.data || [],
          terms: terms.data || [],
          universities: universities.data || [],
          faculties: faculties.data || [],
          departments: departments.data || [],
          offerings: offerings.data || [],
        };
      }}
      toPayload={(form) => ({
        ...form,
        definitionId: Number(form.definitionId),
        termId: Number(form.termId),
        scopeEntityId: form.scopeEntityId ? Number(form.scopeEntityId) : null,
      })}
      fromItem={(item) => ({
        ...item,
        definitionId: item.definitionId != null ? String(item.definitionId) : '',
        termId: item.termId != null ? String(item.termId) : '',
        scopeEntityId: item.scopeEntityId != null ? String(item.scopeEntityId) : '',
      })}
      columns={[
        { key: 'definitionCode', label: t('pages.beu.constraintInstances.definitionCode'), sortable: true },
        { key: 'definitionName', label: t('pages.beu.constraintInstances.definitionName'), sortable: true },
        { key: 'termName', label: t('pages.beu.constraintInstances.term'), sortable: true },
        { key: 'overrideType', label: t('pages.beu.constraintInstances.overrideType'), sortable: true },
        { key: 'overrideWeight', label: t('pages.beu.constraintInstances.overrideWeight'), sortable: true },
        { key: 'isActive', label: t('common.active'), sortable: true, render: (v) => (v ? t('common.yes') : t('common.no')) },
      ]}
      fields={[
        {
          name: 'definitionId',
          label: t('pages.beu.constraintInstances.definitionId'),
          type: 'select',
          required: true,
          options: (deps) => (deps.definitions || []).map((d) => ({ value: d.id, label: d.code + ' - ' + d.name })),
        },
        {
          name: 'termId',
          label: t('pages.beu.constraintInstances.termId'),
          type: 'select',
          required: true,
          options: (deps) => (deps.terms || []).map((term) => ({
            value: term.id,
            label: term.isActive ? term.name + ' (Aktif)' : term.name,
          })),
        },
        {
          // Kapsam varlığı: seçilen kısıt tanımının scope'una göre (University/Faculty/
          // Department/Offering) ilgili listeden SEÇİLİR — ham ID yazılmaz. Boş = global kapsam.
          name: 'scopeEntityId',
          label: t('pages.beu.constraintInstances.scopeEntityId'),
          type: 'select',
          options: (deps, form) => {
            const def = (deps.definitions || []).find((d) => String(d.id) === String(form.definitionId));
            const src = def && SCOPE_SOURCE[def.scope];
            if (!src) return [];
            return (deps[src.dep] || []).map((x) => ({ value: x.id, label: src.label(x) }));
          },
        },
        {
          name: 'overrideType',
          label: t('pages.beu.constraintInstances.overrideType'),
          type: 'select',
          options: [
            { value: '', label: t('pages.beu.constraintInstances.typeDefault') },
            { value: 'Hard', label: 'Katı (Zorunlu)' },
            { value: 'Soft', label: 'Esnek (Tercih)' },
          ],
        },
        { name: 'overrideWeight', label: t('pages.beu.constraintInstances.overrideWeight'), type: 'number' },
        { name: 'isActive', label: t('common.active'), type: 'checkbox' },
      ]}
      emptyForm={{
        definitionId: '',
        termId: '',
        scopeEntityId: '',
        overrideType: '',
        overrideWeight: '',
        isActive: true,
      }}
      filterKeys={['definitionCode', 'definitionName', 'termName']}
    />
  );
}
