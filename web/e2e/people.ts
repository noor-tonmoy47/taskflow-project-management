import { expect, type Page } from '@playwright/test'

export const password = 'correct horse battery'
export const newEmail = () => `${crypto.randomUUID()}@example.com`

/** Fills in the registration form that is on screen. */
export async function register(page: Page, name: string, email = newEmail()) {
  await expect(page.getByRole('heading', { name: 'Create your account' })).toBeVisible()
  await page.getByLabel('Name').fill(name)
  await page.getByLabel('Email').fill(email)
  await page.getByLabel('Password').fill(password)
  await page.getByRole('button', { name: 'Create account' }).click()
}

export async function createWorkspace(page: Page, name: string) {
  await page.getByLabel('Workspace name').fill(name)
  await page.getByRole('button', { name: 'Create workspace' }).click()
  await expect(page.getByRole('heading', { name })).toBeVisible()
}

/** Creates an invitation on the members page and returns its link. */
export async function createLink(page: Page, role: string) {
  await page.getByRole('link', { name: 'Members' }).click()
  await page.getByLabel('Role for the new person').selectOption(role)
  await page.getByRole('button', { name: 'Create link' }).click()
  return page.getByLabel('Invitation link').inputValue()
}
