import { useState } from 'react';
import { getSellerId } from './api/client';
import { DraftDetailPage } from './pages/DraftDetailPage';
import { DraftListPage } from './pages/DraftListPage';
import { LoginPage } from './pages/LoginPage';
import { UploadPage } from './pages/UploadPage';
import type { AppView } from './types';

export default function App() {
  const [view, setView] = useState<AppView>({ page: 'login' });

  function nav(v: AppView) {
    setView(v);
    window.scrollTo(0, 0);
  }

  // ── Router ─────────────────────────────────────────────────────────────────

  if (view.page === 'login') {
    return (
      <LoginPage
        onLogin={() => nav({ page: 'list' })}
      />
    );
  }

  if (view.page === 'upload') {
    return (
      <UploadPage
        onBack={() => nav({ page: 'list' })}
        onUploaded={() => nav({ page: 'list' })}
      />
    );
  }

  if (view.page === 'detail') {
    return (
      <Layout sellerId={getSellerId()} onLogout={() => nav({ page: 'login' })}>
        <DraftDetailPage
          draftId={view.draftId}
          onBack={() => nav({ page: 'list' })}
        />
      </Layout>
    );
  }

  // default: list
  return (
    <Layout sellerId={getSellerId()} onLogout={() => nav({ page: 'login' })}>
      <DraftListPage
        onSelect={id => nav({ page: 'detail', draftId: id })}
        onUpload={() => nav({ page: 'upload' })}
      />
    </Layout>
  );
}

// ── Shell-layout med topbar ─────────────────────────────────────────────────

function Layout({
  children,
  sellerId,
  onLogout,
}: {
  children: React.ReactNode;
  sellerId: string;
  onLogout: () => void;
}) {
  return (
    <div className="layout">
      <nav className="topbar">
        <span className="topbar-logo">🎯 FlowPilot</span>
        <div className="topbar-right">
          <span className="topbar-user">Inloggad som: <strong>{sellerId}</strong></span>
          <button className="btn btn-ghost btn-sm" onClick={onLogout}>Byt ID</button>
        </div>
      </nav>
      <main className="main-content">{children}</main>
    </div>
  );
}
