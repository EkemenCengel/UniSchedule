import { useState } from 'react';
import { Outlet } from 'react-router-dom';
import Sidebar from '../components/layout/Sidebar';
import Topbar from '../components/layout/Topbar';
import './MainLayout.css';

export default function MainLayout() {
  const [sidebarCollapsed, setSidebarCollapsed] = useState(false);
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);

  const toggleSidebar = () => setSidebarCollapsed((prev) => !prev);
  const toggleMobileMenu = () => setMobileMenuOpen((prev) => !prev);

  return (
    <div className="layout">
      {/* Mobile overlay */}
      {mobileMenuOpen && (
        <div className="layout__overlay" onClick={toggleMobileMenu} />
      )}

      <Sidebar
        collapsed={sidebarCollapsed}
        mobileOpen={mobileMenuOpen}
        onToggle={toggleSidebar}
        onMobileClose={toggleMobileMenu}
      />

      <Topbar
        onMenuToggle={toggleMobileMenu}
        collapsed={sidebarCollapsed}
      />

      <main
        className="layout__content"
        style={{
          '--sidebar-offset': sidebarCollapsed ? 'var(--sidebar-collapsed)' : 'var(--sidebar-width)',
        }}
      >
        <Outlet />
      </main>
    </div>
  );
}
