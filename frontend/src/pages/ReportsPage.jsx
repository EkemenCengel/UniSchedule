import { useEffect, useState } from 'react';
import { BarChart, Bar, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis, LineChart, Line } from 'recharts';
import reportsApi from '../api/reportsApi';
import { useToast } from '../components/common/Toast';
import { useLanguage } from '../context/LanguageContext';

export default function ReportsPage() {
  const toast = useToast();
  const { t } = useLanguage();
  const [roomUsage, setRoomUsage] = useState([]);
  const [workload, setWorkload] = useState([]);
  const [density, setDensity] = useState([]);

  useEffect(() => {
    const load = async () => {
      try {
        const [roomUsageRes, workloadRes, densityRes] = await Promise.all([
          reportsApi.getRoomUsage(),
          reportsApi.getWorkload(),
          reportsApi.getDensity(),
        ]);
        setRoomUsage(roomUsageRes.data || []);
        setWorkload(workloadRes.data || []);
        setDensity(densityRes.data || []);
      } catch (error) {
        toast.error(error.friendlyMessage || t('pages.reports.loadError'));
      }
    };

    load();
  }, []);

  return (
    <div className="page-container animate-fade-in">
      <div className="page-header">
        <div>
          <h1 className="page-title">{t('pages.reports.title')}</h1>
          <p className="page-subtitle">{t('pages.reports.subtitle')}</p>
        </div>
      </div>

      <div style={{ display: 'grid', gap: 'var(--space-6)' }}>
        <div className="card">
          <h2 className="page-title" style={{ fontSize: 22 }}>{t('pages.reports.roomUsage')}</h2>
          <div style={{ width: '100%', height: 320 }}>
            <ResponsiveContainer>
              <BarChart data={roomUsage}>
                <CartesianGrid strokeDasharray="3 3" />
                <XAxis dataKey="roomCode" />
                <YAxis />
                <Tooltip />
                <Bar dataKey="usageRate" fill="var(--primary-500)" />
              </BarChart>
            </ResponsiveContainer>
          </div>
        </div>

        <div className="card">
          <h2 className="page-title" style={{ fontSize: 22 }}>{t('pages.reports.instructorWorkload')}</h2>
          <div style={{ width: '100%', height: 320 }}>
            <ResponsiveContainer>
              <BarChart data={workload}>
                <CartesianGrid strokeDasharray="3 3" />
                <XAxis dataKey="instructorName" />
                <YAxis />
                <Tooltip />
                <Bar dataKey="totalHours" fill="var(--success-500)" />
              </BarChart>
            </ResponsiveContainer>
          </div>
        </div>

        <div className="card">
          <h2 className="page-title" style={{ fontSize: 22 }}>{t('pages.reports.density')}</h2>
          <div style={{ width: '100%', height: 320 }}>
            <ResponsiveContainer>
              <LineChart data={density.map((item) => ({ ...item, label: `${item.day} ${item.timeRange}` }))}>
                <CartesianGrid strokeDasharray="3 3" />
                <XAxis dataKey="label" hide />
                <YAxis />
                <Tooltip />
                <Line dataKey="scheduledCount" stroke="var(--warning-500)" strokeWidth={3} />
              </LineChart>
            </ResponsiveContainer>
          </div>
        </div>
      </div>
    </div>
  );
}
