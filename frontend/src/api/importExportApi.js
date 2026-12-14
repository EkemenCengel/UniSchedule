import http from './http';
import ENDPOINTS from './endpoints';

const buildFormData = (file) => {
  const formData = new FormData();
  formData.append('file', file);
  return formData;
};

const importExportApi = {
  getTemplate: (entity, format = 'csv') =>
    http.get(ENDPOINTS.IMPORT_TEMPLATE(entity), { params: { format }, responseType: 'blob' }),
  validateImport: (entity, file) =>
    http.post(ENDPOINTS.IMPORT_VALIDATE(entity), buildFormData(file), {
      headers: { 'Content-Type': 'multipart/form-data' },
    }),
  confirmImport: (entity, file) =>
    http.post(ENDPOINTS.IMPORT_CONFIRM(entity), buildFormData(file), {
      headers: { 'Content-Type': 'multipart/form-data' },
    }),
  exportEntity: (entity, format = 'csv') =>
    http.get(ENDPOINTS.EXPORT(entity), { params: { format }, responseType: 'blob' }),
};

export default importExportApi;
