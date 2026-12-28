import { expect, type Browser, type Page } from '@playwright/test'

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

/** Creates a project on the projects page and waits for its board. */
export async function createProject(page: Page, name: string) {
  await page.getByLabel('Project name').fill(name)
  await page.getByRole('button', { name: 'Create project' }).click()
  await expect(page.getByRole('heading', { name })).toBeVisible()
}

export async function addTask(page: Page, column: string, title: string) {
  await page.getByLabel(`New task in ${column}`).fill(title)
  await page.getByRole('button', { name: `Add task to ${column}` }).click()
  await expect(page.getByRole('region', { name: column }).getByRole('link', { name: title })).toBeVisible()
}

/** Opens a task from its board. The board's filters share labels with the task form, so this waits for the form. */
export async function openTask(page: Page, title: string) {
  await page.getByRole('link', { name: title }).click()
  await expect(page.getByRole('heading', { name: title })).toBeVisible()
}

/** Registers someone new in their own browser and brings them into a workspace through a link. */
export async function join(browser: Browser, link: string, name: string) {
  const page = await (await browser.newContext()).newPage()
  await page.goto(link)
  await page.getByRole('link', { name: 'Create an account' }).click()
  await register(page, name)
  await page.getByRole('button', { name: 'Join workspace' }).click()
  await expect(page.getByRole('link', { name: 'Projects' })).toBeVisible()
  return page
}
