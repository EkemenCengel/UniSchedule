import { useEffect, useState } from 'react';
import { HiOutlineEye } from 'react-icons/hi';
import EntityCrudPage from '../../components/common/EntityCrudPage';
import ExamDetailModal from '../../components/exams/ExamDetailModal';
import examsApi from '../../api/examsApi';
import offeringsApi from '../../api/offeringsApi';
import { useLanguage } from '../../context/LanguageContext';

export default function ExamsPage() {
  const { t } = useLanguage();
  const [offerings, setOfferings] = useState([]);
  // Sweep #16: Sınav detayını açan modal — session/room/proctor CRUD bu modal'da
  const [detailExamId, setDetailExamId] = useState(null);

  useEffect(() => {
    offeringsApi.getAll()
      .then((res) => setOfferings(res.data || []))
      .catch(() => {});
  }, []);

  const examTypeOptions = [
    { value: 'Vize', label: t('pages.beu.exams.midterm') },
    { value: 'Final', label: t('pages.beu.exams.final') },
    { value: 'Butunleme', label: t('pages.beu.exams.makeup') },
  ];

  return (
    <>
    <EntityCrudPage
      title={t('pages.beu.exams.title')}
      subtitle={t('pages.beu.exams.subtitle')}
      fetchItems={async () => (await examsApi.getAll()).data}
      createItem={(payload) => examsApi.create(payload)}
      updateItem={(id, payload) => examsApi.update(id, payload)}
      deleteItem={(id) => examsApi.delete(id)}
      columns={[
        { key: 'courseCode', label: t('pages.beu.exams.courseCode'), sortable: true },
        { key: 'courseName', label: t('pages.beu.exams.courseName'), sortable: true },
        {
          key: 'examType',
          label: t('pages.beu.exams.examType'),
          sortable: true,
          render: (v) => examTypeOptions.find((o) => o.value === v)?.label ?? v,
        },
        { key: 'durationMinutes', label: t('pages.beu.exams.duration'), sortable: true },
        { key: 'requiredSlots', label: t('pages.beu.exams.slots'), sortable: true },
        {
          key: 'specialRoomReq',
          label: t('pages.beu.exams.specialRoom'),
          sortable: true,
          render: (v) => (v ? t('common.yes') : t('common.no')),
        },
      ]}
      fields={[
        {
          name: 'offeringId',
          label: t('pages.beu.exams.offering'),
          type: 'select',
          required: true,
          // Aynı courseCode farklı offering'lere bağlı olabilir (CENG3A + CENG3B grupları için iki offering).
          // Label'a grup kodunu da ekleyerek kullanıcı hangisini seçtiğini ayırt edebilsin.
          options: offerings.map((o) => {
            const code = o.courseCode || `#${o.id}`;
            const name = o.courseName || '';
            const grp = o.studentGroupCode ? ` · ${o.studentGroupCode}` : '';
            return {
              value: o.id,
              label: `${code}${grp} — ${name}`,
            };
          }),
        },
        {
          name: 'examType',
          label: t('pages.beu.exams.examType'),
          type: 'select',
          required: true,
          options: examTypeOptions,
        },
        { name: 'durationMinutes', label: t('pages.beu.exams.durationMinutes'), type: 'number', required: true },
        { name: 'requiredSlots', label: t('pages.beu.exams.requiredSlots'), type: 'number', required: true },
        { name: 'specialRoomReq', label: t('pages.beu.exams.specialRoom'), type: 'checkbox' },
      ]}
      emptyForm={{
        offeringId: '',
        examType: 'Vize',
        durationMinutes: 90,
        requiredSlots: 1,
        specialRoomReq: false,
      }}
      filterKeys={['courseCode', 'courseName', 'examType']}
      extraRowActions={(row) => (
        <button
          className="btn btn-ghost btn-sm"
          onClick={(e) => { e.stopPropagation(); setDetailExamId(row.id); }}
          title={t('examDetail.openButton') || 'Detayları görüntüle / gözetmen ata'}
        >
          <HiOutlineEye />
        </button>
      )}
    />
    <ExamDetailModal
      examId={detailExamId}
      isOpen={!!detailExamId}
      onClose={() => setDetailExamId(null)}
    />
    </>
  );
}
