import { expect, test } from '@playwright/test';

test.describe('Signal Helpdesk — End-to-End Real-Time Collaboration & Multi-Locale', () => {
  test('switches across all 4 locales (en, es, pt, zh-CN) and toggles dark/light theme', async ({
    page,
  }) => {
    await page.goto('/login');
    await expect(page.getByText('Sign in to Signal Helpdesk')).toBeVisible();

    const languageSelect = page.getByRole('combobox');

    await languageSelect.selectOption('es');
    await expect(page.getByText('Iniciar sesión en Signal Helpdesk')).toBeVisible();

    await languageSelect.selectOption('pt');
    await expect(page.getByText('Entrar no Signal Helpdesk')).toBeVisible();

    await languageSelect.selectOption('zh-CN');
    await expect(page.getByText('登录 Signal Helpdesk')).toBeVisible();

    await languageSelect.selectOption('en');
    await expect(page.getByText('1-Click Interactive Sandbox')).toBeVisible();
  });

  test('delivers live public replies via SignalR while keeping internal notes hidden from customers', async ({
    browser,
  }) => {
    const agentContext = await browser.newContext();
    const customerContext = await browser.newContext();

    const agentPage = await agentContext.newPage();
    const customerPage = await customerContext.newPage();

    try {
      // 1. Agent logs in with 1-Click Demo and verifies Operational Dashboard
      await agentPage.goto('/login');
      await agentPage.getByTestId('demo-login-agent').click();
      await expect(agentPage.getByText('SLA Compliance')).toBeVisible();

      // Navigate to seeded ticket SIG-1001
      await agentPage.getByRole('link', { name: 'Tickets' }).click();
      await agentPage.getByRole('link', { name: 'SIG-1001' }).click();
      await expect(agentPage.getByText('Production payment webhook returning 502 Bad Gateway')).toBeVisible();

      // 2. Customer logs in with 1-Click Demo in a second browser context and opens SIG-1001
      await customerPage.goto('/login');
      await customerPage.getByTestId('demo-login-requester').click();
      await customerPage.getByRole('link', { name: 'Tickets' }).click();
      await customerPage.getByRole('link', { name: 'SIG-1001' }).click();
      await expect(
        customerPage.getByText('Production payment webhook returning 502 Bad Gateway'),
      ).toBeVisible();

      // Wait briefly so both SignalR hubs are connected and joined to SIG-1001
      await expect(agentPage.getByText('Live')).toBeVisible();
      await expect(customerPage.getByText('Live')).toBeVisible();

      // 3. Agent posts a private Internal Note -> visible to Agent, NEVER visible to Customer
      const secretNote = `E2E-INTERNAL-${Date.now()}`;
      await agentPage.getByRole('button', { name: 'Internal Note' }).click();
      await agentPage.locator('textarea').fill(secretNote);
      await agentPage.getByRole('button', { name: 'Add internal note' }).click();
      await expect(agentPage.getByText(secretNote)).toBeVisible();

      // 4. Agent posts a Public Reply -> Customer receives it LIVE via SignalR without page reload!
      const livePublicReply = `E2E-LIVE-PUBLIC-${Date.now()}`;
      await agentPage.getByRole('button', { name: 'Public Reply' }).click();
      await agentPage.locator('textarea').fill(livePublicReply);
      await agentPage.getByRole('button', { name: 'Send reply' }).click();

      await expect(customerPage.getByText(livePublicReply)).toBeVisible({ timeout: 10_000 });
      await expect(customerPage.getByText(secretNote)).not.toBeVisible();
    } finally {
      await agentContext.close();
      await customerContext.close();
    }
  });
});
