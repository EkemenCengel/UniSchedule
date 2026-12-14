import EntityCrudPage from '../../components/common/EntityCrudPage';
import roomsApi from '../../api/roomsApi';
import facultiesApi from '../../api/facultiesApi';
import { useLanguage } from '../../context/LanguageContext';

export default function RoomsPage() {
  const { t, translateRoomType } = useLanguage();

  return (
    <EntityCrudPage
      title={t('pages.data.rooms.title')}
      subtitle={t('pages.data.rooms.subtitle')}
      fetchItems={async () => (await roomsApi.getAll()).data}
      createItem={(payload) => roomsApi.create(payload)}
      updateItem={(id, payload) => roomsApi.update(id, payload)}
      deleteItem={(id) => roomsApi.delete(id)}
      columns={[
        { key: 'code', label: t('pages.data.rooms.code'), sortable: true },
        { key: 'name', label: t('pages.data.rooms.name'), sortable: true },
        { key: 'capacity', label: t('pages.data.rooms.capacity'), sortable: true },
        { key: 'roomType', label: t('pages.data.rooms.roomType'), sortable: true, render: (value) => translateRoomType(value) },
        { key: 'building', label: t('pages.data.rooms.building'), sortable: true },
      ]}
      fields={[
        { name: 'code', label: t('pages.data.rooms.code'), required: true },
        { name: 'name', label: t('pages.data.rooms.name'), required: true },
        { name: 'capacity', label: t('pages.data.rooms.capacity'), type: 'number', min: 1, max: 500, required: true },
        {
          name: 'roomType',
          label: t('pages.data.rooms.roomType'),
          type: 'select',
          options: [
            { value: 'Classroom', label: translateRoomType('Classroom') },
            { value: 'Lab', label: translateRoomType('Lab') },
            { value: 'Amphitheater', label: translateRoomType('Amphitheater') },
          ],
        },
        {
          // Bina: kullanıcı isteği üzerine fakülteden seçilir ("bina kaynağı fakülte").
          // Form FacultyId gönderir; backend Building'i bu fakültenin adından doldurur.
          name: 'facultyId',
          label: t('pages.data.rooms.building'),
          type: 'select',
          required: true,
          loadOptions: async () => {
            const res = await facultiesApi.getAll();
            return (res.data || []).map((f) => ({ value: f.id, label: f.code + ' - ' + f.name }));
          },
        },
      ]}
      emptyForm={{ code: '', name: '', capacity: 40, roomType: 'Classroom', facultyId: '' }}
      toPayload={(form) => ({
        code: form.code,
        name: form.name,
        capacity: Number(form.capacity),
        roomType: form.roomType,
        facultyId: form.facultyId ? Number(form.facultyId) : null,
      })}
      fromItem={(item) => ({ ...item, facultyId: item.facultyId ? String(item.facultyId) : '' })}
      filterKeys={['code', 'name', 'roomType', 'building']}
    />
  );
}
