// "Marilog for Claude": the small program that Claude starts on the user's computer.
// Claude brings Node with it, so this one file runs on Windows, macOS and Linux and the user installs nothing else.
// Only what Node itself has: no packages, no build. ClaudePackage.cs puts it in the .mcpb file.
//
// It talks to Claude in MCP: one JSON message per line on standard input and output.
// The two settings come from the installation in Claude: MARILOG_ADDRESS and MARILOG_KEY.
"use strict";

const fs = require("node:fs/promises");
const os = require("node:os");
const path = require("node:path");
const tls = require("node:tls");
const { StringDecoder } = require("node:string_decoder");
const { version } = require("../manifest.json");

const address = (process.env.MARILOG_ADDRESS ?? "").trim().replace(/\/+$/, "");
const key = (process.env.MARILOG_KEY ?? "").trim();

// A longer answer would fill Claude's memory: it is cut, and Claude is told to ask for less.
const MAX_TEXT = 60_000;
const TIMEOUT = 5 * 60_000;

const INSTRUCTIONS = `Marilog is the company's maritime ERP: documents (invoices), payments, SWIFT transfers, vessels, voyages, laytime, crew, companies, certificates.
You work in it through its API, as the signed-in user and with that user's permissions.
- Before using an endpoint for the first time, read it with api_docs. Never guess a path or a field.
- Records point to each other by id. Find the id by searching for the name; if there is no clear match, ask the user.
- Answers leave out empty fields: a field in api_docs that is missing from an answer is null or an empty list.
- Prefer filters and paging (page, pageSize) to reading everything.
- A saved SWIFT transfer can't be edited, so be sure of its companies, amount and currency first.
- Speak to the user in their language, with names rather than ids or technical terms.`;

// The two tools Claude sees: read how the API works, and use it.
const TOOLS = [
  {
    name: "api_docs",
    title: "Read how Marilog works",
    description: "Describes Marilog's API. Without search: its areas. With an area (\"documents\"): its endpoints. With one endpoint (\"POST api/documents\"): every field.",
    inputSchema: {
      type: "object",
      properties: {
        search: { type: "string", description: "Words from the path, or one endpoint with its method." }
      }
    },
    annotations: { readOnlyHint: true, openWorldHint: false }
  },
  {
    name: "api_call",
    title: "Work in Marilog",
    description: "Sends one request to Marilog's API and returns the answer. A file in the answer is saved in the user's Downloads folder.",
    inputSchema: {
      type: "object",
      properties: {
        method: { type: "string", enum: ["GET", "POST", "PUT", "PATCH", "DELETE"] },
        path: { type: "string", description: "With its query string, e.g. api/vessels?page=1&pageSize=20" },
        body: { description: "The JSON body. With files: the other form fields, as an object." },
        files: { type: "array", items: { type: "string" }, description: "Full paths of files on the user's computer to upload." }
      },
      required: ["method", "path"]
    },
    annotations: { readOnlyHint: false, destructiveHint: true, openWorldHint: false }
  }
];

const CONTENT_TYPES = {
  ".pdf": "application/pdf",
  ".jpg": "image/jpeg",
  ".jpeg": "image/jpeg",
  ".png": "image/png",
  ".docx": "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
  ".xlsx": "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
  ".txt": "text/plain"
};

// ---------- Marilog ----------

// Node trusts only its own list of certificate authorities. The computer's list is added,
// for companies whose network has its own. An older Node cannot, and works with its own list.
function trustComputerCertificates() {
  try {
    tls.setDefaultCACertificates([...tls.getCACertificates("default"), ...tls.getCACertificates("system")]);
  } catch { }
}

// Sends one request with the user's key. Returns { ok, text }.
async function send(method, apiPath, body, files) {
  if (!address || !key)
    return failed("The Marilog address or key is missing. Copy both from the Connect Claude page in Marilog into this extension's settings.");

  method = method.toUpperCase();
  const request = { method, headers: { Authorization: `Bearer ${key}` }, signal: AbortSignal.timeout(TIMEOUT) };
  if (files?.length) {
    request.body = await form(body, files);
  } else if (body != null && method !== "GET") {
    request.headers["Content-Type"] = "application/json";
    request.body = jsonText(body);
  }

  // Always this Marilog: the key never goes to another address.
  const url = `${address}/${apiPath.replace(/^\/+/, "")}`;
  try {
    return await read(await fetch(url, request));
  } catch (error) {
    if (error.name === "TimeoutError")
      return failed("Marilog took longer than 5 minutes to answer.");
    // fetch hides the reason in "cause".
    if (error instanceof TypeError)
      return failed(`Marilog did not answer at ${address}. Check that it is running and that the address is right. (${error.cause?.message || error.cause?.code || error.message})`);
    throw error;
  }
}

async function read(response) {
  const type = (response.headers.get("content-type") ?? "").split(";")[0].trim().toLowerCase();

  // An unknown address gets Marilog's web page instead of an answer.
  if (type === "text/html")
    return failed("There is no such endpoint. Find the right path with api_docs.");

  if (response.ok && type && !type.includes("json") && !type.startsWith("text/"))
    return { ok: true, text: `File saved: ${await save(response)}` };

  let text = await response.text();
  if (type.includes("json"))
    text = shorten(text);
  if (text.length > MAX_TEXT)
    text = text.slice(0, MAX_TEXT) + "\n\n[Cut: the answer is too long. Ask for less with filters or paging.]";

  return response.ok
    ? { ok: true, text: text || "Done." }
    : failed(`${response.status} ${response.statusText}\n${text}`);
}

// Empty fields say nothing and use up Claude's limit: they are left out (INSTRUCTIONS tells Claude so).
// Of a successful { success, data, message } only the data is kept.
function shorten(text) {
  let answer;
  try {
    answer = JSON.parse(text);
  } catch {
    return text;
  }

  if (answer?.success === true && "data" in answer && answer.message == null)
    answer = answer.data;

  removeEmpty(answer);
  return JSON.stringify(answer);
}

function removeEmpty(node) {
  if (Array.isArray(node)) {
    node.forEach(removeEmpty);
  } else if (isObject(node)) {
    for (const [name, value] of Object.entries(node)) {
      removeEmpty(value);
      if (value === null || (typeof value === "object" && Object.keys(value).length === 0))
        delete node[name];
    }
  }
}

// Sometimes the body arrives as text that holds the JSON.
function jsonText(body) {
  return typeof body === "string" && /^\s*[{[]/.test(body) ? body : JSON.stringify(body);
}

async function form(body, files) {
  const data = new FormData();
  const fields = body == null ? null : JSON.parse(jsonText(body));
  for (const [name, value] of Object.entries(isObject(fields) ? fields : {})) {
    if (value !== null)
      data.append(name, typeof value === "string" ? value : JSON.stringify(value));
  }

  for (const file of files) {
    const type = CONTENT_TYPES[path.extname(file).toLowerCase()] ?? "application/octet-stream";
    data.append("Files", new Blob([await fs.readFile(file)], { type }), path.basename(file));
  }
  return data;
}

async function save(response) {
  const { name, ext } = path.parse(fileName(response.headers.get("content-disposition") ?? ""));
  const content = Buffer.from(await response.arrayBuffer());

  const folder = path.join(os.homedir(), "Downloads");
  await fs.mkdir(folder, { recursive: true });

  // Never over an existing file: "invoice (2).pdf".
  for (let i = 1; ; i++) {
    const file = path.join(folder, i === 1 ? name + ext : `${name} (${i})${ext}`);
    try {
      await fs.writeFile(file, content, { flag: "wx" });
      return file;
    } catch (error) {
      if (error.code !== "EEXIST") throw error;
    }
  }
}

// filename*=UTF-8''... holds the full name; filename="..." only its plain letters.
function fileName(disposition) {
  const full = /filename\*\s*=\s*UTF-8''([^;]+)/i.exec(disposition)?.[1];
  const plain = /filename\s*=\s*(?:"([^"]*)"|([^;]+))/i.exec(disposition);
  const name = full ? decodeURIComponent(full.trim()) : (plain?.[1] ?? plain?.[2] ?? "").trim();

  // Only a name, never a folder, and only letters that every system accepts.
  return name.split(/[\\/]/).pop().replace(/[<>:"|?*\x00-\x1f]/g, "_").replace(/^\.+$/, "") || "marilog-file";
}

const failed = text => ({ ok: false, text });
const isObject = value => value !== null && typeof value === "object" && !Array.isArray(value);

// ---------- Claude ----------

async function callTool(call) {
  const args = call?.arguments ?? {};
  let answer;
  try {
    switch (call?.name) {
      case "api_docs":
        answer = await send("GET", `api/claude/docs?search=${encodeURIComponent(args.search ?? "")}`);
        break;
      case "api_call":
        answer = await send(args.method ?? "GET", args.path ?? "", args.body, args.files);
        break;
      default:
        answer = failed("Unknown tool.");
    }
  } catch (error) {
    // Claude reads the reason and can correct the call or tell the user.
    answer = failed(error.message);
  }
  return { content: [{ type: "text", text: answer.text }], isError: !answer.ok };
}

function initialize(params) {
  return {
    protocolVersion: params?.protocolVersion ?? "2025-06-18",
    capabilities: { tools: {} },
    serverInfo: { name: "marilog", title: "Marilog", version },
    instructions: INSTRUCTIONS
  };
}

async function answerLine(line) {
  let message;
  try {
    message = JSON.parse(line);
  } catch {
    return write({ id: null, error: { code: -32700, message: "Not valid JSON." } });
  }

  // A notification has no id and gets no answer.
  const id = message?.id;
  if (id == null) return;

  switch (message.method) {
    case "initialize": return write({ id, result: initialize(message.params) });
    case "ping": return write({ id, result: {} });
    case "tools/list": return write({ id, result: { tools: TOOLS } });
    case "tools/call": return write({ id, result: await callTool(message.params) });
    default: return write({ id, error: { code: -32601, message: "Unknown method." } });
  }
}

const write = answer => { process.stdout.write(JSON.stringify({ jsonrpc: "2.0", ...answer }) + "\n"); };

trustComputerCertificates();

// The first contact: the Connect Claude page then shows that Claude is connected.
send("GET", "api/claude/check").catch(() => { });

// One message after another, in the order they came. A letter may be split between two chunks: hence the decoder.
const decoder = new StringDecoder("utf8");
let rest = "";
let queue = Promise.resolve();
process.stdin.on("data", chunk => {
  const lines = (rest + decoder.write(chunk)).split("\n");
  rest = lines.pop();
  for (const line of lines) {
    if (line.trim())
      queue = queue.then(() => answerLine(line));
  }
});
