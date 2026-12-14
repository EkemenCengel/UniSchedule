import './Loading.css';

export default function Loading({ text = 'Yükleniyor...', fullPage = false }) {
  if (fullPage) {
    return (
      <div className="loading-fullpage">
        <div className="loading-spinner" />
        <span className="loading-text">{text}</span>
      </div>
    );
  }

  return (
    <div className="loading-inline">
      <div className="loading-spinner loading-spinner--sm" />
      <span className="loading-text">{text}</span>
    </div>
  );
}
