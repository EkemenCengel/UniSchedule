import { useState } from 'react';
import { HiOutlineDownload, HiOutlineUpload, HiOutlineDocumentDownload } from 'react-icons/hi';
import importExportApi from '../api/importExportApi';
import { useToast } from '../components/common/Toast';
import { useLanguage } from '../context/LanguageContext';
import { downloadBlob } from '../utils/download';

export default function ImportExportPage() {
  const toast = useToast();
  const { t } = useLanguage();
  const [entity, setEntity] = useState('departments');
  const [format, setFormat] = useState('csv');
  const [file, setFile] = useState(null);
  const [preview, setPreview] = useState(null);
  const [importing, setImporting] = useState(false);

  const entities = [
    { value: 'departments', label: t('pages.data.departments.title') },
    { value: 'courses', label: t('pages.data.courses.title') },
    { value: 'rooms', label: t('pages.data.rooms.title') },
    { value: 'student-groups', label: t('pages.data.studentGroups.title') },
    { value: 'time-slots', label: t('pages.data.timeSlots.title') },
    { value: 'instructors', label: t('pages.data.instructors.title') },
    { value: 'offerings', label: t('pages.data.offerings.title') },
    { value: 'curricula', label: t('sidebar.curricula') },
    { value: 'programs', label: t('sidebar.programs') },
  ];

  const downloadTemplate = async () => {
    try {
      const res = await importExportApi.getTemplate(entity, format);
      downloadBlob(res.data, `${entity}-template.${format === 'excel' ? 'xlsx' : 'csv'}`);
    } catch (error) {
      toast.error(error.friendlyMessage || t('pages.importExport.templateError'));
    }
  };

  const validate = async () => {
    if (!file) {
      toast.warning(t('pages.importExport.selectFileFirst'));
      return;
    }

    try {
      const res = await importExportApi.validateImport(entity, file);
      setPreview(res.data);
      if (res.data.errorCount === 0) {
        toast.success(t('pages.importExport.validationPassed'));
      } else {
        toast.warning(t('pages.importExport.validationFinishedWithErrors'));
      }
    } catch (error) {
      toast.error(error.friendlyMessage || t('pages.importExport.validationFailed'));
    }
  };

  const confirmImport = async () => {
    if (!file) {
      toast.warning(t('pages.importExport.selectFileFirst'));
      return;
    }

    try {
      setImporting(true);
      const res = await importExportApi.confirmImport(entity, file);
      setPreview(res.data);
      if (res.data.errorCount === 0) {
        toast.success(t('pages.importExport.importCompleted'));
      } else {
        toast.warning(t('pages.importExport.importStopped'));
      }
    } catch (error) {
      toast.error(error.friendlyMessage || t('pages.importExport.importFailed'));
    } finally {
      setImporting(false);
    }
  };

  const exportEntity = async () => {
    try {
      const res = await importExportApi.exportEntity(entity, format);
      downloadBlob(res.data, `${entity}.${format === 'excel' ? 'xlsx' : 'csv'}`);
    } catch (error) {
      toast.error(error.friendlyMessage || t('pages.importExport.exportingFailed'));
    }
  };

  return (
    <div className="page-container animate-fade-in">
      <div className="page-header">
        <div>
          <h1 className="page-title">{t('pages.importExport.title')}</h1>
          <p className="page-subtitle">{t('pages.importExport.subtitle')}</p>
        </div>
        <div className="page-actions">
          <button className="btn btn-secondary" onClick={downloadTemplate}><HiOutlineDocumentDownload /> {t('common.template')}</button>
          <button className="btn btn-secondary" onClick={exportEntity}><HiOutlineDownload /> {t('common.export')}</button>
          <button className="btn btn-primary" onClick={confirmImport} disabled={importing || !file}><HiOutlineUpload /> {importing ? t('pages.importExport.importing') : t('common.import')}</button>
        </div>
      </div>

      <div className="card" style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(200px, 1fr))', gap: 'var(--space-4)', marginBottom: 'var(--space-6)' }}>
        <div className="form-group">
          <label className="form-label">{t('pages.importExport.entity')}</label>
          <select className="form-select" value={entity} onChange={(e) => setEntity(e.target.value)}>
            {entities.map((item) => <option key={item.value} value={item.value}>{item.label}</option>)}
          </select>
        </div>
        <div className="form-group">
          <label className="form-label">{t('pages.importExport.format')}</label>
          <select className="form-select" value={format} onChange={(e) => setFormat(e.target.value)}>
            <option value="csv">{t('common.csv')}</option>
            <option value="excel">{t('common.excel')}</option>
          </select>
        </div>
        <div className="form-group">
          <label className="form-label">{t('pages.importExport.file')}</label>
          <input className="form-input" type="file" accept=".csv,.xlsx" onChange={(e) => setFile(e.target.files?.[0] || null)} />
        </div>
      </div>

      <div className="card" style={{ marginBottom: 'var(--space-6)' }}>
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 'var(--space-4)' }}>
          <div>
            <h2 className="page-title" style={{ fontSize: 22 }}>{t('pages.importExport.validationPreview')}</h2>
            <p className="page-subtitle">{t('pages.importExport.validationSubtitle')}</p>
          </div>
          <button className="btn btn-primary" onClick={validate}>{t('common.validate')}</button>
        </div>

        {!preview ? (
          <div className="datatable-empty">{t('pages.importExport.uploadPrompt')}</div>
        ) : (
          <div style={{ display: 'grid', gap: 'var(--space-4)' }}>
            <div style={{ display: 'flex', gap: 'var(--space-6)' }}>
              <div><strong>{t('common.rows')}:</strong> {preview.rowCount}</div>
              <div><strong>{t('common.errors')}:</strong> {preview.errorCount}</div>
            </div>

            <div>
              <strong>{t('common.errors')}</strong>
              {(preview.errors || []).length === 0 ? <div className="datatable-empty">{t('pages.importExport.noValidationErrors')}</div> : (
                <ul>
                  {preview.errors.map((error, i) => <li key={i}>{error}</li>)}
                </ul>
              )}
            </div>

            <div>
              <strong>{t('common.preview')}</strong>
              {(preview.preview || []).length === 0 ? (
                <div className="datatable-empty">{t('pages.importExport.noPreviewRows')}</div>
              ) : (
                <div style={{ overflowX: 'auto', marginTop: 'var(--space-2)' }}>
                  <table className="datatable" style={{ width: '100%', borderCollapse: 'collapse', fontSize: 13 }}>
                    <thead>
                      <tr>
                        {Object.keys(preview.preview[0]).map((col) => (
                          <th key={col} style={{ padding: '6px 12px', textAlign: 'left', borderBottom: '2px solid var(--border)', background: 'var(--surface-muted)', whiteSpace: 'nowrap' }}>
                            {col}
                          </th>
                        ))}
                      </tr>
                    </thead>
                    <tbody>
                      {preview.preview.map((row, i) => (
                        <tr key={i} style={{ borderBottom: '1px solid var(--border)' }}>
                          {Object.values(row).map((val, j) => (
                            <td key={j} style={{ padding: '6px 12px', whiteSpace: 'nowrap' }}>
                              {val === '' || val === null || val === undefined ? <span style={{ color: 'var(--text-muted)', fontStyle: 'italic' }}>—</span> : String(val)}
                            </td>
                          ))}
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </div>
          </div>
        )}
      </div>
    </div>
  );
}
