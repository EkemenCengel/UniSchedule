import { useEffect, useMemo, useRef, useState } from 'react';
import { HiOutlinePlus, HiOutlinePencil, HiOutlineSearch, HiOutlineTrash } from 'react-icons/hi';
import DataTable from './DataTable';
import Modal from './Modal';
import ConfirmDialog from './ConfirmDialog';
import { useToast } from './Toast';
import { useLanguage } from '../../context/LanguageContext';
import { isValidEmail, isInRange } from '../../utils/validation';

function defaultFromItem(item) {
  return { ...item };
}

function cloneBaseForm(emptyForm, dependencies) {
  const baseForm = typeof emptyForm === 'function' ? emptyForm(dependencies) : emptyForm;
  return { ...baseForm };
}

function getFieldOptions(field, dependencies, form) {
  const resolved = typeof field.options === 'function' ? field.options(dependencies, form) : field.options || [];
  return resolved.map((option) => ({
    ...option,
    value: option.value == null ? '' : String(option.value),
  }));
}

function createFormState(emptyForm, fields, dependencies) {
  const nextForm = cloneBaseForm(emptyForm, dependencies);

  fields.forEach((field) => {
    if (field.type !== 'select' || !field.autoSelectSingleOption) {
      return;
    }

    const currentValue = nextForm[field.name];
    if (currentValue !== '' && currentValue !== null && currentValue !== undefined) {
      return;
    }

    const options = getFieldOptions(field, dependencies, nextForm);
    if (options.length === 1) {
      nextForm[field.name] = options[0].value;
    }
  });

  return nextForm;
}

function renderField(field, form, setForm, dependencies, t, asyncOptions, optionsLoading) {
  const value = form[field.name] ?? (field.type === 'checkbox' ? false : '');
  const isDisabled = typeof field.disabled === 'function' ? field.disabled(dependencies, form) : !!field.disabled;

  if (field.type === 'checkbox') {
    return (
      <div className="form-group" style={{ flexDirection: 'row', alignItems: 'center', gap: 'var(--space-2)' }}>
        <input
          id={field.name}
          type="checkbox"
          checked={!!value}
          disabled={isDisabled}
          onChange={(event) => setForm((prev) => ({ ...prev, [field.name]: event.target.checked }))}
        />
        <label htmlFor={field.name} className="form-label" style={{ margin: 0 }}>{field.label}</label>
      </div>
    );
  }

  if (field.type === 'select') {
    // loadOptions verilmişse opsiyonlar async cache'ten (asyncOptions) gelir;
    // verilmemişse mevcut statik / (deps,form)=>[] yolu (getFieldOptions) korunur.
    const hasLoadOptions = typeof field.loadOptions === 'function';
    const options = hasLoadOptions
      ? (asyncOptions[field.name] || [])
      : getFieldOptions(field, dependencies, form);
    const isLoading = hasLoadOptions && !!optionsLoading[field.name];
    return (
      <div className="form-group">
        <label className="form-label">{field.label}</label>
        <select
          className="form-select"
          value={value === '' ? '' : String(value)}
          disabled={isDisabled || isLoading}
          onChange={(event) => setForm((prev) => ({ ...prev, [field.name]: event.target.value }))}
        >
          <option value="">{isLoading ? (t('common.loading') || '...') : (field.placeholder || t('common.select'))}</option>
          {options.map((option) => (
            <option key={option.value} value={option.value}>{option.label}</option>
          ))}
        </select>
      </div>
    );
  }

  return (
    <div className="form-group">
      <label className="form-label">{field.label}</label>
      <input
        className="form-input"
        type={field.type || 'text'}
        value={value}
        min={field.min}
        max={field.max}
        disabled={isDisabled}
        placeholder={field.placeholder}
        onChange={(event) => setForm((prev) => ({ ...prev, [field.name]: field.type === 'number' ? (event.target.value === '' ? '' : Number(event.target.value)) : event.target.value }))}
      />
    </div>
  );
}

export default function EntityCrudPage({
  title,
  subtitle,
  fetchItems,
  createItem,
  updateItem,
  deleteItem,
  columns,
  fields,
  emptyForm,
  dependenciesLoader,
  filterKeys = [],
  fromItem = defaultFromItem,
  toPayload = (value) => value,
  canEdit = true,
  canDelete = true,
  canCreate = true,
  extraActions = null,
  // Sweep #16: Tablodaki "İşlemler" sütununa edit/delete'den önce gelen ekstra butonlar.
  // (row, { refresh }) => ReactNode — refresh çağrısıyla parent listeyi yeniden yükler.
  extraRowActions = null,
  // Sayfa başlığının altında gösterilecek bilgi/uyarı şeridi (ReactNode).
  notice = null,
}) {
  const toast = useToast();
  const { t } = useLanguage();
  const [items, setItems] = useState([]);
  const [dependencies, setDependencies] = useState({});
  const [loading, setLoading] = useState(true);
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  // Double-submit guard: hızlı çift tıklama + StrictMode dev'de effect 2x çağırması
  // sonucu toast'ın iki kez tetiklenmesini engeller. Save işlemi bitene kadar buton disable.
  // useState async olduğu için (render'a kadar güncellenmiyor) eş zamanlı 2 click guard'tan
  // geçebilir; useRef sync flag olarak çift submit'i kesin engeller. useState sadece UI için.
  const [saving, setSaving] = useState(false);
  const [deleting, setDeleting] = useState(false);
  const savingRef = useRef(false);
  const deletingRef = useRef(false);
  const [modalOpen, setModalOpen] = useState(false);
  const [confirmOpen, setConfirmOpen] = useState(false);
  const [editItem, setEditItem] = useState(null);
  const [deleteTarget, setDeleteTarget] = useState(null);
  const [form, setForm] = useState(() => cloneBaseForm(emptyForm, {}));
  // field.loadOptions (async) ile beslenen select alanları için alan-bazlı async opsiyon altyapısı.
  // asyncOptions: { [field.name]: [{value:String,label}] } — yüklenmiş opsiyonlar (render kaynağı).
  // optionsLoading: { [field.name]: bool } — select'i disabled + "Yükleniyor..." göstermek için.
  // optionsCacheRef: alan-bazlı kalıcı cache; modal her açılışında yeniden fetch ETMEMEK için.
  const [asyncOptions, setAsyncOptions] = useState({});
  const [optionsLoading, setOptionsLoading] = useState({});
  const optionsCacheRef = useRef({});

  const load = async () => {
    try {
      setLoading(true);
      const [loadedItems, loadedDependencies] = await Promise.all([
        fetchItems(),
        dependenciesLoader ? dependenciesLoader() : Promise.resolve({}),
      ]);
      setItems(loadedItems);
      setDependencies(loadedDependencies);
    } catch (error) {
      toast.error(error.friendlyMessage || t('common.loadError'));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    load();
  }, []);

  // Modal açılınca field.loadOptions olan select alanlarını (alan-bazlı cache'le) yükle.
  useEffect(() => {
    if (!modalOpen) return undefined;
    let cancelled = false;

    fields.forEach((field) => {
      if (field.type !== 'select' || typeof field.loadOptions !== 'function') return;

      const cached = optionsCacheRef.current[field.name];
      if (cached) {
        // Cache zaten dolu: tekrar fetch etme, sadece state'te yoksa yerleştir.
        setAsyncOptions((prev) => (prev[field.name] ? prev : { ...prev, [field.name]: cached }));
        setOptionsLoading((prev) => (prev[field.name] ? { ...prev, [field.name]: false } : prev));
        return;
      }

      setOptionsLoading((prev) => ({ ...prev, [field.name]: true }));
      Promise.resolve()
        .then(() => field.loadOptions())
        .then((result) => {
          if (cancelled) return;
          const normalized = (result || []).map((option) => ({
            ...option,
            value: option.value == null ? '' : String(option.value),
            label: option.label,
          }));
          optionsCacheRef.current[field.name] = normalized;
          setAsyncOptions((prev) => ({ ...prev, [field.name]: normalized }));
          setOptionsLoading((prev) => ({ ...prev, [field.name]: false }));
        })
        .catch(() => {
          if (cancelled) return;
          setAsyncOptions((prev) => ({ ...prev, [field.name]: [] }));
          setOptionsLoading((prev) => ({ ...prev, [field.name]: false }));
        });
    });

    return () => {
      cancelled = true;
    };
  }, [modalOpen]);

  const PAGE_SIZE = 10;

  const filteredItems = useMemo(() => {
    if (!search) return items;
    const needle = search.toLowerCase();
    return items.filter((item) =>
      filterKeys.some((key) => String(item[key] ?? '').toLowerCase().includes(needle))
    );
  }, [items, search, filterKeys]);

  const pagedItems = useMemo(() => {
    const start = (page - 1) * PAGE_SIZE;
    return filteredItems.slice(start, start + PAGE_SIZE);
  }, [filteredItems, page]);

  const tableColumns = useMemo(() => [
    ...columns,
    ...(canEdit || canDelete || extraRowActions ? [{
      key: 'actions',
      label: t('common.actions'),
      render: (_, row) => (
        <div style={{ display: 'flex', gap: 4 }}>
          {/* Custom actions (Detay, vs.) edit/delete'den önce, böylece kullanıcı
              en sık kullanılan butonu solda görür. */}
          {extraRowActions ? extraRowActions(row, { refresh: load }) : null}
          {canEdit && (
            <button className="btn btn-ghost btn-sm" onClick={(event) => { event.stopPropagation(); setEditItem(row); setForm(fromItem(row)); setModalOpen(true); }}>
              <HiOutlinePencil />
            </button>
          )}
          {canDelete && (
            <button className="btn btn-ghost btn-sm" style={{ color: 'var(--error-500)' }} onClick={(event) => { event.stopPropagation(); setDeleteTarget(row); setConfirmOpen(true); }}>
              <HiOutlineTrash />
            </button>
          )}
        </div>
      ),
    }] : []),
  ], [columns, canEdit, canDelete, fromItem, extraRowActions]);

  const save = async () => {
    if (savingRef.current) return; // Sync guard — ilk satırda biter
    // Sweep #15 fix (Bug 3): Frontend-side required field validation. Önceden boş form
    // submit edilince backend 400 dönerdi ama UX kötü (toast geçici, kullanıcı hangi alanı
    // doldurmadığını anlayamayabilir). Şimdi `field.required: true` olan alanlar boşsa
    // toast atılır ve modal AÇIK kalır.
    const missing = fields.filter((f) => {
      if (!f.required) return false;
      const v = form[f.name];
      if (f.type === 'checkbox') return false; // checkbox'a required uygulanamaz
      return v === '' || v === null || v === undefined;
    });
    if (missing.length > 0) {
      const names = missing.map((f) => f.label).join(', ');
      toast.error(t('common.requiredFields', { fields: names }, `Zorunlu alanlar: ${names}`));
      return;
    }
    // Deklaratif field.minLength desteği — metin alanlarına "en az N karakter" kuralı.
    const tooShort = fields.filter((f) => {
      if (!f.minLength || f.type === 'checkbox' || f.type === 'select' || f.type === 'number') return false;
      const v = form[f.name];
      if ((v === '' || v == null) && !f.required) return false; // opsiyonel boş alan serbest
      return String(v ?? '').trim().length < f.minLength;
    });
    if (tooShort.length > 0) {
      const f = tooShort[0];
      toast.error(t('common.minLength', { field: f.label, n: f.minLength }, `${f.label} en az ${f.minLength} karakter olmalı.`));
      return;
    }
    // Deklaratif alan doğrulama: e-posta formatı + sayısal aralık + özel field.validate(value, form).
    // Tüm config-driven formlar tek noktadan doğrulanır. (Kalite denetimi: VAL-EMAIL, VAL-NUMRANGE-FRONT)
    for (const f of fields) {
      const v = form[f.name];
      if (v === '' || v === null || v === undefined) continue; // boş alan required kontrolünde ele alındı
      if ((f.type === 'email' || f.email) && !isValidEmail(v)) {
        toast.error(t('common.invalidEmail', { field: f.label }, `${f.label} geçerli bir e-posta adresi olmalı.`));
        return;
      }
      if (f.type === 'number' && (f.min != null || f.max != null) && !isInRange(v, f.min, f.max)) {
        toast.error(t('common.outOfRange', { field: f.label, min: f.min ?? '', max: f.max ?? '' }, `${f.label} ${f.min ?? ''}–${f.max ?? ''} aralığında olmalı.`));
        return;
      }
      if (typeof f.validate === 'function') {
        const err = f.validate(v, form);
        if (err) { toast.error(err); return; }
      }
    }
    savingRef.current = true;
    setSaving(true);
    try {
      const payload = await toPayload(form, dependencies, editItem);
      if (editItem) {
        await updateItem(editItem.id, payload);
        toast.success(t('common.updateSuccess'));
      } else {
        await createItem(payload);
        toast.success(t('common.createSuccess'));
      }
      setModalOpen(false);
      setForm(createFormState(emptyForm, fields, dependencies));
      setEditItem(null);
      await load();
    } catch (error) {
      toast.error(error.friendlyMessage || t('common.saveError'));
    } finally {
      savingRef.current = false;
      setSaving(false);
    }
  };

  const remove = async () => {
    if (deletingRef.current) return;
    deletingRef.current = true;
    setDeleting(true);
    try {
      await deleteItem(deleteTarget.id);
      toast.success(t('common.deleteSuccess'));
      setConfirmOpen(false);
      setDeleteTarget(null);
      await load();
    } catch (error) {
      toast.error(error.friendlyMessage || t('common.deleteError'));
    } finally {
      deletingRef.current = false;
      setDeleting(false);
    }
  };

  const openCreateModal = () => {
    setEditItem(null);
    setForm(createFormState(emptyForm, fields, dependencies));
    setModalOpen(true);
  };

  return (
    <div className="page-container animate-fade-in">
      <div className="page-header">
        <div>
          <h1 className="page-title">{title}</h1>
          <p className="page-subtitle">{subtitle}</p>
        </div>
        <div className="page-actions">
          {extraActions}
          {canCreate && (
            <button className="btn btn-primary" onClick={openCreateModal}>
              <HiOutlinePlus /> {t('common.new')}
            </button>
          )}
        </div>
      </div>

      {notice}

      <div className="toolbar">
        <div className="toolbar-search">
          <HiOutlineSearch className="search-icon" />
          <input placeholder={t('common.searchPlaceholder')} value={search} onChange={(event) => { setSearch(event.target.value); setPage(1); }} />
        </div>
      </div>

      <DataTable
        columns={tableColumns}
        data={pagedItems}
        loading={loading}
        totalCount={filteredItems.length}
        page={page}
        pageSize={PAGE_SIZE}
        onPageChange={(p) => setPage(p)}
      />

      <Modal
        isOpen={modalOpen}
        onClose={() => setModalOpen(false)}
        closeDisabled={saving}
        title={editItem ? t('entityCrud.editTitle', { title }) : t('entityCrud.newTitle', { title })}
        footer={(
          <>
            <button className="btn btn-secondary" onClick={() => setModalOpen(false)} disabled={saving}>{t('common.cancel')}</button>
            <button className="btn btn-primary" onClick={save} disabled={saving}>{saving ? t('common.saving') || t('common.save') : t('common.save')}</button>
          </>
        )}
      >
        <div style={{ display: 'grid', gap: 'var(--space-4)' }}>
          {fields.map((field) => (
            <div key={field.name}>
              {renderField(field, form, setForm, dependencies, t, asyncOptions, optionsLoading)}
            </div>
          ))}
        </div>
      </Modal>

      <ConfirmDialog
        isOpen={confirmOpen}
        onClose={() => setConfirmOpen(false)}
        onConfirm={remove}
        message={t('entityCrud.deleteSelected')}
      />
    </div>
  );
}
