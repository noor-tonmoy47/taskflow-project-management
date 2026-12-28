import { expect, test, type Locator, type Page } from '@playwright/test'
import { addTask, createLink, createProject, createWorkspace, join, openTask, register } from './people'

const column = (page: Page, name: string) => page.getByRole('region', { name })
const card = (page: Page, title: string) => page.getByRole('listitem').filter({ hasText: title })
const expectTasks = (page: Page, name: string, titles: string[]) =>
  expect(column(page, name).getByRole('listitem').getByRole('link')).toHaveText(titles)

const above = 0.1
const below = 0.9

/** Drags a card with the mouse onto something else. `height` is how far down to drop it, from 0 to 1. */
async function drag(page: Page, title: string, target: Locator, height = 0.5) {
  const from = await card(page, title).boundingBox()
  const to = await target.boundingBox()
  if (!from || !to) throw new Error('Nothing to drag, or nowhere to drop it')
  await page.mouse.move(from.x + from.width / 2, from.y + from.height / 2)
  await page.mouse.down()
  await page.mouse.move(to.x + to.width / 2, to.y + to.height * height, { steps: 10 })
  await page.mouse.up()
}

async function createBoard(page: Page, ...titles: string[]) {
  await page.goto('/register')
  await register(page, 'Olive Owner')
  await createWorkspace(page, 'Apollo')
  await createProject(page, 'Launch')
  for (const title of titles) await addTask(page, 'To do', title)
}

test('tasks are dragged into order, and the order survives a reload', async ({ page }) => {
  await createBoard(page, 'Book the venue', 'Send invites', 'Order food')
  const answers: number[] = []
  page.on('response', (response) => {
    if (response.url().endsWith('/position')) answers.push(response.status())
  })

  await drag(page, 'Order food', card(page, 'Book the venue'), above)
  await expectTasks(page, 'To do', ['Order food', 'Book the venue', 'Send invites'])
  await drag(page, 'Order food', column(page, 'Done'))
  await expectTasks(page, 'Done', ['Order food'])
  await drag(page, 'Send invites', card(page, 'Order food'), below)
  await expectTasks(page, 'Done', ['Order food', 'Send invites'])
  // On a slow connection, the same task moves again before its first move is saved.
  await page.route('**/position', async (route) => {
    await new Promise((resolve) => setTimeout(resolve, 600))
    await route.continue()
  })
  await drag(page, 'Send invites', card(page, 'Order food'), above)
  await drag(page, 'Send invites', column(page, 'In progress'))
  await expectTasks(page, 'In progress', ['Send invites'])
  await expect.poll(() => answers).toEqual([200, 200, 200, 200, 200])

  await page.reload()
  await expectTasks(page, 'To do', ['Book the venue'])
  await expectTasks(page, 'In progress', ['Send invites'])
  await expectTasks(page, 'Done', ['Order food'])
})

test('a task is moved with the keyboard alone', async ({ page }) => {
  await createBoard(page, 'Book the venue', 'Send invites')

  await page.getByRole('link', { name: 'Send invites' }).press('Enter')
  await expect(page.getByRole('heading', { name: 'Send invites' })).toBeVisible()
  await page.getByLabel('Place').press('Home')
  await page.keyboard.press('Tab')
  await page.keyboard.press('Enter')
  await expect(page.getByText('Moved to To do.')).toBeVisible()
  await page.getByRole('link', { name: 'Board' }).press('Enter')
  await expectTasks(page, 'To do', ['Send invites', 'Book the venue'])
})

test('a card goes back when its move fails, and says why', async ({ browser, page: owner }) => {
  await owner.goto('/register')
  await register(owner, 'Olive Owner')
  await createWorkspace(owner, 'Apollo')
  const member = await join(browser, await createLink(owner, 'Member'), 'Mary Member')
  await owner.getByRole('link', { name: 'Projects' }).click()
  await createProject(owner, 'Launch')
  await addTask(owner, 'To do', 'Book the venue')
  await member.reload()
  await member.getByRole('link', { name: 'Launch' }).click()
  await expectTasks(member, 'To do', ['Book the venue'])

  await drag(owner, 'Book the venue', column(owner, 'Done'))
  await expectTasks(owner, 'Done', ['Book the venue'])
  await drag(member, 'Book the venue', column(member, 'In progress'))
  await expect(member.getByRole('alert')).toContainText('Someone else changed the board.')
  await expectTasks(member, 'Done', ['Book the venue'])

  await owner.context().setOffline(true)
  await drag(owner, 'Book the venue', column(owner, 'To do'))
  await expect(owner.getByRole('alert')).toContainText('TaskFlow could not be reached.')
  await expectTasks(owner, 'Done', ['Book the venue'])
})

test('a filter stays while a task is opened, and dropping a card where it was opens nothing', async ({ page }) => {
  await createBoard(page, 'Book the venue', 'Send invites', 'Book the band')

  await page.getByLabel('Title contains').fill('book')
  await expectTasks(page, 'To do', ['Book the venue', 'Book the band'])
  await drag(page, 'Book the band', card(page, 'Book the band'), below)
  await expect(page).toHaveURL(/\/projects\/[^/]+\?title=book$/)
  await openTask(page, 'Book the band')
  await page.getByRole('button', { name: 'Save task' }).click()
  await expectTasks(page, 'To do', ['Book the venue', 'Book the band'])
  await page.reload()
  await expectTasks(page, 'To do', ['Book the venue', 'Book the band'])
  await page.getByRole('button', { name: 'Clear filters' }).click()
  await expectTasks(page, 'To do', ['Book the venue', 'Send invites', 'Book the band'])
})
