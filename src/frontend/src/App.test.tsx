import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import App from '@/App';
import i18n from '@/i18n';
import { ThemeProvider } from '@/providers/ThemeProvider';

function renderApp() {
  const queryClient = new QueryClient({
    defaultOptions: {
      queries: { retry: false },
    },
  });

  return render(
    <QueryClientProvider client={queryClient}>
      <ThemeProvider>
        <App />
      </ThemeProvider>
    </QueryClientProvider>,
  );
}

describe('Signal Helpdesk Stage 0 App', () => {
  beforeEach(async () => {
    window.localStorage.clear();
    await i18n.changeLanguage('en');
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      new Response(
        JSON.stringify({
          service: 'Signal Helpdesk API',
          version: '0.1.0-stage0',
          environment: 'Test',
          architecturePattern: 'Clean Architecture + Custom CQRS (Zero-Mediator)',
          activeLocale: 'en',
          supportedLocales: ['en', 'es', 'pt', 'zh-CN'],
          timestampUtc: new Date().toISOString(),
        }),
        { status: 200, headers: { 'Content-Type': 'application/json' } },
      ),
    );
  });

  it('switches dynamically across English, Spanish, Portuguese, and Mandarin Chinese', async () => {
    const user = userEvent.setup();
    renderApp();

    expect(
      screen.getByRole('heading', {
        name: /Collaborative incident & support operations built for scale/i,
      }),
    ).toBeInTheDocument();

    const languageSelect = screen.getByRole('combobox');

    await user.selectOptions(languageSelect, 'es');
    expect(
      screen.getByRole('heading', {
        name: /Operaciones colaborativas de soporte e incidentes listas para escalar/i,
      }),
    ).toBeInTheDocument();
    expect(document.documentElement.lang).toBe('es');

    await user.selectOptions(languageSelect, 'pt');
    expect(
      screen.getByRole('heading', {
        name: /Operações colaborativas de suporte e incidentes prontas para escalar/i,
      }),
    ).toBeInTheDocument();
    expect(document.documentElement.lang).toBe('pt');

    await user.selectOptions(languageSelect, 'zh-CN');
    expect(
      screen.getByRole('heading', {
        name: /面向高扩展场景的实时工单与事件协作中心/i,
      }),
    ).toBeInTheDocument();
    expect(document.documentElement.lang).toBe('zh-CN');
  });

  it('toggles between dark and light theme modes', async () => {
    const user = userEvent.setup();
    renderApp();

    const initialIsDark = document.documentElement.classList.contains('dark');
    const toggleButton = screen.getByRole('button', { name: /Toggle color theme/i });

    await user.click(toggleButton);

    expect(document.documentElement.classList.contains('dark')).toBe(!initialIsDark);
  });
});
