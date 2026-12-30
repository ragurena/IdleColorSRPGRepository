const MAX_PNG = 256 * 1024;
const MAX_PIXELS = 64 * 64;
const SIZES = [8, 16, 32, 64];

export async function pngDecodable(png, size) {
  if (!png || png.length < 33 || png.length > MAX_PNG || SIZES.indexOf(size) < 0)
    return false;
  if (png[0] !== 137 || png[1] !== 80 || png[2] !== 78 || png[3] !== 71 || png[4] !== 13 || png[5] !== 10 || png[6] !== 26 || png[7] !== 10)
    return false;
  let offset = 8;
  let sawHeader = false;
  let sawEnd = false;
  let width = 0;
  let height = 0;
  let bitDepth = 0;
  let colorType = 0;
  let interlace = 0;
  const parts = [];
  while (offset + 12 <= png.length) {
    const length = u32(png, offset);
    if (length < 0 || offset + 12 + length > png.length)
      return false;
    const type = String.fromCharCode(png[offset + 4], png[offset + 5], png[offset + 6], png[offset + 7]);
    const data = offset + 8;
    if (!sawHeader) {
      if (type !== "IHDR" || length !== 13)
        return false;
      width = u32(png, data);
      height = u32(png, data + 4);
      bitDepth = png[data + 8];
      colorType = png[data + 9];
      if (png[data + 10] !== 0 || png[data + 11] !== 0)
        return false;
      interlace = png[data + 12];
      if (width !== size || height !== size || width * height > MAX_PIXELS)
        return false;
      if (!validFormat(bitDepth, colorType) || (interlace !== 0 && interlace !== 1))
        return false;
      sawHeader = true;
    } else if (type === "IHDR")
      return false;
    else if (type === "IDAT")
      parts.push(png.subarray(data, data + length));
    else if (type === "IEND") {
      if (length !== 0)
        return false;
      sawEnd = true;
      offset += 12 + length;
      break;
    }
    offset += 12 + length;
  }
  if (!sawHeader || parts.length < 1 || !sawEnd || offset !== png.length)
    return false;
  const zlib = concat(parts);
  if (zlib.length < 6 || (zlib[0] & 0x0f) !== 8)
    return false;
  let raw;
  try {
    raw = await inflate(zlib.subarray(2, zlib.length - 4));
  } catch (error) {
    return false;
  }
  return raw.length === rawSize(width, height, bitDepth, colorType, interlace);
}

function validFormat(bitDepth, colorType) {
  if (colorType === 0)
    return bitDepth === 1 || bitDepth === 2 || bitDepth === 4 || bitDepth === 8 || bitDepth === 16;
  if (colorType === 3)
    return bitDepth === 1 || bitDepth === 2 || bitDepth === 4 || bitDepth === 8;
  if (colorType === 2 || colorType === 4 || colorType === 6)
    return bitDepth === 8 || bitDepth === 16;
  return false;
}

function rawSize(width, height, bitDepth, colorType, interlace) {
  const channels = colorType === 2 ? 3 : colorType === 4 ? 2 : colorType === 6 ? 4 : 1;
  if (interlace === 0)
    return passSize(width, height, bitDepth, channels);
  const x0 = [0, 4, 0, 2, 0, 1, 0];
  const y0 = [0, 0, 4, 0, 2, 0, 1];
  const dx = [8, 8, 4, 4, 2, 2, 1];
  const dy = [8, 8, 8, 4, 4, 2, 2];
  let total = 0;
  for (let pass = 0; pass < 7; pass++) {
    const passWidth = width <= x0[pass] ? 0 : Math.ceil((width - x0[pass]) / dx[pass]);
    const passHeight = height <= y0[pass] ? 0 : Math.ceil((height - y0[pass]) / dy[pass]);
    if (passWidth === 0 || passHeight === 0)
      continue;
    const size = passSize(passWidth, passHeight, bitDepth, channels);
    if (size < 0)
      return -1;
    total += size;
  }
  return total;
}

function passSize(width, height, bitDepth, channels) {
  const row = Math.ceil(width * channels * bitDepth / 8);
  return (row + 1) * height;
}

async function inflate(data) {
  const stream = new Blob([data]).stream().pipeThrough(new DecompressionStream("deflate-raw"));
  const reader = stream.getReader();
  const chunks = [];
  let total = 0;
  while (true) {
    const step = await reader.read();
    if (step.done)
      break;
    total += step.value.length;
    if (total > 2 * 1024 * 1024)
      throw new Error("bomb");
    chunks.push(step.value);
  }
  return concat(chunks);
}

function u32(bytes, offset) {
  return ((bytes[offset] << 24) | (bytes[offset + 1] << 16) | (bytes[offset + 2] << 8) | bytes[offset + 3]) >>> 0;
}

function concat(parts) {
  let length = 0;
  for (let i = 0; i < parts.length; i++)
    length += parts[i].length;
  const out = new Uint8Array(length);
  let offset = 0;
  for (let i = 0; i < parts.length; i++) {
    out.set(parts[i], offset);
    offset += parts[i].length;
  }
  return out;
}
