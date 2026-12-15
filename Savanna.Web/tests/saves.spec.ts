import { expect, test } from '@playwright/test';

const password = 'Savanna-Test-123!';

test('registers, saves, lists metadata, reloads without warning, loads and deletes an owned save', async ({ page }) => {
  const email = `save-${crypto.randomUUID()}@example.com`;
  await page.goto('/');
  await page.getByRole('button', { name: 'Register instead' }).click();
  await page.getByLabel('Email', { exact: true }).fill(email);
  await page.getByLabel('Password', { exact: true }).fill(password);
  await page.getByRole('button', { name: 'Create account', exact: true }).click();
  await page.getByRole('button', { name: 'Create game', exact: true }).click();
  await page.getByRole('button', { name: 'Add Zebra', exact: true }).click();
  await page.getByRole('button', { name: 'Step +1', exact: true }).click();
  const animal = page.getByRole('button', { name: /^Zebra, row/ });
  await animal.click();
  const statistics = await page.getByRole('region', { name: 'Animal statistics' }).textContent();
  await page.getByLabel('Save name').fill('Browser test savanna');
  await page.getByRole('button', { name: 'Save game', exact: true }).click();
  await expect(page.getByText('Game saved.', { exact: true })).toBeVisible();
  const saves = page.getByRole('region', { name: 'Saved games' });
  await expect(saves).toContainText('Round 1 · 1 living animals');
  await expect(saves).toContainText('Zebra: 1');
  await expect(saves).toContainText('No unsaved changes.');
  let warned = false;
  page.on('dialog', async dialog => { warned = true; await dialog.accept(); });
  await page.reload();
  expect(warned).toBeFalsy();
  await page.getByLabel('Email', { exact: true }).fill(email);
  await page.getByLabel('Password', { exact: true }).fill(password);
  await page.getByRole('button', { name: 'Sign in', exact: true }).click();
  await expect(page.getByTestId('animal-count')).toHaveText('0');
  await saves.getByRole('button', { name: 'Load', exact: true }).click();
  await expect(page.getByTestId('round')).toHaveText('1');
  await expect(page.getByTestId('animal-count')).toHaveText('1');
  await page.getByRole('button', { name: /^Zebra, row/ }).click();
  await expect(page.getByRole('region', { name: 'Animal statistics' })).toHaveText(statistics!);
  await expect(saves).toContainText('No unsaved changes.');
  await page.getByRole('button', { name: 'Step +1', exact: true }).click();
  await expect(saves).toContainText('You have unsaved changes.');
  await saves.getByRole('button', { name: 'Load', exact: true }).click();
  await expect(page.getByTestId('round')).toHaveText('1');
  await saves.getByRole('button', { name: 'Delete', exact: true }).click();
  await expect(saves).toContainText('No saved games yet.');
});

test('failed saving keeps unsaved progress and sign-in errors stay visible', async ({ page, request }) => {
  const email = `failure-${crypto.randomUUID()}@example.com`;
  await request.post('/api/auth/register', { data: { email, password } });
  await page.goto('/');
  await page.getByLabel('Email', { exact: true }).fill(email);
  await page.getByLabel('Password', { exact: true }).fill('Wrong-123!');
  await page.getByRole('button', { name: 'Sign in', exact: true }).click();
  await expect(page.getByRole('alert')).toContainText('Email or password is incorrect');
  await page.getByLabel('Password', { exact: true }).fill(password);
  await page.getByRole('button', { name: 'Sign in', exact: true }).click();
  await page.getByRole('button', { name: 'Create game', exact: true }).click();
  await page.getByRole('button', { name: 'Add Antelope', exact: true }).click();
  await page.route('**/api/saves', async route => {
    if (route.request().method() === 'POST') await route.fulfill({ status: 503, json: { title: 'Unavailable' } });
    else await route.continue();
  });
  await page.getByRole('button', { name: 'Save game', exact: true }).click();
  await expect(page.getByRole('alert')).toBeVisible();
  await expect(page.getByRole('region', { name: 'Saved games' })).toContainText('You have unsaved changes.');
  await expect(page.getByTestId('animal-count')).toHaveText('1');
});
