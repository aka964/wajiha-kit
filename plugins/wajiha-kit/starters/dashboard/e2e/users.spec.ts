import { expect, loginAs, test } from './fixtures/app';

// Cold Vite dev server + four parallel projects: data can take longer than the 5s default.
const DATA_TIMEOUT = { timeout: 15_000 };

test.describe('users', () => {
  test.beforeEach(async ({ page, mockApi }) => {
    await mockApi.backend();
    await loginAs(page, mockApi);
  });

  test('adds a person and finds them in the list', async ({ page }) => {
    await page.goto('/users');
    await page
      .getByRole('button', { name: /^(Add user|إضافة مستخدم)$/ })
      .click(DATA_TIMEOUT);
    const dialog = page.getByRole('dialog');
    await dialog.getByLabel(/^(Name|الاسم)/).fill('Sample person');
    await dialog.getByLabel(/^(Username|اسم المستخدم)/).fill('sample.person');
    await dialog.getByLabel(/^(Password|كلمة المرور)/).fill('sample-pass-1');
    await dialog.getByRole('combobox', { name: /^(Role|الدور)/ }).click();
    await page.getByRole('option', { name: /^(Viewer|مطّلع)$/ }).click();
    await dialog.getByRole('button', { name: /^(Save|حفظ)$/ }).click();
    await expect(dialog).toBeHidden(DATA_TIMEOUT);

    await page.goto('/users?q=sample.person');
    await expect(
      page.getByRole('cell', { name: 'Sample person', exact: true }),
    ).toBeVisible(DATA_TIMEOUT);
  });
});
