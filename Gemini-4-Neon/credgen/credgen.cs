using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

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

internal sealed class MainForm : Form
{
    private readonly RNGCryptoServiceProvider _rng = new RNGCryptoServiceProvider();
    private readonly System.Windows.Forms.Timer _loopTimer = new System.Windows.Forms.Timer();
    private readonly string _outputPath;
    private int _generatedCount = 0;
    private bool _loopRunning = false;

    private TextBox _txtUser;
    private TextBox _txtPass;
    private TextBox _txtBday;
    private TextBox _txtCreated;
    private NumericUpDown _numDigits;
    private NumericUpDown _numPassLen;
    private NumericUpDown _numMinYear;
    private NumericUpDown _numMaxYear;
    private NumericUpDown _numDelay;
    private CheckBox _chkSymbols;
    private Button _btnGenerate;
    private Button _btnLoop;
    private Button _btnOpenFile;
    private ListBox _lstHistory;
    private Label _lblStatus;

    private static readonly Color BgDark = Color.FromArgb(24, 26, 31);
    private static readonly Color BgCard = Color.FromArgb(34, 38, 46);
    private static readonly Color BgInput = Color.FromArgb(20, 22, 27);
    private static readonly Color FgText = Color.FromArgb(236, 240, 246);
    private static readonly Color FgMuted = Color.FromArgb(156, 163, 175);
    private static readonly Color AccentBlue = Color.FromArgb(59, 130, 246);
    private static readonly Color AccentGreen = Color.FromArgb(34, 197, 94);
    private static readonly Color AccentRed = Color.FromArgb(239, 68, 68);
    private static readonly Color BtnNeutral = Color.FromArgb(52, 58, 70);

    public MainForm()
    {
        _outputPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "credentials.txt");

        Text = "CredGen";
        ClientSize = new Size(580, 520);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = BgDark;
        ForeColor = FgText;
        Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);

        BuildUi();

        _loopTimer.Tick += delegate { GenerateAndSaveOne(); };
        GenerateAndSaveOne();
    }

    private void BuildUi()
    {
        Font monoFont = new Font("Consolas", 10.5f, FontStyle.Regular);
        Font boldFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);

        Label title = new Label();
        title.Text = "CredGen";
        title.Font = new Font("Segoe UI", 14f, FontStyle.Bold);
        title.ForeColor = FgText;
        title.Location = new Point(18, 12);
        title.AutoSize = true;
        Controls.Add(title);

        Label subtitle = new Label();
        subtitle.Text = "Auto-saves to credentials.txt";
        subtitle.ForeColor = FgMuted;
        subtitle.Location = new Point(112, 19);
        subtitle.AutoSize = true;
        Controls.Add(subtitle);

        Panel card = new Panel();
        card.BackColor = BgCard;
        card.Location = new Point(18, 48);
        card.Size = new Size(544, 152);
        Controls.Add(card);

        _txtUser = AddFieldRow(card, "Username", 14, monoFont, true);
        _txtPass = AddFieldRow(card, "Password", 48, monoFont, true);
        _txtBday = AddFieldRow(card, "Birthday", 82, monoFont, true);
        _txtCreated = AddFieldRow(card, "Created", 116, monoFont, false);

        Panel optPanel = new Panel();
        optPanel.BackColor = BgCard;
        optPanel.Location = new Point(18, 212);
        optPanel.Size = new Size(544, 82);
        Controls.Add(optPanel);

        _numDigits = AddNumeric(optPanel, "Digits", 12, 12, 0, 8, 4, 0);
        _numPassLen = AddNumeric(optPanel, "Pass Len", 118, 12, 4, 64, 16, 0);
        _numMinYear = AddNumeric(optPanel, "Min Year", 232, 12, 1900, 2100, 1996, 0);
        _numMaxYear = AddNumeric(optPanel, "Max Year", 350, 12, 1900, 2100, 2003, 0);
        _numDelay = AddNumeric(optPanel, "Delay (s)", 462, 12, 0.1m, 60m, 1.0m, 1);

        _chkSymbols = new CheckBox();
        _chkSymbols.Text = "Include symbols (!@#$&)";
        _chkSymbols.Checked = true;
        _chkSymbols.ForeColor = FgText;
        _chkSymbols.AutoSize = true;
        _chkSymbols.Location = new Point(14, 52);
        optPanel.Controls.Add(_chkSymbols);

        _btnGenerate = MakeButton("Generate", new Point(18, 306), new Size(172, 36), AccentBlue, boldFont);
        _btnGenerate.Click += delegate { GenerateAndSaveOne(); };
        Controls.Add(_btnGenerate);

        _btnLoop = MakeButton("Start Auto-Loop", new Point(202, 306), new Size(176, 36), AccentGreen, boldFont);
        _btnLoop.Click += delegate { ToggleLoop(); };
        Controls.Add(_btnLoop);

        _btnOpenFile = MakeButton("Open credentials.txt", new Point(390, 306), new Size(172, 36), BtnNeutral, boldFont);
        _btnOpenFile.Click += delegate { OpenOutputFile(); };
        Controls.Add(_btnOpenFile);

        Label histLabel = new Label();
        histLabel.Text = "Session History (double-click a line to copy):";
        histLabel.ForeColor = FgMuted;
        histLabel.Location = new Point(18, 352);
        histLabel.AutoSize = true;
        Controls.Add(histLabel);

        _lstHistory = new ListBox();
        _lstHistory.Location = new Point(18, 374);
        _lstHistory.Size = new Size(544, 108);
        _lstHistory.BackColor = BgInput;
        _lstHistory.ForeColor = FgText;
        _lstHistory.BorderStyle = BorderStyle.FixedSingle;
        _lstHistory.Font = new Font("Consolas", 9f, FontStyle.Regular);
        _lstHistory.DoubleClick += delegate
        {
            if (_lstHistory.SelectedItem != null)
            {
                CopyToClipboard(_lstHistory.SelectedItem.ToString(), "History entry copied");
            }
        };
        Controls.Add(_lstHistory);

        _lblStatus = new Label();
        _lblStatus.Location = new Point(18, 490);
        _lblStatus.Size = new Size(544, 22);
        _lblStatus.ForeColor = FgMuted;
        _lblStatus.Text = "Ready";
        Controls.Add(_lblStatus);
    }

    private TextBox AddFieldRow(Panel parent, string labelText, int y, Font monoFont, bool withCopy)
    {
        Label lbl = new Label();
        lbl.Text = labelText;
        lbl.ForeColor = FgMuted;
        lbl.Location = new Point(12, y + 4);
        lbl.Size = new Size(76, 22);
        parent.Controls.Add(lbl);

        TextBox tb = new TextBox();
        tb.ReadOnly = true;
        tb.BackColor = BgInput;
        tb.ForeColor = FgText;
        tb.BorderStyle = BorderStyle.FixedSingle;
        tb.Font = monoFont;
        tb.Location = new Point(92, y);
        tb.Size = new Size(withCopy ? 366 : 438, 25);
        parent.Controls.Add(tb);

        if (withCopy)
        {
            Button copyBtn = MakeButton("Copy", new Point(466, y - 1), new Size(64, 26), BtnNeutral, Font);
            copyBtn.Click += delegate { CopyToClipboard(tb.Text, labelText + " copied"); };
            parent.Controls.Add(copyBtn);
        }

        return tb;
    }

    private NumericUpDown AddNumeric(Panel parent, string labelText, int x, int y, decimal min, decimal max, decimal val, int decimals)
    {
        Label lbl = new Label();
        lbl.Text = labelText;
        lbl.ForeColor = FgMuted;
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
        num.ForeColor = FgText;
        num.Location = new Point(x, y + 18);
        num.Size = new Size(70, 24);
        parent.Controls.Add(num);
        return num;
    }

    private static Button MakeButton(string text, Point loc, Size size, Color bg, Font font)
    {
        Button btn = new Button();
        btn.Text = text;
        btn.Location = loc;
        btn.Size = size;
        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.BorderSize = 0;
        btn.BackColor = bg;
        btn.ForeColor = Color.White;
        btn.Font = font;
        btn.Cursor = Cursors.Hand;
        return btn;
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

        string line = createdAt + " | " + username + ":" + password + ":" + birthday.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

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
            _lblStatus.Text = "Save error: " + ex.Message;
            return;
        }

        _generatedCount++;
        _txtUser.Text = username;
        _txtPass.Text = password;
        _txtBday.Text = birthday.ToString("MMMM dd, yyyy", CultureInfo.InvariantCulture);
        _txtCreated.Text = createdAt;

        _lstHistory.Items.Insert(0, line);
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
            _btnLoop.BackColor = AccentRed;
            _loopTimer.Start();
            _lblStatus.Text = "Auto-loop running every " + _numDelay.Value.ToString("0.0", CultureInfo.InvariantCulture) + "s...";
        }
    }

    private void StopLoop()
    {
        _loopTimer.Stop();
        _loopRunning = false;
        _btnLoop.Text = "Start Auto-Loop";
        _btnLoop.BackColor = AccentGreen;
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

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _loopTimer.Stop();
            _loopTimer.Dispose();
            _rng.Dispose();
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
