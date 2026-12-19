#!/usr/bin/env python3
"""Minimal CSPRNG random username, password, and birthday generator."""

import argparse
import base64
import calendar
from datetime import date, datetime
import hashlib
import json
import os
from pathlib import Path
import secrets
import shutil
import socket
import string
import struct
import subprocess
import sys
import tempfile
import time
from urllib.error import URLError
from urllib.parse import urlparse
from urllib.request import urlopen

FIRST_WORDS = (
    "Amber", "Apex", "Arctic", "Ash", "Astral", "Atomic", "Azure", "Blaze",
    "Bold", "Brave", "Bright", "Brisk", "Bronze", "Calm", "Cedar", "Cinder",
    "Clever", "Cobalt", "Copper", "Coral", "Cosmic", "Crimson", "Crisp", "Cyber",
    "Daring", "Dawn", "Deep", "Delta", "Dusk", "Eager", "Electric", "Ember",
    "Fierce", "Fleet", "Flint", "Frost", "Gilded", "Glacial", "Golden", "Granite",
    "Hidden", "Hollow", "Hunter", "Hyper", "Iron", "Ivory", "Jade", "Keen",
    "Kinetic", "Lively", "Lone", "Lucky", "Lunar", "Mighty", "Misty", "Mystic",
    "Neon", "Nimble", "Noble", "Nordic", "Obsidian", "Onyx", "Opal", "Orbit",
    "Phantom", "Pixel", "Polar", "Prime", "Prism", "Quantum", "Quick", "Quiet",
    "Radiant", "Rapid", "Rebel", "Risky", "Rogue", "Royal", "Ruby", "Rustic",
    "Savage", "Scarlet", "Seeker", "Shadow", "Sharp", "Silent", "Silver", "Slick",
    "Solar", "Sonic", "Steady", "Steel", "Storm", "Stray", "Swift", "Titan",
    "Turbo", "Velvet", "Vivid", "Wild",
)

SECOND_WORDS = (
    "Anchor", "Anvil", "Arrow", "Atlas", "Badger", "Beacon", "Bear", "Blade",
    "Bolt", "Bow", "Bridge", "Brook", "Cafe", "Canyon", "Castle", "Cedar",
    "Cipher", "Claw", "Cloud", "Cobra", "Comet", "Compass", "Condor", "Core",
    "Cove", "Crane", "Crest", "Crow", "Crown", "Dagger", "Drift", "Dune",
    "Eagle", "Echo", "Edge", "Falcon", "Fang", "Field", "Finch", "Flame",
    "Flare", "Forge", "Fox", "Gale", "Gate", "Ghost", "Glade", "Grove",
    "Harbor", "Hawk", "Helm", "Heron", "Horizon", "Hound", "Isle", "Jaguar",
    "Jet", "Keep", "Kite", "Knight", "Lance", "Lantern", "Lark", "Leaf",
    "Lynx", "Mantle", "Meadow", "Mesa", "Meteor", "Mint", "Mirage", "Nova",
    "Oak", "Orchard", "Osprey", "Otter", "Owl", "Peak", "Pebble", "Phoenix",
    "Pike", "Pine", "Port", "Pulse", "Quill", "Raven", "Reef", "Ridge",
    "River", "Scout", "Shield", "Spark", "Spear", "Spire", "Summit", "Talon",
    "Tower", "Trail", "Viper", "Wolf",
)

PASSWORD_SYMBOLS = "!@#$&"
DEFAULT_OUTPUT_FILE = "starshifterproduct.txt"
APP_NAME = "StarShifter"
APP_AUTHOR = "Failure"
APP_VERSION = "1.0.0"

# Verified 2026-12-15 against live https://www.roblox.com/CreateAccount
# (https://roblox.com/signup redirected to https://www.roblox.com/).
ROBLOX_SIGNUP_URL = "https://roblox.com/signup"
ROBLOX_CREATE_ACCOUNT_URL = "https://www.roblox.com/CreateAccount"
ROBLOX_MONTH_VALUES = (
    "Jan", "Feb", "Mar", "Apr", "May", "Jun",
    "Jul", "Aug", "Sep", "Oct", "Nov", "Dec",
)
ROBLOX_SELECTORS = {
    "month": ("#MonthDropdown", 'select[name="birthdayMonth"]'),
    "day": ("#DayDropdown", 'select[name="birthdayDay"]'),
    "year": ("#YearDropdown", 'select[name="birthdayYear"]'),
    "username": ("#signup-username", 'input[name="signupUsername"]'),
    "password": ("#signup-password", 'input[name="signupPassword"]'),
}


def generate_username(digit_count: int = 4) -> str:
    if digit_count < 0 or digit_count > 8:
        raise ValueError("--digits must be between 0 and 8")
    w1 = secrets.choice(FIRST_WORDS)
    w2 = secrets.choice(SECOND_WORDS)
    if digit_count == 0:
        return f"{w1}{w2}"
    suffix = "".join(secrets.choice(string.digits) for _ in range(digit_count))
    return f"{w1}{w2}{suffix}"


def generate_password(length: int = 16, use_symbols: bool = True) -> str:
    pools = [string.ascii_lowercase, string.ascii_uppercase, string.digits]
    if use_symbols:
        pools.append(PASSWORD_SYMBOLS)

    if length < len(pools):
        raise ValueError(f"password length must be at least {len(pools)}")

    chars = [secrets.choice(pool) for pool in pools]
    all_chars = "".join(pools)
    chars.extend(secrets.choice(all_chars) for _ in range(length - len(chars)))

    # Fisher-Yates shuffle using CSPRNG
    for i in range(len(chars) - 1, 0, -1):
        j = secrets.randbelow(i + 1)
        chars[i], chars[j] = chars[j], chars[i]

    return "".join(chars)


def generate_birthday(min_year: int = 1996, max_year: int = 2003) -> date:
    if min_year < 1900 or max_year > 2100 or min_year > max_year:
        raise ValueError("year range must satisfy 1900 <= min-year <= max-year <= 2100")
    year = min_year + secrets.randbelow(max_year - min_year + 1)
    month = 1 + secrets.randbelow(12)
    day = 1 + secrets.randbelow(calendar.monthrange(year, month)[1])
    return date(year, month, day)


def find_chrome_binary(custom_path: str | None = None) -> str | None:
    if custom_path:
        path = Path(custom_path)
        return str(path) if path.is_file() else None

    candidates: list[str] = []
    if sys.platform == "win32":
        for env_var in ("PROGRAMFILES", "PROGRAMFILES(X86)", "LOCALAPPDATA"):
            base = os.environ.get(env_var)
            if base:
                candidates.append(str(Path(base) / "Google" / "Chrome" / "Application" / "chrome.exe"))
        for name in ("chrome.exe", "chrome"):
            found = shutil.which(name)
            if found:
                candidates.append(found)
    elif sys.platform == "darwin":
        candidates.append("/Applications/Google Chrome.app/Contents/MacOS/Google Chrome")
        for name in ("google-chrome", "chromium"):
            found = shutil.which(name)
            if found:
                candidates.append(found)
    else:
        for name in ("google-chrome", "google-chrome-stable", "chromium", "chromium-browser"):
            found = shutil.which(name)
            if found:
                candidates.append(found)

    for candidate in candidates:
        if Path(candidate).is_file():
            return candidate
    return None


def _pick_free_port() -> int:
    with socket.socket(socket.AF_INET, socket.SOCK_STREAM) as sock:
        sock.bind(("127.0.0.1", 0))
        return int(sock.getsockname()[1])


class _CdpWebSocket:
    """Minimal RFC 6455 client for local Chrome DevTools Protocol."""

    _WS_GUID = "258EAFA5-E914-47DA-95CA-C5AB0DC85B11"

    def __init__(self, ws_url: str, timeout: float = 20.0) -> None:
        parsed = urlparse(ws_url)
        if parsed.scheme != "ws" or not parsed.hostname or not parsed.port:
            raise ValueError(f"unsupported CDP WebSocket URL: {ws_url}")
        self._sock = socket.create_connection((parsed.hostname, parsed.port), timeout=timeout)
        self._sock.settimeout(timeout)
        self._buf = bytearray()
        self._next_id = 1

        path = parsed.path or "/"
        if parsed.query:
            path += f"?{parsed.query}"

        key = base64.b64encode(os.urandom(16)).decode("ascii")
        expected_accept = base64.b64encode(
            hashlib.sha1((key + self._WS_GUID).encode("ascii")).digest()
        ).decode("ascii")

        req = (
            f"GET {path} HTTP/1.1\r\n"
            f"Host: {parsed.hostname}:{parsed.port}\r\n"
            "Upgrade: websocket\r\n"
            "Connection: Upgrade\r\n"
            f"Sec-WebSocket-Key: {key}\r\n"
            "Sec-WebSocket-Version: 13\r\n\r\n"
        )
        self._sock.sendall(req.encode("ascii"))

        while b"\r\n\r\n" not in self._buf:
            chunk = self._sock.recv(4096)
            if not chunk:
                raise ConnectionError("CDP WebSocket handshake closed unexpectedly")
            self._buf.extend(chunk)

        sep = self._buf.index(b"\r\n\r\n")
        header_text = self._buf[:sep].decode("iso-8859-1")
        del self._buf[: sep + 4]

        lines = header_text.split("\r\n")
        if not lines or "101" not in lines[0]:
            raise ConnectionError(f"CDP WebSocket upgrade failed: {lines[0] if lines else 'empty'}")
        headers = {}
        for line in lines[1:]:
            if ":" in line:
                k, v = line.split(":", 1)
                headers[k.strip().lower()] = v.strip()
        if headers.get("sec-websocket-accept") != expected_accept:
            raise ConnectionError("CDP WebSocket accept key mismatch")

    def close(self) -> None:
        try:
            self._send_frame(0x8, b"")
        except OSError:
            pass
        try:
            self._sock.close()
        except OSError:
            pass

    def __enter__(self) -> "_CdpWebSocket":
        return self

    def __exit__(self, *_exc: object) -> None:
        self.close()

    def _recv_exact(self, n: int) -> bytes:
        while len(self._buf) < n:
            chunk = self._sock.recv(max(4096, n - len(self._buf)))
            if not chunk:
                raise EOFError("CDP WebSocket closed")
            self._buf.extend(chunk)
        out = bytes(self._buf[:n])
        del self._buf[:n]
        return out

    def _send_frame(self, opcode: int, payload: bytes) -> None:
        header = bytearray([0x80 | (opcode & 0x0F)])
        length = len(payload)
        if length < 126:
            header.append(0x80 | length)
        elif length < 65536:
            header.append(0x80 | 126)
            header.extend(struct.pack("!H", length))
        else:
            header.append(0x80 | 127)
            header.extend(struct.pack("!Q", length))
        mask = os.urandom(4)
        header.extend(mask)
        masked = bytes(b ^ mask[i & 3] for i, b in enumerate(payload))
        self._sock.sendall(bytes(header) + masked)

    def _recv_text(self) -> str:
        fragments: list[bytes] = []
        while True:
            b1, b2 = self._recv_exact(2)
            fin = bool(b1 & 0x80)
            opcode = b1 & 0x0F
            masked = bool(b2 & 0x80)
            length = b2 & 0x7F
            if length == 126:
                length = struct.unpack("!H", self._recv_exact(2))[0]
            elif length == 127:
                length = struct.unpack("!Q", self._recv_exact(8))[0]
            mask = self._recv_exact(4) if masked else b""
            data = self._recv_exact(length)
            if masked:
                data = bytes(b ^ mask[i & 3] for i, b in enumerate(data))

            if opcode == 0x9:  # Ping
                self._send_frame(0xA, data)
                continue
            if opcode == 0xA:  # Pong
                continue
            if opcode == 0x8:  # Close
                raise EOFError("CDP WebSocket received close frame")
            if opcode in (0x1, 0x0):
                fragments.append(data)
                if fin:
                    return b"".join(fragments).decode("utf-8")

    def call(self, method: str, params: dict | None = None) -> dict:
        msg_id = self._next_id
        self._next_id += 1
        payload = json.dumps({"id": msg_id, "method": method, "params": params or {}}).encode("utf-8")
        self._send_frame(0x1, payload)
        while True:
            msg = json.loads(self._recv_text())
            if msg.get("id") == msg_id:
                if "error" in msg:
                    raise RuntimeError(f"CDP {method} failed: {msg['error']}")
                return msg.get("result", {})


def _wait_for_cdp_page_ws(port: int, target_host: str, timeout: float = 15.0) -> str:
    deadline = time.monotonic() + timeout
    last_err: Exception | None = None
    while time.monotonic() < deadline:
        for endpoint in ("/json/list", "/json"):
            try:
                with urlopen(f"http://127.0.0.1:{port}{endpoint}", timeout=2.0) as resp:
                    targets = json.loads(resp.read().decode("utf-8"))
                pages = [
                    t for t in targets
                    if t.get("type") == "page" and t.get("webSocketDebuggerUrl")
                ]
                for page in pages:
                    if target_host and target_host in (page.get("url") or "").lower():
                        return str(page["webSocketDebuggerUrl"])
                if pages:
                    return str(pages[0]["webSocketDebuggerUrl"])
            except (URLError, OSError, ValueError) as exc:
                last_err = exc
        time.sleep(0.2)
    raise RuntimeError(f"Chrome DevTools endpoint did not become ready on port {port}: {last_err}")


def _is_transient_cdp_context_error(msg: str) -> bool:
    low = msg.lower()
    return (
        "execution context was destroyed" in low
        or "cannot find context" in low
        or "cannot find default execution context" in low
        or "inspected target navigated" in low
        or "unique context id not found" in low
    )


def _eval_js_with_retry(
    ws: _CdpWebSocket,
    expression: str,
    timeout: float = 25.0,
) -> dict:
    """Evaluate async JS over CDP, retrying cleanly if navigation destroys the execution context."""
    deadline = time.monotonic() + timeout
    last_err: Exception | None = None
    while time.monotonic() < deadline:
        try:
            res = ws.call(
                "Runtime.evaluate",
                {
                    "expression": expression,
                    "awaitPromise": True,
                    "returnByValue": True,
                },
            )
            exc = res.get("exceptionDetails")
            if exc:
                text = json.dumps(exc)
                if _is_transient_cdp_context_error(text):
                    time.sleep(0.35)
                    continue
                raise RuntimeError(f"CDP JS exception: {text}")
            return res
        except RuntimeError as err:
            if _is_transient_cdp_context_error(str(err)):
                last_err = err
                time.sleep(0.35)
                continue
            raise
    raise RuntimeError(f"CDP Runtime.evaluate timed out during navigation: {last_err}")


def _build_roblox_probe_js() -> str:
    return """(async () => {
  const isVisible = (el) => {
    if (!el) return false;
    const r = el.getBoundingClientRect();
    return r.width > 0 && r.height > 0;
  };
  const deadline = Date.now() + 6000;
  while (Date.now() < deadline) {
    const u = document.querySelector('#signup-username, input[name="signupUsername"], input[autocomplete="signup-username"], input[autocomplete="username"]');
    const p = document.querySelector('#signup-password, input[name="signupPassword"], input[type="password"]');
    const m = document.querySelector('#MonthDropdown, select[name="birthdayMonth"]');
    if (isVisible(u) || isVisible(p) || isVisible(m)) {
      return { hasForm: true, url: location.href, host: location.hostname, path: location.pathname };
    }
    if (document.readyState === 'complete') {
      const h = (location.hostname || '').toLowerCase();
      const path = (location.pathname || '').toLowerCase();
      if (h.includes('roblox.com') && !path.includes('createaccount') && !path.includes('signup')) {
        return { hasForm: false, url: location.href, host: location.hostname, path: location.pathname };
      }
    }
    await new Promise(r => setTimeout(r, 150));
  }
  return { hasForm: false, url: location.href, host: location.hostname, path: location.pathname };
})()"""


def _build_roblox_fill_js(username: str, password: str, birthday: date) -> str:
    payload = {
        "month": ROBLOX_MONTH_VALUES[birthday.month - 1],
        "monthIndex": birthday.month,
        "day": f"{birthday.day:02d}",
        "dayNum": str(birthday.day),
        "year": f"{birthday.year:04d}",
        "username": username,
        "password": password,
        "selectors": ROBLOX_SELECTORS,
    }
    return f"""(async (cfg) => {{
  const sleep = (ms) => new Promise(r => setTimeout(r, ms));

  const isVisible = (el) => {{
    if (!el || el.disabled) return false;
    const r = el.getBoundingClientRect();
    return r.width > 0 && r.height > 0;
  }};

  const pickVisible = (list) => {{
    for (const sel of list) {{
      for (const el of document.querySelectorAll(sel)) {{
        if (isVisible(el)) return el;
      }}
    }}
    return null;
  }};

  const findSelectByOptions = (kind) => {{
    for (const sel of document.querySelectorAll('select')) {{
      if (!isVisible(sel) || sel.options.length < 10) continue;
      const vals = Array.from(sel.options).map(o => (o.value || '').trim().toLowerCase());
      const texts = Array.from(sel.options).map(o => (o.text || '').trim().toLowerCase());
      if (kind === 'month' && (vals.includes('jan') || texts.some(t => t === 'january'))) return sel;
      if (kind === 'day' && (vals.includes('01') || vals.includes('1')) && (vals.includes('28') || vals.includes('31'))) return sel;
      if (kind === 'year' && vals.includes('2000') && vals.includes('1996')) return sel;
    }}
    return null;
  }};

  const findFields = () => {{
    const month = pickVisible(cfg.selectors.month) || findSelectByOptions('month');
    const day = pickVisible(cfg.selectors.day) || findSelectByOptions('day');
    const year = pickVisible(cfg.selectors.year) || findSelectByOptions('year');
    const username = pickVisible([
      ...cfg.selectors.username,
      'input[autocomplete="signup-username"]',
      'input[autocomplete="username"]',
      'input[placeholder*="real name" i]',
      'input[placeholder*="username" i]',
      'input[aria-label*="username" i]',
    ]);
    const password = pickVisible([
      ...cfg.selectors.password,
      'input[autocomplete="new-password"]',
      'input[type="password"]',
    ]);
    return {{ month, day, year, username, password }};
  }};

  const setReactValue = (el, targetVal) => {{
    const proto = el.tagName === 'SELECT'
      ? HTMLSelectElement.prototype
      : HTMLInputElement.prototype;
    const setter = Object.getOwnPropertyDescriptor(proto, 'value')?.set;
    const prev = el.value;
    el.focus();
    if (setter) {{
      setter.call(el, targetVal);
    }} else {{
      el.value = targetVal;
    }}
    if (el._valueTracker) {{
      el._valueTracker.setValue(prev);
    }}
    el.dispatchEvent(new Event('input', {{ bubbles: true }}));
    el.dispatchEvent(new Event('change', {{ bubbles: true }}));
    el.dispatchEvent(new Event('blur', {{ bubbles: true }}));
    return el.value === targetVal;
  }};

  const resolveOptionValue = (sel, candidates) => {{
    const opts = Array.from(sel.options || []);
    for (const cand of candidates) {{
      const low = String(cand).toLowerCase();
      const exact = opts.find(o => !o.disabled && String(o.value).toLowerCase() === low);
      if (exact) return exact.value;
    }}
    for (const cand of candidates) {{
      const low = String(cand).toLowerCase();
      const byText = opts.find(o => !o.disabled && (o.text || '').trim().toLowerCase().startsWith(low));
      if (byText) return byText.value;
    }}
    return candidates[0];
  }};

  const findNextStepButton = () => {{
    const allowed = new Set(['continue', 'next']);
    for (const btn of document.querySelectorAll('button, input[type="button"], input[type="submit"]')) {{
      if (!isVisible(btn)) continue;
      const txt = (btn.innerText || btn.textContent || btn.value || '').trim().toLowerCase();
      if (allowed.has(txt)) return btn;
    }}
    return null;
  }};

  const mCands = [cfg.month, String(cfg.monthIndex).padStart(2, '0'), String(cfg.monthIndex)];
  const dCands = [cfg.day, cfg.dayNum];

  const fillStepFields = async (els, want) => {{
    const filled = {{}};
    for (let attempt = 0; attempt < 3; attempt++) {{
      if (want.year && els.year) {{
        filled.year = setReactValue(els.year, resolveOptionValue(els.year, [cfg.year]));
        await sleep(80);
      }}
      if (want.month && els.month) {{
        filled.month = setReactValue(els.month, resolveOptionValue(els.month, mCands));
        await sleep(80);
      }}
      if (want.day && els.day) {{
        filled.day = setReactValue(els.day, resolveOptionValue(els.day, dCands));
        await sleep(80);
      }}
      if (want.username && els.username) {{
        filled.username = setReactValue(els.username, cfg.username);
        await sleep(80);
      }}
      if (want.password && els.password) {{
        filled.password = setReactValue(els.password, cfg.password);
        await sleep(80);
      }}

      await sleep(180);
      const ok =
        (!want.year || (els.year && els.year.value === resolveOptionValue(els.year, [cfg.year]))) &&
        (!want.month || (els.month && els.month.value === resolveOptionValue(els.month, mCands))) &&
        (!want.day || (els.day && els.day.value === resolveOptionValue(els.day, dCands))) &&
        (!want.username || (els.username && els.username.value === cfg.username)) &&
        (!want.password || (els.password && els.password.value === cfg.password));
      if (ok) return {{ ok: true, filled, attempts: attempt + 1 }};
    }}
    return {{ ok: false, filled, attempts: 3 }};
  }};

  // Wait for either single-step UI, multi-step Step 1 (birthday+username), or multi-step Step 2 (password)
  const deadline = Date.now() + 20000;
  let els = findFields();
  let mode = null;
  while (Date.now() < deadline) {{
    if (document.readyState !== 'loading') {{
      els = findFields();
      const bdayReady = els.month && els.day && els.year
        && els.month.options.length > 1
        && els.day.options.length > 1
        && els.year.options.length > 1;
      if (bdayReady && els.username && els.password) {{
        mode = 'single_step';
        break;
      }}
      if (bdayReady && els.username && !els.password) {{
        await sleep(400);
        els = findFields();
        mode = els.password ? 'single_step' : 'multi_step_1';
        break;
      }}
      if (!els.username && !els.month && els.password) {{
        mode = 'multi_step_2';
        break;
      }}
    }}
    await sleep(200);
  }}

  await sleep(250);

  if (mode === 'single_step') {{
    const r = await fillStepFields(els, {{ year: true, month: true, day: true, username: true, password: true }});
    return {{ ok: r.ok, mode, url: location.href, missing: [], filled: r.filled, attempts: r.attempts }};
  }}

  if (mode === 'multi_step_2') {{
    const r = await fillStepFields(els, {{ password: true }});
    return {{ ok: r.ok, mode, url: location.href, missing: [], filled: r.filled, attempts: r.attempts }};
  }}

  if (mode === 'multi_step_1') {{
    const r1 = await fillStepFields(els, {{ year: true, month: true, day: true, username: true }});
    const combined = Object.assign({{}}, r1.filled);
    if (!r1.ok) {{
      return {{ ok: false, mode, url: location.href, missing: ['step1_verify'], filled: combined, attempts: r1.attempts }};
    }}

    // Wait briefly for Continue/Next button to enable, then advance to Password step (never click Sign Up / Add password)
    const nextDeadline = Date.now() + 6000;
    let clickedNext = false;
    while (Date.now() < nextDeadline) {{
      const nextBtn = findNextStepButton();
      if (nextBtn) {{
        nextBtn.click();
        clickedNext = true;
        break;
      }}
      await sleep(200);
    }}

    if (!clickedNext) {{
      return {{ ok: false, mode, url: location.href, missing: ['next_button'], filled: combined, attempts: r1.attempts }};
    }}

    // Wait for Step 2 Password input to mount, then fill without clicking "Add password"
    const step2Deadline = Date.now() + 12000;
    let passEl = null;
    while (Date.now() < step2Deadline) {{
      const cur = findFields();
      if (cur.password) {{
        passEl = cur.password;
        break;
      }}
      await sleep(200);
    }}

    if (!passEl) {{
      return {{ ok: false, mode: 'multi_step_2', url: location.href, missing: ['password'], filled: combined, attempts: r1.attempts }};
    }}

    await sleep(200);
    const r2 = await fillStepFields({{ password: passEl }}, {{ password: true }});
    Object.assign(combined, r2.filled);
    return {{ ok: r2.ok, mode: 'multi_step', url: location.href, missing: [], filled: combined, attempts: r1.attempts + r2.attempts }};
  }}

  const missing = Object.entries(els).filter(([, v]) => !v).map(([k]) => k);
  return {{ ok: false, mode: 'unknown', url: location.href, missing, filled: {{}}, attempts: 0 }};
}})({json.dumps(payload)})"""


def open_roblox_signup_incognito(
    username: str,
    password: str,
    birthday: date,
    chrome_path: str | None = None,
    signup_url: str = ROBLOX_SIGNUP_URL,
    extra_chrome_args: list[str] | None = None,
) -> dict:
    """Launch incognito Chrome, navigate to Roblox signup, and fill fields without submitting."""
    binary = find_chrome_binary(chrome_path)
    if not binary:
        raise FileNotFoundError(
            "Google Chrome not found; install Chrome or pass --chrome-path"
        )

    port = _pick_free_port()
    user_data_dir = tempfile.mkdtemp(prefix="starshifter-chrome-")
    cmd = [
        binary,
        "--incognito",
        f"--remote-debugging-port={port}",
        f"--user-data-dir={user_data_dir}",
        "--no-first-run",
        "--no-default-browser-check",
    ]
    if extra_chrome_args:
        cmd.extend(extra_chrome_args)
    cmd.append(signup_url)

    popen_kwargs: dict = {
        "stdout": subprocess.DEVNULL,
        "stderr": subprocess.DEVNULL,
    }
    if sys.platform == "win32":
        popen_kwargs["creationflags"] = (
            getattr(subprocess, "DETACHED_PROCESS", 0)
            | getattr(subprocess, "CREATE_NEW_PROCESS_GROUP", 0)
        )
    else:
        popen_kwargs["start_new_session"] = True

    proc = subprocess.Popen(cmd, **popen_kwargs)
    target_host = (urlparse(signup_url).hostname or "").lower()
    ws_url = _wait_for_cdp_page_ws(port, target_host, timeout=20.0)

    with _CdpWebSocket(ws_url, timeout=35.0) as ws:
        ws.call("Page.enable")
        ws.call("Runtime.enable")

        probe_res = _eval_js_with_retry(ws, _build_roblox_probe_js(), timeout=15.0)
        probe_val = (probe_res.get("result") or {}).get("value") or {}
        if (
            not probe_val.get("hasForm")
            and "roblox.com" in str(probe_val.get("host", "")).lower()
            and "createaccount" not in str(probe_val.get("path", "")).lower()
        ):
            ws.call("Page.navigate", {"url": ROBLOX_CREATE_ACCOUNT_URL})
            time.sleep(0.8)

        fill_res = _eval_js_with_retry(
            ws, _build_roblox_fill_js(username, password, birthday), timeout=30.0
        )
        value = (fill_res.get("result") or {}).get("value")
        if not isinstance(value, dict):
            raise RuntimeError(f"unexpected CDP autofill response: {fill_res}")
        value["pid"] = proc.pid
        return value


def parse_args(argv: list[str] | None = None) -> argparse.Namespace:
    parser = argparse.ArgumentParser(
        description=f"{APP_NAME} by {APP_AUTHOR} v{APP_VERSION} - Generate random username, password, and birthday entries."
    )
    parser.add_argument(
        "-n",
        "--count",
        type=int,
        default=None,
        help="number of entries to generate; 0 auto-loops until Ctrl+C (default: 0, or 1 with --roblox-signup)",
    )
    parser.add_argument(
        "--delay",
        type=float,
        default=1.0,
        help="seconds between generated entries in loop (default: 1.0)",
    )
    parser.add_argument(
        "--digits",
        type=int,
        default=4,
        help="trailing digits on username, 0..8 (default: 4)",
    )
    parser.add_argument(
        "--pass-len", type=int, default=16, help="password length, >= 4 (default: 16)"
    )
    parser.add_argument(
        "--min-year", type=int, default=1996, help="minimum birthday year (default: 1996)"
    )
    parser.add_argument(
        "--max-year", type=int, default=2003, help="maximum birthday year (default: 2003)"
    )
    parser.add_argument(
        "--no-symbols", action="store_true", help="exclude symbols (!@#$&) from passwords"
    )
    parser.add_argument(
        "-o",
        "--out",
        type=str,
        default=None,
        help=f"output file path (default: {DEFAULT_OUTPUT_FILE} next to script)",
    )
    parser.add_argument(
        "--roblox-signup",
        action="store_true",
        help="open incognito Chrome to https://roblox.com/signup and fill username, password, and birthday without submitting",
    )
    parser.add_argument(
        "--chrome-path",
        type=str,
        default=None,
        help="explicit path to Chrome/Chromium executable for --roblox-signup",
    )
    parser.add_argument(
        "--signup-url",
        type=str,
        default=ROBLOX_SIGNUP_URL,
        help=f"signup URL to open with --roblox-signup (default: {ROBLOX_SIGNUP_URL})",
    )
    return parser.parse_args(argv)


def resolve_output_path(custom_path: str | None) -> Path:
    if not custom_path:
        return Path(__file__).resolve().parent / DEFAULT_OUTPUT_FILE
    return Path(custom_path).resolve()


def main(argv: list[str] | None = None) -> int:
    args = parse_args(argv)
    count = args.count if args.count is not None else (1 if args.roblox_signup else 0)
    if count < 0:
        print("error: --count must be 0 (infinite) or >= 1", file=sys.stderr)
        return 2
    if args.delay < 0:
        print("error: --delay must be >= 0", file=sys.stderr)
        return 2
    if args.digits < 0 or args.digits > 8:
        print("error: --digits must be between 0 and 8", file=sys.stderr)
        return 2
    if args.min_year < 1900 or args.max_year > 2100 or args.min_year > args.max_year:
        print("error: year range must satisfy 1900 <= --min-year <= --max-year <= 2100", file=sys.stderr)
        return 2
    min_pass_len = 3 if args.no_symbols else 4
    if args.pass_len < min_pass_len:
        print(f"error: password length must be at least {min_pass_len}", file=sys.stderr)
        return 2

    out_path = resolve_output_path(args.out)
    try:
        out_path.parent.mkdir(parents=True, exist_ok=True)
    except OSError as exc:
        print(f"error: failed creating output directory: {exc}", file=sys.stderr)
        return 1

    generated = 0
    try:
        with out_path.open("a", encoding="utf-8", newline="\n") as fh:
            print(f"Saving to: {out_path}", flush=True)
            while True:
                username = generate_username(args.digits)
                password = generate_password(args.pass_len, use_symbols=not args.no_symbols)
                birthday = generate_birthday(args.min_year, args.max_year)
                created_at = datetime.now().strftime("%Y-%m-%d %H:%M:%S")

                fh.write(f"{created_at} | {username}:{password}:{birthday.isoformat()}\n")
                fh.flush()

                print(flush=True)
                print(f"Created:  {created_at}", flush=True)
                print(f"Username: {username}", flush=True)
                print(f"Password: {password}", flush=True)
                print(f"Birthday: {birthday.strftime('%B %d, %Y')}", flush=True)

                if args.roblox_signup:
                    try:
                        fill_result = open_roblox_signup_incognito(
                            username=username,
                            password=password,
                            birthday=birthday,
                            chrome_path=args.chrome_path,
                            signup_url=args.signup_url,
                        )
                        if fill_result.get("ok"):
                            print(
                                f"Chrome:   Filled {fill_result.get('url')} (Create Account NOT clicked)",
                                flush=True,
                            )
                        else:
                            print(
                                f"Chrome:   Partial fill on {fill_result.get('url')} "
                                f"(missing={fill_result.get('missing')}, filled={fill_result.get('filled')})",
                                file=sys.stderr,
                                flush=True,
                            )
                    except Exception as exc:
                        print(f"error: Chrome signup autofill failed: {exc}", file=sys.stderr, flush=True)
                        return 1

                generated += 1

                if count > 0 and generated >= count:
                    break
                if args.delay > 0:
                    time.sleep(args.delay)
    except OSError as exc:
        print(f"error: failed writing output file: {exc}", file=sys.stderr)
        return 1
    except KeyboardInterrupt:
        return 0

    return 0


if __name__ == "__main__":
    raise SystemExit(main())
