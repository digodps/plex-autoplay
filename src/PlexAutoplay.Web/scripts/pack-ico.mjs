import { readFileSync, writeFileSync } from 'fs';
import { resolve } from 'path';

// Pack PNGs into a PNG-based .ico (Vista+). 
const dir = resolve(import.meta.dirname, '../public/icons');
const pngs = [16, 32, 48].map(s => ({
  size: s,
  data: readFileSync(`${dir}/icon-${s}.png`),
}));

const count = pngs.length;
const header = Buffer.alloc(6);
header.writeUInt16LE(0, 0);      // reserved
header.writeUInt16LE(1, 2);      // type: icon
header.writeUInt16LE(count, 4);  // count

let offset = 6 + 16 * count;
const entries = [];
for (const { size, data } of pngs) {
  const e = Buffer.alloc(16);
  e.writeUInt8(size >= 256 ? 0 : size, 0); // width
  e.writeUInt8(size >= 256 ? 0 : size, 1); // height
  e.writeUInt8(0, 2);                       // colors
  e.writeUInt8(0, 3);                       // reserved
  e.writeUInt16LE(1, 4);                    // planes
  e.writeUInt16LE(32, 6);                   // bpp
  e.writeUInt32LE(data.length, 8);          // bytes
  e.writeUInt32LE(offset, 12);              // offset
  entries.push(e);
  offset += data.length;
}

const ico = Buffer.concat([header, ...entries, ...pngs.map(p => p.data)]);
writeFileSync(resolve(import.meta.dirname, '../public/favicon.ico'), ico);
console.log(`favicon.ico written: ${ico.length} bytes, ${count} sizes`);