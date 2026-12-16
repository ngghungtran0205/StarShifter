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
        DateTime deadline = DateTime.UtcNow.AddSeconds(15);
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
                    using (HttpWebResponse resp = (HttpWebResponse)await req.GetResponseAsync())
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
        string idToken = "\"id\":" + id.ToString(CultureInfo.InvariantCulture);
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
                if (msg.IndexOf(idToken, StringComparison.Ordinal) >= 0)
                {
                    return msg;
                }
            }
        }
    }

    private static string BuildProbeJs()
    {
        return "(async () => {"
            + "const deadline = Date.now() + 3500;"
            + "while (Date.now() < deadline) {"
            + "  if (document.querySelector('#signup-username, input[name=\"signupUsername\"]')) {"
            + "    return 'HAS_FORM';"
            + "  }"
            + "  await new Promise(r => setTimeout(r, 150));"
            + "}"
            + "const h = location.hostname.toLowerCase();"
            + "const p = location.pathname.toLowerCase();"
            + "if (h.indexOf('roblox.com') >= 0 && p.indexOf('createaccount') < 0) return 'NEED_NAV';"
            + "return 'NO_FORM';"
            + "})()";
    }

    private static string BuildFillJs(string username, string password, DateTime birthday)
    {
        string monthVal = MonthValues[birthday.Month - 1];
        string dayVal = birthday.Day.ToString("00", CultureInfo.InvariantCulture);
        string yearVal = birthday.Year.ToString("0000", CultureInfo.InvariantCulture);

        return "(async (cfg) => {"
            + "const pick = (list) => { for (const s of list) { const e = document.querySelector(s); if (e) return e; } return null; };"
            + "const setNative = (el, val) => {"
            + "  const proto = el.tagName === 'SELECT' ? HTMLSelectElement.prototype : HTMLInputElement.prototype;"
            + "  const d = Object.getOwnPropertyDescriptor(proto, 'value');"
            + "  if (d && d.set) d.set.call(el, val); else el.value = val;"
            + "  el.dispatchEvent(new Event('input', { bubbles: true }));"
            + "  el.dispatchEvent(new Event('change', { bubbles: true }));"
            + "  el.dispatchEvent(new Event('blur', { bubbles: true }));"
            + "  return el.value === val;"
            + "};"
            + "const deadline = Date.now() + 15000;"
            + "let els = null;"
            + "while (Date.now() < deadline) {"
            + "  els = {"
            + "    month: pick(['#MonthDropdown', 'select[name=\"birthdayMonth\"]']),"
            + "    day: pick(['#DayDropdown', 'select[name=\"birthdayDay\"]']),"
            + "    year: pick(['#YearDropdown', 'select[name=\"birthdayYear\"]']),"
            + "    username: pick(['#signup-username', 'input[name=\"signupUsername\"]']),"
            + "    password: pick(['#signup-password', 'input[name=\"signupPassword\"]'])"
            + "  };"
            + "  if (els.month && els.day && els.year && els.username && els.password) break;"
            + "  await new Promise(r => setTimeout(r, 200));"
            + "}"
            + "const missing = [];"
            + "if (!els.month) missing.push('month');"
            + "if (!els.day) missing.push('day');"
            + "if (!els.year) missing.push('year');"
            + "if (!els.username) missing.push('username');"
            + "if (!els.password) missing.push('password');"
            + "const ok = missing.length === 0"
            + "  && setNative(els.month, cfg.month)"
            + "  && setNative(els.day, cfg.day)"
            + "  && setNative(els.year, cfg.year)"
            + "  && setNative(els.username, cfg.username)"
            + "  && setNative(els.password, cfg.password);"
            + "return ok ? ('OK|' + location.href) : ('PARTIAL|' + missing.join(',') + '|' + location.href);"
            + "})({"
            + "month:" + JsonEscape(monthVal) + ","
            + "day:" + JsonEscape(dayVal) + ","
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
        string userDataDir = Path.Combine(Path.GetTempPath(), "credgen-chrome-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(userDataDir);

        string args = "--incognito"
            + " --remote-debugging-port=" + port.ToString(CultureInfo.InvariantCulture)
            + " --user-data-dir=\"" + userDataDir + "\""
            + " --no-first-run --no-default-browser-check"
            + " \"" + SignupUrl + "\"";

        ProcessStartInfo psi = new ProcessStartInfo(chromePath, args);
        psi.UseShellExecute = false;
        Process.Start(psi);

        using (CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromSeconds(30)))
        {
            string wsUrl = await WaitForCdpWebSocketUrlAsync(port, cts.Token);
            using (ClientWebSocket ws = new ClientWebSocket())
            {
                await ws.ConnectAsync(new Uri(wsUrl), cts.Token);
                int id = 1;
                await SendCdpCommandAsync(ws, id++, "Page.enable", "{}", cts.Token);
                await SendCdpCommandAsync(ws, id++, "Runtime.enable", "{}", cts.Token);

                string probeParams = "{\"expression\":" + JsonEscape(BuildProbeJs()) + ",\"awaitPromise\":true,\"returnByValue\":true}";
                string probeResp = await SendCdpCommandAsync(ws, id++, "Runtime.evaluate", probeParams, cts.Token);
                if (probeResp.IndexOf("NEED_NAV", StringComparison.Ordinal) >= 0)
                {
                    string navParams = "{\"url\":" + JsonEscape(CreateAccountUrl) + "}";
                    await SendCdpCommandAsync(ws, id++, "Page.navigate", navParams, cts.Token);
                    await Task.Delay(1000, cts.Token);
                }

                string fillParams = "{\"expression\":" + JsonEscape(BuildFillJs(username, password, birthday)) + ",\"awaitPromise\":true,\"returnByValue\":true}";
                string fillResp = await SendCdpCommandAsync(ws, id++, "Runtime.evaluate", fillParams, cts.Token);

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
                return "Opened incognito Chrome, but some signup fields were not found";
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

internal sealed class MainForm : Form
{
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    private readonly RNGCryptoServiceProvider _rng = new RNGCryptoServiceProvider();
    private readonly System.Windows.Forms.Timer _loopTimer = new System.Windows.Forms.Timer();
    private readonly string _outputPath;
    private int _generatedCount = 0;
    private bool _loopRunning = false;
    private bool _passwordHidden = false;
    private string _lastUsername = "";
    private string _lastPassword = "";
    private DateTime _lastBirthday = new DateTime(2000, 1, 1);

    private StatusPill _statusPill;
    private Label _lblCounter;
    private TextBox _txtUser;
    private TextBox _txtPass;
    private TextBox _txtBday;
    private TextBox _txtCreated;
    private ModernButton _btnTogglePass;
    private NumericUpDown _numDigits;
    private NumericUpDown _numPassLen;
    private NumericUpDown _numMinYear;
    private NumericUpDown _numMaxYear;
    private NumericUpDown _numDelay;
    private CheckBox _chkSymbols;
    private ModernButton _btnGenerate;
    private ModernButton _btnLoop;
    private ModernButton _btnRobloxFill;
    private ListBox _lstHistory;
    private Label _lblStatus;

    private Font _fontTitle;
    private Font _fontSection;
    private Font _fontMono;
    private Font _fontBold;
    private Font _fontSmall;
    private Font _fontHistUser;
    private Font _fontHistMeta;

    private static readonly Color BgWindow = Color.FromArgb(14, 17, 23);
    private static readonly Color BgCard = Color.FromArgb(22, 26, 35);
    private static readonly Color BgInput = Color.FromArgb(15, 19, 26);
    private static readonly Color BorderSubtle = Color.FromArgb(42, 49, 64);
    private static readonly Color FgPrimary = Color.FromArgb(241, 245, 249);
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
        _outputPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "starshifterproduct.txt");

        DoubleBuffered = true;
        KeyPreview = true;
        Text = "StarShifter v1.0.0";
        ClientSize = new Size(804, 566);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = BgWindow;
        ForeColor = FgPrimary;
        Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);

        _fontTitle = new Font("Segoe UI", 15f, FontStyle.Bold);
        _fontSection = new Font("Segoe UI", 8.25f, FontStyle.Bold);
        _fontMono = new Font("Consolas", 10.5f, FontStyle.Regular);
        _fontBold = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        _fontSmall = new Font("Segoe UI", 8.5f, FontStyle.Regular);
        _fontHistUser = new Font("Consolas", 9.25f, FontStyle.Bold);
        _fontHistMeta = new Font("Segoe UI", 8f, FontStyle.Regular);

        BuildUi();

        _loopTimer.Tick += delegate { GenerateAndSaveOne(); };
        KeyDown += OnFormKeyDown;
        HandleCreated += delegate { EnableDarkTitleBar(); };

        GenerateAndSaveOne();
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
        // Header
        Label title = new Label();
        title.Text = "StarShifter";
        title.Font = _fontTitle;
        title.ForeColor = FgPrimary;
        title.Location = new Point(20, 14);
        title.AutoSize = true;
        Controls.Add(title);

        Label authorVer = new Label();
        authorVer.Text = "by Failure  •  version 1.0.0";
        authorVer.Font = _fontSmall;
        authorVer.ForeColor = FgMuted;
        authorVer.Location = new Point(142, 23);
        authorVer.AutoSize = true;
        Controls.Add(authorVer);

        Label subtitle = new Label();
        subtitle.Text = "CSPRNG CREDENTIAL GENERATOR  •  ROBLOX INCOGNITO AUTOFILL";
        subtitle.Font = new Font("Segoe UI", 7.75f, FontStyle.Bold);
        subtitle.ForeColor = FgMuted;
        subtitle.Location = new Point(22, 42);
        subtitle.AutoSize = true;
        Controls.Add(subtitle);

        _lblCounter = new Label();
        _lblCounter.Text = "0 SAVED";
        _lblCounter.Font = _fontSection;
        _lblCounter.ForeColor = AccentCyan;
        _lblCounter.TextAlign = ContentAlignment.MiddleRight;
        _lblCounter.Location = new Point(540, 22);
        _lblCounter.Size = new Size(112, 24);
        Controls.Add(_lblCounter);

        _statusPill = new StatusPill();
        _statusPill.Text = "READY";
        _statusPill.DotColor = AccentGreen;
        _statusPill.Location = new Point(662, 21);
        _statusPill.Size = new Size(122, 26);
        Controls.Add(_statusPill);

        // Left Column: Active Credential Card
        ModernCard credCard = new ModernCard();
        credCard.FillColor = BgCard;
        credCard.BorderColor = BorderSubtle;
        credCard.AccentStripColor = AccentCyan;
        credCard.Location = new Point(20, 68);
        credCard.Size = new Size(476, 216);
        Controls.Add(credCard);

        Label credHeader = new Label();
        credHeader.Text = "ACTIVE CREDENTIAL";
        credHeader.Font = _fontSection;
        credHeader.ForeColor = FgSecondary;
        credHeader.Location = new Point(18, 14);
        credHeader.AutoSize = true;
        credCard.Controls.Add(credHeader);

        ModernButton btnCopyAll = MakeButton("Copy All", new Point(386, 10), new Size(76, 24), BtnSurface, _fontSmall);
        btnCopyAll.BorderColor = BorderSubtle;
        btnCopyAll.CornerRadius = 6;
        btnCopyAll.Click += delegate
        {
            string bundle = _lastUsername + ":" + _lastPassword + ":" + _lastBirthday.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            CopyToClipboard(bundle, "Copied user:pass:birthday to clipboard");
        };
        credCard.Controls.Add(btnCopyAll);

        _txtUser = AddFieldRow(credCard, "Username", 44, true, false);
        _txtPass = AddFieldRow(credCard, "Password", 86, true, true);
        _txtBday = AddFieldRow(credCard, "Birthday", 128, true, false);
        _txtCreated = AddFieldRow(credCard, "Generated", 170, false, false);

        // Left Column: Primary Actions
        _btnGenerate = MakeButton("Generate New   (Ctrl+G)", new Point(20, 296), new Size(232, 38), AccentBlue, _fontBold);
        _btnGenerate.Click += delegate { GenerateAndSaveOne(); };
        Controls.Add(_btnGenerate);

        _btnLoop = MakeButton("Start Auto-Loop", new Point(264, 296), new Size(232, 38), AccentGreen, _fontBold);
        _btnLoop.Click += delegate { ToggleLoop(); };
        Controls.Add(_btnLoop);

        _btnRobloxFill = MakeButton("Open Incognito Chrome & Fill Roblox Signup   (Ctrl+R)", new Point(20, 344), new Size(476, 40), AccentIndigo, _fontBold);
        _btnRobloxFill.Click += delegate { OpenRobloxSignup(); };
        Controls.Add(_btnRobloxFill);

        // Left Column: Settings Card
        ModernCard optCard = new ModernCard();
        optCard.FillColor = BgCard;
        optCard.BorderColor = BorderSubtle;
        optCard.Location = new Point(20, 396);
        optCard.Size = new Size(476, 124);
        Controls.Add(optCard);

        Label optHeader = new Label();
        optHeader.Text = "GENERATOR OPTIONS";
        optHeader.Font = _fontSection;
        optHeader.ForeColor = FgSecondary;
        optHeader.Location = new Point(16, 12);
        optHeader.AutoSize = true;
        optCard.Controls.Add(optHeader);

        _numDigits = AddNumeric(optCard, "Digits", 16, 36, 0, 8, 4, 0, 78);
        _numPassLen = AddNumeric(optCard, "Pass Len", 106, 36, 4, 64, 16, 0, 78);
        _numMinYear = AddNumeric(optCard, "Min Year", 196, 36, 1900, 2100, 1996, 0, 82);
        _numMaxYear = AddNumeric(optCard, "Max Year", 290, 36, 1900, 2100, 2003, 0, 82);
        _numDelay = AddNumeric(optCard, "Delay (s)", 384, 36, 0.1m, 60m, 1.0m, 1, 76);

        _chkSymbols = new CheckBox();
        _chkSymbols.Text = "Include symbols (!@#$&) in generated passwords";
        _chkSymbols.Checked = true;
        _chkSymbols.ForeColor = FgPrimary;
        _chkSymbols.Font = _fontSmall;
        _chkSymbols.AutoSize = true;
        _chkSymbols.Location = new Point(16, 90);
        optCard.Controls.Add(_chkSymbols);

        // Right Column: Session History Card
        ModernCard histCard = new ModernCard();
        histCard.FillColor = BgCard;
        histCard.BorderColor = BorderSubtle;
        histCard.Location = new Point(508, 68);
        histCard.Size = new Size(276, 452);
        Controls.Add(histCard);

        Label histHeader = new Label();
        histHeader.Text = "SESSION HISTORY";
        histHeader.Font = _fontSection;
        histHeader.ForeColor = FgSecondary;
        histHeader.Location = new Point(14, 14);
        histHeader.AutoSize = true;
        histCard.Controls.Add(histHeader);

        ModernButton btnOpenFile = MakeButton("Open File", new Point(136, 10), new Size(68, 24), BtnSurface, _fontSmall);
        btnOpenFile.BorderColor = BorderSubtle;
        btnOpenFile.CornerRadius = 6;
        btnOpenFile.Click += delegate { OpenOutputFile(); };
        histCard.Controls.Add(btnOpenFile);

        ModernButton btnClearHist = MakeButton("Clear", new Point(210, 10), new Size(52, 24), BtnSurface, _fontSmall);
        btnClearHist.BorderColor = BorderSubtle;
        btnClearHist.CornerRadius = 6;
        btnClearHist.Click += delegate
        {
            _lstHistory.Items.Clear();
            _lblStatus.Text = "Session history cleared (starshifterproduct.txt kept intact)";
        };
        histCard.Controls.Add(btnClearHist);

        _lstHistory = new ListBox();
        _lstHistory.Location = new Point(12, 44);
        _lstHistory.Size = new Size(252, 376);
        _lstHistory.BackColor = BgInput;
        _lstHistory.ForeColor = FgPrimary;
        _lstHistory.BorderStyle = BorderStyle.None;
        _lstHistory.DrawMode = DrawMode.OwnerDrawFixed;
        _lstHistory.ItemHeight = 40;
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

        Label histHint = new Label();
        histHint.Text = "Double-click any entry to copy full line";
        histHint.Font = new Font("Segoe UI", 7.75f, FontStyle.Regular);
        histHint.ForeColor = FgMuted;
        histHint.Location = new Point(14, 426);
        histHint.AutoSize = true;
        histCard.Controls.Add(histHint);

        // Footer Bar
        Panel footer = new Panel();
        footer.BackColor = Color.FromArgb(18, 21, 29);
        footer.Location = new Point(0, 532);
        footer.Size = new Size(804, 34);
        Controls.Add(footer);

        Panel footerLine = new Panel();
        footerLine.BackColor = BorderSubtle;
        footerLine.Location = new Point(0, 0);
        footerLine.Size = new Size(804, 1);
        footer.Controls.Add(footerLine);

        _lblStatus = new Label();
        _lblStatus.Location = new Point(20, 8);
        _lblStatus.Size = new Size(540, 20);
        _lblStatus.Font = _fontSmall;
        _lblStatus.ForeColor = FgSecondary;
        _lblStatus.Text = "Ready";
        footer.Controls.Add(_lblStatus);

        Label lblFileTag = new Label();
        lblFileTag.Location = new Point(564, 8);
        lblFileTag.Size = new Size(220, 20);
        lblFileTag.Font = _fontSmall;
        lblFileTag.ForeColor = FgMuted;
        lblFileTag.TextAlign = ContentAlignment.TopRight;
        lblFileTag.Text = "Auto-save: starshifterproduct.txt";
        footer.Controls.Add(lblFileTag);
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
        Color rowBg = selected ? Color.FromArgb(37, 47, 72) : (e.Index % 2 == 0 ? BgInput : Color.FromArgb(18, 22, 30));

        using (SolidBrush bg = new SolidBrush(rowBg))
        {
            e.Graphics.FillRectangle(bg, e.Bounds);
        }

        if (selected)
        {
            using (SolidBrush bar = new SolidBrush(AccentCyan))
            {
                e.Graphics.FillRectangle(bar, e.Bounds.X, e.Bounds.Y + 4, 3, e.Bounds.Height - 8);
            }
        }

        using (Pen sep = new Pen(Color.FromArgb(28, 34, 46), 1f))
        {
            e.Graphics.DrawLine(sep, e.Bounds.X + 8, e.Bounds.Bottom - 1, e.Bounds.Right - 8, e.Bounds.Bottom - 1);
        }

        Rectangle userRect = new Rectangle(e.Bounds.X + 10, e.Bounds.Y + 4, e.Bounds.Width - 16, 18);
        Rectangle metaRect = new Rectangle(e.Bounds.X + 10, e.Bounds.Y + 21, e.Bounds.Width - 16, 15);

        TextRenderer.DrawText(e.Graphics, entry.Username, _fontHistUser, userRect, FgPrimary, TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        TextRenderer.DrawText(e.Graphics, entry.Meta, _fontHistMeta, metaRect, FgMuted, TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
    }

    private TextBox AddFieldRow(Control parent, string labelText, int y, bool withCopy, bool withHideToggle)
    {
        Label lbl = new Label();
        lbl.Text = labelText;
        lbl.Font = _fontSmall;
        lbl.ForeColor = FgSecondary;
        lbl.Location = new Point(18, y + 6);
        lbl.Size = new Size(74, 20);
        parent.Controls.Add(lbl);

        int boxWidth = withHideToggle ? 244 : (withCopy ? 302 : 366);
        ModernCard inputWrap = new ModernCard();
        inputWrap.FillColor = BgInput;
        inputWrap.BorderColor = BorderSubtle;
        inputWrap.CornerRadius = 6;
        inputWrap.Location = new Point(96, y);
        inputWrap.Size = new Size(boxWidth, 30);
        parent.Controls.Add(inputWrap);

        TextBox tb = new TextBox();
        tb.ReadOnly = true;
        tb.BackColor = BgInput;
        tb.ForeColor = FgPrimary;
        tb.BorderStyle = BorderStyle.None;
        tb.Font = _fontMono;
        tb.Location = new Point(10, 6);
        tb.Size = new Size(boxWidth - 20, 19);
        inputWrap.Controls.Add(tb);

        if (withHideToggle)
        {
            _btnTogglePass = MakeButton("Hide", new Point(346, y), new Size(52, 30), BtnSurface, _fontSmall);
            _btnTogglePass.BorderColor = BorderSubtle;
            _btnTogglePass.CornerRadius = 6;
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
            ModernButton copyBtn = MakeButton("Copy", new Point(404, y), new Size(58, 30), BtnSurface, _fontSmall);
            copyBtn.BorderColor = BorderSubtle;
            copyBtn.CornerRadius = 6;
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
        num.Location = new Point(x, y + 19);
        num.Size = new Size(width, 25);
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
            using (FileStream fs = new FileStream(_outputPath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite))
            using (StreamWriter writer = new StreamWriter(fs, new UTF8Encoding(false)))
            {
                writer.WriteLine(line);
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

        string meta = isoBday + "  •  " + DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        _lstHistory.Items.Insert(0, new HistoryEntry(line, username, meta));
        if (_lstHistory.Items.Count > 200)
        {
            _lstHistory.Items.RemoveAt(_lstHistory.Items.Count - 1);
        }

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
            if (_fontTitle != null) _fontTitle.Dispose();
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
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
    }
}
