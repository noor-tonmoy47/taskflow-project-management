import AxeBuilder from '@axe-core/playwright'
import { expect, test, type Page } from '@playwright/test'
import { createLink, createWorkspace, register } from './people'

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

  await page.getByRole('link', { name: 'Settings' }).click()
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
