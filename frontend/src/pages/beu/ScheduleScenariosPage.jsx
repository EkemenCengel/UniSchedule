import { useState } from 'react';
import { HiOutlineCheckCircle, HiOutlineXCircle } from 'react-icons/hi';
import EntityCrudPage from '../../components/common/EntityCrudPage';
import scheduleScenariosApi from '../../api/scheduleScenariosApi';
import academicTermsApi from '../../api/academicTermsApi';
import { useToast } from '../../components/common/Toast';
import { useLanguage } from '../../context/LanguageContext';

export default function ScheduleScenariosPage() {
  const { t } = useLanguage();
  const toast = useToast();
  const [refreshKey, setRefreshKey] = useState(0);

  const handleApprove = async (item) => {
    try {
      await scheduleScenariosApi.approve(item.id);
      toast.success(t('pages.beu.scheduleScenarios.approveSuccess'));
      setRefreshKey((k) => k + 1);
    } catch {
      toast.error(t('pages.beu.scheduleScenarios.approveError'));
    }
  };

  const handleReject = async (item) => {
    try {
      await scheduleScenariosApi.reject(item.id);
      toast.success(t('pages.beu.scheduleScenarios.rejectSuccess'));
      setRefreshKey((k) => k + 1);
    } catch {
      toast.error(t('pages.beu.scheduleScenarios.rejectError'));
    }
  };

  return (
    <EntityCrudPage
      key={refreshKey}
      title={t('pages.beu.scheduleScenarios.title')}
      subtitle={t('pages.beu.scheduleScenarios.subtitle')}
      fetchItems={async () => (await scheduleScenariosApi.getAll()).data}
      // Form'da termId dropdown'u için academic term listesi gerekli.
      // Backend ScheduleScenario.TermId aslında AcademicTerm'e FK; numeric input
      // kullanıcıya hangi ID'lerin geçerli olduğunu söylemediği için 500 üretiyordu.
      dependenciesLoader={async () => ({
        terms: (await academicTermsApi.getAll()).data || [],
      })}
      createItem={(payload) => scheduleScenariosApi.create(payload)}
      updateItem={(id, payload) => scheduleScenariosApi.update(id, payload)}
      deleteItem={(id) => scheduleScenariosApi.delete(id)}
      columns={[
        { key: 'name', label: t('pages.beu.scheduleScenarios.name'), sortable: true },
        { key: 'termName', label: t('pages.beu.scheduleScenarios.term'), sortable: true },
        { key: 'status', label: t('common.status'), sortable: true },
        { key: 'totalPenalty', label: t('pages.beu.scheduleScenarios.totalPenalty'), sortable: true },
        { key: 'hardViolations', label: t('pages.beu.scheduleScenarios.hardViolations'), sortable: true },
        { key: 'assignmentCount', label: t('pages.beu.scheduleScenarios.assignmentCount'), sortable: true },
        { key: 'locked', label: t('pages.beu.scheduleScenarios.locked'), sortable: true, render: (v) => (v ? t('common.yes') : t('common.no')) },
        {
          key: '_actions',
          label: '',
          render: (_, row) => (
            <div style={{ display: 'flex', gap: 'var(--space-1)' }}>
              <button className="btn btn-ghost btn-sm" onClick={(e) => { e.stopPropagation(); handleApprove(row); }} title={t('pages.beu.scheduleScenarios.approve')} style={{ color: 'var(--success-500)' }}>
                <HiOutlineCheckCircle />
              </button>
              <button className="btn btn-ghost btn-sm" onClick={(e) => { e.stopPropagation(); handleReject(row); }} title={t('pages.beu.scheduleScenarios.reject')} style={{ color: 'var(--error-500)' }}>
                <HiOutlineXCircle />
              </button>
            </div>
          ),
        },
      ]}
      fields={[
        {
          name: 'termId',
          label: t('pages.beu.scheduleScenarios.termId'),
          type: 'select',
          // Mevcut akademik dönemleri dropdown'a doldur. Tek terim varsa otomatik seç.
          options: ({ terms }) =>
            (terms || []).map((term) => ({
              value: term.id,
              label: term.isActive ? `${term.name} (Aktif)` : term.name,
            })),
          autoSelectSingleOption: true,
          required: true,
        },
        { name: 'name', label: t('pages.beu.scheduleScenarios.name'), required: true, minLength: 5 },
      ]}
      // Form ilk açıldığında aktif terim varsa onu seçili getir.
      emptyForm={({ terms } = {}) => {
        const active = (terms || []).find((term) => term.isActive);
        return { termId: active ? active.id : '', name: '' };
      }}
      filterKeys={['name', 'termName', 'status']}
    />
  );
}
