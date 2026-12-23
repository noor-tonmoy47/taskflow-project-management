import { expect, test } from '@playwright/test'
import { newEmail, password, register } from './people'

test('a visitor registers, signs out and signs back in', async ({ page }) => {
  const email = newEmail()
  await page.goto('/')
  await page.getByRole('link', { name: 'Create an account' }).click()
  await register(page, 'Ada Lovelace', email)
  await expect(page.getByText('Ada Lovelace')).toBeVisible()

  await page.reload()
  await expect(page.getByText('Ada Lovelace')).toBeVisible()

  await page.getByRole('button', { name: 'Sign out' }).click()
  await expect(page.getByRole('heading', { name: 'Sign in' })).toBeVisible()

  await page.getByLabel('Email').fill(email)
  await page.getByLabel('Password').fill('not the password')
  await page.getByRole('button', { name: 'Sign in' }).click()
  await expect(page.getByRole('alert')).toContainText('incorrect')

  await page.getByLabel('Password').fill(password)
  await page.getByRole('button', { name: 'Sign in' }).click()
  await expect(page.getByText('Ada Lovelace')).toBeVisible()
})

test('a change still works after the session changes in another tab', async ({ context, page }) => {
  await page.goto('/sign-in')
  await page.getByLabel('Email').fill('nobody@example.com')
  await page.getByLabel('Password').fill('not the password')
  await page.getByRole('button', { name: 'Sign in' }).click()
  await expect(page.getByRole('alert')).toBeVisible()

  const email = newEmail()
  const otherTab = await context.newPage()
  await otherTab.goto('/register')
  await register(otherTab, 'Ada Lovelace', email)
  await expect(otherTab.getByText('Ada Lovelace')).toBeVisible()

  await page.getByLabel('Email').fill(email)
  await page.getByLabel('Password').fill(password)
  await page.getByRole('button', { name: 'Sign in' }).click()
  await expect(page.getByText('Ada Lovelace')).toBeVisible()
})
