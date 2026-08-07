const path = require('path');
const fs = require('fs');
const { chromium } = require('C:/Users/21429/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules/playwright');

(async () => {
  const outputDir = path.join(__dirname, 'png');
  fs.mkdirSync(outputDir, { recursive: true });

  const browser = await chromium.launch({
    headless: true,
    executablePath: 'C:/Program Files/Google/Chrome/Application/chrome.exe',
  });
  const page = await browser.newPage({ viewport: { width: 1920, height: 1080 }, deviceScaleFactor: 1 });
  await page.goto('http://127.0.0.1:4173/index.html', { waitUntil: 'load' });

  const frames = page.locator('.page');
  const count = await frames.count();
  if (count !== 8) throw new Error(`Expected 8 pages, found ${count}`);

  const names = [
    '01-overview',
    '02-design-challenge',
    '03-core-loop',
    '04-body-as-resource',
    '05-spatial-topology',
    '06-iteration',
    '07-player-journey',
    '08-contribution-reflection',
  ];

  for (let i = 0; i < count; i += 1) {
    await frames.nth(i).screenshot({ path: path.join(outputDir, `${names[i]}.png`) });
  }

  await browser.close();
  console.log(JSON.stringify({ outputDir, count }));
})().catch((error) => {
  console.error(error);
  process.exitCode = 1;
});
