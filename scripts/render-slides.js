// Render every SVG slide in a folder to PNG (1600x900 at 2x = 3200x1800) with the preinstalled Playwright Chromium.
//   node scripts/render-slides.js <svg-folder> <png-folder> [scale]
// e.g. node scripts/render-slides.js docs/presentation/diagrams out/diagrams
//      node scripts/render-slides.js docs/presentation/mgmt out/mgmt 1
// PNGs are NOT committed (no renders in git); the SVGs are the source.
const { chromium } = require('playwright');
const fs = require('fs'), path = require('path');
(async () => {
  const [dir, out, scale] = process.argv.slice(2);
  fs.mkdirSync(out, { recursive: true });
  const b = await chromium.launch();
  const p = await b.newPage({ viewport: { width: 1600, height: 900 }, deviceScaleFactor: Number(scale || 2) });
  for (const f of fs.readdirSync(dir).filter(f => f.endsWith('.svg')).sort()) {
    await p.goto('file://' + path.resolve(dir, f));
    await p.waitForTimeout(f.includes('animated') ? 4500 : 200);   // the animated slide: a representative moment
    await p.screenshot({ path: path.join(out, f.replace('.svg', '.png')) });
    console.log(path.join(out, f.replace('.svg', '.png')));
  }
  await b.close();
})();
