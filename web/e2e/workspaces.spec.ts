import { expect, test } from '@playwright/test'
import { createLink, createWorkspace, register } from './people'

test('an owner invites a viewer, who joins and is later removed', async ({ browser, page: owner }) => {
  await owner.goto('/register')
  await register(owner, 'Olive Owner')
  await createWorkspace(owner, 'Apollo')
  const link = await createLink(owner, 'Viewer')

  const guest = await (await browser.newContext()).newPage()
  await guest.goto(link)
  await expect(guest.getByRole('heading', { name: 'Join Apollo' })).toBeVisible()
  await guest.getByRole('link', { name: 'Create an account' }).click()
  await register(guest, 'Vera Viewer')
  await guest.getByRole('button', { name: 'Join workspace' }).click()

  await expect(guest.getByRole('heading', { name: 'Apollo' })).toBeVisible()
  await expect(guest.getByRole('link', { name: 'Settings' })).toBeHidden()
  await guest.getByRole('link', { name: 'Members' }).click()
  await expect(guest.getByRole('listitem').filter({ hasText: 'Olive Owner' })).toBeVisible()
  await expect(guest.getByRole('button', { name: 'Create link' })).toBeHidden()

  await owner.reload()
  const vera = owner.getByRole('listitem').filter({ hasText: 'Vera Viewer' })
  await vera.getByRole('combobox').selectOption('Admin')
  await expect(vera.getByRole('combobox')).toHaveValue('Admin')
  await guest.reload()
  await expect(guest.getByRole('button', { name: 'Create link' })).toBeVisible()

  await vera.getByRole('button', { name: 'Remove Vera Viewer' }).click()
  await vera.getByRole('button', { name: 'Yes, remove' }).click()
  await expect(vera).toBeHidden()
  await guest.reload()
  await expect(guest.getByRole('heading', { name: 'This workspace isn’t available' })).toBeVisible()
  await guest.goto(link)
  await expect(guest.getByText('This invitation is no longer valid.')).toBeVisible()
})

test('an owner renames and then deletes a workspace', async ({ page }) => {
  await page.goto('/register')
  await register(page, 'Olive Owner')
  await createWorkspace(page, 'Apollo')

  await page.getByRole('link', { name: 'Settings' }).click()
  await page.getByLabel('Workspace name').fill('Gemini')
  await page.getByRole('button', { name: 'Save name' }).click()
  await expect(page.getByRole('heading', { name: 'Gemini' })).toBeVisible()

  await page.getByLabel('Type Gemini to confirm').fill('Gemini')
  await page.getByRole('button', { name: 'Delete workspace' }).click()
  await expect(page.getByRole('heading', { name: 'Create your first workspace' })).toBeVisible()
})
