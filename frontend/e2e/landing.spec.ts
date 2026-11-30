import { test, expect } from '@playwright/test'
import AxeBuilder from '@axe-core/playwright'

for (const width of [320, 390, 768, 1024, 1440]) {
  test(`landing navigation and layout at ${width}px`, async ({ page }) => {
    await page.setViewportSize({ width, height: 900 })
    await page.goto('/')
    await expect(page.getByRole('heading', { level: 1 })).toHaveText(/Matter software/)
    await page.getByRole('button', { name: /Document history/ }).click()
    await expect(page.getByRole('heading', { level: 3, name: 'Document history' })).toBeVisible()
    expect(await page.evaluate(() => document.documentElement.scrollWidth <= innerWidth)).toBe(true)
    expect(await page.evaluate(() => [...document.querySelectorAll('body *')].filter(el => {
      const rect = el.getBoundingClientRect()
      return rect.width > 0 && (rect.right > innerWidth + 1 || rect.left < -1)
    }).map(el => ({ element: el.tagName, className: el.getAttribute('class') })))).toEqual([])
    expect((await new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa', 'wcag21aa']).analyze()).violations).toEqual([])
    await page.goto('/#platform')
    await page.reload()
    await expect(page.getByRole('heading', { level: 1 })).toHaveText(/Matter software/)
    if (width < 700) {
      await page.getByRole('button', { name: 'Open menu' }).click()
      await expect(page.getByRole('button', { name: 'Close menu' })).toHaveAttribute('aria-expanded', 'true')
      await page.getByRole('navigation', { name: 'Product navigation' }).getByRole('link', { name: 'Signatures' }).click()
      await expect(page.getByRole('button', { name: 'Open menu' })).toHaveAttribute('aria-expanded', 'false')
    }
    await page.getByRole('link', { name: 'Open workspace' }).last().click()
    await expect(page).toHaveURL(/\/workspace$/)
    await expect(page.getByLabel('Email address')).toBeVisible()
  })
}
