import assert from 'node:assert/strict';
import { before, after, test } from 'node:test';
import { chromium } from 'playwright';

const baseUrl = process.env.QUOTEDESK_URL ?? 'http://127.0.0.1:5284/';
let browser;

before(async () => {
    browser = await chromium.launch({ executablePath: process.env.QUOTEDESK_BROWSER });
});
after(async () => { await browser?.close(); });

test('rejects ambiguous pasted amounts and saves after a valid correction', async () => {
    const page = await browser.newPage({ viewport: { width: 390, height: 844 }, isMobile: true, hasTouch: true });
    try {
        await page.goto(baseUrl);
        await page.locator('#Title').fill('آزمون خرید تجهیزات');
        await page.locator('#Quotes_0__Supplier').fill('فروشنده الف');
        await page.locator('#Quotes_1__Supplier').fill('فروشنده ب');
        await page.locator('#Quotes_1__Price').fill('20000');

        const price = page.locator('#Quotes_0__Price');
        const formError = page.locator('#Quotes_0__Price-error');
        const paste = text => price.evaluate((input, value) => {
            input.focus();
            input.select();
            const clipboardData = new DataTransfer();
            clipboardData.setData('text/plain', value);
            input.dispatchEvent(new ClipboardEvent('paste', { clipboardData, bubbles: true, cancelable: true }));
        }, text);

        const save = page.getByRole('button', { name: 'ذخیره و مقایسه' });
        await paste('1,23');
        assert.equal(await price.inputValue(), '۰');
        assert.equal(await price.getAttribute('aria-invalid'), 'true');
        assert.match(await formError.innerText(), /هر سه رقم/);
        await save.click();
        assert.equal(page.url(), baseUrl);
        assert.equal(await price.evaluate(input => input === document.activeElement), true);

        await paste('12,345');
        assert.equal(await price.inputValue(), '۱۲٬۳۴۵');
        assert.equal(await price.getAttribute('aria-invalid'), null);
        await Promise.all([page.waitForURL(/\/Comparisons\/Details\//), save.click()]);
        const result = page.locator('#comparison-rows tr').first();
        assert.match(await result.getAttribute('data-total'), /^12345(?:\.0+)?$/);
    } finally {
        await page.close();
    }
});
