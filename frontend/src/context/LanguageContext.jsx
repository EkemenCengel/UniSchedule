import { createContext, useContext, useEffect, useMemo, useState } from 'react';
import { translations } from '../i18n/translations';

const STORAGE_KEY = 'language';
const DEFAULT_LANGUAGE = 'tr';

const DAY_NAME_INDEX = {
  sunday: 0,
  monday: 1,
  tuesday: 2,
  wednesday: 3,
  thursday: 4,
  friday: 5,
  saturday: 6,
  pazar: 0,
  pazartesi: 1,
  sali: 2,
  'salı': 2,
  carsamba: 3,
  'çarşamba': 3,
  persembe: 4,
  'perşembe': 4,
  cuma: 5,
  cumartesi: 6,
};

const LANGUAGE_OPTIONS = [
  { code: 'tr', labelKey: 'languages.tr' },
  { code: 'en', labelKey: 'languages.en' },
];

const LanguageContext = createContext(null);

function resolveKey(source, key) {
  return key.split('.').reduce((current, part) => current?.[part], source);
}

function interpolate(template, params) {
  return Object.entries(params).reduce(
    (value, [paramKey, paramValue]) => value.replace(new RegExp(`\\{${paramKey}\\}`, 'g'), String(paramValue)),
    template
  );
}

export function LanguageProvider({ children }) {
  const [language, setLanguage] = useState(() => {
    const stored = localStorage.getItem(STORAGE_KEY);
    return translations[stored] ? stored : DEFAULT_LANGUAGE;
  });

  useEffect(() => {
    localStorage.setItem(STORAGE_KEY, language);
    document.documentElement.lang = language;
  }, [language]);

  const value = useMemo(() => {
    const t = (key, params = {}, fallback = key) => {
      const template =
        resolveKey(translations[language], key) ??
        resolveKey(translations[DEFAULT_LANGUAGE], key) ??
        fallback;

      if (typeof template !== 'string') {
        return template ?? fallback;
      }

      return interpolate(template, params);
    };

    const translateRole = (role) => {
      if (!role) {
        return t('common.notAvailable');
      }

      return t(`roles.${role}`, {}, role);
    };

    const translateDayOfWeek = (day) => {
      if (day === null || day === undefined || day === '') {
        return '';
      }

      const normalized =
        typeof day === 'number'
          ? day
          : DAY_NAME_INDEX[String(day).toLowerCase()] ?? String(day);

      return t(`days.${normalized}`, {}, String(day));
    };

    const translateRoomType = (roomType) => {
      if (!roomType) {
        return '';
      }

      return t(`roomTypes.${roomType}`, {}, roomType);
    };

    return {
      language,
      setLanguage,
      languages: LANGUAGE_OPTIONS.map((item) => ({ code: item.code, label: t(item.labelKey) })),
      t,
      translateRole,
      translateDayOfWeek,
      translateRoomType,
    };
  }, [language]);

  return <LanguageContext.Provider value={value}>{children}</LanguageContext.Provider>;
}

export function useLanguage() {
  const context = useContext(LanguageContext);
  if (!context) {
    throw new Error('useLanguage must be used within LanguageProvider');
  }

  return context;
}

