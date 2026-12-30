import { readFileSync } from "node:fs";
import { inflateRawSync } from "node:zlib";
import worker from "../src/index.js";

const sample = readFileSync(new URL("../../../../ShareTests/sample.piqua", import.meta.url));
const otherSample = readFileSync(new URL("../../../../ShareTests/sample-other.piqua", import.meta.url));
const conflictSample = readFileSync(new URL("../../../../ShareTests/sample-conflict.piqua", import.meta.url));

let failed = 0;

function check(name, ok, detail) {
  if (ok)
    console.log("OK " + name);
  else {
    failed++;
    console.log("NG " + name + (detail ? " " + detail : ""));
  }
}

class FakeBucket {
  constructor() {
    this.objects = new Map();
    this.seq = 0;
  }

  record(key) {
    return this.objects.get(key) || null;
  }

  wrap(key, stored, withBody) {
    if (!stored)
      return null;
    const object = {
      key: key,
      size: stored.body.length,
      etag: stored.etag,
      uploaded: stored.uploaded,
      customMetadata: stored.customMetadata || {},
      httpMetadata: stored.httpMetadata || {}
    };
    if (withBody) {
      const body = stored.body;
      object.body = body;
      object.text = async () => new TextDecoder().decode(body);
      object.arrayBuffer = async () => body.buffer.slice(body.byteOffset, body.byteOffset + body.byteLength);
    }
    return object;
  }

  async head(key) {
    return this.wrap(key, this.record(key), false);
  }

  async get(key) {
    return this.wrap(key, this.record(key), true);
  }

  async put(key, value, options) {
    const current = this.record(key);
    const headers = options && options.onlyIf;
    if (headers) {
      const none = typeof headers.get === "function" ? headers.get("If-None-Match") : null;
      const match = headers.etagMatches;
      if (none === "*" && current)
        return null;
      if (match && (!current || current.etag !== match))
        return null;
    }
    const body = await toBytes(value);
    this.seq++;
    const stored = {
      body: body,
      etag: "etag-" + this.seq,
      uploaded: new Date(),
      customMetadata: (options && options.customMetadata) || {},
      httpMetadata: (options && options.httpMetadata) || {}
    };
    this.objects.set(key, stored);
    return this.wrap(key, stored, false);
  }

  async delete(key) {
    this.objects.delete(key);
  }
}

async function toBytes(value) {
  if (value instanceof Uint8Array)
    return value;
  if (Buffer.isBuffer(value))
    return new Uint8Array(value);
  if (value instanceof ArrayBuffer)
    return new Uint8Array(value);
  if (typeof value === "string")
    return new TextEncoder().encode(value);
  return new Uint8Array(await new Response(value).arrayBuffer());
}

function envOf(bucket, enabled) {
  return { SHARE_BUCKET: bucket, SHARE_ENABLED: enabled == null ? "true" : enabled };
}

async function call(bucket, path, init, enabled) {
  const request = new Request("https://piqua-share.example" + path, init);
  return worker.fetch(request, envOf(bucket, enabled));
}

function uploadInit(body, headers) {
  return {
    method: "POST",
    headers: Object.assign({
      "content-type": "application/octet-stream",
      "cf-connecting-ip": "203.0.113.10"
    }, headers || {}),
    body: body
  };
}

function extract(zip, name) {
  let offset = 0;
  while (offset + 30 < zip.length) {
    if (zip.readUInt32LE(offset) !== 0x04034b50)
      break;
    const method = zip.readUInt16LE(offset + 8);
    const compressed = zip.readUInt32LE(offset + 18);
    const nameLength = zip.readUInt16LE(offset + 26);
    const extraLength = zip.readUInt16LE(offset + 28);
    const entry = zip.subarray(offset + 30, offset + 30 + nameLength).toString("utf8");
    const start = offset + 30 + nameLength + extraLength;
    const data = zip.subarray(start, start + compressed);
    if (entry === name)
      return method === 0 ? data : inflateRawSync(data);
    offset = start + compressed;
  }
  throw new Error("missing " + name);
}

function age(bucket, id, days) {
  const when = new Date(Date.now() - days * 24 * 60 * 60 * 1000);
  const file = bucket.record("files/" + id + ".piqua");
  if (file) {
    file.uploaded = when;
    file.customMetadata = Object.assign({}, file.customMetadata, { uploadedAt: when.toISOString() });
  }
  const note = bucket.record("expiry/" + id);
  if (note) {
    const expires = new Date(when.getTime() + 180 * 24 * 60 * 60 * 1000);
    const purge = new Date(when.getTime() + 210 * 24 * 60 * 60 * 1000);
    note.body = new TextEncoder().encode(JSON.stringify({
      fileId: id,
      uploadedAt: when.toISOString(),
      expiresAt: expires.toISOString(),
      purgeAt: purge.toISOString()
    }));
    note.uploaded = when;
  }
}

async function main() {
  const manifest = JSON.parse(extract(sample, "manifest.json").toString("utf8"));
  check("sample file id", /^[0-9a-f-]{36}$/.test(manifest.fileId));

  const bucket = new FakeBucket();
  const created = await call(bucket, "/v1/files", uploadInit(sample));
  check("upload 201", created.status === 201, String(created.status));
  check("expiry written", !!bucket.record("expiry/" + manifest.fileId));

  const page = await call(bucket, "/v1/share/" + manifest.fileId, { method: "GET", headers: { "cf-connecting-ip": "203.0.113.11" } });
  const pageText = await page.text();
  check("share page 200", page.status === 200, String(page.status));
  check("share page expiry", pageText.indexOf("有効期限（UTC）") >= 0);

  const file = await call(bucket, "/v1/files/" + manifest.fileId, { method: "GET", headers: { "cf-connecting-ip": "203.0.113.12" } });
  check("download 200", file.status === 200, String(file.status));

  const again = await call(bucket, "/v1/files", uploadInit(sample, { "cf-connecting-ip": "203.0.113.13" }));
  check("same file same hash 200", again.status === 200, String(again.status));

  const conflict = await call(bucket, "/v1/files", uploadInit(conflictSample, { "cf-connecting-ip": "203.0.113.14" }));
  check("same id different content 409", conflict.status === 409, String(conflict.status));
  const stored = bucket.record("files/" + manifest.fileId + ".piqua");
  check("existing file kept", stored && Buffer.from(stored.body).equals(sample));

  const otherManifest = JSON.parse(extract(otherSample, "manifest.json").toString("utf8"));
  const other = await call(bucket, "/v1/files", uploadInit(otherSample, { "cf-connecting-ip": "203.0.113.15" }));
  check("other author new file accepted", other.status === 201, String(other.status));
  const original = bucket.record("files/" + manifest.fileId + ".piqua");
  check("other author does not overwrite", original && Buffer.from(original.body).equals(sample));
  check("other author stored separately", !!bucket.record("files/" + otherManifest.fileId + ".piqua"));

  const huge = new Uint8Array(1024 * 1024 + 8);
  const tooBig = await call(bucket, "/v1/files", uploadInit(huge, { "content-length": "10", "cf-connecting-ip": "203.0.113.16" }));
  check("spoofed length still 413", tooBig.status === 413, String(tooBig.status));

  const noLength = await call(bucket, "/v1/files", {
    method: "POST",
    headers: { "content-type": "application/octet-stream", "cf-connecting-ip": "203.0.113.17" },
    body: huge
  });
  check("missing length still 413", noLength.status === 413, String(noLength.status));

  const badType = await call(bucket, "/v1/files", uploadInit(sample, { "content-type": "application/zip", "cf-connecting-ip": "203.0.113.18" }));
  check("content type rejected", badType.status === 415, String(badType.status));

  const rateBucket = new FakeBucket();
  let lastUpload = 0;
  for (let i = 0; i < 31; i++) {
    const response = await call(rateBucket, "/v1/files", uploadInit(new Uint8Array([1, 2, 3]), { "cf-connecting-ip": "198.51.100.8" }));
    lastUpload = response.status;
  }
  check("31st upload 429", lastUpload === 429, String(lastUpload));

  const readBucket = new FakeBucket();
  await call(readBucket, "/v1/files", uploadInit(sample, { "cf-connecting-ip": "198.51.100.9" }));
  let lastGet = 0;
  let lastHead = 0;
  for (let i = 0; i < 20; i++) {
    const response = await call(readBucket, "/v1/files/" + manifest.fileId, { method: i % 2 === 0 ? "GET" : "HEAD", headers: { "cf-connecting-ip": "198.51.100.10" } });
    if (i % 2 === 0)
      lastGet = response.status;
    else
      lastHead = response.status;
  }
  const overFile = await call(readBucket, "/v1/files/" + manifest.fileId, { method: "GET", headers: { "cf-connecting-ip": "198.51.100.10" } });
  check("file get and head counted", lastGet === 200 && lastHead === 200, lastGet + "/" + lastHead);
  check("21st file read 429", overFile.status === 429, String(overFile.status));

  let lastPage = 0;
  for (let i = 0; i < 20; i++) {
    const response = await call(readBucket, "/v1/share/" + manifest.fileId, { method: i % 2 === 0 ? "GET" : "HEAD", headers: { "cf-connecting-ip": "198.51.100.11" } });
    lastPage = response.status;
  }
  const overPage = await call(readBucket, "/v1/share/" + manifest.fileId, { method: "HEAD", headers: { "cf-connecting-ip": "198.51.100.11" } });
  check("page reads counted", lastPage === 200, String(lastPage));
  check("21st page read 429", overPage.status === 429, String(overPage.status));

  const raceBucket = new FakeBucket();
  const raced = await Promise.all(Array.from({ length: 40 }, () => call(raceBucket, "/v1/files", uploadInit(new Uint8Array([1]), { "cf-connecting-ip": "198.51.100.12" }))));
  const accepted = raced.filter((response) => response.status !== 429).length;
  const limited = raced.filter((response) => response.status === 429).length;
  check("concurrent uploads stay within 30", accepted <= 30 && limited >= 10, accepted + "/" + limited);

  const oldBucket = new FakeBucket();
  await call(oldBucket, "/v1/files", uploadInit(sample, { "cf-connecting-ip": "198.51.100.13" }));
  age(oldBucket, manifest.fileId, 181);
  const expired = await call(oldBucket, "/v1/files/" + manifest.fileId, { method: "GET", headers: { "cf-connecting-ip": "198.51.100.14" } });
  const expiredPage = await call(oldBucket, "/v1/share/" + manifest.fileId, { method: "GET", headers: { "cf-connecting-ip": "198.51.100.15" } });
  check("181 days file 410", expired.status === 410, String(expired.status));
  check("181 days page 410", expiredPage.status === 410, String(expiredPage.status));
  check("tombstone kept after expiry", !!oldBucket.record("expiry/" + manifest.fileId));

  oldBucket.objects.delete("files/" + manifest.fileId + ".piqua");
  const kept = await call(oldBucket, "/v1/share/" + manifest.fileId, { method: "GET", headers: { "cf-connecting-ip": "198.51.100.16" } });
  check("tombstone alone still 410", kept.status === 410, String(kept.status));

  age(oldBucket, manifest.fileId, 211);
  const gone = await call(oldBucket, "/v1/share/" + manifest.fileId, { method: "GET", headers: { "cf-connecting-ip": "198.51.100.17" } });
  check("211 days 404", gone.status === 404, String(gone.status));

  const deleteBucket = new FakeBucket();
  await call(deleteBucket, "/v1/files", uploadInit(sample, { "cf-connecting-ip": "198.51.100.18" }));
  await deleteBucket.delete("files/" + manifest.fileId + ".piqua");
  await deleteBucket.delete("expiry/" + manifest.fileId);
  const deleted = await call(deleteBucket, "/v1/files/" + manifest.fileId, { method: "GET", headers: { "cf-connecting-ip": "198.51.100.19" } });
  check("manual delete 404", deleted.status === 404, String(deleted.status));

  const stopped = await call(new FakeBucket(), "/v1/files", uploadInit(sample), "false");
  const stoppedBody = await stopped.text();
  check("disabled 503", stopped.status === 503 && stoppedBody.indexOf("共有サービスを利用できません") >= 0, String(stopped.status));

  const missing = await call(new FakeBucket(), "/v1/files/" + manifest.fileId, { method: "GET", headers: { "cf-connecting-ip": "198.51.100.20" } });
  check("missing 404", missing.status === 404, String(missing.status));

  if (failed > 0) {
    console.log("FAILED " + failed);
    process.exit(1);
  }
  console.log("OK");
}

await main();
