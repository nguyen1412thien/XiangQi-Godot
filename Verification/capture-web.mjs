import { createRequire } from 'node:module';
import { mkdir, writeFile } from 'node:fs/promises';
import { join, resolve } from 'node:path';

const require = createRequire(resolve(process.env.PLAYWRIGHT_ROOT ?? '.', 'package.json'));
const { chromium } = require('playwright-core');
const output = resolve(process.argv[2] ?? 'web-baseline');
const origin = process.env.WEB_ORIGIN ?? 'http://127.0.0.1:18765';
const browser = await chromium.launch({
  executablePath: process.env.CHROME_PATH ??
    '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome',
});
const viewports = [
  [1280, 720], [1440, 900], [390, 844, true], [844, 390, true],
  [720, 844, true], [721, 844, true], [900, 720], [901, 720],
  [1024, 720], [1025, 720], [844, 500, true], [844, 501, true],
];
const cdp = await browser.newBrowserCDPSession();
const { gpu } = await cdp.send('SystemInfo.getInfo');
await cdp.detach();
const report = { browser: browser.version(), os: process.platform, architecture: process.arch,
  gpu, origin, seed: 1009, fixedDate: '2026-12-03T10:00:00Z', captures: [] };

try {
  await mkdir(output, { recursive: true });
  const matrix = process.env.CAPTURE_MATRIX === '1';
  const interactions = process.env.CAPTURE_INTERACTIONS === '1';
  const timeline = process.env.CAPTURE_TIMELINE === '1';
  for (const [width, height, touch = false] of matrix || timeline ? [viewports[0]] : interactions ? viewports.slice(0, 4) : viewports) {
    const context = await browser.newContext({
      viewport: { width, height }, hasTouch: touch, isMobile: touch,
      deviceScaleFactor: 1, locale: 'vi-VN', timezoneId: 'Asia/Ho_Chi_Minh',
    });
    const page = await context.newPage();
    await page.clock.setFixedTime(new Date('2026-12-03T10:00:00Z'));
    await page.addInitScript(() => {
      let seed = 1009;
      Math.random = () => ((seed = (Math.imul(1664525, seed) + 1013904223) >>> 0) / 4294967296);
    });
    await page.route('https://xiangqi-server-uwks.onrender.com/**', async route => {
      if (new URL(route.request().url()).pathname.endsWith('/events')) {
        await route.abort();
        return;
      }
      const response = await route.fetch({ url: new URL(new URL(route.request().url()).pathname, origin).href });
      await route.fulfill({ response });
    });
    let matrixSide = 'r';
    if (matrix) {
      await page.route('**/api/state', route => route.fulfill({ json: {
        playerSide: matrixSide,
        moves: [{ from: [7, 7], to: [7, 4] }, { from: [0, 7], to: [2, 6] }],
      } }));
    }
    if (timeline) {
      await page.addInitScript(() => {
        const animate = Element.prototype.animate;
        window.referenceSlides = [];
        Element.prototype.animate = function (frames, options) {
          const animation = animate.call(this, frames, options);
          if (this.classList.contains('piece') && [420, 580].includes(options?.duration)) {
            animation.pause();
            animation.currentTime = 0;
            window.referenceSlides.push(animation);
          }
          return animation;
        };
      });
    }
    await page.goto(origin, { waitUntil: 'load' });
    await page.evaluate(() => document.fonts.ready);
    const capture = async state => {
      const name = `${width}x${height}-${state}`;
      const details = await page.evaluate(() => ({
        viewport: [innerWidth, innerHeight], dpr: devicePixelRatio,
        coarsePointer: matchMedia('(pointer: coarse)').matches,
        theme: document.body.dataset.theme,
        slide: window.referenceSlides?.slice(-1).map(animation => ({
          time: animation.currentTime, keyframes: animation.effect.getKeyframes(),
          timing: animation.effect.getTiming(),
          rect: animation.effect.target.getBoundingClientRect().toJSON(),
        }))[0],
        fonts: Array.from(document.fonts, f => [f.family, f.weight, f.status]),
        controls: [...document.querySelectorAll('button, select, input')].map(el => ({
          id: el.id, text: el.textContent.trim(), value: el.value, title: el.title,
          ariaLabel: el.getAttribute('aria-label'), disabled: el.disabled,
          visible: !!el.getClientRects().length, tabIndex: el.tabIndex,
        })),
        boxes: Object.fromEntries([
          '.app-header', '#game-controls', '#main-layout', '#status-banner',
          '#board-svg', '#workspace-chat', '#workspace-moves', '.piece',
          '#settings-modal .modal', '#saves-modal .modal', '#pvp-modal .modal',
        ].map(selector => {
          const el = document.querySelector(selector);
          if (!el) return [selector, null];
          const style = getComputedStyle(el);
          return [selector, {
            rect: el.getBoundingClientRect().toJSON(), color: style.color,
            background: style.background, font: style.font, border: style.border,
            transform: style.transform, boxShadow: style.boxShadow,
          }];
        })),
      }));
      await page.screenshot({ path: join(output, name + '.png'), animations: 'allow' });
      report.captures.push({ name, ...details });
    };
    if (matrix) {
      for (const side of ['r', 'b']) {
        matrixSide = side;
        await page.reload({ waitUntil: 'load' });
        await page.waitForFunction(() => document.querySelector('#move-count').textContent.trim() === '2 nước');
        const themes = await page.locator('#visual-theme option').evaluateAll(options => options.map(o => o.value));
        const styles = await page.locator('#piece-style option').evaluateAll(options => options.map(o => o.value));
        for (const theme of themes) {
          for (const style of styles) {
            await page.evaluate(([theme, style]) => {
              for (const [id, value] of [['visual-theme', theme], ['piece-style', style]]) {
                const select = document.getElementById(id);
                if (select.value === value) continue;
                select.value = value;
                select.dispatchEvent(new Event('change', { bubbles: true }));
              }
            }, [theme, style]);
            await page.evaluate(() => document.fonts.ready);
            await capture(`${theme}-${style}-${side}`);
          }
        }
      }
      await context.close();
      continue;
    }
    if (interactions || timeline) {
      await page.locator('[data-mode="local"]').evaluate(el => el.click());
      const square = async (row, column) => {
        const box = await page.locator('#board-svg').boundingBox();
        return [box.x + box.width * (30 + column * 60) / 540,
          box.y + box.height * (30 + row * 60) / 600];
      };
      const input = touch ? page.touchscreen.tap.bind(page.touchscreen) : page.mouse.click.bind(page.mouse);
      if (timeline) {
        for (const theme of ['classic', 'forest']) {
          await page.evaluate(theme => {
            const control = document.getElementById('visual-theme');
            control.value = theme;
            control.dispatchEvent(new Event('change', { bubbles: true }));
            document.getElementById('btn-new-game').click();
            window.referenceSlides.length = 0;
          }, theme);
          // Select a pawn, then click its legal destination one rank forward.
          await input(...await square(6, 4));
          await input(...await square(5, 4));
          await page.waitForFunction(() => window.referenceSlides.length === 1);
          const duration = await page.evaluate(() => window.referenceSlides[0].effect.getTiming().duration);
          for (const fraction of [0, 0.22, 0.5, 0.82, 0.999]) {
            await page.evaluate(time => { window.referenceSlides[0].currentTime = time; }, duration * fraction);
            await capture(`${theme}-slide-${fraction}`);
          }
          await page.evaluate(() => window.referenceSlides[0].finish());
          await capture(`${theme}-impact`);

          await page.locator('#btn-new-game').click();
          await page.evaluate(() => { window.referenceSlides.length = 0; });
          await input(...await square(7, 1));
          await input(...await square(0, 1));
          await page.waitForFunction(() => window.referenceSlides.length === 1);
          await page.evaluate(time => { window.referenceSlides[0].currentTime = time; }, duration / 2);
          await capture(`${theme}-capture-midflight`);
          await page.evaluate(() => window.referenceSlides[0].finish());
          await capture(`${theme}-capture-impact`);

          await page.locator('#btn-new-game').click();
          await page.evaluate(() => { window.referenceSlides.length = 0; });
          const from = await square(6, 4);
          await page.mouse.move(...from);
          await capture(`${theme}-hover`);
          await page.mouse.down();
          await page.mouse.move(...await square(5, 5), { steps: 8 });
          await capture(`${theme}-drag-illegal-target`);
          await page.mouse.up();
          await capture(`${theme}-drop-illegal`);
          await page.mouse.move(...from);
          await page.mouse.down();
          await page.mouse.move(...await square(5, 4), { steps: 8 });
          await capture(`${theme}-drag-legal-target`);
          await page.mouse.up();
          await page.waitForFunction(() => document.querySelector('#move-count').textContent.trim() === '1 nước');
          if (await page.evaluate(() => window.referenceSlides.length)) {
            throw new Error('A valid drop unexpectedly started a slide');
          }
          await capture(`${theme}-drop-legal`);
        }
        await context.close();
        continue;
      }
      await capture('local-startup');
      await input(...await square(6, 4));
      await page.locator('.piece.selected').waitFor();
      await capture('selected');
      await input(...await square(5, 4));
      await page.waitForFunction(() => document.querySelector('#move-count').textContent.trim() === '1 nước');
      await capture('move-first-frame');
      await page.waitForFunction(() => !document.querySelector('.piece').getAnimations().some(a => a.playState === 'running'));
      await page.waitForTimeout(675);
      await capture('move-settled');
      await page.locator('#btn-rep-first').evaluate(el => el.click());
      await capture('replay-first');
      await page.locator('#btn-rep-live').evaluate(el => el.click());
      await page.locator('#btn-resign').evaluate(el => el.click());
      await page.locator('#gameover-overlay').waitFor();
      await capture('resigned');
      await page.locator('[data-mode="pvp"]').evaluate(el => el.click());
      await page.locator('#pvp-join-code').fill('ZZZZZZ');
      await page.locator('#btn-join-room').click();
      await page.locator('#pvp-modal-error').waitFor();
      await capture('pvp-join-error');
      await page.locator('#pvp-host-side').selectOption('r');
      await page.locator('#btn-create-room').click();
      await page.locator('#pvp-share-view').waitFor();
      await capture('pvp-waiting');
      await context.close();
      continue;
    }
    await capture('startup');
    if (viewports.findIndex(viewport => viewport[0] === width && viewport[1] === height) < 4) {
      for (const [state, open, close] of [
        ['settings', '#btn-settings', '#btn-close-settings'],
        ['saves', '#btn-saves', '#btn-close-saves'],
      ]) {
        await page.locator(open).evaluate(el => el.click());
        await capture(state);
        await page.locator(close).evaluate(el => el.click());
      }
    }
    if (width === 1280) {
      await page.locator('[data-mode="pvp"]').click();
      if (!await page.locator('#pvp-modal').isVisible()) await page.locator('#btn-pvp-lobby').click();
      await capture('pvp-setup');
    }
    await context.close();
  }
} finally {
  await writeFile(join(output, 'measurements.json'), JSON.stringify(report, null, 2) + '\n');
  await browser.close();
}
