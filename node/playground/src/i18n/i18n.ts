import i18n from 'i18next';
import { initReactI18next } from 'react-i18next';
import fr from './fr.json';

export const defaultNS = 'playground';
export const resources = { fr: { playground: fr } } as const;

void i18n.use(initReactI18next).init({
  lng: 'fr',
  defaultNS,
  resources,
  interpolation: { escapeValue: false },
});

export { i18n };
