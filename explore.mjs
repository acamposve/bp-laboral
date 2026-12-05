import { chromium } from 'playwright';
import fs from 'node:fs/promises';
import readline from 'node:readline/promises';

const BASE_URL = 'https://bplaboral.free.nf/';
const OUTPUT = './discovery';

await fs.mkdir(OUTPUT, { recursive: true });

const rl = readline.createInterface({
  input: process.stdin,
  output: process.stdout
});

const browser = await chromium.launch({
  headless: false
});

const context = await browser.newContext({
  viewport: { width: 1440, height: 1000 }
});

const page = await context.newPage();

await page.goto(BASE_URL);

console.log('\nInicia sesión manualmente en BP Laboral.');
console.log('No introduzcas tus credenciales en el código.');

await rl.question('\nCuando estés dentro de la aplicación, pulsa ENTER...');

let counter = 0;

async function capture() {
  counter++;

  const name = `screen-${String(counter).padStart(3, '0')}`;
  const screenshot = `${OUTPUT}/${name}.png`;

  await page.screenshot({
    path: screenshot,
    fullPage: true
  });

  const data = await page.evaluate(() => {
    const clean = value =>
      (value || '').replace(/\s+/g, ' ').trim();

    return {
      title: document.title,
      url: location.href,

      headings: [...document.querySelectorAll(
        'h1, h2, h3, h4'
      )].map(x => clean(x.innerText)).filter(Boolean),

      buttons: [...document.querySelectorAll(
        'button, input[type=submit], input[type=button]'
      )].map(x => clean(x.innerText || x.value)).filter(Boolean),

      links: [...document.querySelectorAll('a')].map(x => ({
        text: clean(x.innerText),
        href: x.getAttribute('href')
      })).filter(x => x.text),

      fields: [...document.querySelectorAll(
        'input, select, textarea'
      )].map(x => ({
        type: x.type || x.tagName.toLowerCase(),
        name: x.name,
        label: clean(
          x.labels?.[0]?.innerText ||
          x.getAttribute('aria-label') ||
          x.placeholder
        )
      })),

      visibleText: clean(document.body.innerText)
    };
  });

  await fs.writeFile(
    `${OUTPUT}/${name}.json`,
    JSON.stringify(data, null, 2)
  );

  console.log(`\nCaptura guardada: ${name}`);
  console.log(`Título: ${data.title}`);
  console.log(`URL: ${data.url}`);
  console.log(`Campos: ${data.fields.length}`);
  console.log(`Enlaces: ${data.links.length}`);
}

console.log('\nComandos disponibles:');
console.log('  c = capturar pantalla actual');
console.log('  q = salir');

while (true) {
  const command = await rl.question('\nComando: ');

  if (command.toLowerCase() === 'q') break;

  if (command.toLowerCase() === 'c') {
    await capture();
  }
}

await browser.close();
rl.close();