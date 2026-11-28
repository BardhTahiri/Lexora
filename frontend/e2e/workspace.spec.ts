import { expect, test, type Page } from '@playwright/test'
import AxeBuilder from '@axe-core/playwright'

async function signIn(page: Page) {
  const password = process.env.DEMO_ADMIN_PASSWORD
  if (!password) throw new Error('Set DEMO_ADMIN_PASSWORD to the generated local demo password.')
  await page.goto('/')
  await page.getByLabel('Email address').fill('admin@lexora.example')
  await page.getByLabel('Password', { exact: true }).fill(password)
  await page.getByRole('button', { name: 'Sign in', exact: true }).click()
}
const sizes = [{ width: 375, height: 812 }, { width: 768, height: 1024 }, { width: 1440, height: 900 }]
for (const viewport of sizes) {
  test(`admin workspace at ${viewport.width}px`, async ({ page }, testInfo) => {
    await page.setViewportSize(viewport)
    await signIn(page)
    await expect(page.getByRole('heading', { name: 'Practice overview' })).toBeVisible()
    await page.reload()
    await expect(page.getByRole('heading', { name: 'Recent matters' })).toBeVisible()
    await page.evaluate(() => document.fonts.ready)
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth)).toBe(true)
    expect((await new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa', 'wcag21aa']).analyze()).violations).toEqual([])
    await page.screenshot({ path: testInfo.outputPath('overview.png'), fullPage: true })
    await page.getByRole('link', { name: 'Recent matters' }).click()
    const matter = page.getByRole('button', { name: 'Harborline lease renewal', exact: true })
    await matter.click()
    await expect(page.getByRole('dialog')).toContainText('Harborline Studio')
    await page.keyboard.press('Escape')
    await expect(matter).toBeFocused()
    await page.getByRole('button', { name: 'Sign out' }).click()
    await expect(page.getByRole('heading', { name: 'Welcome back.' })).toBeVisible()
    await page.reload()
    await expect(page.getByLabel('Email address')).toBeVisible()
  })
}
test('dashboard offers retry, handles empty lists and ends expired sessions', async ({ page }) => {
  await page.route('**/api/dashboard', route => route.fulfill({ status: 503 }))
  await signIn(page)
  await expect(page.getByRole('alert')).toContainText('couldn’t load')
  await page.route('**/api/dashboard', route => route.fulfill({ json: {
    asOf: '2030-06-17', openMatters: 0, clients: 0, dueInSevenDays: 0, recentMatters: [], upcomingDeadlines: [],
  } }))
  await page.getByRole('button', { name: 'Try again' }).click()
  await expect(page.getByText('Your matter register is empty.')).toBeVisible()
  await expect(page.getByText('No upcoming matter deadlines.')).toBeVisible()
  await page.route('**/api/dashboard', route => route.fulfill({ status: 401 }))
  await page.reload()
  await expect(page.getByLabel('Email address')).toBeVisible()
})
test('sign-in is accessible and a rejected login can be corrected', async ({ page }, testInfo) => {
  await page.goto('/')
  await expect(page.getByLabel('Email address')).toBeVisible()
  await page.evaluate(() => document.fonts.ready)
  expect((await new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa', 'wcag21aa']).analyze()).violations).toEqual([])
  await page.screenshot({ path: testInfo.outputPath('signin.png') })
  await page.getByLabel('Email address').fill('nobody@example.test')
  await page.getByLabel('Password', { exact: true }).fill('invalid')
  await page.getByRole('button', { name: 'Show password' }).click()
  await expect(page.getByLabel('Password', { exact: true })).toHaveAttribute('type', 'text')
  await page.getByRole('button', { name: 'Sign in', exact: true }).click()
  await expect(page.getByRole('alert')).toContainText('Sign-in failed')
  await signIn(page)
  await expect(page.getByRole('heading', { name: 'Practice overview' })).toBeVisible()
})
