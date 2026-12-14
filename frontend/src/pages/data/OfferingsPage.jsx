import EntityCrudPage from '../../components/common/EntityCrudPage';
import offeringsApi from '../../api/offeringsApi';
import coursesApi from '../../api/coursesApi';
import instructorsApi from '../../api/instructorsApi';
import groupsApi from '../../api/groupsApi';
import semestersApi from '../../api/semestersApi';
import { useLanguage } from '../../context/LanguageContext';

export default function OfferingsPage() {
  const { t, translateRoomType } = useLanguage();

  return (
    <EntityCrudPage
      title={t('pages.data.offerings.title')}
      subtitle={t('pages.data.offerings.subtitle')}
      fetchItems={async () => (await offeringsApi.getAll()).data}
      createItem={(payload) => offeringsApi.create(payload)}
      updateItem={(id, payload) => offeringsApi.update(id, payload)}
      deleteItem={(id) => offeringsApi.delete(id)}
      dependenciesLoader={async () => ({
        courses: (await coursesApi.getAll()).data || [],
        instructors: (await instructorsApi.getAll()).data || [],
        groups: (await groupsApi.getAll()).data || [],
        semesters: (await semestersApi.getAll()).data || [],
      })}
      columns={[
        { key: 'courseCode', label: t('pages.data.offerings.course'), sortable: true, render: (_, row) => `${row.courseCode} - ${row.courseName}` },
        { key: 'instructorName', label: t('pages.data.offerings.instructor'), sortable: true },
        { key: 'studentGroupCode', label: t('pages.data.offerings.group'), sortable: true },
        { key: 'weeklySessionCount', label: t('pages.data.offerings.weeklySessions'), sortable: true },
        { key: 'sessionDurationSlots', label: t('pages.data.offerings.durationSlots'), sortable: true },
        { key: 'requiredRoomType', label: t('pages.data.offerings.requiredRoomType'), sortable: true, render: (value) => translateRoomType(value) },
      ]}
      fields={[
        { name: 'courseId', label: t('pages.data.offerings.course'), type: 'select', required: true, options: (deps) => (deps.courses || []).map((item) => ({ value: item.id, label: `${item.code} - ${item.name}` })) },
        { name: 'instructorId', label: t('pages.data.offerings.instructor'), type: 'select', required: true, options: (deps) => (deps.instructors || []).map((item) => ({ value: item.id, label: item.fullName })) },
        { name: 'studentGroupId', label: t('pages.data.offerings.group'), type: 'select', required: true, options: (deps) => (deps.groups || []).map((item) => ({ value: item.id, label: `${item.code} - ${item.name}` })) },
        { name: 'semesterId', label: t('common.semester'), type: 'select', required: true, options: (deps) => (deps.semesters || []).map((item) => ({ value: item.id, label: item.name })) },
        { name: 'weeklySessionCount', label: t('pages.data.offerings.weeklySessionCount'), type: 'number', min: 1, max: 10 },
        { name: 'sessionDurationSlots', label: t('pages.data.offerings.sessionDurationSlots'), type: 'number', min: 1, max: 6 },
        {
          name: 'requiredRoomType',
          label: t('pages.data.offerings.requiredRoomType'),
          type: 'select',
          options: [
            { value: 'Classroom', label: translateRoomType('Classroom') },
            { value: 'Lab', label: translateRoomType('Lab') },
            { value: 'Amphitheater', label: translateRoomType('Amphitheater') },
          ],
        },
        { name: 'mustBeConsecutive', label: t('pages.data.offerings.mustBeConsecutive'), type: 'checkbox' },
      ]}
      emptyForm={{ courseId: '', instructorId: '', studentGroupId: '', semesterId: '', weeklySessionCount: 2, sessionDurationSlots: 1, requiredRoomType: 'Classroom', mustBeConsecutive: false }}
      filterKeys={['courseCode', 'courseName', 'instructorName', 'studentGroupCode']}
      toPayload={(form) => ({
        ...form,
        courseId: Number(form.courseId),
        instructorId: Number(form.instructorId),
        studentGroupId: Number(form.studentGroupId),
        semesterId: Number(form.semesterId),
      })}
      fromItem={(item) => ({
        ...item,
        courseId: String(item.courseId),
        instructorId: String(item.instructorId),
        studentGroupId: String(item.studentGroupId),
        semesterId: String(item.semesterId),
        mustBeConsecutive: !!item.mustBeConsecutive,
      })}
    />
  );
}
