import { useEffect, useMemo, useState } from 'react';
import { HiOutlineBookmark, HiOutlineTrash, HiOutlineCheck } from 'react-icons/hi';
import { useLanguage } from '../../context/LanguageContext';
import { useToast } from './Toast';
import './SelectionPresets.css';

/**
 * Named selection presets, persisted in localStorage and scoped per term.
 *
 * Lets a user save the current offering selection (e.g. "CENG 4. sınıf seçmeli")
 * and re-apply it on a later visit without re-picking — useful when a department
 * repeatedly solves the same section subset.
 *
 * Props:
 *   storageScope : string                  namespace, e.g. 'schedule' | 'exam'
 *   termId       : number | ''             current term; presets are keyed per term
 *   value        : number[]                currently selected offering ids
 *   onApply      : (ids: number[]) => void called when a preset is applied
 */
const KEY_PREFIX = 'unischedule:selection-presets:';

function readStore(scope) {
  try {
    const raw = localStorage.getItem(KEY_PREFIX + scope);
    const parsed = raw ? JSON.parse(raw) : {};
    return parsed && typeof parsed === 'object' ? parsed : {};
  } catch {
    return {};
  }
}

function writeStore(scope, data) {
  try {
    localStorage.setItem(KEY_PREFIX + scope, JSON.stringify(data));
  } catch {
    /* ignore quota / serialization errors */
  }
}

export default function SelectionPresets({ storageScope, termId, value, onApply }) {
  const { t } = useLanguage();
  const toast = useToast();
  const [store, setStore] = useState(() => readStore(storageScope));
  const [selectedName, setSelectedName] = useState('');
  const [newName, setNewName] = useState('');

  const termKey = termId === '' || termId == null ? '' : String(termId);

  // Reload from storage when the scope changes; reset the active preset on term change.
  useEffect(() => { setStore(readStore(storageScope)); }, [storageScope]);
  useEffect(() => { setSelectedName(''); }, [termKey]);

  const presets = useMemo(() => store[termKey] || {}, [store, termKey]);
  const presetNames = useMemo(
    () => Object.keys(presets).sort((a, b) => a.localeCompare(b)),
    [presets],
  );

  const selected = Array.isArray(value) ? value : [];

  if (!termKey) return null; // no term selected → nothing to scope presets to

  const persist = (nextTermPresets) => {
    const next = { ...store, [termKey]: nextTermPresets };
    setStore(next);
    writeStore(storageScope, next);
  };

  const handleSave = () => {
    const name = newName.trim();
    if (!name) {
      toast.error(t('presets.nameRequired'));
      return;
    }
    if (selected.length === 0) {
      toast.error(t('presets.saveEmpty'));
      return;
    }
    persist({ ...presets, [name]: [...selected] });
    setSelectedName(name);
    setNewName('');
    toast.success(t('presets.saved', { name }));
  };

  const handleApply = () => {
    if (!selectedName || !presets[selectedName]) return;
    onApply?.([...presets[selectedName]]);
    toast.success(t('presets.applied', { name: selectedName }));
  };

  const handleDelete = () => {
    if (!selectedName || !presets[selectedName]) return;
    const { [selectedName]: _removed, ...rest } = presets;
    persist(rest);
    const deleted = selectedName;
    setSelectedName('');
    toast.success(t('presets.deleted', { name: deleted }));
  };

  return (
    <div className="selection-presets">
      <span className="selection-presets-label">
        <HiOutlineBookmark /> {t('presets.title')}
      </span>
      <div className="selection-presets-row">
        <select
          className="form-select"
          value={selectedName}
          onChange={(e) => setSelectedName(e.target.value)}
          disabled={presetNames.length === 0}
        >
          <option value="">
            {presetNames.length === 0 ? t('presets.none') : t('presets.selectPlaceholder')}
          </option>
          {presetNames.map((name) => (
            <option key={name} value={name}>
              {name} ({(presets[name] || []).length})
            </option>
          ))}
        </select>
        <button type="button" className="btn btn-sm btn-secondary" onClick={handleApply} disabled={!selectedName}>
          <HiOutlineCheck /> {t('presets.apply')}
        </button>
        <button type="button" className="btn btn-sm btn-ghost" onClick={handleDelete} disabled={!selectedName}>
          <HiOutlineTrash /> {t('presets.delete')}
        </button>
      </div>
      <div className="selection-presets-row">
        <input
          type="text"
          className="form-input"
          placeholder={t('presets.savePlaceholder')}
          value={newName}
          maxLength={60}
          onChange={(e) => setNewName(e.target.value)}
          onKeyDown={(e) => { if (e.key === 'Enter') { e.preventDefault(); handleSave(); } }}
        />
        <button type="button" className="btn btn-sm btn-primary" onClick={handleSave}>
          <HiOutlineBookmark /> {t('presets.save')}
        </button>
      </div>
    </div>
  );
}
