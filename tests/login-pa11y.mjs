import puppeteer from 'puppeteer';
import pa11y from 'pa11y';

const baseUrl = 'http://localhost:5203';

async function loginAndScan(username, password, targetPath) {
    const browser = await puppeteer.launch({ headless: true });
    const page = await browser.newPage();

    try {
        // Step 1: Username page
        await page.goto(`${baseUrl}/Login/Username`, { waitUntil: 'networkidle2' });
        await page.type('input[name*="Username"], input[type="text"]', username);
        await Promise.all([
            page.waitForNavigation({ waitUntil: 'networkidle2' }),
            page.click('button[type="submit"], input[type="submit"]'),
        ]);
        console.log('URL after username submit:', page.url());
        console.log('Page text:', await page.evaluate(() => document.body.innerText.trim()))

        // Step 2: Password page
        await page.waitForSelector('#password');
        await page.type('#password', password);
        await Promise.all([
            page.waitForNavigation({ waitUntil: 'networkidle2' }),
            page.click('button[type="submit"]'),
        ]);

        // Navigate to the dashboard page and run Pa11y on the logged-in page
        await page.goto(`${baseUrl}${targetPath}`, { waitUntil: 'networkidle2' });
        const results = await pa11y(`${baseUrl}${targetPath}`, {
            browser,
            page,
            ignoreUrl: true,
        });

        console.log(`\n=== Results for ${targetPath} ===`);
        console.log(`Errors: ${results.issues.filter((i) => i.type === 'error').length}`);
        for (const issue of results.issues) {
            console.log(`[${issue.type}] ${issue.message} (${issue.selector})`);
        }
    } finally {
        await browser.close();
    }
}

await loginAndScan('hootjx@instantbox.live', 'passSH8889', '/Dashboard/StudentDash');
await loginAndScan('editheprc9@instantbox.live', 'njufi*!aw£', '/Dashboard/StaffDash');