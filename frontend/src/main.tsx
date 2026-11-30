import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import App from './App';

// React uygulamasını index.html'deki <div id="root"> içine yerleştir
createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App />
  </StrictMode>,
);
