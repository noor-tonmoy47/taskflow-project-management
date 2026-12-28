import AxeBuilder from '@axe-core/playwright'
import { expect, test, type Page } from '@playwright/test'
import { addTask, createLink, createProject, createWorkspace, openTask, register } from './people'

async function expectNoViolations(page: Page) {
  const { violations } = await new AxeBuilder({ page })
    .withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'])
    .analyze()
  expect.soft(violations.map((v) => `${page.url()} ${v.id}: ${v.nodes.map((n) => n.target).join(', ')}`)).toEqual([])
}

test.use({ contextOptions: { reducedMotion: 'reduce' } })

test('pages meet WCAG 2.2 AA in an automated scan', async ({ browser, page }) => {
  await page.goto('/sign-in')
  await expect(page.getByRole('heading', { name: 'Sign in' })).toBeVisible()
  await expectNoViolations(page)

  await page.goto('/register')
  await page.getByRole('button', { name: 'Create account' }).click()
  await expect(page.getByLabel('Name')).toBeFocused()
  await expectNoViolations(page)

  await register(page, 'Ada Lovelace')
  await expect(page.getByRole('heading', { name: 'Create your first workspace' })).toBeVisible()
  await expectNoViolations(page)

  await createWorkspace(page, 'Apollo')
  await expectNoViolations(page)

  const link = await createLink(page, 'Member')
  await expect(page.getByRole('heading', { name: 'Unused links' })).toBeVisible()
  await expectNoViolations(page)

  await page.getByRole('link', { name: 'Projects' }).click()
  await createProject(page, 'Launch')
  await addTask(page, 'To do', 'Book the venue')
  await openTask(page, 'Book the venue')
  await page.getByLabel('Priority').selectOption('High')
  await page.getByLabel('Due date').fill('2027-01-15')
  await page.getByLabel('Labels').fill('events')
  await expectNoViolations(page)
  await page.getByRole('button', { name: 'Save task' }).click()
  await expect(page.getByText('High priority')).toBeVisible()
  await page.getByLabel('Label').selectOption('events')
  await expect(page.getByText('Showing 1 of 1 tasks')).toBeVisible()
  await expectNoViolations(page)

  await page.getByRole('link', { name: 'Project settings' }).click()
  await expect(page.getByRole('heading', { name: 'Columns' })).toBeVisible()
  await expectNoViolations(page)

  await page.getByRole('link', { name: 'Settings', exact: true }).click()
  await expect(page.getByRole('heading', { name: 'Delete this workspace' })).toBeVisible()
  await expectNoViolations(page)

  await page.getByRole('link', { name: 'TaskFlow, your workspaces' }).click()
  await expect(page.getByRole('heading', { name: 'Your workspaces' })).toBeVisible()
  await expectNoViolations(page)

  const guest = await (await browser.newContext({ reducedMotion: 'reduce' })).newPage()
  await guest.goto(link)
  await expect(guest.getByRole('heading', { name: 'Join Apollo' })).toBeVisible()
  await expectNoViolations(guest)
})
