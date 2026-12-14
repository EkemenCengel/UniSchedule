import { useEffect, useRef } from 'react';
import { HiOutlineX } from 'react-icons/hi';
import './Modal.css';

export default function Modal({
  isOpen,
  onClose,
  title,
  children,
  footer,
  size = 'md', // sm, md, lg, xl
  // FE-UX-01: true iken ESC / overlay tıklama / X butonu kapatmayı engeller
  // (ör. kaydetme sürerken). Geriye uyumlu: default false.
  closeDisabled = false,
}) {
  const overlayRef = useRef(null);

  useEffect(() => {
    if (isOpen) {
      document.body.style.overflow = 'hidden';
    } else {
      document.body.style.overflow = '';
    }
    return () => {
      document.body.style.overflow = '';
    };
  }, [isOpen]);

  useEffect(() => {
    const handleEsc = (e) => {
      if (closeDisabled) return;
      if (e.key === 'Escape') onClose?.();
    };
    if (isOpen) window.addEventListener('keydown', handleEsc);
    return () => window.removeEventListener('keydown', handleEsc);
  }, [isOpen, onClose, closeDisabled]);

  if (!isOpen) return null;

  const handleOverlayClick = (e) => {
    if (closeDisabled) return;
    if (e.target === overlayRef.current) onClose?.();
  };

  return (
    <div className="modal-overlay" ref={overlayRef} onClick={handleOverlayClick}>
      <div className={`modal modal--${size}`}>
        {/* Header */}
        <div className="modal__header">
          <h3 className="modal__title">{title}</h3>
          <button
            className="modal__close"
            onClick={() => { if (closeDisabled) return; onClose?.(); }}
            disabled={closeDisabled}
          >
            <HiOutlineX />
          </button>
        </div>

        {/* Body */}
        <div className="modal__body">{children}</div>

        {/* Footer */}
        {footer && <div className="modal__footer">{footer}</div>}
      </div>
    </div>
  );
}
