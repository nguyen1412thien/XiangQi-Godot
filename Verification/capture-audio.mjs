import { createRequire } from 'node:module';
import { mkdir, writeFile } from 'node:fs/promises';
import { join, resolve } from 'node:path';

const require = createRequire(resolve(process.env.PLAYWRIGHT_ROOT ?? '.', 'package.json'));
const { chromium } = require('playwright-core');
const origin = process.env.WEB_ORIGIN ?? 'http://127.0.0.1:18765';
const output = resolve(process.argv[2] ?? 'web-audio');
const browser = await chromium.launch({
  executablePath: process.env.CHROME_PATH ??
    '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome',
});
const events = ['playPickup', 'playMove', 'playCapture', 'playCheck', 'playForestStoneTap',
  'playChatPing', 'playWin', 'playLose'];
const sampleRate = 48_000;
const report = { browser: browser.version(), sampleRate, seed: 1009, captures: [] };

try {
  await mkdir(output, { recursive: true });
  const page = await browser.newPage();
  await page.goto(origin);
  for (const profile of ['wood', 'stone']) {
    for (const event of events) {
      const samples = await page.evaluate(async ({ origin, event, profile, sampleRate }) => {
        const frame = document.createElement('iframe');
        const ready = new Promise(resolve => frame.addEventListener('load', resolve, { once: true }));
        frame.srcdoc = '<!doctype html><html><head></head><body></body></html>';
        document.body.append(frame);
        await ready;
        try {
          const win = frame.contentWindow;
          const context = new OfflineAudioContext(1, sampleRate, sampleRate);
          win.AudioContext = class { constructor() { return context; } };
          let seed = 1009;
          win.Math.random = () => ((seed = (Math.imul(1664525, seed) + 1013904223) >>> 0) / 4294967296);
          const script = win.document.createElement('script');
          script.src = new URL('/js/sound.js?v=20261202a', origin).href;
          const loaded = new Promise((resolve, reject) => {
            script.onload = resolve;
            script.onerror = reject;
          });
          win.document.head.append(script);
          await loaded;
          win.XiangqiSound.setProfile(profile);
          win.XiangqiSound[event]();
          return Array.from((await context.startRendering()).getChannelData(0));
        } finally {
          frame.remove();
        }
      }, { origin, event, profile, sampleRate });

      const wav = Buffer.alloc(44 + samples.length * 4);
      wav.write('RIFF', 0);
      wav.writeUInt32LE(wav.length - 8, 4);
      wav.write('WAVEfmt ', 8);
      wav.writeUInt32LE(16, 16);
      wav.writeUInt16LE(3, 20);
      wav.writeUInt16LE(1, 22);
      wav.writeUInt32LE(sampleRate, 24);
      wav.writeUInt32LE(sampleRate * 4, 28);
      wav.writeUInt16LE(4, 32);
      wav.writeUInt16LE(32, 34);
      wav.write('data', 36);
      wav.writeUInt32LE(samples.length * 4, 40);
      let peak = 0;
      let sumSquares = 0;
      let first = -1;
      let last = -1;
      for (const [index, sample] of samples.entries()) {
        wav.writeFloatLE(sample, 44 + index * 4);
        peak = Math.max(peak, Math.abs(sample));
        sumSquares += sample * sample;
        if (Math.abs(sample) > 0.0001) {
          if (first < 0) first = index;
          last = index;
        }
      }
      if (first < 0) throw new Error(`Silent reference for ${profile}/${event}`);
      const file = `${profile}-${event}.wav`;
      await writeFile(join(output, file), wav);
      report.captures.push({ file, profile, event, peak, rms: Math.sqrt(sumSquares / samples.length),
        firstMs: first * 1000 / sampleRate, lastMs: last * 1000 / sampleRate });
    }
  }
} finally {
  await writeFile(join(output, 'measurements.json'), JSON.stringify(report, null, 2) + '\n');
  await browser.close();
}
