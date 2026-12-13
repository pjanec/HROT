// Render an animated (SMIL) SVG slide to numbered PNG frames, for ffmpeg.
//   node scripts/render-svg-animation.js <slide.svg> <frames-folder> [fps=30] [seconds=10]
//   ffmpeg -framerate 30 -i <frames-folder>/f%04d.png -c:v libx264 -pix_fmt yuv420p out.mp4
const { chromium } = require('playwright');
const fs = require('fs'), path = require('path');
(async () => {
  const [svg, out, fps = 30, secs = 10] = process.argv.slice(2);
  fs.mkdirSync(out, { recursive: true });
  const b = await chromium.launch();
  const p = await b.newPage({ viewport: { width: 1600, height: 900 }, deviceScaleFactor: 1 });
  await p.goto('file://' + path.resolve(svg));
  await p.evaluate(() => document.documentElement.pauseAnimations());
  const n = Number(fps) * Number(secs);
  for (let i = 0; i < n; i++) {
    await p.evaluate(t => document.documentElement.setCurrentTime(t), i / Number(fps));
    await p.screenshot({ path: `${out}/f${String(i).padStart(4, '0')}.png` });
  }
  await b.close();
})();
