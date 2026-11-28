import { chromium } from 'playwright';
import { writeFileSync, mkdirSync } from 'fs';
import { resolve } from 'path';

const sizes = [16, 32, 48, 72, 96, 128, 144, 152, 180, 192, 256, 384, 512];
const outDir = resolve(import.meta.dirname, '../public/icons');
mkdirSync(outDir, { recursive: true });

const browser = await chromium.launch();
const page = await browser.newPage();

const svgContent = `
<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 32 32" fill="none">
  <style>
    .bg { fill: #171717; }
    .ring { stroke: #7c3aed; }
    .play { stroke: #e4e4e7; }
    .arc { stroke: #a855f7; }
    @media (prefers-color-scheme: light) {
      .bg { fill: #ffffff; }
      .play { stroke: #18181b; }
    }
  </style>
  <rect class="bg" width="32" height="32" rx="8"/>
  <circle class="ring" cx="16" cy="16" r="10" stroke-width="1.5" stroke-opacity="0.4"/>
  <path class="play" d="M13 10.5 22 16l-9 5.5z" stroke-width="2" stroke-linejoin="round" stroke-linecap="round"/>
  <path class="arc" d="M16 4a12 12 0 0 1 12 12" stroke-width="2" stroke-linecap="round"/>
  <path class="arc" d="M16 28A12 12 0 0 1 4 16" stroke-width="2" stroke-linecap="round" stroke-opacity="0.5"/>
</svg>`;

const htmlTemplate = (size, isDark = true) => `
<!DOCTYPE html>
<html>
<head>
  <meta charset="utf-8">
  <style>
    body { margin: 0; display: flex; justify-content: center; align-items: center; width: ${size}px; height: ${size}px; background: transparent; }
    svg { width: ${size}px; height: ${size}px; }
    ${isDark ? '@media (prefers-color-scheme: light) { body { background: transparent; } }' : ''}
  </style>
</head>
<body>
  ${svgContent}
</body>
</html>`;

for (const size of sizes) {
  // Dark
  await page.setContent(htmlTemplate(size, true));
  await page.setViewportSize({ width: size, height: size });
  await page.screenshot({ path: `${outDir}/icon-${size}.png`, omitBackground: true });
  
  // Light
  await page.setContent(htmlTemplate(size, false));
  await page.screenshot({ path: `${outDir}/icon-${size}-light.png`, omitBackground: true });
  console.log(`✓ ${size}x${size}`);
}

await browser.close();
console.log('Done. PNGs in public/icons/');