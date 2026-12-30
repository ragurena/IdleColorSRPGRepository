// ピクア！共有ステージ。POST /v1/files で .piqua を受け、GET/HEAD /v1/files/:fileId で返す。
// 秘密鍵は使わない。R2 は SHARE_BUCKET バインドだけ。
// 配信停止の判定は UTC。オブジェクトキーはファイル ID のまま。投稿者 ID では上書きしない。

import { pngDecodable } from "./png.js";

const MAX_ZIP = 1024 * 1024;
const MAX_UNCOMPRESSED = 2 * 1024 * 1024;
const MAX_PNG = 256 * 1024;
const MAX_ENTRIES = 16;
const MAX_RATIO = 100;
const DAILY_UPLOADS = 30;
const HOURLY_READS = 20;
const SHARE_DAYS = 180;
const KEEP_DAYS = 210;
const DAY_MS = 24 * 60 * 60 * 1000;
const MIN_FORMAT_VERSION = 1;
const MAX_FORMAT_VERSION = 3;
const GAME_VERSION = "0.0.9";
const LEVEL_MAX = 9999;
const FUSION_MAX = 9999;
const STAT_MAX = 1000000000000;
const UUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/;
const SIZES = [8, 16, 32, 64];
const BACKGROUNDS = ["", "kougisitu", "nekohatakouen", "chigusa_room", "moa_room", "souga_room"];
const ATTRIBUTES = ["None", "Fire", "Grass", "Water", "Light", "Dark"];
const STOPPED = "現在、共有サービスを利用できません。時間をおいて再度お試しください。";
const BUSY = "アクセスが集中しています。時間をおいて再度お試しください。";
const EXPIRED = "この共有の期限が切れています。";
const MISSING = "ファイルが見つかりません。";

export default {
  async fetch(request, env) {
    if (!shareEnabled(env))
      return stopped(request);
    const url = new URL(request.url);
    if (request.method === "OPTIONS")
      return new Response(null, { status: 204 });
    if (url.pathname === "/v1/files" && request.method === "POST")
      return upload(request, env);
    const match = url.pathname.match(/^\/v1\/files\/([0-9a-f-]{36})$/);
    if (match && (request.method === "GET" || request.method === "HEAD"))
      return download(request, env, match[1]);
    const share = url.pathname.match(/^\/v1\/share\/([0-9a-f-]{36})$/);
    if (share && (request.method === "GET" || request.method === "HEAD"))
      return sharePage(request, env, share[1], url.origin);
    return json(404, MISSING);
  }
};

function shareEnabled(env) {
  const value = env && env.SHARE_ENABLED;
  if (value == null || value === "")
    return true;
  return String(value).toLowerCase() !== "false" && String(value) !== "0";
}

function stopped(request) {
  const url = new URL(request.url);
  if (url.pathname.indexOf("/v1/share/") === 0)
    return html(503, messagePage(STOPPED));
  return json(503, STOPPED);
}

async function upload(request, env) {
  if (!env.SHARE_BUCKET)
    return json(500, "サーバーの保存先が未設定です。");
  const type = (request.headers.get("content-type") || "").split(";")[0].trim().toLowerCase();
  if (type !== "application/octet-stream")
    return json(415, "対応していないファイル形式です。");
  const limited = await limit(request, env, "upload", DAILY_UPLOADS, dayStamp());
  if (limited)
    return limited;
  const body = await readBody(request, MAX_ZIP);
  if (body.error)
    return json(body.error, body.error === 413 ? "ファイル容量を超えています。" : "ファイルが破損しています。");
  if (body.bytes.length < 22)
    return json(400, "ファイルが破損しています。");
  let files;
  try {
    files = await unzip(body.bytes);
  } catch (error) {
    return json(400, "対応していないファイル形式です。");
  }
  let document;
  try {
    document = await validate(files);
  } catch (error) {
    return json(400, error.message || "対応していないファイル形式です。");
  }
  const key = "files/" + document.fileId + ".piqua";
  const existing = await env.SHARE_BUCKET.head(key);
  if (existing) {
    const storedHash = existing.customMetadata && (existing.customMetadata.contentHash || existing.customMetadata.contenthash);
    const same = storedHash === document.contentHash;
    if (!same)
      return json(409, "同じファイルIDは上書きできません。");
    return json(200, "ok", { fileId: document.fileId });
  }
  const uploadedAt = new Date();
  const expiresAt = new Date(uploadedAt.getTime() + SHARE_DAYS * DAY_MS);
  const purgeAt = new Date(uploadedAt.getTime() + KEEP_DAYS * DAY_MS);
  const stored = await env.SHARE_BUCKET.put(key, body.bytes, {
    httpMetadata: {
      contentType: "application/octet-stream",
      contentDisposition: "attachment; filename=\"" + document.fileId + ".piqua\"; hash=" + document.contentHash
    },
    customMetadata: {
      stageId: document.stageId,
      authorId: document.authorId,
      revision: String(document.revision),
      updatedAt: document.updatedAt,
      uploadedAt: uploadedAt.toISOString(),
      contentHash: document.contentHash
    },
    onlyIf: new Headers({ "If-None-Match": "*" })
  });
  if (!stored) {
    const raced = await env.SHARE_BUCKET.head(key);
    const storedHash = raced && raced.customMetadata && (raced.customMetadata.contentHash || raced.customMetadata.contenthash);
    if (raced && storedHash === document.contentHash)
      return json(200, "ok", { fileId: document.fileId });
    return json(409, "同じファイルIDは上書きできません。");
  }
  try {
    await writeExpiry(env, document.fileId, uploadedAt, expiresAt, purgeAt);
  } catch (error) {
    await env.SHARE_BUCKET.delete(key);
    return json(500, "サーバーの保存先が未設定です。");
  }
  return json(201, "ok", { fileId: document.fileId, expiresAt: expiresAt.toISOString() });
}

async function sharePage(request, env, fileId, origin) {
  if (!UUID.test(fileId))
    return json(400, "URLが正しくありません。");
  if (!env.SHARE_BUCKET)
    return json(500, "サーバーの保存先が未設定です。");
  const limited = await limit(request, env, "page", HOURLY_READS, hourStamp());
  if (limited)
    return html(429, messagePage(BUSY));
  const state = await fileState(env, fileId);
  if (state.kind === "missing")
    return html(404, missingPage());
  if (state.kind === "expired")
    return html(410, messagePage(EXPIRED));
  if (request.method === "HEAD")
    return new Response(null, { status: 200, headers: { "Content-Type": "text/html; charset=utf-8" } });
  const shareUrl = origin + "/v1/share/" + fileId;
  const fileUrl = origin + "/v1/files/" + fileId;
  return html(200, copyPage(shareUrl, fileUrl, state.expiresAt));
}

function copyPage(shareUrl, fileUrl, expiresAt) {
  const safeShare = escapeHtml(shareUrl);
  const safeFile = escapeHtml(fileUrl);
  const safeExpiry = escapeHtml(expiresAt || "");
  return "<!DOCTYPE html><html lang=\"ja\"><head><meta charset=\"utf-8\">"
    + "<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">"
    + "<title>ピクア！の共有ステージ</title>"
    + "<style>"
    + "body{margin:0;background:#111;color:#fff;font-family:sans-serif;}"
    + "main{max-width:40rem;margin:0 auto;padding:1.5rem;}"
    + "h1{font-size:1.4rem;}"
    + "p{line-height:1.6;}"
    + "textarea{width:100%;min-height:6rem;font-size:1rem;box-sizing:border-box;}"
    + "button,a.button{display:inline-block;margin:0.75rem 0.75rem 0 0;padding:0.7rem 1rem;"
    + "background:#fff;color:#111;border:0;text-decoration:none;font-size:1rem;}"
    + ".note{color:#ccc;font-size:0.9rem;}"
    + "</style></head><body><main>"
    + "<h1>ピクア！の共有ステージ</h1>"
    + "<p>下のURLをコピーして、ゲームの共有ステージに貼ってください。</p>"
    + "<p>有効期限（UTC）: " + safeExpiry + "</p>"
    + "<textarea id=\"url\" readonly>" + safeShare + "</textarea>"
    + "<div><button type=\"button\" id=\"copy\">URLをコピー</button>"
    + "<a class=\"button\" href=\"" + safeFile + "\">ファイルを保存</a></div>"
    + "<p class=\"note\" id=\"status\"></p>"
    + "<p class=\"note\">このURLを知っている人は、共有ステージを取得できます。URLはパスワードではありません。</p>"
    + "<p class=\"note\">ファイルには、投稿者名、コメント、キャラクター名、レベル、合成回数、画像が入ります。本名などの個人情報は書かないでください。</p>"
    + "<p class=\"note\">QRコードは株式会社デンソーウェーブの登録商標です</p>"
    + "<script>"
    + "const url=document.getElementById('url');"
    + "const status=document.getElementById('status');"
    + "document.getElementById('copy').onclick=async function(){"
    + "url.focus();url.select();"
    + "try{await navigator.clipboard.writeText(url.value);status.textContent='コピーしました。ゲームの共有ステージに貼ってください。';}"
    + "catch(e){status.textContent='コピーできないときは、URLを長押ししてコピーしてください。';}"
    + "};"
    + "</script></main></body></html>";
}

function missingPage() {
  return messagePage(MISSING);
}

function messagePage(message) {
  return "<!DOCTYPE html><html lang=\"ja\"><head><meta charset=\"utf-8\">"
    + "<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">"
    + "<title>ピクア！の共有ステージ</title>"
    + "<style>body{margin:0;background:#111;color:#fff;font-family:sans-serif;}"
    + "main{max-width:40rem;margin:0 auto;padding:1.5rem;}</style></head>"
    + "<body><main><h1>ピクア！の共有ステージ</h1>"
    + "<p>" + escapeHtml(message) + "</p></main></body></html>";
}

function escapeHtml(text) {
  return String(text).replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;").replace(/"/g, "&quot;");
}

function html(status, body) {
  return new Response(body, {
    status: status,
    headers: { "Content-Type": "text/html; charset=utf-8" }
  });
}

async function download(request, env, fileId) {
  if (!UUID.test(fileId))
    return json(400, "URLが正しくありません。");
  if (!env.SHARE_BUCKET)
    return json(500, "サーバーの保存先が未設定です。");
  const limited = await limit(request, env, "file", HOURLY_READS, hourStamp());
  if (limited)
    return limited;
  const state = await fileState(env, fileId);
  if (state.kind === "missing")
    return request.method === "HEAD" ? new Response(null, { status: 404 }) : json(404, MISSING);
  if (state.kind === "expired")
    return request.method === "HEAD" ? new Response(null, { status: 410 }) : json(410, EXPIRED);
  if (request.method === "HEAD") {
    return new Response(null, {
      status: 200,
      headers: { "Content-Type": "application/octet-stream", "Content-Length": String(state.size) }
    });
  }
  const object = await env.SHARE_BUCKET.get("files/" + fileId + ".piqua");
  if (!object)
    return json(404, MISSING);
  return new Response(object.body, {
    status: 200,
    headers: {
      "Content-Type": "application/octet-stream",
      "Content-Disposition": "attachment; filename=\"" + fileId + ".piqua\""
    }
  });
}

async function fileState(env, fileId) {
  const now = Date.now();
  const head = await env.SHARE_BUCKET.head("files/" + fileId + ".piqua");
  if (head) {
    const uploaded = uploadedTime(head);
    const expires = uploaded + SHARE_DAYS * DAY_MS;
    const purge = uploaded + KEEP_DAYS * DAY_MS;
    if (now < expires)
      return { kind: "live", size: head.size, expiresAt: new Date(expires).toISOString() };
    await ensureExpiry(env, fileId, new Date(uploaded), new Date(expires), new Date(purge));
    if (now >= purge)
      return { kind: "missing" };
    return { kind: "expired" };
  }
  const note = await readExpiry(env, fileId);
  if (!note)
    return { kind: "missing" };
  if (now >= note.purgeAt)
    return { kind: "missing" };
  if (now >= note.expiresAt)
    return { kind: "expired" };
  return { kind: "missing" };
}

function uploadedTime(head) {
  const meta = head && head.customMetadata && (head.customMetadata.uploadedAt || head.customMetadata.uploadedat);
  const parsed = meta ? Date.parse(meta) : NaN;
  if (!isNaN(parsed))
    return parsed;
  if (head && head.uploaded instanceof Date && !isNaN(head.uploaded.getTime()))
    return head.uploaded.getTime();
  return Date.now();
}

async function writeExpiry(env, fileId, uploadedAt, expiresAt, purgeAt) {
  const body = JSON.stringify({
    fileId: fileId,
    uploadedAt: uploadedAt.toISOString(),
    expiresAt: expiresAt.toISOString(),
    purgeAt: purgeAt.toISOString()
  });
  await env.SHARE_BUCKET.put("expiry/" + fileId, body, {
    httpMetadata: { contentType: "application/json; charset=utf-8" }
  });
}

async function ensureExpiry(env, fileId, uploadedAt, expiresAt, purgeAt) {
  const existing = await env.SHARE_BUCKET.head("expiry/" + fileId);
  if (existing)
    return;
  try {
    await writeExpiry(env, fileId, uploadedAt, expiresAt, purgeAt);
  } catch (error) {
    // 控えが作れなくても、期限切れのファイルは返さない。
  }
}

async function readExpiry(env, fileId) {
  const object = await env.SHARE_BUCKET.get("expiry/" + fileId);
  if (!object)
    return null;
  try {
    const note = JSON.parse(await object.text());
    const expiresAt = Date.parse(note.expiresAt);
    const purgeAt = Date.parse(note.purgeAt);
    if (isNaN(expiresAt) || isNaN(purgeAt))
      return null;
    return { expiresAt: expiresAt, purgeAt: purgeAt };
  } catch (error) {
    return null;
  }
}

async function readBody(request, max) {
  const declaredHeader = request.headers.get("content-length");
  if (declaredHeader != null && declaredHeader !== "") {
    const declared = Number(declaredHeader);
    if (!Number.isFinite(declared) || declared > max)
      return { error: 413 };
  }
  if (!request.body)
    return { bytes: new Uint8Array(0) };
  const reader = request.body.getReader();
  const chunks = [];
  let total = 0;
  while (true) {
    const step = await reader.read();
    if (step.done)
      break;
    total += step.value.byteLength;
    if (total > max) {
      try {
        await reader.cancel();
      } catch (error) {
      }
      return { error: 413 };
    }
    chunks.push(step.value);
  }
  return { bytes: concat(chunks) };
}

async function limit(request, env, kind, max, stamp) {
  const ip = request.headers.get("CF-Connecting-IP") || "unknown";
  const digest = await crypto.subtle.digest("SHA-256", new TextEncoder().encode(ip));
  const hash = hex(new Uint8Array(digest)).slice(0, 16);
  const key = "rate/" + kind + "/" + stamp + "/" + hash;
  for (let attempt = 0; attempt < 8; attempt++) {
    const current = await env.SHARE_BUCKET.get(key);
    const parsed = current ? Number(await current.text()) : 0;
    const count = Number.isFinite(parsed) ? parsed : 0;
    if (count >= max)
      return json(429, BUSY);
    const next = String(count + 1);
    let stored = null;
    if (!current)
      stored = await env.SHARE_BUCKET.put(key, next, { onlyIf: new Headers({ "If-None-Match": "*" }) });
    else
      stored = await env.SHARE_BUCKET.put(key, next, { onlyIf: { etagMatches: current.etag } });
    if (stored)
      return null;
  }
  return json(429, BUSY);
}

function dayStamp() {
  return new Date().toISOString().slice(0, 10);
}

function hourStamp() {
  return new Date().toISOString().slice(0, 13);
}

async function validate(files) {
  const names = Object.keys(files);
  if (!files["manifest.json"] || !files["stage.json"])
    throw new Error("対応していないファイル形式です。");
  let manifest;
  let stage;
  try {
    manifest = JSON.parse(text(files["manifest.json"]));
    stage = JSON.parse(text(files["stage.json"]));
  } catch (error) {
    throw new Error("ファイルが破損しています。");
  }
  if (!manifest || !stage || typeof manifest !== "object" || typeof stage !== "object")
    throw new Error("ファイルが破損しています。");
  if (!Number.isInteger(manifest.formatVersion) || manifest.formatVersion < MIN_FORMAT_VERSION || manifest.formatVersion > MAX_FORMAT_VERSION)
    throw new Error("対応していないファイル形式です。");
  if (compareVersion(manifest.gameVersion, GAME_VERSION) > 0)
    throw new Error("アプリのバージョンが古いため、このステージを読めません。");
  if (!UUID.test(manifest.fileId || "") || !UUID.test(manifest.stageId || "") || !UUID.test(manifest.authorId || ""))
    throw new Error("対応していないファイル形式です。");
  if (!Number.isInteger(manifest.revision) || manifest.revision < 1 || manifest.revision > 1000000)
    throw new Error("対応していないファイル形式です。");
  if (!instant(manifest.createdAt) || !instant(manifest.updatedAt) || manifest.updatedAt < manifest.createdAt)
    throw new Error("ファイルが破損しています。");
  if (typeof manifest.contentHash !== "string" || !/^[0-9a-f]{64}$/.test(manifest.contentHash))
    throw new Error("ファイルが破損しています。");
  if (!plain(manifest.authorName, 16, true))
    throw new Error("対応していないファイル形式です。");
  if (!plain(stage.name, 20, false) || !plain(stage.comment, 80, true))
    throw new Error("対応していないファイル形式です。");
  if (BACKGROUNDS.indexOf(stage.background) < 0 || stage.floorCount !== 300)
    throw new Error("対応していないファイル形式です。");
  const color = stage.mainColor || {};
  if (!byte(color.r) || !byte(color.g) || !byte(color.b))
    throw new Error("不正なキャラクターデータです。");
  if (!Array.isArray(stage.characters) || stage.characters.length < 1 || stage.characters.length > 9)
    throw new Error("不正なキャラクターデータです。");
  const used = { "manifest.json": true, "stage.json": true };
  const ordered = stage.characters.slice().sort((a, b) => a.slot - b.slot);
  for (let i = 0; i < ordered.length; i++) {
    const character = ordered[i];
    const file = "characters/character_" + String(i + 1).padStart(3, "0") + ".png";
    if (!character || character.slot !== i + 1 || character.file !== file)
      throw new Error("不正なキャラクターデータです。");
    if (!plain(character.name, 20, false) || ATTRIBUTES.indexOf(character.attribute) < 0)
      throw new Error("不正なキャラクターデータです。");
    if (SIZES.indexOf(character.size) < 0)
      throw new Error("不正なキャラクターデータです。");
    if (!Number.isInteger(character.level) || character.level < 1 || character.level > LEVEL_MAX)
      throw new Error("不正なキャラクターデータです。");
    if (!Number.isInteger(character.fusionCount) || character.fusionCount < 0 || character.fusionCount > FUSION_MAX)
      throw new Error("不正なキャラクターデータです。");
    if (!Number.isInteger(character.spd) || character.spd < 0 || character.spd > 255)
      throw new Error("不正なキャラクターデータです。");
    if (!stat(character.hp) || !stat(character.atk) || !stat(character.def) || !stat(character.luc) || !stat(character.obs))
      throw new Error("不正なキャラクターデータです。");
    if (manifest.formatVersion >= 2) {
      if (!Number.isInteger(character.sourceId) || character.sourceId < 10001 || character.sourceId >= 20000)
        throw new Error("不正なキャラクターデータです。");
      for (let j = 0; j < i; j++) {
        if (ordered[j].sourceId === character.sourceId)
          throw new Error("不正なキャラクターデータです。");
      }
    }
    if (manifest.formatVersion >= 3) {
      if (!Number.isInteger(character.cell) || character.cell < 1 || character.cell > 9)
        throw new Error("不正なキャラクターデータです。");
      for (let j = 0; j < i; j++) {
        if (ordered[j].cell === character.cell)
          throw new Error("不正なキャラクターデータです。");
      }
    }
    const png = files[file];
    if (!png || png.length > MAX_PNG || !(await pngDecodable(png, character.size)))
      throw new Error("不正なキャラクターデータです。");
    used[file] = true;
  }
  for (let i = 0; i < names.length; i++) {
    if (!used[names[i]])
      throw new Error("対応していないファイル形式です。");
  }
  const hash = await contentHash(stage, files, manifest.formatVersion);
  if (hash !== manifest.contentHash)
    throw new Error("ファイルが破損しています。");
  return manifest;
}

async function contentHash(stage, files, formatVersion) {
  const ordered = stage.characters.slice().sort((a, b) => a.slot - b.slot);
  const parts = [new TextEncoder().encode(stageJson(stage, ordered, formatVersion))];
  for (let i = 0; i < ordered.length; i++) {
    parts.push(new TextEncoder().encode(ordered[i].file + "\n"));
    parts.push(files[ordered[i].file]);
  }
  const digest = await crypto.subtle.digest("SHA-256", concat(parts));
  return hex(new Uint8Array(digest));
}

function stageJson(stage, ordered, formatVersion) {
  let json = "{\"background\":" + quote(stage.background) + ",\"characters\":[";
  for (let i = 0; i < ordered.length; i++) {
    if (i > 0)
      json += ",";
    const c = ordered[i];
    json += "{\"atk\":" + c.atk + ",\"attribute\":" + quote(c.attribute);
    if (formatVersion >= 3)
      json += ",\"cell\":" + c.cell;
    json += ",\"def\":" + c.def
      + ",\"file\":" + quote(c.file) + ",\"fusionCount\":" + c.fusionCount + ",\"hp\":" + c.hp
      + ",\"level\":" + c.level + ",\"luc\":" + c.luc + ",\"name\":" + quote(c.name);
    if (c.noEnemyFlip)
      json += ",\"noEnemyFlip\":true";
    json += ",\"obs\":" + c.obs + ",\"size\":" + c.size + ",\"slot\":" + c.slot;
    if (formatVersion >= 2)
      json += ",\"sourceId\":" + c.sourceId;
    json += ",\"spd\":" + c.spd + "}";
  }
  json += "],\"comment\":" + quote(stage.comment) + ",\"floorCount\":" + stage.floorCount
    + ",\"mainColor\":{\"b\":" + stage.mainColor.b + ",\"g\":" + stage.mainColor.g + ",\"r\":" + stage.mainColor.r
    + "},\"name\":" + quote(stage.name) + "}";
  return json;
}

function quote(text) {
  let json = "\"";
  const value = text == null ? "" : String(text);
  for (let i = 0; i < value.length; i++) {
    const code = value.charCodeAt(i);
    if (value[i] === "\"" || value[i] === "\\")
      json += "\\" + value[i];
    else if (code < 32)
      json += "\\u" + code.toString(16).padStart(4, "0");
    else
      json += value[i];
  }
  return json + "\"";
}

async function unzip(bytes) {
  const eocd = findEocd(bytes);
  const count = u16(bytes, eocd + 10);
  if (count < 2 || count > MAX_ENTRIES)
    throw new Error("entries");
  let offset = u32le(bytes, eocd + 16);
  const files = {};
  let total = 0;
  for (let i = 0; i < count; i++) {
    if (u32le(bytes, offset) !== 0x02014b50)
      throw new Error("central");
    const flags = u16(bytes, offset + 8);
    const method = u16(bytes, offset + 10);
    const compressed = u32le(bytes, offset + 20);
    const uncompressed = u32le(bytes, offset + 24);
    const nameLength = u16(bytes, offset + 28);
    const extraLength = u16(bytes, offset + 30);
    const commentLength = u16(bytes, offset + 32);
    const local = u32le(bytes, offset + 42);
    const name = text(bytes.subarray(offset + 46, offset + 46 + nameLength));
    offset += 46 + nameLength + extraLength + commentLength;
    if ((flags & 1) !== 0 || (flags & 8) !== 0 || name.indexOf("..") >= 0 || name.indexOf("\\") >= 0 || name.startsWith("/"))
      throw new Error("path");
    if (method !== 0 && method !== 8)
      throw new Error("method");
    if (uncompressed > MAX_UNCOMPRESSED || compressed > MAX_ZIP)
      throw new Error("size");
    if (compressed > 0 && uncompressed / compressed > MAX_RATIO)
      throw new Error("ratio");
    if (u32le(bytes, local) !== 0x04034b50)
      throw new Error("local");
    const localName = u16(bytes, local + 26);
    const localExtra = u16(bytes, local + 28);
    const start = local + 30 + localName + localExtra;
    const data = bytes.subarray(start, start + compressed);
    const body = method === 0 ? data : await inflate(data, uncompressed);
    if (body.length !== uncompressed)
      throw new Error("length");
    total += body.length;
    if (total > MAX_UNCOMPRESSED)
      throw new Error("total");
    if (files[name])
      throw new Error("duplicate");
    files[name] = body;
  }
  return files;
}

async function inflate(data, expected) {
  const stream = new Blob([data]).stream().pipeThrough(new DecompressionStream("deflate-raw"));
  const reader = stream.getReader();
  const chunks = [];
  let total = 0;
  while (true) {
    const step = await reader.read();
    if (step.done)
      break;
    total += step.value.length;
    if (total > expected || total > MAX_UNCOMPRESSED)
      throw new Error("bomb");
    chunks.push(step.value);
  }
  return concat(chunks);
}

function findEocd(bytes) {
  const start = Math.max(0, bytes.length - 65557);
  for (let i = bytes.length - 22; i >= start; i--) {
    if (bytes[i] === 0x50 && bytes[i + 1] === 0x4b && bytes[i + 2] === 0x05 && bytes[i + 3] === 0x06)
      return i;
  }
  throw new Error("eocd");
}

function plain(value, max, allowEmpty) {
  if (typeof value !== "string" || value.length > max)
    return false;
  if (!allowEmpty && value.length === 0)
    return false;
  for (let i = 0; i < value.length; i++) {
    if (value.charCodeAt(i) < 32)
      return false;
  }
  return true;
}

function byte(value) {
  return Number.isInteger(value) && value >= 0 && value <= 255;
}

function stat(value) {
  return Number.isInteger(value) && value >= 0 && value <= STAT_MAX;
}

function instant(value) {
  return typeof value === "string" && /^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}Z$/.test(value);
}

function compareVersion(left, right) {
  const a = String(left || "").split(".");
  const b = String(right || "").split(".");
  const n = Math.max(a.length, b.length);
  for (let i = 0; i < n; i++) {
    const x = Number(a[i] || 0);
    const y = Number(b[i] || 0);
    if (x !== y)
      return x > y ? 1 : -1;
  }
  return 0;
}

function text(bytes) {
  return new TextDecoder("utf-8", { fatal: true }).decode(bytes);
}

function u16(bytes, offset) {
  return bytes[offset] | (bytes[offset + 1] << 8);
}

function u32le(bytes, offset) {
  return (bytes[offset] | (bytes[offset + 1] << 8) | (bytes[offset + 2] << 16) | (bytes[offset + 3] << 24)) >>> 0;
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

function hex(bytes) {
  let text = "";
  for (let i = 0; i < bytes.length; i++)
    text += bytes[i].toString(16).padStart(2, "0");
  return text;
}

function json(status, message, extra) {
  const body = extra ? Object.assign({ error: message }, extra) : { error: message };
  if (status >= 200 && status < 300 && message === "ok")
    body.ok = true;
  return new Response(JSON.stringify(body), {
    status: status,
    headers: { "Content-Type": "application/json; charset=utf-8" }
  });
}
