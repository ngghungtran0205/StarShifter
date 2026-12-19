using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

internal static class CredGenerator
{
    private static readonly string[] FirstWords = new string[]
    {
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
        "Turbo", "Velvet", "Vivid", "Wild"
    };

    private static readonly string[] SecondWords = new string[]
    {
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
        "Tower", "Trail", "Viper", "Wolf"
    };

    private const string Lowercase = "abcdefghijklmnopqrstuvwxyz";
    private const string Uppercase = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
    private const string Digits = "0123456789";
    public const string PasswordSymbols = "!@#$&";

    private static int NextInt(RandomNumberGenerator rng, int maxExclusive)
    {
        if (maxExclusive <= 1)
        {
            return 0;
        }
        uint range = (uint)maxExclusive;
        uint limit = uint.MaxValue - (uint.MaxValue % range);
        byte[] buf = new byte[4];
        while (true)
        {
            rng.GetBytes(buf);
            uint val = BitConverter.ToUInt32(buf, 0);
            if (val < limit)
            {
                return (int)(val % range);
            }
        }
    }

    private static char PickChar(RandomNumberGenerator rng, string pool)
    {
        return pool[NextInt(rng, pool.Length)];
    }

    public static string GenerateUsername(RandomNumberGenerator rng, int digitCount)
    {
        string w1 = FirstWords[NextInt(rng, FirstWords.Length)];
        string w2 = SecondWords[NextInt(rng, SecondWords.Length)];
        if (digitCount <= 0)
        {
            return w1 + w2;
        }
        char[] suffix = new char[digitCount];
        for (int i = 0; i < digitCount; i++)
        {
            suffix[i] = Digits[NextInt(rng, Digits.Length)];
        }
        return w1 + w2 + new string(suffix);
    }

    public static string GeneratePassword(RandomNumberGenerator rng, int length, bool useSymbols)
    {
        List<string> pools = new List<string>(4);
        pools.Add(Lowercase);
        pools.Add(Uppercase);
        pools.Add(Digits);
        if (useSymbols)
        {
            pools.Add(PasswordSymbols);
        }
        if (length < pools.Count)
        {
            length = pools.Count;
        }

        char[] chars = new char[length];
        for (int i = 0; i < pools.Count; i++)
        {
            chars[i] = PickChar(rng, pools[i]);
        }

        string allChars = string.Concat(pools.ToArray());
        for (int i = pools.Count; i < length; i++)
        {
            chars[i] = PickChar(rng, allChars);
        }

        for (int i = chars.Length - 1; i > 0; i--)
        {
            int j = NextInt(rng, i + 1);
            char tmp = chars[i];
            chars[i] = chars[j];
            chars[j] = tmp;
        }

        return new string(chars);
    }

    public static DateTime GenerateBirthday(RandomNumberGenerator rng, int minYear, int maxYear)
    {
        if (minYear > maxYear)
        {
            int tmp = minYear;
            minYear = maxYear;
            maxYear = tmp;
        }
        int year = minYear + NextInt(rng, (maxYear - minYear) + 1);
        int month = 1 + NextInt(rng, 12);
        int day = 1 + NextInt(rng, DateTime.DaysInMonth(year, month));
        return new DateTime(year, month, day);
    }
}

internal static class RobloxChromeAutofill
{
    // Verified 2026-12-15 against live https://www.roblox.com/CreateAccount
    // (https://roblox.com/signup redirected to https://www.roblox.com/).
    public const string SignupUrl = "https://roblox.com/signup";
    public const string CreateAccountUrl = "https://www.roblox.com/CreateAccount";

    private static readonly string[] MonthValues = new string[]
    {
        "Jan", "Feb", "Mar", "Apr", "May", "Jun",
        "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"
    };

    public static string FindChromePath()
    {
        List<string> candidates = new List<string>();
        string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        if (!string.IsNullOrEmpty(pf))
        {
            candidates.Add(Path.Combine(pf, "Google", "Chrome", "Application", "chrome.exe"));
        }
        if (!string.IsNullOrEmpty(pf86))
        {
            candidates.Add(Path.Combine(pf86, "Google", "Chrome", "Application", "chrome.exe"));
        }
        if (!string.IsNullOrEmpty(localApp))
        {
            candidates.Add(Path.Combine(localApp, "Google", "Chrome", "Application", "chrome.exe"));
        }

        string[] regKeys = new string[]
        {
            @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\chrome.exe",
            @"HKEY_CURRENT_USER\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\chrome.exe"
        };
        for (int i = 0; i < regKeys.Length; i++)
        {
            try
            {
                object val = Registry.GetValue(regKeys[i], "", null);
                if (val != null)
                {
                    candidates.Add(val.ToString());
                }
            }
            catch
            {
            }
        }

        string pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
        string[] pathDirs = pathEnv.Split(Path.PathSeparator);
        for (int i = 0; i < pathDirs.Length; i++)
        {
            string dir = pathDirs[i].Trim();
            if (dir.Length > 0)
            {
                candidates.Add(Path.Combine(dir, "chrome.exe"));
            }
        }

        for (int i = 0; i < candidates.Count; i++)
        {
            if (!string.IsNullOrEmpty(candidates[i]) && File.Exists(candidates[i]))
            {
                return candidates[i];
            }
        }
        return null;
    }

    private static int PickFreePort()
    {
        TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private static string JsonEscape(string value)
    {
        if (value == null)
        {
            return "null";
        }
        StringBuilder sb = new StringBuilder(value.Length + 8);
        sb.Append('"');
        for (int i = 0; i < value.Length; i++)
        {
            char c = value[i];
            switch (c)
            {
                case '\\': sb.Append("\\\\"); break;
                case '"': sb.Append("\\\""); break;
                case '\b': sb.Append("\\b"); break;
                case '\f': sb.Append("\\f"); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                default:
                    if (c < 0x20)
                    {
                        sb.Append("\\u" + ((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        sb.Append(c);
                    }
                    break;
            }
        }
        sb.Append('"');
        return sb.ToString();
    }

    private static string UnescapeJsonString(string raw)
    {
        return raw.Replace("\\/", "/").Replace("\\\"", "\"").Replace("\\\\", "\\");
    }

    private static async Task<string> WaitForCdpWebSocketUrlAsync(int port, CancellationToken ct)
    {
        DateTime deadline = DateTime.UtcNow.AddSeconds(20);
        string[] endpoints = new string[] { "/json/list", "/json" };
        Regex objRegex = new Regex(@"\{[^{}]*""type""\s*:\s*""page""[^{}]*\}", RegexOptions.Singleline);
        Regex wsRegex = new Regex(@"""webSocketDebuggerUrl""\s*:\s*""([^""]+)""");
        Regex urlRegex = new Regex(@"""url""\s*:\s*""([^""]*)""");

        while (DateTime.UtcNow < deadline)
        {
            ct.ThrowIfCancellationRequested();
            for (int e = 0; e < endpoints.Length; e++)
            {
                try
                {
                    HttpWebRequest req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + port + endpoints[e]);
                    req.Timeout = 2000;
                    Task<WebResponse> respTask = req.GetResponseAsync();
                    Task completed = await Task.WhenAny(respTask, Task.Delay(2000, ct));
                    if (completed != respTask)
                    {
                        try { req.Abort(); } catch { }
                        continue;
                    }
                    using (HttpWebResponse resp = (HttpWebResponse)await respTask)
                    using (Stream stream = resp.GetResponseStream())
                    using (StreamReader reader = new StreamReader(stream, Encoding.UTF8))
                    {
                        string body = await reader.ReadToEndAsync();
                        MatchCollection matches = objRegex.Matches(body);
                        string fallbackWs = null;
                        for (int m = 0; m < matches.Count; m++)
                        {
                            string entry = matches[m].Value;
                            Match wsMatch = wsRegex.Match(entry);
                            if (!wsMatch.Success)
                            {
                                continue;
                            }
                            string wsUrl = UnescapeJsonString(wsMatch.Groups[1].Value);
                            Match urlMatch = urlRegex.Match(entry);
                            if (urlMatch.Success && urlMatch.Groups[1].Value.IndexOf("roblox.com", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                return wsUrl;
                            }
                            if (fallbackWs == null)
                            {
                                fallbackWs = wsUrl;
                            }
                        }
                        if (fallbackWs != null)
                        {
                            return fallbackWs;
                        }
                    }
                }
                catch
                {
                }
            }
            await Task.Delay(200, ct);
        }

        throw new TimeoutException("Chrome DevTools endpoint did not become ready on port " + port + ".");
    }

    private static async Task<string> SendCdpCommandAsync(ClientWebSocket ws, int id, string method, string paramsJson, CancellationToken ct)
    {
        string cmd = "{\"id\":" + id.ToString(CultureInfo.InvariantCulture)
            + ",\"method\":" + JsonEscape(method)
            + ",\"params\":" + paramsJson + "}";
        byte[] sendBytes = Encoding.UTF8.GetBytes(cmd);
        await ws.SendAsync(new ArraySegment<byte>(sendBytes), WebSocketMessageType.Text, true, ct);

        byte[] recvBuf = new byte[16384];
        Regex idRegex = new Regex("\"id\"\\s*:\\s*" + id.ToString(CultureInfo.InvariantCulture) + "(?=[,\\s}])");
        while (true)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                WebSocketReceiveResult result;
                do
                {
                    result = await ws.ReceiveAsync(new ArraySegment<byte>(recvBuf), ct);
                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        throw new IOException("Chrome DevTools WebSocket closed unexpectedly.");
                    }
                    ms.Write(recvBuf, 0, result.Count);
                }
                while (!result.EndOfMessage);

                string msg = Encoding.UTF8.GetString(ms.ToArray());
                if (idRegex.IsMatch(msg))
                {
                    return msg;
                }
            }
        }
    }

    private static bool IsTransientNavError(string cdpResponse)
    {
        return cdpResponse.IndexOf("Execution context was destroyed", StringComparison.OrdinalIgnoreCase) >= 0
            || cdpResponse.IndexOf("Cannot find context", StringComparison.OrdinalIgnoreCase) >= 0
            || cdpResponse.IndexOf("Cannot find default execution context", StringComparison.OrdinalIgnoreCase) >= 0
            || cdpResponse.IndexOf("Unique context id not found", StringComparison.OrdinalIgnoreCase) >= 0
            || cdpResponse.IndexOf("Inspected target navigated", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static async Task<string> EvalJsWithRetryAsync(ClientWebSocket ws, int[] idBox, string expression, int timeoutSeconds, CancellationToken ct)
    {
        DateTime deadline = DateTime.UtcNow.AddSeconds(timeoutSeconds);
        string paramsJson = "{\"expression\":" + JsonEscape(expression) + ",\"awaitPromise\":true,\"returnByValue\":true}";
        while (DateTime.UtcNow < deadline)
        {
            ct.ThrowIfCancellationRequested();
            string resp = await SendCdpCommandAsync(ws, idBox[0]++, "Runtime.evaluate", paramsJson, ct);
            if (IsTransientNavError(resp))
            {
                await Task.Delay(350, ct);
                continue;
            }
            return resp;
        }
        throw new TimeoutException("Timed out waiting for page navigation to settle.");
    }

    private static string BuildProbeJs()
    {
        return "(async () => {"
            + "const isVisible = (el) => { if (!el) return false; const r = el.getBoundingClientRect(); return r.width > 0 && r.height > 0; };"
            + "const deadline = Date.now() + 6000;"
            + "while (Date.now() < deadline) {"
            + "  const u = document.querySelector('#signup-username, input[name=\"signupUsername\"], input[autocomplete=\"signup-username\"], input[autocomplete=\"username\"]');"
            + "  const p = document.querySelector('#signup-password, input[name=\"signupPassword\"], input[type=\"password\"]');"
            + "  const m = document.querySelector('#MonthDropdown, select[name=\"birthdayMonth\"]');"
            + "  if (isVisible(u) || isVisible(p) || isVisible(m)) return 'HAS_FORM';"
            + "  if (document.readyState === 'complete') {"
            + "    const h = (location.hostname || '').toLowerCase();"
            + "    const path = (location.pathname || '').toLowerCase();"
            + "    if (h.indexOf('roblox.com') >= 0 && path.indexOf('createaccount') < 0 && path.indexOf('signup') < 0) return 'NEED_NAV';"
            + "  }"
            + "  await new Promise(r => setTimeout(r, 150));"
            + "}"
            + "const h = (location.hostname || '').toLowerCase();"
            + "const path = (location.pathname || '').toLowerCase();"
            + "if (h.indexOf('roblox.com') >= 0 && path.indexOf('createaccount') < 0) return 'NEED_NAV';"
            + "return 'NO_FORM';"
            + "})()";
    }

    private static string BuildFillJs(string username, string password, DateTime birthday)
    {
        string monthVal = MonthValues[birthday.Month - 1];
        string monthIdx = birthday.Month.ToString(CultureInfo.InvariantCulture);
        string dayVal = birthday.Day.ToString("00", CultureInfo.InvariantCulture);
        string dayNum = birthday.Day.ToString(CultureInfo.InvariantCulture);
        string yearVal = birthday.Year.ToString("0000", CultureInfo.InvariantCulture);

        return "(async (cfg) => {"
            + "const sleep = (ms) => new Promise(r => setTimeout(r, ms));"
            + "const isVisible = (el) => { if (!el || el.disabled) return false; const r = el.getBoundingClientRect(); return r.width > 0 && r.height > 0; };"
            + "const pickVisible = (list) => {"
            + "  for (const s of list) {"
            + "    for (const el of document.querySelectorAll(s)) { if (isVisible(el)) return el; }"
            + "  }"
            + "  return null;"
            + "};"
            + "const findSelectByOpts = (kind) => {"
            + "  for (const sel of document.querySelectorAll('select')) {"
            + "    if (!isVisible(sel) || sel.options.length < 10) continue;"
            + "    const vals = Array.from(sel.options).map(o => (o.value || '').trim().toLowerCase());"
            + "    const texts = Array.from(sel.options).map(o => (o.text || '').trim().toLowerCase());"
            + "    if (kind === 'month' && (vals.indexOf('jan') >= 0 || texts.indexOf('january') >= 0)) return sel;"
            + "    if (kind === 'day' && (vals.indexOf('01') >= 0 || vals.indexOf('1') >= 0) && (vals.indexOf('28') >= 0 || vals.indexOf('31') >= 0)) return sel;"
            + "    if (kind === 'year' && vals.indexOf('2000') >= 0 && vals.indexOf('1996') >= 0) return sel;"
            + "  }"
            + "  return null;"
            + "};"
            + "const findFields = () => ({"
            + "  month: pickVisible(['#MonthDropdown', 'select[name=\"birthdayMonth\"]']) || findSelectByOpts('month'),"
            + "  day: pickVisible(['#DayDropdown', 'select[name=\"birthdayDay\"]']) || findSelectByOpts('day'),"
            + "  year: pickVisible(['#YearDropdown', 'select[name=\"birthdayYear\"]']) || findSelectByOpts('year'),"
            + "  username: pickVisible(['#signup-username', 'input[name=\"signupUsername\"]', 'input[autocomplete=\"signup-username\"]', 'input[autocomplete=\"username\"]', 'input[placeholder*=\"real name\" i]', 'input[placeholder*=\"username\" i]']),"
            + "  password: pickVisible(['#signup-password', 'input[name=\"signupPassword\"]', 'input[autocomplete=\"new-password\"]', 'input[type=\"password\"]'])"
            + "});"
            + "const setReact = (el, val) => {"
            + "  const proto = el.tagName === 'SELECT' ? HTMLSelectElement.prototype : HTMLInputElement.prototype;"
            + "  const d = Object.getOwnPropertyDescriptor(proto, 'value');"
            + "  const prev = el.value;"
            + "  el.focus();"
            + "  if (d && d.set) d.set.call(el, val); else el.value = val;"
            + "  if (el._valueTracker) el._valueTracker.setValue(prev);"
            + "  el.dispatchEvent(new Event('input', { bubbles: true }));"
            + "  el.dispatchEvent(new Event('change', { bubbles: true }));"
            + "  el.dispatchEvent(new Event('blur', { bubbles: true }));"
            + "  return el.value === val;"
            + "};"
            + "const resolveOpt = (sel, cands) => {"
            + "  const opts = Array.from(sel.options || []);"
            + "  for (const c of cands) {"
            + "    const low = String(c).toLowerCase();"
            + "    const ex = opts.find(o => !o.disabled && String(o.value).toLowerCase() === low);"
            + "    if (ex) return ex.value;"
            + "  }"
            + "  for (const c of cands) {"
            + "    const low = String(c).toLowerCase();"
            + "    const tx = opts.find(o => !o.disabled && (o.text || '').trim().toLowerCase().indexOf(low) === 0);"
            + "    if (tx) return tx.value;"
            + "  }"
            + "  return cands[0];"
            + "};"
            + "const findNextBtn = () => {"
            + "  for (const b of document.querySelectorAll('button, input[type=\"button\"], input[type=\"submit\"]')) {"
            + "    if (!isVisible(b)) continue;"
            + "    const t = (b.innerText || b.textContent || b.value || '').trim().toLowerCase();"
            + "    if (t === 'continue' || t === 'next') return b;"
            + "  }"
            + "  return null;"
            + "};"
            + "const mCands = [cfg.month, cfg.monthIdx.padStart(2, '0'), cfg.monthIdx];"
            + "const dCands = [cfg.day, cfg.dayNum];"
            + "const fillStep = async (els, want) => {"
            + "  for (let attempt = 0; attempt < 3; attempt++) {"
            + "    if (want.year && els.year) { setReact(els.year, resolveOpt(els.year, [cfg.year])); await sleep(80); }"
            + "    if (want.month && els.month) { setReact(els.month, resolveOpt(els.month, mCands)); await sleep(80); }"
            + "    if (want.day && els.day) { setReact(els.day, resolveOpt(els.day, dCands)); await sleep(80); }"
            + "    if (want.username && els.username) { setReact(els.username, cfg.username); await sleep(80); }"
            + "    if (want.password && els.password) { setReact(els.password, cfg.password); await sleep(80); }"
            + "    await sleep(180);"
            + "    const ok ="
            + "      (!want.year || (els.year && els.year.value === resolveOpt(els.year, [cfg.year]))) &&"
            + "      (!want.month || (els.month && els.month.value === resolveOpt(els.month, mCands))) &&"
            + "      (!want.day || (els.day && els.day.value === resolveOpt(els.day, dCands))) &&"
            + "      (!want.username || (els.username && els.username.value === cfg.username)) &&"
            + "      (!want.password || (els.password && els.password.value === cfg.password));"
            + "    if (ok) return attempt + 1;"
            + "  }"
            + "  return 0;"
            + "};"
            + "const deadline = Date.now() + 20000;"
            + "let els = findFields();"
            + "let mode = null;"
            + "while (Date.now() < deadline) {"
            + "  if (document.readyState !== 'loading') {"
            + "    els = findFields();"
            + "    const bdayReady = els.month && els.day && els.year && els.month.options.length > 1 && els.day.options.length > 1 && els.year.options.length > 1;"
            + "    if (bdayReady && els.username && els.password) { mode = 'single'; break; }"
            + "    if (bdayReady && els.username && !els.password) { await sleep(400); els = findFields(); mode = els.password ? 'single' : 'multi1'; break; }"
            + "    if (!els.username && !els.month && els.password) { mode = 'multi2'; break; }"
            + "  }"
            + "  await sleep(200);"
            + "}"
            + "await sleep(250);"
            + "if (mode === 'single') {"
            + "  const a = await fillStep(els, { year: true, month: true, day: true, username: true, password: true });"
            + "  return a > 0 ? ('OK|single|' + location.href) : ('PARTIAL|verify_mismatch|' + location.href);"
            + "}"
            + "if (mode === 'multi2') {"
            + "  const a = await fillStep(els, { password: true });"
            + "  return a > 0 ? ('OK|multi2|' + location.href) : ('PARTIAL|password_verify|' + location.href);"
            + "}"
            + "if (mode === 'multi1') {"
            + "  const a1 = await fillStep(els, { year: true, month: true, day: true, username: true });"
            + "  if (a1 === 0) return 'PARTIAL|step1_verify|' + location.href;"
            + "  const nd = Date.now() + 6000;"
            + "  let clicked = false;"
            + "  while (Date.now() < nd) { const nb = findNextBtn(); if (nb) { nb.click(); clicked = true; break; } await sleep(200); }"
            + "  if (!clicked) return 'PARTIAL|next_button|' + location.href;"
            + "  const s2 = Date.now() + 12000;"
            + "  let passEl = null;"
            + "  while (Date.now() < s2) { const c = findFields(); if (c.password) { passEl = c.password; break; } await sleep(200); }"
            + "  if (!passEl) return 'PARTIAL|step2_password|' + location.href;"
            + "  await sleep(200);"
            + "  const a2 = await fillStep({ password: passEl }, { password: true });"
            + "  return a2 > 0 ? ('OK|multi|' + location.href) : ('PARTIAL|step2_verify|' + location.href);"
            + "}"
            + "const missing = [];"
            + "if (!els.month) missing.push('month');"
            + "if (!els.day) missing.push('day');"
            + "if (!els.year) missing.push('year');"
            + "if (!els.username) missing.push('username');"
            + "if (!els.password) missing.push('password');"
            + "return 'PARTIAL|' + missing.join(',') + '|' + location.href;"
            + "})({"
            + "month:" + JsonEscape(monthVal) + ","
            + "monthIdx:" + JsonEscape(monthIdx) + ","
            + "day:" + JsonEscape(dayVal) + ","
            + "dayNum:" + JsonEscape(dayNum) + ","
            + "year:" + JsonEscape(yearVal) + ","
            + "username:" + JsonEscape(username) + ","
            + "password:" + JsonEscape(password)
            + "})";
    }

    public static async Task<string> OpenAndFillAsync(string username, string password, DateTime birthday)
    {
        string chromePath = FindChromePath();
        if (string.IsNullOrEmpty(chromePath))
        {
            throw new FileNotFoundException("Google Chrome (chrome.exe) was not found.");
        }

        int port = PickFreePort();
        string userDataDir = Path.Combine(Path.GetTempPath(), "starshifter-chrome-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(userDataDir);

        string args = "--incognito"
            + " --remote-debugging-port=" + port.ToString(CultureInfo.InvariantCulture)
            + " --user-data-dir=\"" + userDataDir + "\""
            + " --no-first-run --no-default-browser-check"
            + " \"" + SignupUrl + "\"";

        ProcessStartInfo psi = new ProcessStartInfo(chromePath, args);
        psi.UseShellExecute = false;
        Process.Start(psi);

        using (CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromSeconds(45)))
        {
            string wsUrl = await WaitForCdpWebSocketUrlAsync(port, cts.Token);
            using (ClientWebSocket ws = new ClientWebSocket())
            {
                await ws.ConnectAsync(new Uri(wsUrl), cts.Token);
                int[] idBox = new int[] { 1 };
                await SendCdpCommandAsync(ws, idBox[0]++, "Page.enable", "{}", cts.Token);
                await SendCdpCommandAsync(ws, idBox[0]++, "Runtime.enable", "{}", cts.Token);

                string probeResp = await EvalJsWithRetryAsync(ws, idBox, BuildProbeJs(), 15, cts.Token);
                if (probeResp.IndexOf("NEED_NAV", StringComparison.Ordinal) >= 0)
                {
                    string navParams = "{\"url\":" + JsonEscape(CreateAccountUrl) + "}";
                    await SendCdpCommandAsync(ws, idBox[0]++, "Page.navigate", navParams, cts.Token);
                    await Task.Delay(800, cts.Token);
                }

                string fillResp = await EvalJsWithRetryAsync(ws, idBox, BuildFillJs(username, password, birthday), 30, cts.Token);

                try
                {
                    await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None);
                }
                catch
                {
                }

                if (fillResp.IndexOf("OK|", StringComparison.Ordinal) >= 0)
                {
                    return "Filled Roblox signup in incognito Chrome (Create Account NOT clicked)";
                }
                Match partialMatch = Regex.Match(fillResp, @"PARTIAL\|([^|""]+)\|");
                if (partialMatch.Success)
                {
                    return "Partial fill (" + partialMatch.Groups[1].Value + ") — check incognito Chrome";
                }
                return "Opened incognito Chrome, but signup form did not finish loading";
            }
        }
    }
}

internal static class UiDraw
{
    public static GraphicsPath RoundRect(Rectangle rect, int radius)
    {
        GraphicsPath path = new GraphicsPath();
        int d = radius * 2;
        if (d > rect.Width) d = rect.Width;
        if (d > rect.Height) d = rect.Height;
        if (d <= 0)
        {
            path.AddRectangle(rect);
            return path;
        }
        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    public static Color Blend(Color c, int delta)
    {
        int r = Math.Max(0, Math.Min(255, c.R + delta));
        int g = Math.Max(0, Math.Min(255, c.G + delta));
        int b = Math.Max(0, Math.Min(255, c.B + delta));
        return Color.FromArgb(c.A, r, g, b);
    }
}

internal sealed class ModernCard : Panel
{
    public Color FillColor = Color.FromArgb(22, 26, 35);
    public Color BorderColor = Color.FromArgb(42, 49, 64);
    public Color AccentStripColor = Color.Empty;
    public int CornerRadius = 10;

    public ModernCard()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Rectangle bounds = new Rectangle(0, 0, Width - 1, Height - 1);

        using (GraphicsPath path = UiDraw.RoundRect(bounds, CornerRadius))
        using (SolidBrush fill = new SolidBrush(FillColor))
        using (Pen border = new Pen(BorderColor, 1f))
        {
            e.Graphics.FillPath(fill, path);

            if (!AccentStripColor.IsEmpty)
            {
                Region oldClip = e.Graphics.Clip;
                e.Graphics.SetClip(path);
                using (SolidBrush strip = new SolidBrush(AccentStripColor))
                {
                    e.Graphics.FillRectangle(strip, 0, 0, 4, Height);
                }
                e.Graphics.Clip = oldClip;
            }

            e.Graphics.DrawPath(border, path);
        }
    }
}

internal sealed class ModernButton : Control
{
    private bool _hovered = false;
    private bool _pressed = false;
    private Color _fillColor = Color.FromArgb(59, 130, 246);
    private Color _borderColor = Color.Empty;
    private int _radius = 8;

    public Color FillColor
    {
        get { return _fillColor; }
        set { _fillColor = value; Invalidate(); }
    }

    public Color BorderColor
    {
        get { return _borderColor; }
        set { _borderColor = value; Invalidate(); }
    }

    public int CornerRadius
    {
        get { return _radius; }
        set { _radius = value; Invalidate(); }
    }

    public ModernButton()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        ForeColor = Color.White;
        Cursor = Cursors.Hand;
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hovered = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hovered = false;
        _pressed = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && Enabled)
        {
            _pressed = true;
            Invalidate();
        }
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        _pressed = false;
        Invalidate();
        base.OnMouseUp(e);
    }

    protected override void OnTextChanged(EventArgs e)
    {
        Invalidate();
        base.OnTextChanged(e);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        Cursor = Enabled ? Cursors.Hand : Cursors.Default;
        Invalidate();
        base.OnEnabledChanged(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        Color bg = _fillColor;
        Color fg = ForeColor;
        if (!Enabled)
        {
            bg = Color.FromArgb(40, 46, 58);
            fg = Color.FromArgb(120, 130, 148);
        }
        else if (_pressed)
        {
            bg = UiDraw.Blend(_fillColor, -18);
        }
        else if (_hovered)
        {
            bg = UiDraw.Blend(_fillColor, 16);
        }

        Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using (GraphicsPath path = UiDraw.RoundRect(rect, _radius))
        using (SolidBrush brush = new SolidBrush(bg))
        {
            e.Graphics.FillPath(brush, path);
            if (!_borderColor.IsEmpty)
            {
                using (Pen pen = new Pen(_borderColor, 1f))
                {
                    e.Graphics.DrawPath(pen, path);
                }
            }
        }

        TextRenderer.DrawText(
            e.Graphics,
            Text,
            Font,
            new Rectangle(0, 0, Width, Height),
            fg,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis
        );
    }
}

internal sealed class StatusPill : Control
{
    private Color _dotColor = Color.FromArgb(34, 197, 94);
    private Color _pillBg = Color.FromArgb(24, 34, 46);
    private Color _pillBorder = Color.FromArgb(46, 56, 74);

    public Color DotColor
    {
        get { return _dotColor; }
        set { _dotColor = value; Invalidate(); }
    }

    public StatusPill()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        ForeColor = Color.FromArgb(226, 232, 240);
        Font = new Font("Segoe UI", 8.25f, FontStyle.Bold);
    }

    protected override void OnTextChanged(EventArgs e)
    {
        Invalidate();
        base.OnTextChanged(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using (GraphicsPath path = UiDraw.RoundRect(rect, Height / 2))
        using (SolidBrush bg = new SolidBrush(_pillBg))
        using (Pen border = new Pen(_pillBorder, 1f))
        {
            e.Graphics.FillPath(bg, path);
            e.Graphics.DrawPath(border, path);
        }

        int dotSize = 7;
        int dotY = (Height - dotSize) / 2;
        using (SolidBrush dot = new SolidBrush(_dotColor))
        {
            e.Graphics.FillEllipse(dot, 10, dotY, dotSize, dotSize);
        }

        TextRenderer.DrawText(
            e.Graphics,
            Text,
            Font,
            new Rectangle(22, 0, Width - 28, Height),
            ForeColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis
        );
    }
}

internal sealed class HistoryEntry
{
    public string FullLine;
    public string Username;
    public string Meta;

    public HistoryEntry(string fullLine, string username, string meta)
    {
        FullLine = fullLine;
        Username = username;
        Meta = meta;
    }

    public override string ToString()
    {
        return FullLine;
    }
}

internal sealed class SidebarButton : Control
{
    private bool _hovered = false;
    private bool _active = false;

    public bool Active
    {
        get { return _active; }
        set { _active = value; Invalidate(); }
    }

    public SidebarButton()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        ForeColor = Color.FromArgb(148, 163, 184);
        Font = new Font("Segoe UI", 10f, FontStyle.Bold);
        Cursor = Cursors.Hand;
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        _hovered = true;
        Invalidate();
        base.OnMouseEnter(e);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        _hovered = false;
        Invalidate();
        base.OnMouseLeave(e);
    }

    protected override void OnTextChanged(EventArgs e)
    {
        Invalidate();
        base.OnTextChanged(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

        Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
        if (_active || _hovered)
        {
            Color bg = _active ? Color.FromArgb(26, 35, 52) : Color.FromArgb(21, 27, 40);
            using (GraphicsPath path = UiDraw.RoundRect(rect, 8))
            using (SolidBrush brush = new SolidBrush(bg))
            {
                e.Graphics.FillPath(brush, path);
                if (_active)
                {
                    using (Pen border = new Pen(Color.FromArgb(46, 62, 90), 1f))
                    {
                        e.Graphics.DrawPath(border, path);
                    }
                }
            }
        }

        if (_active)
        {
            using (GraphicsPath bar = UiDraw.RoundRect(new Rectangle(2, 8, 4, Height - 16), 2))
            using (SolidBrush accent = new SolidBrush(Color.FromArgb(6, 182, 212)))
            {
                e.Graphics.FillPath(accent, bar);
            }
        }

        Color fg = _active ? Color.FromArgb(248, 250, 252) : (_hovered ? Color.FromArgb(226, 232, 240) : Color.FromArgb(148, 163, 184));
        TextRenderer.DrawText(
            e.Graphics,
            Text,
            Font,
            new Rectangle(18, 0, Width - 24, Height),
            fg,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis
        );
    }
}

internal sealed class StarLogoBox : Control
{
    private Image _logoImage;

    public StarLogoBox()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        _logoImage = LoadLogoImage();
    }

    private static Image LoadLogoImage()
    {
        try
        {
            using (Stream s = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("StarShifter.png"))
            {
                if (s != null)
                {
                    using (Image tmp = Image.FromStream(s))
                    {
                        return new Bitmap(tmp);
                    }
                }
            }
        }
        catch
        {
        }

        try
        {
            string icoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "StarShifter.ico");
            if (File.Exists(icoPath))
            {
                using (Icon ic = new Icon(icoPath, 64, 64))
                {
                    return ic.ToBitmap();
                }
            }
        }
        catch
        {
        }

        try
        {
            using (Icon exeIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath))
            {
                if (exeIcon != null)
                {
                    return exeIcon.ToBitmap();
                }
            }
        }
        catch
        {
        }

        return null;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

        if (_logoImage != null)
        {
            e.Graphics.DrawImage(_logoImage, new Rectangle(0, 0, Width, Height));
            return;
        }

        Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using (GraphicsPath bgPath = UiDraw.RoundRect(rect, 7))
        using (SolidBrush bg = new SolidBrush(Color.FromArgb(18, 24, 38)))
        using (Pen border = new Pen(Color.FromArgb(44, 58, 84), 1f))
        {
            e.Graphics.FillPath(bg, bgPath);
            e.Graphics.DrawPath(border, bgPath);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && _logoImage != null)
        {
            _logoImage.Dispose();
            _logoImage = null;
        }
        base.Dispose(disposing);
    }
}

internal static class DataDirResolver
{
    public static string ResolveWritableDirectory()
    {
        string exeDir = AppDomain.CurrentDomain.BaseDirectory;
        if (CanWriteToDirectory(exeDir))
        {
            return exeDir;
        }
        string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (!string.IsNullOrEmpty(localApp))
        {
            string fallback = Path.Combine(localApp, "StarShifter");
            try
            {
                Directory.CreateDirectory(fallback);
                if (CanWriteToDirectory(fallback))
                {
                    return fallback;
                }
            }
            catch
            {
            }
        }
        return exeDir;
    }

    private static bool CanWriteToDirectory(string dir)
    {
        if (string.IsNullOrEmpty(dir))
        {
            return false;
        }
        string probe = Path.Combine(dir, ".ss_write_probe_" + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            using (FileStream fs = new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                fs.WriteByte(0x53);
                fs.Flush(true);
            }
            File.Delete(probe);
            return true;
        }
        catch
        {
            try { if (File.Exists(probe)) File.Delete(probe); } catch { }
            return false;
        }
    }
}

internal sealed class LocalAuthStore
{
    private const int Pbkdf2Iterations = 100000;
    private const int SaltBytes = 16;
    private const int HashBytes = 32;
    private static readonly Regex UsernameRegex = new Regex("^[A-Za-z0-9_-]{3,32}$");
    private readonly string _storePath;
    private readonly string _backupPath;
    private readonly string _mutexName;

    public LocalAuthStore(string storePath)
    {
        _storePath = storePath;
        _backupPath = storePath + ".bak";
        using (SHA256 sha = SHA256.Create())
        {
            byte[] h = sha.ComputeHash(Encoding.UTF8.GetBytes(storePath.ToLowerInvariant()));
            _mutexName = "Local\\StarShifterAuth_" + BitConverter.ToString(h, 0, 8).Replace("-", "");
        }
    }

    public bool HasAnyUsers()
    {
        return LoadUsers().Count > 0;
    }

    public bool Register(string username, string password, string confirmPassword, out string error)
    {
        error = "";
        string u = (username ?? "").Trim();
        if (!UsernameRegex.IsMatch(u))
        {
            error = "Username must be 3-32 characters (letters, numbers, _ or -).";
            return false;
        }
        if (string.IsNullOrEmpty(password) || password.Length < 6)
        {
            error = "Password must be at least 6 characters.";
            return false;
        }
        if (!string.Equals(password, confirmPassword, StringComparison.Ordinal))
        {
            error = "Passwords do not match.";
            return false;
        }

        using (Mutex mtx = new Mutex(false, _mutexName))
        {
            bool acquired = false;
            try
            {
                try { acquired = mtx.WaitOne(5000); }
                catch (AbandonedMutexException) { acquired = true; }

                if (!acquired)
                {
                    error = "Auth store is busy; please try again.";
                    return false;
                }

                Dictionary<string, string> records = LoadValidRecords();
                if (records.ContainsKey(u.ToLowerInvariant()))
                {
                    error = "Username already exists. Please log in instead.";
                    return false;
                }

                byte[] salt = new byte[SaltBytes];
                using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider())
                {
                    rng.GetBytes(salt);
                }

                byte[] hash;
                using (Rfc2898DeriveBytes pbkdf2 = new Rfc2898DeriveBytes(password, salt, Pbkdf2Iterations))
                {
                    hash = pbkdf2.GetBytes(HashBytes);
                }

                string createdAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                string body = u + "|" + Pbkdf2Iterations.ToString(CultureInfo.InvariantCulture)
                    + "|" + Convert.ToBase64String(salt)
                    + "|" + Convert.ToBase64String(hash)
                    + "|" + createdAt;
                string record = body + "|chk:" + ComputeChecksum(body);

                records[u.ToLowerInvariant()] = record;
                SaveRecordsAtomically(records.Values);
                return true;
            }
            catch (Exception ex)
            {
                error = "Failed saving account: " + ex.Message;
                return false;
            }
            finally
            {
                if (acquired)
                {
                    try { mtx.ReleaseMutex(); } catch { }
                }
            }
        }
    }

    public bool Verify(string username, string password, out string canonicalUser, out string error)
    {
        canonicalUser = "";
        error = "";
        string u = (username ?? "").Trim();
        if (u.Length == 0 || string.IsNullOrEmpty(password))
        {
            error = "Enter both username and password.";
            return false;
        }

        Dictionary<string, string[]> users = LoadUsers();
        string[] parts;
        if (!users.TryGetValue(u.ToLowerInvariant(), out parts))
        {
            error = "Invalid username or password.";
            return false;
        }

        try
        {
            int iterations = int.Parse(parts[1], CultureInfo.InvariantCulture);
            byte[] salt = Convert.FromBase64String(parts[2]);
            byte[] expectedHash = Convert.FromBase64String(parts[3]);
            byte[] actualHash;
            using (Rfc2898DeriveBytes pbkdf2 = new Rfc2898DeriveBytes(password, salt, iterations))
            {
                actualHash = pbkdf2.GetBytes(expectedHash.Length);
            }

            if (FixedTimeEquals(expectedHash, actualHash))
            {
                canonicalUser = parts[0];
                return true;
            }
        }
        catch
        {
        }

        error = "Invalid username or password.";
        return false;
    }

    private void SaveRecordsAtomically(IEnumerable<string> lines)
    {
        string dir = Path.GetDirectoryName(_storePath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        string tempPath = _storePath + ".tmp." + Guid.NewGuid().ToString("N");
        try
        {
            using (FileStream fs = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (StreamWriter writer = new StreamWriter(fs, new UTF8Encoding(false)))
            {
                foreach (string line in lines)
                {
                    writer.WriteLine(line);
                }
                writer.Flush();
                fs.Flush(true);
            }

            if (File.Exists(_storePath))
            {
                try
                {
                    File.Replace(tempPath, _storePath, _backupPath, true);
                    return;
                }
                catch
                {
                    File.Copy(_storePath, _backupPath, true);
                    File.Delete(_storePath);
                }
            }
            File.Move(tempPath, _storePath);
        }
        finally
        {
            try { if (File.Exists(tempPath)) File.Delete(tempPath); } catch { }
        }
    }

    private Dictionary<string, string> LoadValidRecords()
    {
        Dictionary<string, string> map = ParseRecordsFromFile(_storePath);
        if (map.Count == 0 && File.Exists(_backupPath))
        {
            map = ParseRecordsFromFile(_backupPath);
            if (map.Count > 0)
            {
                try { SaveRecordsAtomically(map.Values); } catch { }
            }
        }
        return map;
    }

    private Dictionary<string, string[]> LoadUsers()
    {
        Dictionary<string, string> valid = LoadValidRecords();
        Dictionary<string, string[]> result = new Dictionary<string, string[]>();
        foreach (KeyValuePair<string, string> kv in valid)
        {
            result[kv.Key] = kv.Value.Split('|');
        }
        return result;
    }

    private static Dictionary<string, string> ParseRecordsFromFile(string path)
    {
        Dictionary<string, string> map = new Dictionary<string, string>();
        if (!File.Exists(path))
        {
            return map;
        }
        try
        {
            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0) continue;
                string[] parts = line.Split('|');
                if (!IsRecordValid(parts)) continue;
                map[parts[0].ToLowerInvariant()] = line;
            }
        }
        catch
        {
        }
        return map;
    }

    private static bool IsRecordValid(string[] parts)
    {
        if (parts == null || parts.Length < 5)
        {
            return false;
        }
        if (!UsernameRegex.IsMatch(parts[0]))
        {
            return false;
        }
        int iterations;
        if (!int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out iterations))
        {
            return false;
        }
        if (iterations < 10000 || iterations > 2000000)
        {
            return false;
        }
        try
        {
            byte[] salt = Convert.FromBase64String(parts[2]);
            byte[] hash = Convert.FromBase64String(parts[3]);
            if (salt.Length < 8 || hash.Length < 16)
            {
                return false;
            }
        }
        catch
        {
            return false;
        }

        if (parts.Length >= 6 && parts[5].StartsWith("chk:", StringComparison.Ordinal))
        {
            string body = parts[0] + "|" + parts[1] + "|" + parts[2] + "|" + parts[3] + "|" + parts[4];
            string expected = ComputeChecksum(body);
            string actual = parts[5].Substring(4);
            if (!string.Equals(expected, actual, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }
        return true;
    }

    private static string ComputeChecksum(string body)
    {
        using (SHA256 sha = SHA256.Create())
        {
            byte[] h = sha.ComputeHash(Encoding.UTF8.GetBytes(body));
            return BitConverter.ToString(h, 0, 8).Replace("-", "").ToLowerInvariant();
        }
    }

    private static bool FixedTimeEquals(byte[] a, byte[] b)
    {
        if (a == null || b == null || a.Length != b.Length)
        {
            return false;
        }
        int diff = 0;
        for (int i = 0; i < a.Length; i++)
        {
            diff |= a[i] ^ b[i];
        }
        return diff == 0;
    }
}

internal sealed class MainForm : Form
{
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    private readonly RNGCryptoServiceProvider _rng = new RNGCryptoServiceProvider();
    private readonly System.Windows.Forms.Timer _loopTimer = new System.Windows.Forms.Timer();
    private readonly string _outputPath;
    private readonly LocalAuthStore _authStore;
    private bool _isAuthenticated = false;
    private bool _authSignUpMode = false;
    private bool _authPassVisible = false;
    private string _currentUser = "";
    private int _generatedCount = 0;
    private bool _loopRunning = false;
    private bool _passwordHidden = false;
    private string _lastUsername = "";
    private string _lastPassword = "";
    private DateTime _lastBirthday = new DateTime(2000, 1, 1);

    private Panel _authOverlay;
    private ModernButton _btnAuthTabLogin;
    private ModernButton _btnAuthTabSignup;
    private TextBox _txtAuthUser;
    private TextBox _txtAuthPass;
    private TextBox _txtAuthConfirm;
    private Label _lblAuthConfirm;
    private ModernCard _wrapAuthConfirm;
    private ModernButton _btnAuthTogglePass;
    private ModernButton _btnAuthSubmit;
    private Label _lblAuthMsg;
    private Label _lblAuthHint;
    private Label _lblSignedInUser;

    private StatusPill _statusPill;
    private Label _lblCounter;
    private Label _lblStatus;

    private SidebarButton _navMain;
    private SidebarButton _navSettings;
    private SidebarButton _navHistory;
    private SidebarButton _navAbout;

    private Panel _pageMain;
    private Panel _pageSettings;
    private Panel _pageHistory;
    private Panel _pageAbout;

    private TextBox _txtUser;
    private TextBox _txtPass;
    private TextBox _txtBday;
    private TextBox _txtCreated;
    private ModernButton _btnTogglePass;
    private ModernButton _btnGenerate;
    private ModernButton _btnLoop;
    private ModernButton _btnRobloxFill;

    private NumericUpDown _numDigits;
    private NumericUpDown _numPassLen;
    private NumericUpDown _numMinYear;
    private NumericUpDown _numMaxYear;
    private NumericUpDown _numDelay;
    private CheckBox _chkSymbols;

    private ListBox _lstHistory;

    private Font _fontBrand;
    private Font _fontPageTitle;
    private Font _fontSection;
    private Font _fontMono;
    private Font _fontBold;
    private Font _fontSmall;
    private Font _fontHistUser;
    private Font _fontHistMeta;

    private static readonly Color BgWindow = Color.FromArgb(14, 17, 23);
    private static readonly Color BgHeader = Color.FromArgb(18, 22, 31);
    private static readonly Color BgSidebar = Color.FromArgb(17, 21, 30);
    private static readonly Color BgCard = Color.FromArgb(22, 27, 37);
    private static readonly Color BgInput = Color.FromArgb(14, 18, 26);
    private static readonly Color BorderSubtle = Color.FromArgb(39, 47, 63);
    private static readonly Color FgPrimary = Color.FromArgb(248, 250, 252);
    private static readonly Color FgSecondary = Color.FromArgb(148, 163, 184);
    private static readonly Color FgMuted = Color.FromArgb(100, 116, 139);
    private static readonly Color AccentCyan = Color.FromArgb(6, 182, 212);
    private static readonly Color AccentBlue = Color.FromArgb(37, 99, 235);
    private static readonly Color AccentIndigo = Color.FromArgb(99, 102, 241);
    private static readonly Color AccentGreen = Color.FromArgb(16, 185, 129);
    private static readonly Color AccentRed = Color.FromArgb(239, 68, 68);
    private static readonly Color AccentAmber = Color.FromArgb(245, 158, 11);
    private static readonly Color BtnSurface = Color.FromArgb(36, 43, 58);

    public MainForm()
    {
        string dataDir = DataDirResolver.ResolveWritableDirectory();
        _outputPath = Path.Combine(dataDir, "starshifterproduct.txt");
        _authStore = new LocalAuthStore(Path.Combine(dataDir, "starshifter_users.dat"));

        AutoScaleMode = AutoScaleMode.None;
        DoubleBuffered = true;
        KeyPreview = true;
        Text = "StarShifter v1.0.0";
        ClientSize = new Size(860, 560);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = BgWindow;
        ForeColor = FgPrimary;
        Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);

        LoadAppIcon();

        _fontBrand = new Font("Segoe UI", 14f, FontStyle.Bold);
        _fontPageTitle = new Font("Segoe UI", 13.5f, FontStyle.Bold);
        _fontSection = new Font("Segoe UI", 8.25f, FontStyle.Bold);
        _fontMono = new Font("Consolas", 11f, FontStyle.Regular);
        _fontBold = new Font("Segoe UI", 9.75f, FontStyle.Bold);
        _fontSmall = new Font("Segoe UI", 8.5f, FontStyle.Regular);
        _fontHistUser = new Font("Consolas", 10f, FontStyle.Bold);
        _fontHistMeta = new Font("Segoe UI", 8.5f, FontStyle.Regular);

        BuildUi();
        BuildAuthOverlay();
        SelectTab("main");
        SetAuthMode(!_authStore.HasAnyUsers());

        _loopTimer.Tick += delegate { GenerateAndSaveOne(); };
        KeyDown += OnFormKeyDown;
        HandleCreated += delegate { EnableDarkTitleBar(); };
    }

    private void LoadAppIcon()
    {
        try
        {
            Icon exeIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            if (exeIcon != null)
            {
                Icon = exeIcon;
                return;
            }
        }
        catch
        {
        }

        try
        {
            string icoPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "StarShifter.ico");
            if (File.Exists(icoPath))
            {
                Icon = new Icon(icoPath);
            }
        }
        catch
        {
        }
    }

    private void EnableDarkTitleBar()
    {
        try
        {
            int useDark = 1;
            if (DwmSetWindowAttribute(Handle, 20, ref useDark, sizeof(int)) != 0)
            {
                DwmSetWindowAttribute(Handle, 19, ref useDark, sizeof(int));
            }
        }
        catch
        {
        }
    }

    private void OnFormKeyDown(object sender, KeyEventArgs e)
    {
        if (!_isAuthenticated)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                SubmitAuth();
            }
            return;
        }
        if (e.Control && e.KeyCode == Keys.G)
        {
            e.SuppressKeyPress = true;
            GenerateAndSaveOne();
        }
        else if (e.Control && e.KeyCode == Keys.R)
        {
            e.SuppressKeyPress = true;
            if (_btnRobloxFill.Enabled)
            {
                OpenRobloxSignup();
            }
        }
    }

    private void BuildUi()
    {
        // Top Header Bar
        Panel header = new Panel();
        header.BackColor = BgHeader;
        header.Location = new Point(0, 0);
        header.Size = new Size(860, 58);
        Controls.Add(header);

        StarLogoBox logo = new StarLogoBox();
        logo.Location = new Point(18, 14);
        logo.Size = new Size(30, 30);
        header.Controls.Add(logo);

        Label brand = new Label();
        brand.Text = "StarShifter";
        brand.Font = _fontBrand;
        brand.ForeColor = FgPrimary;
        brand.Location = new Point(56, 15);
        brand.AutoSize = true;
        header.Controls.Add(brand);

        Label authorVer = new Label();
        authorVer.Text = "by Failure  •  version 1.0.0";
        authorVer.Font = _fontSmall;
        authorVer.ForeColor = FgMuted;
        authorVer.Location = new Point(170, 22);
        authorVer.AutoSize = true;
        header.Controls.Add(authorVer);

        _lblCounter = new Label();
        _lblCounter.Text = "0 SAVED";
        _lblCounter.Font = _fontSection;
        _lblCounter.ForeColor = AccentCyan;
        _lblCounter.TextAlign = ContentAlignment.MiddleRight;
        _lblCounter.Location = new Point(606, 17);
        _lblCounter.Size = new Size(106, 24);
        header.Controls.Add(_lblCounter);

        _statusPill = new StatusPill();
        _statusPill.Text = "READY";
        _statusPill.DotColor = AccentGreen;
        _statusPill.Location = new Point(722, 16);
        _statusPill.Size = new Size(120, 26);
        header.Controls.Add(_statusPill);

        Panel headerDivider = new Panel();
        headerDivider.BackColor = BorderSubtle;
        headerDivider.Location = new Point(0, 57);
        headerDivider.Size = new Size(860, 1);
        header.Controls.Add(headerDivider);

        // Left Sidebar Navigation
        Panel sidebar = new Panel();
        sidebar.BackColor = BgSidebar;
        sidebar.Location = new Point(0, 58);
        sidebar.Size = new Size(178, 470);
        Controls.Add(sidebar);

        Label navLabel = new Label();
        navLabel.Text = "MENU";
        navLabel.Font = _fontSection;
        navLabel.ForeColor = FgMuted;
        navLabel.Location = new Point(20, 18);
        navLabel.AutoSize = true;
        sidebar.Controls.Add(navLabel);

        _navMain = MakeNavButton("Main", 44);
        _navMain.Click += delegate { SelectTab("main"); };
        sidebar.Controls.Add(_navMain);

        _navSettings = MakeNavButton("Settings", 90);
        _navSettings.Click += delegate { SelectTab("settings"); };
        sidebar.Controls.Add(_navSettings);

        _navHistory = MakeNavButton("History", 136);
        _navHistory.Click += delegate { SelectTab("history"); };
        sidebar.Controls.Add(_navHistory);

        _navAbout = MakeNavButton("About", 182);
        _navAbout.Click += delegate { SelectTab("about"); };
        sidebar.Controls.Add(_navAbout);

        _lblSignedInUser = new Label();
        _lblSignedInUser.Text = "";
        _lblSignedInUser.Font = _fontSection;
        _lblSignedInUser.ForeColor = AccentCyan;
        _lblSignedInUser.Location = new Point(16, 356);
        _lblSignedInUser.Size = new Size(146, 18);
        sidebar.Controls.Add(_lblSignedInUser);

        ModernButton btnLogout = MakeButton("Logout", new Point(14, 380), new Size(150, 32), BtnSurface, _fontSmall);
        btnLogout.BorderColor = BorderSubtle;
        btnLogout.CornerRadius = 7;
        btnLogout.Click += delegate { Logout(); };
        sidebar.Controls.Add(btnLogout);

        Label sideFooter = new Label();
        sideFooter.Text = "StarShifter v1.0.0\nby Failure";
        sideFooter.Font = new Font("Segoe UI", 8f, FontStyle.Regular);
        sideFooter.ForeColor = FgMuted;
        sideFooter.Location = new Point(20, 422);
        sideFooter.Size = new Size(140, 34);
        sidebar.Controls.Add(sideFooter);

        Panel sideDivider = new Panel();
        sideDivider.BackColor = BorderSubtle;
        sideDivider.Location = new Point(177, 0);
        sideDivider.Size = new Size(1, 470);
        sidebar.Controls.Add(sideDivider);

        // Right Content Host
        Panel contentHost = new Panel();
        contentHost.BackColor = BgWindow;
        contentHost.Location = new Point(178, 58);
        contentHost.Size = new Size(682, 470);
        Controls.Add(contentHost);

        _pageMain = BuildMainPage();
        _pageSettings = BuildSettingsPage();
        _pageHistory = BuildHistoryPage();
        _pageAbout = BuildAboutPage();

        contentHost.Controls.Add(_pageMain);
        contentHost.Controls.Add(_pageSettings);
        contentHost.Controls.Add(_pageHistory);
        contentHost.Controls.Add(_pageAbout);

        // Bottom Status Bar
        Panel footer = new Panel();
        footer.BackColor = BgHeader;
        footer.Location = new Point(0, 528);
        footer.Size = new Size(860, 32);
        Controls.Add(footer);

        Panel footerLine = new Panel();
        footerLine.BackColor = BorderSubtle;
        footerLine.Location = new Point(0, 0);
        footerLine.Size = new Size(860, 1);
        footer.Controls.Add(footerLine);

        _lblStatus = new Label();
        _lblStatus.Location = new Point(18, 7);
        _lblStatus.Size = new Size(596, 20);
        _lblStatus.Font = _fontSmall;
        _lblStatus.ForeColor = FgSecondary;
        _lblStatus.Text = "Ready";
        footer.Controls.Add(_lblStatus);

        Label lblFileTag = new Label();
        lblFileTag.Location = new Point(620, 7);
        lblFileTag.Size = new Size(222, 20);
        lblFileTag.Font = _fontSmall;
        lblFileTag.ForeColor = FgMuted;
        lblFileTag.TextAlign = ContentAlignment.TopRight;
        lblFileTag.Text = "Auto-save: starshifterproduct.txt";
        footer.Controls.Add(lblFileTag);
    }

    private void BuildAuthOverlay()
    {
        _authOverlay = new Panel();
        _authOverlay.BackColor = BgWindow;
        _authOverlay.Location = new Point(0, 0);
        _authOverlay.Size = new Size(860, 560);
        Controls.Add(_authOverlay);
        _authOverlay.BringToFront();

        ModernCard card = new ModernCard();
        card.FillColor = BgCard;
        card.BorderColor = BorderSubtle;
        card.AccentStripColor = AccentCyan;
        card.CornerRadius = 12;
        card.Location = new Point(220, 52);
        card.Size = new Size(420, 456);
        _authOverlay.Controls.Add(card);

        StarLogoBox logo = new StarLogoBox();
        logo.Location = new Point(28, 24);
        logo.Size = new Size(38, 38);
        card.Controls.Add(logo);

        Label brand = new Label();
        brand.Text = "StarShifter";
        brand.Font = new Font("Segoe UI", 16f, FontStyle.Bold);
        brand.ForeColor = FgPrimary;
        brand.Location = new Point(76, 20);
        brand.AutoSize = true;
        card.Controls.Add(brand);

        Label sub = new Label();
        sub.Text = "by Failure  •  version 1.0.0";
        sub.Font = _fontSmall;
        sub.ForeColor = FgMuted;
        sub.Location = new Point(78, 49);
        sub.AutoSize = true;
        card.Controls.Add(sub);

        _btnAuthTabLogin = MakeButton("Login", new Point(28, 82), new Size(178, 34), AccentBlue, _fontBold);
        _btnAuthTabLogin.CornerRadius = 7;
        _btnAuthTabLogin.Click += delegate { SetAuthMode(false); };
        card.Controls.Add(_btnAuthTabLogin);

        _btnAuthTabSignup = MakeButton("Sign Up", new Point(214, 82), new Size(178, 34), BtnSurface, _fontBold);
        _btnAuthTabSignup.CornerRadius = 7;
        _btnAuthTabSignup.Click += delegate { SetAuthMode(true); };
        card.Controls.Add(_btnAuthTabSignup);

        _lblAuthHint = new Label();
        _lblAuthHint.Font = _fontSmall;
        _lblAuthHint.ForeColor = FgSecondary;
        _lblAuthHint.Location = new Point(28, 126);
        _lblAuthHint.Size = new Size(364, 20);
        card.Controls.Add(_lblAuthHint);

        Label lblUser = new Label();
        lblUser.Text = "Username";
        lblUser.Font = _fontSmall;
        lblUser.ForeColor = FgSecondary;
        lblUser.Location = new Point(28, 152);
        lblUser.AutoSize = true;
        card.Controls.Add(lblUser);

        ModernCard wrapUser = new ModernCard();
        wrapUser.FillColor = BgInput;
        wrapUser.BorderColor = BorderSubtle;
        wrapUser.CornerRadius = 7;
        wrapUser.Location = new Point(28, 172);
        wrapUser.Size = new Size(364, 36);
        card.Controls.Add(wrapUser);

        _txtAuthUser = new TextBox();
        _txtAuthUser.BackColor = BgInput;
        _txtAuthUser.ForeColor = FgPrimary;
        _txtAuthUser.BorderStyle = BorderStyle.None;
        _txtAuthUser.Font = _fontMono;
        _txtAuthUser.Location = new Point(12, 9);
        _txtAuthUser.Size = new Size(340, 20);
        wrapUser.Controls.Add(_txtAuthUser);

        Label lblPass = new Label();
        lblPass.Text = "Password";
        lblPass.Font = _fontSmall;
        lblPass.ForeColor = FgSecondary;
        lblPass.Location = new Point(28, 218);
        lblPass.AutoSize = true;
        card.Controls.Add(lblPass);

        ModernCard wrapPass = new ModernCard();
        wrapPass.FillColor = BgInput;
        wrapPass.BorderColor = BorderSubtle;
        wrapPass.CornerRadius = 7;
        wrapPass.Location = new Point(28, 238);
        wrapPass.Size = new Size(294, 36);
        card.Controls.Add(wrapPass);

        _txtAuthPass = new TextBox();
        _txtAuthPass.BackColor = BgInput;
        _txtAuthPass.ForeColor = FgPrimary;
        _txtAuthPass.BorderStyle = BorderStyle.None;
        _txtAuthPass.Font = _fontMono;
        _txtAuthPass.UseSystemPasswordChar = true;
        _txtAuthPass.Location = new Point(12, 9);
        _txtAuthPass.Size = new Size(270, 20);
        wrapPass.Controls.Add(_txtAuthPass);

        _btnAuthTogglePass = MakeButton("Show", new Point(330, 238), new Size(62, 36), BtnSurface, _fontSmall);
        _btnAuthTogglePass.BorderColor = BorderSubtle;
        _btnAuthTogglePass.CornerRadius = 7;
        _btnAuthTogglePass.Click += delegate
        {
            _authPassVisible = !_authPassVisible;
            _txtAuthPass.UseSystemPasswordChar = !_authPassVisible;
            _txtAuthConfirm.UseSystemPasswordChar = !_authPassVisible;
            _btnAuthTogglePass.Text = _authPassVisible ? "Hide" : "Show";
        };
        card.Controls.Add(_btnAuthTogglePass);

        _lblAuthConfirm = new Label();
        _lblAuthConfirm.Text = "Confirm Password";
        _lblAuthConfirm.Font = _fontSmall;
        _lblAuthConfirm.ForeColor = FgSecondary;
        _lblAuthConfirm.Location = new Point(28, 284);
        _lblAuthConfirm.AutoSize = true;
        card.Controls.Add(_lblAuthConfirm);

        _wrapAuthConfirm = new ModernCard();
        _wrapAuthConfirm.FillColor = BgInput;
        _wrapAuthConfirm.BorderColor = BorderSubtle;
        _wrapAuthConfirm.CornerRadius = 7;
        _wrapAuthConfirm.Location = new Point(28, 304);
        _wrapAuthConfirm.Size = new Size(364, 36);
        card.Controls.Add(_wrapAuthConfirm);

        _txtAuthConfirm = new TextBox();
        _txtAuthConfirm.BackColor = BgInput;
        _txtAuthConfirm.ForeColor = FgPrimary;
        _txtAuthConfirm.BorderStyle = BorderStyle.None;
        _txtAuthConfirm.Font = _fontMono;
        _txtAuthConfirm.UseSystemPasswordChar = true;
        _txtAuthConfirm.Location = new Point(12, 9);
        _txtAuthConfirm.Size = new Size(340, 20);
        _wrapAuthConfirm.Controls.Add(_txtAuthConfirm);

        _lblAuthMsg = new Label();
        _lblAuthMsg.Font = _fontSmall;
        _lblAuthMsg.ForeColor = AccentRed;
        _lblAuthMsg.Location = new Point(28, 350);
        _lblAuthMsg.Size = new Size(364, 32);
        card.Controls.Add(_lblAuthMsg);

        _btnAuthSubmit = MakeButton("Login", new Point(28, 388), new Size(364, 42), AccentBlue, _fontBold);
        _btnAuthSubmit.CornerRadius = 8;
        _btnAuthSubmit.Click += delegate { SubmitAuth(); };
        card.Controls.Add(_btnAuthSubmit);
    }

    private void SetAuthMode(bool signUpMode)
    {
        _authSignUpMode = signUpMode;
        _lblAuthMsg.Text = "";
        _lblAuthConfirm.Visible = signUpMode;
        _wrapAuthConfirm.Visible = signUpMode;

        if (signUpMode)
        {
            _btnAuthTabSignup.FillColor = AccentIndigo;
            _btnAuthTabSignup.BorderColor = Color.Empty;
            _btnAuthTabLogin.FillColor = BtnSurface;
            _btnAuthTabLogin.BorderColor = BorderSubtle;
            _btnAuthSubmit.Text = "Create Account";
            _btnAuthSubmit.FillColor = AccentIndigo;
            _lblAuthHint.Text = _authStore.HasAnyUsers()
                ? "Create a new local StarShifter account."
                : "First time here? Create your local StarShifter account.";
        }
        else
        {
            _btnAuthTabLogin.FillColor = AccentBlue;
            _btnAuthTabLogin.BorderColor = Color.Empty;
            _btnAuthTabSignup.FillColor = BtnSurface;
            _btnAuthTabSignup.BorderColor = BorderSubtle;
            _btnAuthSubmit.Text = "Login";
            _btnAuthSubmit.FillColor = AccentBlue;
            _lblAuthHint.Text = "Sign in to access StarShifter.";
        }
    }

    private void SubmitAuth()
    {
        string user = _txtAuthUser.Text;
        string pass = _txtAuthPass.Text;
        string err;

        if (_authSignUpMode)
        {
            string confirm = _txtAuthConfirm.Text;
            if (!_authStore.Register(user, pass, confirm, out err))
            {
                _lblAuthMsg.ForeColor = AccentRed;
                _lblAuthMsg.Text = err;
                return;
            }
            CompleteLogin(user.Trim());
        }
        else
        {
            string canonicalUser;
            if (!_authStore.Verify(user, pass, out canonicalUser, out err))
            {
                _lblAuthMsg.ForeColor = AccentRed;
                _lblAuthMsg.Text = err;
                return;
            }
            CompleteLogin(canonicalUser);
        }
    }

    private void CompleteLogin(string username)
    {
        _isAuthenticated = true;
        _currentUser = username;
        _txtAuthPass.Text = "";
        _txtAuthConfirm.Text = "";
        _lblAuthMsg.Text = "";
        _lblSignedInUser.Text = "User: " + _currentUser;
        _authOverlay.Visible = false;
        SelectTab("main");

        if (_generatedCount == 0)
        {
            GenerateAndSaveOne();
        }
        else
        {
            _lblStatus.Text = "Signed in as " + _currentUser;
        }
    }

    private void Logout()
    {
        if (_loopRunning)
        {
            StopLoop();
        }
        _isAuthenticated = false;
        _currentUser = "";
        _lblSignedInUser.Text = "";
        _txtAuthPass.Text = "";
        _txtAuthConfirm.Text = "";
        SetAuthMode(false);
        _authOverlay.Visible = true;
        _authOverlay.BringToFront();
        _txtAuthUser.Focus();
    }

    private SidebarButton MakeNavButton(string text, int y)
    {
        SidebarButton btn = new SidebarButton();
        btn.Text = text;
        btn.Location = new Point(12, y);
        btn.Size = new Size(154, 38);
        return btn;
    }

    private Panel CreatePagePanel()
    {
        Panel p = new Panel();
        p.BackColor = BgWindow;
        p.Location = new Point(0, 0);
        p.Size = new Size(682, 470);
        p.Visible = false;
        return p;
    }

    private void AddPageHeader(Panel page, string titleText, string subText)
    {
        Label title = new Label();
        title.Text = titleText;
        title.Font = _fontPageTitle;
        title.ForeColor = FgPrimary;
        title.Location = new Point(24, 18);
        title.AutoSize = true;
        page.Controls.Add(title);

        Label sub = new Label();
        sub.Text = subText;
        sub.Font = _fontSmall;
        sub.ForeColor = FgSecondary;
        sub.Location = new Point(25, 44);
        sub.AutoSize = true;
        page.Controls.Add(sub);
    }

    private Panel BuildMainPage()
    {
        Panel page = CreatePagePanel();
        AddPageHeader(page, "Main", "Generate CSPRNG credentials and autofill Roblox signup in incognito Chrome");

        ModernCard credCard = new ModernCard();
        credCard.FillColor = BgCard;
        credCard.BorderColor = BorderSubtle;
        credCard.AccentStripColor = AccentCyan;
        credCard.Location = new Point(24, 76);
        credCard.Size = new Size(634, 246);
        page.Controls.Add(credCard);

        Label credHeader = new Label();
        credHeader.Text = "ACTIVE CREDENTIAL";
        credHeader.Font = _fontSection;
        credHeader.ForeColor = FgSecondary;
        credHeader.Location = new Point(20, 16);
        credHeader.AutoSize = true;
        credCard.Controls.Add(credHeader);

        ModernButton btnCopyAll = MakeButton("Copy All", new Point(536, 12), new Size(82, 26), BtnSurface, _fontSmall);
        btnCopyAll.BorderColor = BorderSubtle;
        btnCopyAll.CornerRadius = 6;
        btnCopyAll.Click += delegate
        {
            string bundle = _lastUsername + ":" + _lastPassword + ":" + _lastBirthday.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            CopyToClipboard(bundle, "Copied user:pass:birthday to clipboard");
        };
        credCard.Controls.Add(btnCopyAll);

        _txtUser = AddFieldRow(credCard, "Username", 50, true, false);
        _txtPass = AddFieldRow(credCard, "Password", 98, true, true);
        _txtBday = AddFieldRow(credCard, "Birthday", 146, true, false);
        _txtCreated = AddFieldRow(credCard, "Generated", 194, false, false);

        _btnGenerate = MakeButton("Generate New   (Ctrl+G)", new Point(24, 338), new Size(310, 44), AccentBlue, _fontBold);
        _btnGenerate.Click += delegate { GenerateAndSaveOne(); };
        page.Controls.Add(_btnGenerate);

        _btnLoop = MakeButton("Start Auto-Loop", new Point(348, 338), new Size(310, 44), AccentGreen, _fontBold);
        _btnLoop.Click += delegate { ToggleLoop(); };
        page.Controls.Add(_btnLoop);

        _btnRobloxFill = MakeButton("Open Incognito Chrome & Fill Roblox Signup   (Ctrl+R)", new Point(24, 394), new Size(634, 46), AccentIndigo, _fontBold);
        _btnRobloxFill.Click += delegate { OpenRobloxSignup(); };
        page.Controls.Add(_btnRobloxFill);

        return page;
    }

    private Panel BuildSettingsPage()
    {
        Panel page = CreatePagePanel();
        AddPageHeader(page, "Settings", "Adjust username, password, birthday range, and auto-loop delay");

        ModernCard optCard = new ModernCard();
        optCard.FillColor = BgCard;
        optCard.BorderColor = BorderSubtle;
        optCard.Location = new Point(24, 76);
        optCard.Size = new Size(634, 210);
        page.Controls.Add(optCard);

        Label optHeader = new Label();
        optHeader.Text = "GENERATOR RULES";
        optHeader.Font = _fontSection;
        optHeader.ForeColor = FgSecondary;
        optHeader.Location = new Point(20, 16);
        optHeader.AutoSize = true;
        optCard.Controls.Add(optHeader);

        _numDigits = AddNumeric(optCard, "Username Digits (0-8)", 20, 46, 0, 8, 4, 0, 176);
        _numPassLen = AddNumeric(optCard, "Password Length (4-64)", 228, 46, 4, 64, 16, 0, 176);
        _numDelay = AddNumeric(optCard, "Auto-Loop Delay (s)", 436, 46, 0.1m, 60m, 1.0m, 1, 176);

        _numMinYear = AddNumeric(optCard, "Min Birthday Year", 20, 110, 1900, 2100, 1996, 0, 176);
        _numMaxYear = AddNumeric(optCard, "Max Birthday Year", 228, 110, 1900, 2100, 2003, 0, 176);

        _chkSymbols = new CheckBox();
        _chkSymbols.Text = "Include symbols (!@#$&) in generated passwords";
        _chkSymbols.Checked = true;
        _chkSymbols.ForeColor = FgPrimary;
        _chkSymbols.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
        _chkSymbols.AutoSize = true;
        _chkSymbols.Location = new Point(20, 172);
        optCard.Controls.Add(_chkSymbols);

        ModernCard fileCard = new ModernCard();
        fileCard.FillColor = BgCard;
        fileCard.BorderColor = BorderSubtle;
        fileCard.Location = new Point(24, 302);
        fileCard.Size = new Size(634, 110);
        page.Controls.Add(fileCard);

        Label fileHeader = new Label();
        fileHeader.Text = "OUTPUT FILE";
        fileHeader.Font = _fontSection;
        fileHeader.ForeColor = FgSecondary;
        fileHeader.Location = new Point(20, 16);
        fileHeader.AutoSize = true;
        fileCard.Controls.Add(fileHeader);

        ModernCard pathWrap = new ModernCard();
        pathWrap.FillColor = BgInput;
        pathWrap.BorderColor = BorderSubtle;
        pathWrap.CornerRadius = 6;
        pathWrap.Location = new Point(20, 46);
        pathWrap.Size = new Size(476, 36);
        fileCard.Controls.Add(pathWrap);

        TextBox txtPath = new TextBox();
        txtPath.ReadOnly = true;
        txtPath.BackColor = BgInput;
        txtPath.ForeColor = FgSecondary;
        txtPath.BorderStyle = BorderStyle.None;
        txtPath.Font = new Font("Consolas", 9.5f, FontStyle.Regular);
        txtPath.Text = _outputPath;
        txtPath.Location = new Point(10, 9);
        txtPath.Size = new Size(456, 19);
        pathWrap.Controls.Add(txtPath);

        ModernButton btnOpenOut = MakeButton("Open File", new Point(508, 46), new Size(106, 36), BtnSurface, _fontBold);
        btnOpenOut.BorderColor = BorderSubtle;
        btnOpenOut.Click += delegate { OpenOutputFile(); };
        fileCard.Controls.Add(btnOpenOut);

        return page;
    }

    private Panel BuildHistoryPage()
    {
        Panel page = CreatePagePanel();
        AddPageHeader(page, "History", "Double-click any saved credential below to copy the full line");

        ModernButton btnCopySel = MakeButton("Copy Selected", new Point(366, 26), new Size(116, 32), AccentBlue, _fontSmall);
        btnCopySel.CornerRadius = 6;
        btnCopySel.Click += delegate
        {
            HistoryEntry entry = _lstHistory.SelectedItem as HistoryEntry;
            if (entry != null)
            {
                CopyToClipboard(entry.FullLine, "Copied history line for " + entry.Username);
            }
        };
        page.Controls.Add(btnCopySel);

        ModernButton btnOpenFile = MakeButton("Open File", new Point(490, 26), new Size(86, 32), BtnSurface, _fontSmall);
        btnOpenFile.BorderColor = BorderSubtle;
        btnOpenFile.CornerRadius = 6;
        btnOpenFile.Click += delegate { OpenOutputFile(); };
        page.Controls.Add(btnOpenFile);

        ModernButton btnClearHist = MakeButton("Clear", new Point(584, 26), new Size(74, 32), BtnSurface, _fontSmall);
        btnClearHist.BorderColor = BorderSubtle;
        btnClearHist.CornerRadius = 6;
        btnClearHist.Click += delegate
        {
            _lstHistory.Items.Clear();
            UpdateHistoryNavLabel();
            _lblStatus.Text = "Session history cleared (starshifterproduct.txt kept intact)";
        };
        page.Controls.Add(btnClearHist);

        ModernCard histCard = new ModernCard();
        histCard.FillColor = BgCard;
        histCard.BorderColor = BorderSubtle;
        histCard.Location = new Point(24, 76);
        histCard.Size = new Size(634, 368);
        page.Controls.Add(histCard);

        _lstHistory = new ListBox();
        _lstHistory.Location = new Point(12, 12);
        _lstHistory.Size = new Size(610, 344);
        _lstHistory.BackColor = BgInput;
        _lstHistory.ForeColor = FgPrimary;
        _lstHistory.BorderStyle = BorderStyle.None;
        _lstHistory.DrawMode = DrawMode.OwnerDrawFixed;
        _lstHistory.ItemHeight = 46;
        _lstHistory.IntegralHeight = false;
        _lstHistory.DrawItem += DrawHistoryItem;
        _lstHistory.DoubleClick += delegate
        {
            HistoryEntry entry = _lstHistory.SelectedItem as HistoryEntry;
            if (entry != null)
            {
                CopyToClipboard(entry.FullLine, "Copied history line for " + entry.Username);
            }
        };
        histCard.Controls.Add(_lstHistory);

        return page;
    }

    private Panel BuildAboutPage()
    {
        Panel page = CreatePagePanel();
        AddPageHeader(page, "About", "StarShifter utility details and keyboard shortcuts");

        ModernCard infoCard = new ModernCard();
        infoCard.FillColor = BgCard;
        infoCard.BorderColor = BorderSubtle;
        infoCard.AccentStripColor = AccentIndigo;
        infoCard.Location = new Point(24, 76);
        infoCard.Size = new Size(634, 300);
        page.Controls.Add(infoCard);

        Label appName = new Label();
        appName.Text = "StarShifter";
        appName.Font = new Font("Segoe UI", 16f, FontStyle.Bold);
        appName.ForeColor = FgPrimary;
        appName.Location = new Point(24, 20);
        appName.AutoSize = true;
        infoCard.Controls.Add(appName);

        Label appMeta = new Label();
        appMeta.Text = "by Failure version 1.0.0";
        appMeta.Font = _fontBold;
        appMeta.ForeColor = AccentCyan;
        appMeta.Location = new Point(26, 52);
        appMeta.AutoSize = true;
        infoCard.Controls.Add(appMeta);

        Label details = new Label();
        details.Text =
            "This is an app that help you create account to play Roblox! Generate username and password automatically!\n"
            + "• Auto-saves every generated account into starshifterproduct.txt\n"
            + "• Auto Fill in Incognito Chrome CDP autofill\n"
            + "• Save your times in creating account!\n\n"
            + "Shortcuts:\n"
            + "   Ctrl + G    Generate and save a new credential\n"
            + "   Ctrl + R    Open incognito Chrome and fill Roblox signup";
        details.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
        details.ForeColor = FgSecondary;
        details.Location = new Point(26, 86);
        details.Size = new Size(584, 196);
        infoCard.Controls.Add(details);

        return page;
    }

    private void SelectTab(string tab)
    {
        _navMain.Active = (tab == "main");
        _navSettings.Active = (tab == "settings");
        _navHistory.Active = (tab == "history");
        _navAbout.Active = (tab == "about");

        _pageMain.Visible = (tab == "main");
        _pageSettings.Visible = (tab == "settings");
        _pageHistory.Visible = (tab == "history");
        _pageAbout.Visible = (tab == "about");
    }

    private void UpdateHistoryNavLabel()
    {
        int count = _lstHistory.Items.Count;
        _navHistory.Text = count > 0 ? ("History (" + count.ToString(CultureInfo.InvariantCulture) + ")") : "History";
    }

    private void DrawHistoryItem(object sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= _lstHistory.Items.Count)
        {
            return;
        }
        HistoryEntry entry = _lstHistory.Items[e.Index] as HistoryEntry;
        if (entry == null)
        {
            return;
        }

        bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
        Color rowBg = selected ? Color.FromArgb(32, 44, 68) : (e.Index % 2 == 0 ? BgInput : Color.FromArgb(18, 22, 31));

        using (SolidBrush bg = new SolidBrush(rowBg))
        {
            e.Graphics.FillRectangle(bg, e.Bounds);
        }

        if (selected)
        {
            using (SolidBrush bar = new SolidBrush(AccentCyan))
            {
                e.Graphics.FillRectangle(bar, e.Bounds.X, e.Bounds.Y + 6, 3, e.Bounds.Height - 12);
            }
        }

        using (Pen sep = new Pen(Color.FromArgb(28, 34, 46), 1f))
        {
            e.Graphics.DrawLine(sep, e.Bounds.X + 10, e.Bounds.Bottom - 1, e.Bounds.Right - 10, e.Bounds.Bottom - 1);
        }

        Rectangle userRect = new Rectangle(e.Bounds.X + 14, e.Bounds.Y + 6, e.Bounds.Width - 28, 20);
        Rectangle metaRect = new Rectangle(e.Bounds.X + 14, e.Bounds.Y + 25, e.Bounds.Width - 28, 16);

        TextRenderer.DrawText(e.Graphics, entry.Username, _fontHistUser, userRect, FgPrimary, TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        TextRenderer.DrawText(e.Graphics, entry.Meta, _fontHistMeta, metaRect, FgSecondary, TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
    }

    private TextBox AddFieldRow(Control parent, string labelText, int y, bool withCopy, bool withHideToggle)
    {
        Label lbl = new Label();
        lbl.Text = labelText;
        lbl.Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
        lbl.ForeColor = FgSecondary;
        lbl.Location = new Point(20, y + 7);
        lbl.Size = new Size(86, 22);
        parent.Controls.Add(lbl);

        int boxWidth = withHideToggle ? 360 : (withCopy ? 430 : 506);
        ModernCard inputWrap = new ModernCard();
        inputWrap.FillColor = BgInput;
        inputWrap.BorderColor = BorderSubtle;
        inputWrap.CornerRadius = 7;
        inputWrap.Location = new Point(112, y);
        inputWrap.Size = new Size(boxWidth, 34);
        parent.Controls.Add(inputWrap);

        TextBox tb = new TextBox();
        tb.ReadOnly = true;
        tb.BackColor = BgInput;
        tb.ForeColor = FgPrimary;
        tb.BorderStyle = BorderStyle.None;
        tb.Font = _fontMono;
        tb.Location = new Point(12, 8);
        tb.Size = new Size(boxWidth - 24, 20);
        inputWrap.Controls.Add(tb);

        if (withHideToggle)
        {
            _btnTogglePass = MakeButton("Hide", new Point(480, y), new Size(62, 34), BtnSurface, _fontSmall);
            _btnTogglePass.BorderColor = BorderSubtle;
            _btnTogglePass.CornerRadius = 7;
            _btnTogglePass.Click += delegate
            {
                _passwordHidden = !_passwordHidden;
                tb.UseSystemPasswordChar = _passwordHidden;
                _btnTogglePass.Text = _passwordHidden ? "Show" : "Hide";
            };
            parent.Controls.Add(_btnTogglePass);
        }

        if (withCopy)
        {
            ModernButton copyBtn = MakeButton("Copy", new Point(550, y), new Size(68, 34), BtnSurface, _fontSmall);
            copyBtn.BorderColor = BorderSubtle;
            copyBtn.CornerRadius = 7;
            copyBtn.Click += delegate
            {
                string val = withHideToggle ? _lastPassword : tb.Text;
                CopyToClipboard(val, labelText + " copied to clipboard");
            };
            parent.Controls.Add(copyBtn);
        }

        return tb;
    }

    private NumericUpDown AddNumeric(Control parent, string labelText, int x, int y, decimal min, decimal max, decimal val, int decimals, int width)
    {
        Label lbl = new Label();
        lbl.Text = labelText;
        lbl.Font = _fontSmall;
        lbl.ForeColor = FgSecondary;
        lbl.Location = new Point(x, y);
        lbl.AutoSize = true;
        parent.Controls.Add(lbl);

        NumericUpDown num = new NumericUpDown();
        num.Minimum = min;
        num.Maximum = max;
        num.DecimalPlaces = decimals;
        num.Increment = decimals > 0 ? 0.1m : 1m;
        num.Value = val;
        num.BackColor = BgInput;
        num.ForeColor = FgPrimary;
        num.BorderStyle = BorderStyle.FixedSingle;
        num.Font = _fontMono;
        num.Location = new Point(x, y + 22);
        num.Size = new Size(width, 28);
        parent.Controls.Add(num);
        return num;
    }

    private static ModernButton MakeButton(string text, Point loc, Size size, Color bg, Font font)
    {
        ModernButton btn = new ModernButton();
        btn.Text = text;
        btn.Location = loc;
        btn.Size = size;
        btn.FillColor = bg;
        btn.ForeColor = Color.White;
        btn.Font = font;
        btn.CornerRadius = 8;
        return btn;
    }

    private void SetStatusBadge(string text, Color dotColor)
    {
        _statusPill.Text = text;
        _statusPill.DotColor = dotColor;
    }

    private void CopyToClipboard(string text, string statusMsg)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }
        try
        {
            Clipboard.SetText(text);
            _lblStatus.Text = statusMsg;
        }
        catch (Exception ex)
        {
            _lblStatus.Text = "Clipboard error: " + ex.Message;
        }
    }

    private void GenerateAndSaveOne()
    {
        int digits = (int)_numDigits.Value;
        int passLen = (int)_numPassLen.Value;
        int minYear = (int)_numMinYear.Value;
        int maxYear = (int)_numMaxYear.Value;
        bool useSymbols = _chkSymbols.Checked;

        string username = CredGenerator.GenerateUsername(_rng, digits);
        string password = CredGenerator.GeneratePassword(_rng, passLen, useSymbols);
        DateTime birthday = CredGenerator.GenerateBirthday(_rng, minYear, maxYear);
        string createdAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        string isoBday = birthday.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        string line = createdAt + " | " + username + ":" + password + ":" + isoBday;

        try
        {
            string outDir = Path.GetDirectoryName(_outputPath);
            if (!string.IsNullOrEmpty(outDir) && !Directory.Exists(outDir))
            {
                Directory.CreateDirectory(outDir);
            }

            bool needsLeadingNewline = false;
            if (File.Exists(_outputPath))
            {
                FileInfo fi = new FileInfo(_outputPath);
                if (fi.Length > 0)
                {
                    using (FileStream checkFs = new FileStream(_outputPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    {
                        checkFs.Seek(-1, SeekOrigin.End);
                        int lastByte = checkFs.ReadByte();
                        needsLeadingNewline = (lastByte != '\n' && lastByte != '\r');
                    }
                }
            }

            using (FileStream fs = new FileStream(_outputPath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite))
            using (StreamWriter writer = new StreamWriter(fs, new UTF8Encoding(false)))
            {
                if (needsLeadingNewline)
                {
                    writer.WriteLine();
                }
                writer.WriteLine(line);
                writer.Flush();
                fs.Flush(true);
            }
        }
        catch (Exception ex)
        {
            StopLoop();
            SetStatusBadge("IO ERROR", AccentRed);
            _lblStatus.Text = "Save error: " + ex.Message;
            return;
        }

        _generatedCount++;
        _lastUsername = username;
        _lastPassword = password;
        _lastBirthday = birthday;

        _txtUser.Text = username;
        _txtPass.Text = password;
        _txtBday.Text = birthday.ToString("MMMM dd, yyyy", CultureInfo.InvariantCulture);
        _txtCreated.Text = createdAt;
        _lblCounter.Text = _generatedCount.ToString(CultureInfo.InvariantCulture) + " SAVED";

        string meta = "Birthday: " + isoBday + "   •   Created: " + createdAt;
        _lstHistory.Items.Insert(0, new HistoryEntry(line, username, meta));
        if (_lstHistory.Items.Count > 200)
        {
            _lstHistory.Items.RemoveAt(_lstHistory.Items.Count - 1);
        }
        UpdateHistoryNavLabel();

        _lblStatus.Text = "Saved #" + _generatedCount + " -> " + _outputPath;
    }

    private void ToggleLoop()
    {
        if (_loopRunning)
        {
            StopLoop();
        }
        else
        {
            int intervalMs = Math.Max(100, (int)Math.Round((double)_numDelay.Value * 1000.0));
            _loopTimer.Interval = intervalMs;
            _loopRunning = true;
            _btnLoop.Text = "Stop Auto-Loop";
            _btnLoop.FillColor = AccentRed;
            SetStatusBadge("AUTO-LOOP", AccentAmber);
            _loopTimer.Start();
            _lblStatus.Text = "Auto-loop running every " + _numDelay.Value.ToString("0.0", CultureInfo.InvariantCulture) + "s...";
        }
    }

    private void StopLoop()
    {
        _loopTimer.Stop();
        _loopRunning = false;
        _btnLoop.Text = "Start Auto-Loop";
        _btnLoop.FillColor = AccentGreen;
        SetStatusBadge("READY", AccentGreen);
        _lblStatus.Text = "Auto-loop stopped (" + _generatedCount + " saved)";
    }

    private void OpenOutputFile()
    {
        try
        {
            if (!File.Exists(_outputPath))
            {
                File.WriteAllText(_outputPath, "", new UTF8Encoding(false));
            }
            Process.Start(new ProcessStartInfo(_outputPath) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            _lblStatus.Text = "Open error: " + ex.Message;
        }
    }

    private void OpenRobloxSignup()
    {
        if (string.IsNullOrEmpty(_lastUsername) || string.IsNullOrEmpty(_lastPassword))
        {
            GenerateAndSaveOne();
        }

        string username = _lastUsername;
        string password = _lastPassword;
        DateTime birthday = _lastBirthday;

        _btnRobloxFill.Enabled = false;
        _btnRobloxFill.Text = "Opening Incognito Chrome & Filling Form...";
        SetStatusBadge("FILLING...", AccentIndigo);
        _lblStatus.Text = "Launching incognito Chrome and filling Roblox signup...";

        Task.Run(delegate
        {
            string status;
            bool ok = true;
            try
            {
                status = RobloxChromeAutofill.OpenAndFillAsync(username, password, birthday).GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                ok = false;
                status = "Chrome autofill error: " + ex.Message;
            }

            if (!IsDisposed && IsHandleCreated)
            {
                BeginInvoke((Action)delegate
                {
                    _btnRobloxFill.Enabled = true;
                    _btnRobloxFill.Text = "Open Incognito Chrome & Fill Roblox Signup   (Ctrl+R)";
                    SetStatusBadge(_loopRunning ? "AUTO-LOOP" : (ok ? "READY" : "ERROR"), _loopRunning ? AccentAmber : (ok ? AccentGreen : AccentRed));
                    _lblStatus.Text = status;
                });
            }
        });
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _loopTimer.Stop();
            _loopTimer.Dispose();
            _rng.Dispose();
            if (_fontBrand != null) _fontBrand.Dispose();
            if (_fontPageTitle != null) _fontPageTitle.Dispose();
            if (_fontSection != null) _fontSection.Dispose();
            if (_fontMono != null) _fontMono.Dispose();
            if (_fontBold != null) _fontBold.Dispose();
            if (_fontSmall != null) _fontSmall.Dispose();
            if (_fontHistUser != null) _fontHistUser.Dispose();
            if (_fontHistMeta != null) _fontHistMeta.Dispose();
        }
        base.Dispose(disposing);
    }
}

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        try
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
        }
        catch
        {
        }

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
        {
            MessageBox.Show("Unexpected error: " + e.Exception.Message, "StarShifter", MessageBoxButtons.OK, MessageBoxIcon.Error);
        };
        AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
        {
            Exception ex = e.ExceptionObject as Exception;
            if (ex != null)
            {
                MessageBox.Show("Fatal error: " + ex.Message, "StarShifter", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        };

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
    }
}
