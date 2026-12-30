// FiveM Widget - liczba graczy na serwerze FiveM/RedM na pasku zadań Windows 10/11.
// Pokazuje też baterie urządzeń bezprzewodowych (Bluetooth, Logitech, pady Xbox).
// Łączy się z API cfx.re albo z podanym adresem serwera i z GitHubem po aktualizacje. Po włączeniu funkcji Discord
// także z aplikacją Discorda na tym komputerze oraz z discord.com (logowanie i awatary).
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.IO.Pipes;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

[assembly: System.Reflection.AssemblyVersion("1.7.9.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.7.9.0")]
[assembly: System.Reflection.AssemblyTitle("FiveM Widget")]
[assembly: System.Reflection.AssemblyProduct("FiveM Widget")]

// Skróty .lnk: interfejs Windows, kolejność metod musi zostać bez zmian
[ComImport, Guid("00021401-0000-0000-C000-000000000046")] class ShellLink { }
[ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IShellLink
{
    void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder f, int n, IntPtr data, uint flags);
    void GetIDList(out IntPtr id);
    void SetIDList(IntPtr id);
    void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n);
    void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string s);
    void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n);
    void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string s);
    void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n);
    void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string s);
    void GetHotkey(out short k);
    void SetHotkey(short k);
    void GetShowCmd(out int c);
    void SetShowCmd(int c);
    void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder s, int n, out int i);
    void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string s, int i);
    void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string s, uint r);
    void Resolve(IntPtr h, uint flags);
    void SetPath([MarshalAs(UnmanagedType.LPWStr)] string s);
}

static class Cfg
{
    // ---- wartości do zmiany ----
    public const string UpdateUrl = "https://raw.githubusercontent.com/xagresywny12/FiveMWidget/main/";
    public const string UpdateKey = "<RSAKeyValue><Modulus>3fjCA9fBmMNjMJx/t4Ru/Ix4d5D/4rCWVKEwbdnn5H+UhsDLApmOeEBbZpHOyv+zNA084St/h9ARvddhMmNfDTcLucocvvxppaH/0Uxqlo/L27Atg268TQ7EjI9/WYLmX6VctxUUFXCDgysouIQ67CpayV0LbmXfgDSI7U+1edSFxQ5RggyNjb9GFJLhJRGzJSONEcA8+c+jyO8eYCXvMHTl0SoqfjpvZ9RmLGSTCee/VatJ/M7vP3kKBoe58Q3THhttulsf/gnkO9MTKsxL7Y8u2tOAq2oLFIfflCSVvsHVYzwOdd3IIcKODArKPqqDB0dPtBEtF56rPlwafhA7EyXt266QalZK66fKX6Hj4RBcHJ9nxb8w1aBcYsJbp40MRyuA1FgPcHBibTgNogrCAxlKLeY7HsoMRHJwKIckseMmra1KgmiUw9tp25lMo9u6w5+SZdSbkcz+NLff35z17qYF1rThr8lv9ezeEEDAVrYmuglHyGusCuMdgjaCaZFh</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>";          // klucz publiczny autora (klucz-publiczny.txt)
    // lista zmian pokazywana po aktualizacji, do zmiany przy każdej wersji
    public static readonly string[] Changes = {
        "Dużo lepszy czas na baterii: widget uczy się każdego procentu osobno" };
    public const int ToastSeconds = 15;          // jak długo widać tę listę
    public const int UpdateMinutes = 60;         // co ile sprawdzać aktualizacje
    public static readonly int[] RefreshChoices = { 5, 15, 30, 60, 300 }; // sekundy; pierwsza to „na żywo”
    public const int CodeSeconds = 60;           // przy kodzie cfx.re częściej nie ma sensu, ich lista się spóźnia
    public const int MaxJsonBytes = 8 * 1024 * 1024; // większej odpowiedzi serwera nie czytamy
    public static int Refresh = 60;              // co ile sekund pytać o graczy
    public const int TimeoutMs = 10000;
    public const int FailsBeforeOffline = 3;     // tyle nieudanych prób z rzędu = "offline"
    public const int DefaultPort = 30120;
    public const int UsbSeconds = 5;             // co ile sprawdzać, czy coś podłączono lub odłączono
    public const int MouseSeconds = 10;          // szybkie sprawdzanie myszy na odbiorniku 3151 (wykrywa ładowanie)
    public const int ChargeHoldMinutes = 10;     // po tylu minutach bez wzrostu uznajemy, że nie ładuje
    public const int BatterySeconds = 300;       // co ile sprawdzać baterie
    public const int BatteryKeepMinutes = 60;    // jak długo pokazywać ostatni odczyt uśpionego urządzenia
    public const int BatteryMax = 4;             // ile baterii najwyżej na pasku
    public const int BatteryLow = 15, BatteryMid = 30;
    public const int GapPx = 6;                  // odstęp od zegara/traya
    public static readonly Color Online = Color.FromArgb(63, 200, 110);
    public static readonly Color Full = Color.FromArgb(240, 160, 40);
    public static readonly Color Offline = Color.FromArgb(225, 75, 75);
    public static readonly string[] Api = {
        "https://frontend.cfx-services.net/api/servers/single/",
        "https://servers-frontend.fivem.net/api/servers/single/"
    };

    // ---- ustawienia użytkownika: %APPDATA%\FiveMWidget\ustawienia.txt ----
    public static string Server = "";
    public static string Name = "NightSide";     // własna nazwa; pusta = nazwa z serwera
    public static bool ShowBatteries = true;
    public static List<string> HiddenBatteries = new List<string>();
    public static string PremiumCode = "";       // kod premium (podpisany kluczem autora), odblokowuje szybkie odświeżanie
    public static bool WarnLow = true;           // powiadomienie o słabej baterii
    public static readonly int[] WarnAt = { 20, 10 }; // procenty, od największego
    public static Dictionary<string, int> Warned = new Dictionary<string, int>(); // o jakim progu już powiadomiliśmy
    public static bool Animate = true;           // krótkie animacje przy zmianach
    public static int Zoom = 100;                // wielkość w procentach (100 = jak zegar Windows)
    public const int ZoomMin = 80, ZoomMax = 140;
    public static int Style = 0;                 // wygląd na pasku: 0 czysty, 1 kapsułki, 2 paski
    public static int KeyMic = 0, KeyHead = 0;   // skróty: kod klawisza + Hotkeys.Ctrl/Shift/Alt, 0 = brak
    public static bool AllScreens = true;
    public static bool Split = false;            // osoby, baterie i serwer jako osobne kawałki paska
    public const int Auto = int.MinValue;        // kawałek jeszcze nieprzeciągnięty: stoi obok pozostałych
    public static readonly int[] Places = { Auto, Auto, Auto, Auto, Auto, Auto }; // serwer, baterie, osoby: główny ekran, potem dodatkowe
    public static bool ShowServer = true;       // wyłączone: widget to tylko baterie i Discord
    public static int Face = 0;                  // czcionka na pasku, numer z Faces.Names
    public static bool AutostartSet = false;     // autostart włączamy sami tylko raz, potem decyduje użytkownik
    public static bool AutoUpdate = true;
    public static string SkipVersion = "";       // wersja, która się nie uruchomiła
    public static bool InGame = false;           // odświeżaj też wtedy, gdy gra zasłania pasek
    public static int Offset2 = 0;               // przesunięcie na dodatkowych ekranach
    public static int Offset = 0;                // przesunięcie w lewo (przeciąganie myszą)
    static string Dir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FiveMWidget"); } }

    public static void Load()
    {
        try
        {
            string f = Path.Combine(Dir, "ustawienia.txt");
            if (!File.Exists(f)) return;
            foreach (string line in File.ReadAllLines(f))
            {
                int i = line.IndexOf('=');
                if (i < 1) continue;
                string k = line.Substring(0, i).Trim(), v = line.Substring(i + 1).Trim();
                if (k == "serwer") Server = Fetcher.Normalize(v) ?? "";
                if (k == "nazwa") Name = v;
                if (k == "styl") { int st; if (int.TryParse(v, out st)) Style = Math.Max(0, Math.Min(2, st)); }
                if (k == "skrot_mikrofon") int.TryParse(v, out KeyMic);
                if (k == "skrot_sluchawki") int.TryParse(v, out KeyHead);
                if (k == "rozdzielone") Split = v == "1";
                if (k == "miejsca")
                {
                    string[] all = v.Split(',');
                    for (int n = 0; n < Places.Length && n < all.Length; n++) { int at; Places[n] = int.TryParse(all[n], out at) ? at : Auto; }
                }
                if (k == "pokaz_serwer") ShowServer = v != "0";
                if (k == "baterie") ShowBatteries = v != "0";
                if (k == "ukryte_baterie") HiddenBatteries = new List<string>(v.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries));
                if (k == "ostatni_poziom") level = v;
                if (k == "animacje") Animate = v != "0";
                if (k == "premium") PremiumCode = v;
                if (k == "slaba_bateria") WarnLow = v != "0";
                if (k == "powiadomiono")
                    foreach (string one in v.Split('|'))
                    {
                        int c = one.LastIndexOf(':'), p;
                        if (c > 0 && int.TryParse(one.Substring(c + 1), out p)) Warned[one.Substring(0, c)] = p;
                    }
                if (k == "rozmiar") { int old; int.TryParse(v, out old); Zoom = old == 2 ? 133 : old == 1 ? 117 : 100; } // stare ustawienie: mały, średni, duży
                if (k == "wielkosc") { int z; if (int.TryParse(v, out z)) Zoom = Math.Max(ZoomMin, Math.Min(ZoomMax, z)); }
                if (k == "wszystkie_ekrany") AllScreens = v != "0";
                int face, every;
                if (k == "odswiezanie" && int.TryParse(v, out every) && Array.IndexOf(RefreshChoices, every) >= 0) Refresh = every;
                if (k == "czcionka" && int.TryParse(v, out face) && face >= 0 && face <= Faces.Names.Length) Face = face;
                if (k == "autostart_ustawiony") AutostartSet = v == "1";
                if (k == "aktualizuj") AutoUpdate = v != "0";
                if (k == "pomin_wersje") SkipVersion = v;
                if (k == "odswiezaj_w_grze") InGame = v == "1";
                if (k == "przesuniecie2") int.TryParse(v, out Offset2);
                if (k == "przesuniecie") int.TryParse(v, out Offset);
            }
        }
        catch (Exception e) { Log(e); }
    }

    public static void Save()
    {
        try
        {
            Directory.CreateDirectory(Dir);
            List<string> warned = new List<string>();
            foreach (KeyValuePair<string, int> w in Warned) warned.Add(w.Key + ":" + w.Value);
            File.WriteAllLines(Path.Combine(Dir, "ustawienia.txt"), new[] { "premium=" + PremiumCode, "animacje=" + (Animate ? 1 : 0), "slaba_bateria=" + (WarnLow ? 1 : 0), "powiadomiono=" + string.Join("|", warned.ToArray()), "serwer=" + Server, "nazwa=" + Name, "rozdzielone=" + (Split ? 1 : 0), "miejsca=" + string.Join(",", Array.ConvertAll(Places, delegate(int n) { return n == Auto ? "" : n.ToString(); })), "pokaz_serwer=" + (ShowServer ? 1 : 0), "baterie=" + (ShowBatteries ? 1 : 0), "ukryte_baterie=" + string.Join("|", HiddenBatteries.ToArray()), "ostatni_poziom=" + level, "rozmiar=" + (Zoom > 125 ? 2 : Zoom > 108 ? 1 : 0), "wielkosc=" + Zoom, "styl=" + Style, "skrot_mikrofon=" + KeyMic, "skrot_sluchawki=" + KeyHead, "wszystkie_ekrany=" + (AllScreens ? 1 : 0), "odswiezanie=" + Refresh, "czcionka=" + Face, "autostart_ustawiony=" + (AutostartSet ? 1 : 0), "aktualizuj=" + (AutoUpdate ? 1 : 0), "pomin_wersje=" + SkipVersion, "odswiezaj_w_grze=" + (InGame ? 1 : 0), "przesuniecie2=" + Offset2, "przesuniecie=" + Offset });
        }
        catch (Exception e) { Log(e); }
    }

    // poziom sprzed podłączenia kabla, na wypadek uruchomienia widgetu z myszą na kablu
    static string level = "";
    public static void SaveLevel(string name, int percent)
    {
        string v = name.Replace("|", " ") + "|" + percent;
        if (percent < 0 || v == level) return;
        level = v; Save();
    }
    public static int LastLevel(string name)
    {
        int p;
        string n = name.Replace("|", " ") + "|";
        return level.StartsWith(n) && int.TryParse(level.Substring(n.Length), out p) && p >= 0 && p <= 100 ? p : -1;
    }

    // ostatnie zmiany odpowiedzi odbiornika myszy, przydatne przy szukaniu oznak ładowania
    static readonly List<string> history = new List<string>();
    public static void History(string raw)
    {
        history.Add(DateTime.Now.ToString("HH:mm:ss") + "  " + raw);
        if (history.Count > 200) history.RemoveAt(0);
        try { Directory.CreateDirectory(Dir); File.WriteAllLines(Path.Combine(Dir, "mysz.txt"), history.ToArray()); }
        catch (Exception e) { Log(e); }
    }

    public static Usage LoadUsage()
    {
        string[] l = new string[0];
        try { string f = Path.Combine(Dir, "zuzycie.txt"); if (File.Exists(f)) l = File.ReadAllLines(f); }
        catch (Exception e) { Log(e); }
        return Usage.Load(l, DateTime.Now);
    }
    public static string Shortcut(string exe, string args)
    {
        Directory.CreateDirectory(Dir);
        string file = Path.Combine(Dir, "Dolacz do serwera.lnk");
        IShellLink link = (IShellLink)new ShellLink();
        try
        {
            link.SetPath(exe);
            link.SetArguments(args);
            link.SetWorkingDirectory(Path.GetDirectoryName(exe));
            ((System.Runtime.InteropServices.ComTypes.IPersistFile)link).Save(file, true);
        }
        finally { Marshal.ReleaseComObject(link); }
        return file;
    }
    public static BatHistory LoadHistory()
    {
        string[] l = new string[0];
        try { string f = Path.Combine(Dir, "historia.txt"); if (File.Exists(f)) l = File.ReadAllLines(f); }
        catch (Exception e) { Log(e); }
        return BatHistory.Load(l, DateTime.Now);
    }
    public static void SaveHistory(BatHistory h)
    {
        try { Directory.CreateDirectory(Dir); File.WriteAllLines(Path.Combine(Dir, "historia.txt"), h.Save()); }
        catch (Exception e) { Log(e); }
    }
    public static void SaveUsage(Usage u)
    {
        try { Directory.CreateDirectory(Dir); File.WriteAllLines(Path.Combine(Dir, "zuzycie.txt"), u.Save());
            if (u.Checks.Count > 0)
            {
                string f = Path.Combine(Dir, "prognoza.txt");
                if (File.Exists(f) && new FileInfo(f).Length > 200000) File.Delete(f);
                File.AppendAllLines(f, u.Checks.ToArray());
                u.Checks.Clear();
            } }
        catch (Exception e) { Log(e); }
    }

    static string lastReport;
    public static void Report(string text) // lista wykrytych urządzeń, pomaga gdy czegoś brakuje
    {
        if (text == lastReport) return; // bez zbędnych zapisów na dysk
        lastReport = text;
        try { Directory.CreateDirectory(Dir); File.WriteAllText(Path.Combine(Dir, "urzadzenia.txt"), text); }
        catch (Exception e) { Log(e); }
    }

    public static void Log(Exception e) { Log(e.Message); }
    public static void Log(string text)
    {
        try
        {
            Directory.CreateDirectory(Dir);
            string f = Path.Combine(Dir, "log.txt");
            if (File.Exists(f) && new FileInfo(f).Length > 100000) File.Delete(f);
            File.AppendAllText(f, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " [FiveMWidget] " + text + Environment.NewLine);
        }
        catch { }
    }
}

class Status
{
    public bool Ok, NotFound;
    public int Players, Max;
    public string Name = "";
    public bool RedM;
}

// Mały parser JSON. Zastępuje System.Web.Extensions, które wczytuje do pamięci pół ASP.NET.
class MiniJson
{
    readonly string s; int i;
    MiniJson(string t) { s = t; }
    public static Dictionary<string, object> Parse(string t)
    {
        MiniJson j = new MiniJson(t);
        return j.Value(0) as Dictionary<string, object>;
    }
    static Exception Bad() { return new FormatException("Zły JSON"); }
    char Peek() { while (i < s.Length && s[i] <= ' ' || i == 0 && i < s.Length && s[i] == '\uFEFF') i++; if (i >= s.Length) throw Bad(); return s[i]; }
    void Need(char c) { if (Peek() != c) throw Bad(); i++; }

    object Value(int depth)
    {
        if (depth > 60) throw Bad();
        char c = Peek();
        if (c == '"') return Str();
        if (c == '{')
        {
            Dictionary<string, object> d = new Dictionary<string, object>();
            i++;
            if (Peek() == '}') { i++; return d; }
            while (true)
            {
                if (Peek() != '"') throw Bad();
                string k = Str();
                Need(':');
                d[k] = Value(depth + 1);
                if (Peek() == ',') { i++; continue; }
                Need('}');
                return d;
            }
        }
        if (c == '[')
        {
            List<object> l = new List<object>();
            i++;
            if (Peek() == ']') { i++; return l; }
            while (true)
            {
                l.Add(Value(depth + 1));
                if (Peek() == ',') { i++; continue; }
                Need(']');
                return l;
            }
        }
        int a = i;
        while (i < s.Length && (char.IsLetterOrDigit(s[i]) || s[i] == '-' || s[i] == '+' || s[i] == '.')) i++;
        string w = s.Substring(a, i - a);
        if (w == "true") return true;
        if (w == "false") return false;
        if (w == "null") return null;
        double n;
        if (!double.TryParse(w, NumberStyles.Float, CultureInfo.InvariantCulture, out n)) throw Bad();
        return n;
    }

    string Str()
    {
        int a = ++i;
        while (i < s.Length && s[i] != '"' && s[i] != '\\') i++;
        if (i >= s.Length) throw Bad();
        if (s[i] == '"') return s.Substring(a, i++ - a);
        StringBuilder b = new StringBuilder(s, a, i - a, 64);
        while (true)
        {
            if (i >= s.Length) throw Bad();
            char c = s[i++];
            if (c == '"') return b.ToString();
            if (c != '\\') { b.Append(c); continue; }
            if (i >= s.Length) throw Bad();
            c = s[i++];
            if (c == 'u')
            {
                int u;
                if (i + 4 > s.Length || !int.TryParse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out u)) throw Bad();
                b.Append((char)u); i += 4;
            }
            else b.Append(c == 'n' ? '\n' : c == 't' ? '\t' : c == 'r' ? '\r' : c == 'b' ? '\b' : c == 'f' ? '\f' : c);
        }
    }
}

static class Fetcher
{
    // Zwraca kod cfx ("abc123") albo "host:port"; null = zły adres.
    public static string Normalize(string s)
    {
        s = (s ?? "").Trim().ToLowerInvariant();
        s = Regex.Replace(s, @"^connect\s+", "");
        s = Regex.Replace(s, @"^[a-z]+://", "").TrimEnd(new[] { '/' });
        s = Regex.Replace(s, @"^connect/", "");
        s = Regex.Replace(s, @"^(www\.)?cfx\.re/join/", "");
        if (Regex.IsMatch(s, @"^[a-z0-9]{5,8}$")) return s;
        Match m = Regex.Match(s, @"^([a-z0-9-]+(?:\.[a-z0-9-]+)+|localhost)(?::(\d{1,5}))?$");
        if (!m.Success) return null;
        int port = m.Groups[2].Success ? int.Parse(m.Groups[2].Value) : Cfg.DefaultPort;
        return port < 1 || port > 65535 ? null : m.Groups[1].Value + ":" + port;
    }

    public static Status Get(string server)
    {
        return server.Contains(":") ? Direct(server) : ByCode(server);
    }

    // info.json bywa duży, a nazwa i rodzaj gry się nie zmieniają: pobieramy raz (po błędzie ponownie za 10 minut)
    static string infoFor, infoName = "";
    static bool infoRedM, infoOk;
    static DateTime infoAt;
    static Status Direct(string server)
    {
        Status st = Read(Json("http://" + server + "/dynamic.json"));
        if (infoFor != server || (!infoOk && (DateTime.UtcNow - infoAt).TotalMinutes > 10))
        {
            infoFor = server; infoAt = DateTime.UtcNow; infoOk = infoRedM = false; infoName = "";
            try
            {
                object o;
                Dictionary<string, object> v = Json("http://" + server + "/info.json").TryGetValue("vars", out o) ? o as Dictionary<string, object> : null;
                infoRedM = IsRedM(v);
                if (v != null && v.TryGetValue("sv_projectName", out o)) infoName = Clean(Convert.ToString(o));
                infoOk = true;
            }
            catch (Exception) { } // info.json bywa zablokowany; licznik działa bez niego
        }
        st.RedM = infoRedM;
        if (st.Name == "default FXServer" && infoName != "") st.Name = infoName;
        return st;
    }

    static Status ByCode(string code)
    {
        Exception last = null;
        foreach (string api in Cfg.Api)
        {
            try
            {
                Dictionary<string, object> root = Json(api + code);
                object o;
                Dictionary<string, object> d = root.TryGetValue("Data", out o) ? o as Dictionary<string, object> : null;
                if (d == null) throw new Exception("Brak pola Data w odpowiedzi API");
                Status st = Read(d);
                if (d.TryGetValue("vars", out o)) st.RedM = IsRedM(o);
                return st;
            }
            catch (WebException e)
            {
                HttpWebResponse r = e.Response as HttpWebResponse;
                if (r != null && r.StatusCode == HttpStatusCode.NotFound) return new Status { NotFound = true };
                last = e;
            }
            catch (Exception e) { last = e; }
        }
        throw last;
    }

    static bool IsRedM(object vars)
    {
        Dictionary<string, object> v = vars as Dictionary<string, object>;
        object g;
        return v != null && v.TryGetValue("gamename", out g) && Convert.ToString(g) == "rdr3";
    }

    static Status Read(Dictionary<string, object> d)
    {
        object o;
        if (!d.TryGetValue("clients", out o)) throw new Exception("Brak pola clients w odpowiedzi");
        Status st = new Status { Ok = true, Players = Convert.ToInt32(o) };
        if (d.TryGetValue("sv_maxclients", out o) || d.TryGetValue("svMaxclients", out o)) st.Max = Convert.ToInt32(o);
        if (d.TryGetValue("hostname", out o)) st.Name = Clean(Convert.ToString(o));
        return st;
    }

    static string Clean(string s) // bez kodów kolorów ^1 i nowych linii
    {
        s = Regex.Replace(s ?? "", @"\^[0-9]", "");
        s = Regex.Replace(s, @"\s+", " ").Trim();
        return s.Length > 100 ? s.Substring(0, 100) : s;
    }

    // Obcy serwer nie może zapchać pamięci ani trzymać połączenia bez końca.
    public static byte[] ReadLimited(Stream s, int maxBytes, int maxMs)
    {
        Stopwatch t = Stopwatch.StartNew();
        using (MemoryStream m = new MemoryStream())
        {
            byte[] b = new byte[65536];
            for (int n; (n = s.Read(b, 0, b.Length)) > 0; )
            {
                m.Write(b, 0, n);
                if (m.Length > maxBytes) throw new IOException("Odpowiedź jest za duża");
                if (t.ElapsedMilliseconds > maxMs) throw new IOException("Odpowiedź trwa za długo");
            }
            return m.ToArray();
        }
    }

    static Dictionary<string, object> Json(string url)
    {
        HttpWebRequest r = (HttpWebRequest)WebRequest.Create(url);
        r.Timeout = r.ReadWriteTimeout = Cfg.TimeoutMs;
        r.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) FiveMWidget/1.0";
        r.Accept = "application/json";
        r.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
        using (WebResponse res = r.GetResponse())
        using (Stream s = res.GetResponseStream())
        {
            Dictionary<string, object> d = MiniJson.Parse(Encoding.UTF8.GetString(ReadLimited(s, Cfg.MaxJsonBytes, 3 * Cfg.TimeoutMs)).TrimStart(new[] { '\uFEFF' }));
            if (d == null) throw new Exception("Zła odpowiedź: " + url);
            return d;
        }
    }
}

class Battery
{
    public string Id, Name;
    public string Kind = "inne";  // mysz, klawiatura, sluchawki, pad, inne
    public int Percent;          // -1 = nieznany
    public ushort Pid;
    public string Label { get { return Percent < 0 ? "?" : Percent + "%"; } }
    public bool Charging;
    public DateTime Seen = DateTime.Now, Rise = DateTime.MinValue;
    public bool GuessCharging, Cable, WasCable, Asleep, RoseAsleep;
}

// Odczyt baterii urządzeń bezprzewodowych: Bluetooth (dane z Windows), Logitech (HID++), pady Xbox (XInput).
static class Batteries
{
    static readonly Dictionary<string, Battery> known = new Dictionary<string, Battery>();
    static readonly StringBuilder report = new StringBuilder();

    public static List<Battery> Scan()
    {
        report.Length = 0;
        hid = null;
        List<Battery> now = new List<Battery>();
        Step("Bluetooth", now, Bluetooth);
        Step("Logitech", now, Logitech);
        missing = false;
        Step("Rongyuan", now, Rongyuan);
        Step("SteelSeries", now, SteelSeries);
        Step("Klawiatura", now, GamingKb);
        Step("Katalog", now, FromCatalog);
        Step("Razer", now, Razer);
        Step("CompX", now, Compx);
        Step("PlayStation", now, PlayStation);
        Step("Pady", now, Pads);
        foreach (Battery b in now) Note("WYNIK: " + b.Name + " | " + b.Kind + " | " + b.Percent + "%" + (b.Charging ? " | ładuje się" : ""));

        // kabel odpięty, a odbiornik jeszcze się nie odezwał: od razu gasimy błyskawicę
        foreach (Battery b in known.Values) if (b.Cable) { b.Cable = b.Charging = false; b.WasCable = true; b.Seen = DateTime.Now; }
        foreach (Battery b in now)
        {
            Battery old;
            known.TryGetValue(b.Id, out old);
            if (b.GuessCharging) GuessCharge(old != null && old.WasCable ? null : old, b, DateTime.Now);
            known[b.Id] = b;
        }
        Cfg.Report(report.ToString());
        return Collect();
    }

    // Odbiornik nie mówi, czy mysz się ładuje. Poznajemy to po podłączonym kablu albo po rosnącym poziomie.
    public static void GuessCharge(Battery old, Battery b, DateTime now)
    {
        if (old != null && !old.Cable) // po odpięciu kabla wyższy procent to skutek, a nie oznaka ładowania
        {
            b.Rise = old.Rise; b.RoseAsleep = old.RoseAsleep;
            if (b.Percent > old.Percent && (now - old.Seen).TotalMinutes < 10 && b.Asleep) { b.Rise = now; b.RoseAsleep = b.Asleep; }
            else if (b.Percent != old.Percent) b.Rise = DateTime.MinValue; // skok u myszy w ręce: wróciła z ładowania, już się nie ładuje
        }
        if (b.RoseAsleep && !b.Asleep) b.Rise = DateTime.MinValue; // zdjęta z ładowania i znów w ręce
        b.Charging = b.Cable || (b.Percent < 100 && (now - b.Rise).TotalMinutes < Cfg.ChargeHoldMinutes);
    }

    // Tania kontrola: Windows oddaje listę podłączonych urządzeń HID jednym wywołaniem, bez otwierania czegokolwiek.
    static string plugged;
    static int again;          // tyle razy powtórzyć pełne sprawdzenie, bo nowe urządzenie nie od razu odpowiada
    static DateTime nextQuick, nextRetry = DateTime.UtcNow.AddSeconds(30);
    static bool missing;       // znane urządzenie nie odpowiedziało
    static int retries = 10;
    public static List<Battery> Watch()
    {
        string p = Hid.Present();
        if (p != null && p != plugged)
        {
            bool first = plugged == null;
            plugged = p;
            if (!first)
            {
                List<string> ids = new List<string>();
                foreach (Match m in Regex.Matches(p, @"vid_3151&pid_([0-9a-f]{4})", RegexOptions.IgnoreCase)) if (!ids.Contains(m.Groups[1].Value)) ids.Add(m.Groups[1].Value);
                Cfg.History("USB: " + (ids.Count == 0 ? "brak myszy i odbiornika" : string.Join(", ", ids.ToArray())));
                again = 3;
                retries = 10;
            }
        }
        if (again > 0) { again--; return Scan(); }
        if (missing && retries > 0 && DateTime.UtcNow > nextRetry) // urządzenie jest, ale śpi: ponawiamy co 30 s, najwyżej 10 razy
        {
            retries--;
            nextRetry = DateTime.UtcNow.AddSeconds(30);
            return Scan();
        }
        if (DateTime.UtcNow < nextQuick) return null;
        nextQuick = DateTime.UtcNow.AddSeconds(Cfg.MouseSeconds - .5);
        return Quick();
    }

    // Szybkie sprawdzenie samej myszy: jedno pytanie do odbiornika, bez szukania urządzeń.
    static List<Battery> Quick()
    {
        bool any = false;
        foreach (Hid.Info d in new List<Hid.Info>(receivers.Values))
        {
            Battery old, b = AskRongyuan(d, 1);
            if (b == null) continue;
            if (known.TryGetValue(b.Id, out old)) b.Cable = old.Cable; // zmianę kabla zgłasza Windows, wtedy robimy pełne sprawdzenie
            GuessCharge(old != null && old.WasCable ? null : old, b, DateTime.Now);
            known[b.Id] = b;
            any = true;
        }
        return any ? Collect() : null;
    }

    static List<Battery> Collect()
    {
        List<Battery> all = new List<Battery>();
        foreach (string id in new List<string>(known.Keys))
        {
            Battery b = known[id];
            // uśpiona mysz nie odpowiada, więc przez jakiś czas pokazujemy ostatni odczyt
            if (!b.Cable && (DateTime.Now - b.Seen).TotalMinutes > Cfg.BatteryKeepMinutes) { known.Remove(id); continue; }
            if (!all.Exists(delegate(Battery o) { return o.Name == b.Name; })) all.Add(b);
        }
        all.Sort(delegate(Battery a, Battery b) { return string.CompareOrdinal(a.Id, b.Id); });
        return all;
    }

    static void Step(string name, List<Battery> res, Action<List<Battery>> f)
    {
        try { f(res); }
        catch (Exception e) { Note(name + ": błąd " + e.Message); Cfg.Log(e); }
    }
    static List<Hid.Info> hid; // lista urządzeń USB pobierana raz na sprawdzenie
    static List<Hid.Info> HidNow() { return hid ?? (hid = Hid.List()); }
    static readonly Dictionary<string, DateTime> noBattery = new Dictionary<string, DateTime>(); // np. słuchawki na kablu
    static void Note(string s) { report.AppendLine(s); }

    public static string KindFromName(string n)
    {
        n = n.ToLowerInvariant();
        if (Regex.IsMatch(n, "mouse|mysz|superlight|trackball|mx master|mx anywhere|viper|deathadder|basilisk")) return "mysz";
        if (Regex.IsMatch(n, "keyboard|klawiatur|keys|keychron")) return "klawiatura";
        if (Regex.IsMatch(n, "controller|gamepad|dualsense|dualshock|xbox")) return "pad";
        if (Regex.IsMatch(n, "headset|headphone|buds|airpods|słuchawk|hands-free|wh-|wf-|jbl|tune|freebuds|earphone")) return "sluchawki";
        return "inne";
    }

    // ---- Bluetooth: poziom baterii, który zna sam Windows ----
    static void Bluetooth(List<Battery> res)
    {
        Guid none = Guid.Empty;
        IntPtr set = Hid.SetupDiGetClassDevs(ref none, null, IntPtr.Zero, 0x2 | 0x4); // obecne, wszystkie klasy
        if (set == new IntPtr(-1)) return;
        try
        {
            Hid.DEVINFO di = Hid.DEVINFO.Create();
            for (int i = 0; Hid.SetupDiEnumDeviceInfo(set, i, ref di); i++)
            {
                byte[] lvl = Hid.Prop(set, ref di, "104EA319-6EE2-4701-BD47-8DDBF425BBE5", 2);
                if (lvl == null || lvl.Length != 1 || lvl[0] > 100) continue;
                string name = Str(Hid.Prop(set, ref di, "A45C254E-DF1C-4EFD-8020-67D146A850E0", 14));  // FriendlyName
                if (name == "") name = Str(Hid.Prop(set, ref di, "A45C254E-DF1C-4EFD-8020-67D146A850E0", 2)); // opis
                if (name == "") name = "Bluetooth";
                string kind = KindFromName(name);
                name = Regex.Replace(name, @"\s*Hands-Free.*$", "", RegexOptions.IgnoreCase);
                byte[] con = Hid.Prop(set, ref di, "83DA6326-97A6-4088-9453-A1923F573B29", 15); // czy połączone
                bool off = con != null && con.Length == 1 && con[0] == 0;
                Note("Bluetooth: " + name + " | " + lvl[0] + "%" + (off ? " | rozłączone" : ""));
                if (!off) res.Add(new Battery { Id = "bt:" + name, Name = name, Kind = kind, Percent = lvl[0] });
            }
        }
        finally { Hid.SetupDiDestroyDeviceInfoList(set); }
    }
    static string Str(byte[] b) { return b == null ? "" : Encoding.Unicode.GetString(b).TrimEnd(new[] { '\0' }).Trim(); }

    // ---- Logitech przez odbiornik USB lub kabel ----
    static void Logitech(List<Battery> res)
    {
        Dictionary<string, Hid.Info[]> groups = new Dictionary<string, Hid.Info[]>(); // [krótkie raporty, długie raporty]
        foreach (Hid.Info d in HidNow())
        {
            if (d.Page < 0xFF00) continue;
            Note(string.Format("HID: {0:X4}:{1:X4} strona {2:X4} użycie {3:X4} we {4} wy {5} | {6}", d.Vid, d.Pid, d.Page, d.Usage, d.In, d.Out, d.Product));
            if (d.Vid != 0x046D) continue;
            int slot = d.Out == 7 ? 0 : d.Out == 20 ? 1 : -1;
            if (slot < 0) continue;
            string key = Regex.Replace(d.Path.ToLowerInvariant(), @"&col[0-9a-f]+", "");
            key = Regex.Replace(key, @"&[0-9a-f]{4}#\{", "#{");
            if (!groups.ContainsKey(key)) groups[key] = new Hid.Info[2];
            if (groups[key][slot] == null) groups[key][slot] = d;
        }
        foreach (KeyValuePair<string, Hid.Info[]> g in groups)
        {
            DateTime when;
            if (noBattery.TryGetValue(g.Key, out when) && (DateTime.Now - when).TotalMinutes < 60) { Note("Logitech: pominięte, bez baterii"); continue; }
            HidPP.VoltageCurve = Catalog.LogitechCurve((g.Value[1] ?? g.Value[0]).Pid);
            using (HidLink link = new HidLink(g.Value[0], g.Value[1]))
            {
                if (!link.Ready) { Note("Logitech: nie można otworzyć urządzenia"); continue; }
                foreach (byte index in new byte[] { 0xFF, 1, 2, 3, 4, 5, 6 })
                {
                    Battery b = HidPP.Read(link, index, Note);
                    if (b == null && index == 0xFF && HidPP.Answered) { noBattery[g.Key] = DateTime.Now; break; }
                    if (b == null) continue;
                    b.Id = "logi:" + g.Key + ":" + index;
                    res.Add(b);
                    if (index == 0xFF) break;
                }
            }
        }
    }

    // ---- odbiorniki Rongyuan (3151): Secret Gear, Attack Shark, AJAZZ i inne ----
    // Protokół opisany w projektach battery-hub i ajazz-battery. Pytamy odbiornik, nie mysz, więc nie wpływa to na grę.
    static readonly Dictionary<string, Hid.Info> receivers = new Dictionary<string, Hid.Info>();
    static readonly Dictionary<string, string> lastRaw = new Dictionary<string, string>();

    static void Rongyuan(List<Battery> res)
    {
        receivers.Clear();
        foreach (Hid.Info d in HidNow())
        {
            if (d.Vid != 0x3151 || d.Page != 0xFFFF || d.Usage != 2 || d.Feature < 65) continue;
            Battery b = AskRongyuan(d, 5);
            Note(d.Product + ": " + (lastRaw.ContainsKey(d.Path) ? lastRaw[d.Path] : "brak odpowiedzi"));
            if (b == null)
            {
                Battery was;
                known.TryGetValue(IdOf(d), out was);
                if (!IsWired(d, lastEcho, was)) { receivers[d.Path] = d; continue; } // odbiornik jeszcze milczy, zapytamy za chwilę
                // Mysz na kablu nie podaje procentu, więc pokazujemy ostatni znany i błyskawicę.
                Note(NameOf(d) + ": na kablu");
                b = new Battery { Id = IdOf(d), Name = NameOf(d), Kind = "mysz", GuessCharging = true, Cable = true, Pid = was != null ? was.Pid : (ushort)0 };
                b.Percent = was != null ? was.Percent : Cfg.LastLevel(b.Name);
                if (was != null) { b.Seen = was.Seen; Cfg.SaveLevel(b.Name, b.Percent); }
                res.Add(b);
                continue;
            }
            b.Cable = HasCable(HidNow(), d);
            receivers[d.Path] = d;
            res.Add(b);
        }
    }

    static string NameOf(Hid.Info d) { return d.Product == "" ? "Mysz" : d.Product; }
    static string IdOf(Hid.Info d) { return "ry:" + NameOf(d); }
    static bool lastEcho;

    // Secret Gear ZX1 Ultra: odbiornik 5007 znika, a pojawia się mysz 4026, która na pytanie o baterię odsyła samo pytanie.
    public static bool IsWired(Hid.Info d, bool echo, Battery was)
    {
        return echo && (d.Pid == 0x4026 || (was != null && was.Pid != 0 && was.Pid != d.Pid));
    }

    // Mysz na kablu zgłasza się w Windows jako osobne urządzenie tej samej firmy, z innym numerem niż odbiornik.
    public static bool HasCable(List<Hid.Info> all, Hid.Info receiver)
    {
        return all.Exists(delegate(Hid.Info o)
        {
            if (o.Vid != receiver.Vid || o.Pid == receiver.Pid || KindFromName(o.Product) == "klawiatura") return false;
            return o.Pid == receiver.Pid + 1 || (o.Product != "" && (o.Product.Contains(receiver.Product) || receiver.Product.Contains(o.Product)))
                || (o.Page == 1 && o.Usage == 2 && !Regex.IsMatch(o.Product, "receiver|dongle|2\\.4g", RegexOptions.IgnoreCase));
        });
    }

    static Battery AskRongyuan(Hid.Info d, int tries)
    {
        byte[] ask = new byte[d.Feature];
        ask[1] = 0xF7; // stan baterii
        ask[8] = 0x08; // suma kontrolna
        for (int i = 0; i < tries; i++)
        {
            if (i > 0) Thread.Sleep(40);
            byte[] f = Hid.FeatureQuery(d, ask);
            lastEcho = f != null && f[1] == 0xF7;
            string raw = f == null ? "brak odpowiedzi" : BitConverter.ToString(f, 0, 12), was;
            if (!lastRaw.TryGetValue(d.Path, out was) || was != raw) { lastRaw[d.Path] = raw; Cfg.History(raw); }
            Battery b = ParseRongyuan(f, NameOf(d));
            if (b != null) { b.Id = IdOf(d); b.Pid = d.Pid; return b; }
        }
        return null;
    }

    // 00 <gotowe> <klawiatura %> <mysz %> <łącze klawiatury> <łącze myszy> .. <co sparowane: 1 klawiatura, 2 mysz>
    public static Battery ParseRongyuan(byte[] f, string name)
    {
        if (f == null || f.Length < 8 || f[1] == 0xF7) return null;
        bool keyboard = f[7] == 1 || (f[7] != 2 && KindFromName(name) == "klawiatura");
        int level = keyboard ? f[2] : f[3];
        if (level < 1 || level > 100) return null;
        return new Battery { Name = name, Kind = keyboard ? "klawiatura" : "mysz", Percent = level, Asleep = (keyboard ? f[4] : f[5]) != 0, GuessCharging = true };
    }

    // ---- SteelSeries Aerox i Prime (protokół z projektów rivalcfg, battery-hub i BatteryHub) ----
    static readonly ushort[] AeroxAir = { 0x1838, 0x1878, 0x1890, 0x1852, 0x185C, 0x1858, 0x1840, 0x1848, 0x1860 };   // odbiorniki
    static readonly ushort[] AeroxCable = { 0x183A, 0x187A, 0x1892, 0x1854, 0x185E, 0x185A, 0x1842, 0x184A };         // ta sama mysz na kablu

    static void SteelSeries(List<Battery> res)
    {
        foreach (bool cable in new[] { false, true }) // kabel na końcu, bo jego odczyt jest ważniejszy
            foreach (Hid.Info d in HidNow())
            {
                if (d.Vid != 0x1038 || d.Page != 0xFFC0 || d.Usage != 1 || d.Out < 3 || Array.IndexOf(cable ? AeroxCable : AeroxAir, d.Pid) < 0) continue;
                byte cmd = (byte)(cable ? 0x92 : 0xD2);
                bool percent = d.Pid == 0x1890 || d.Pid == 0x1892;
                string name = d.Product == "" ? "SteelSeries" : d.Product, id = "ss:" + (cable ? d.Pid - 2 : d.Pid).ToString("X4");
                Battery b = null;
                using (HidPipe pipe = new HidPipe(d))
                    for (int i = 0; i < 3 && b == null && pipe.Ready; i++)
                    {
                        byte[] ask = new byte[d.Out];
                        ask[1] = cmd;
                        if (!pipe.Send(ask)) break;
                        byte[] f = pipe.Wait(400, delegate(byte[] x) { return x.Length > 3 && x[1] == cmd; });
                        Note(name + (cable ? " (kabel): " : ": ") + (f == null ? "brak odpowiedzi" : BitConverter.ToString(f, 0, Math.Min(8, f.Length))));
                        b = ParseAerox(f, percent, cable);
                    }
                if (b == null) { missing = true; continue; }
                Battery was;
                if (b.Percent < 0 && known.TryGetValue(id, out was)) b.Percent = was.Percent;
                b.Id = id; b.Name = name; b.Kind = "mysz"; b.Cable = cable;
                res.RemoveAll(delegate(Battery o) { return o.Id == id; });
                res.Add(b);
            }
    }

    // 00 <polecenie> <stan> <procent>; starsze modele: 00 <polecenie> <ładowanie w najstarszym bicie, poziom co 5%>
    public static Battery ParseAerox(byte[] f, bool percent, bool cable)
    {
        if (f == null || f.Length < 4) return null;
        int state = f[2], level = f[3];
        if (percent)
        {
            if (state > 2 || (!cable && state == 0 && level == 0)) return null; // mysz wyłączona
            if (level > 100 && state == 0) return null;                          // jeszcze nieznany
            return new Battery { Percent = level > 100 ? -1 : level, Charging = state != 0 };
        }
        int step = state & 0x7F;
        if (step < 1 || step > 21) return null;
        return new Battery { Percent = (step - 1) * 5, Charging = (state & 0x80) != 0 };
    }

    // ---- urządzenia z tabeli Catalog ----
    static int Iface(Hid.Info d)
    {
        Match m = Regex.Match(d.Path, @"mi_([0-9a-f]{2})", RegexOptions.IgnoreCase);
        return m.Success ? Convert.ToInt32(m.Groups[1].Value, 16) : 0;
    }
    static bool Generic(string p) { return p.Length < 4 || Regex.IsMatch(p, @"receiver|dongle|2\.4g|^usb|wireless device|gaming mouse$", RegexOptions.IgnoreCase); }
    static byte[] Bare(byte[] f) { if (f == null || f.Length < 2 || f[0] != 0) return f; byte[] r = new byte[f.Length - 1]; Array.Copy(f, 1, r, 0, r.Length); return r; }
    static byte[] Fit(byte[] ask, int size) // Windows przyjmuje raport tylko o dokładnej długości
    {
        if (size <= 0) return null;
        for (int i = size; i < ask.Length; i++) if (ask[i] != 0) return null;
        byte[] r = new byte[size];
        Array.Copy(ask, r, Math.Min(size, ask.Length));
        return r;
    }

    static void FromCatalog(List<Battery> res)
    {
        foreach (bool wired in new[] { false, true }) // kabel na końcu, bo jego odczyt jest ważniejszy
            foreach (Model m in Catalog.All)
            {
                if (m.Wired != wired) continue;
                foreach (int pid in m.Pids)
                {
                    List<Hid.Info> dev = HidNow().FindAll(delegate(Hid.Info d) { return d.Vid == m.Vid && d.Pid == pid; });
                    if (dev.Count == 0) continue;
                    List<Hid.Info> chans = new List<Hid.Info>();
                    foreach (Chan c in m.Where ?? new[] { new Chan() })
                        foreach (Hid.Info d in dev)
                            if (!chans.Contains(d) && (m.Where == null ? d.Page >= 0xFF00 : (c.Page < 0 || d.Page == c.Page) && (c.Usage < 0 || d.Usage == c.Usage) && (c.Iface < 0 || Iface(d) == c.Iface))) chans.Add(d);
                    Talk t = null;
                    Got got = Got.Nothing;
                    foreach (Hid.Info d in chans)
                    {
                        t = new Talk { Pid = pid };
                        got = Converse(d, m.Steps, t);
                        if (got == Got.Nothing && m.Fallback != null) { t = new Talk { Pid = pid }; got = Converse(d, m.Fallback, t); }
                        if (got != Got.Nothing) break;
                    }
                    Note(m.Name + ": " + (got == Got.Ok ? "odczytane" : got == Got.Off ? "wyłączone albo uśpione" : "brak odpowiedzi"));
                    if (got == Got.Nothing) missing = true;
                    if (got != Got.Ok || t.Percent < 0) continue;
                    string product = dev[0].Product, id = "db:" + (m.Family ?? m.Name);
                    res.RemoveAll(delegate(Battery o) { return o.Id == id; });
                    res.Add(new Battery { Id = id, Name = Generic(product) ? m.Name : product, Kind = m.Kind, Percent = t.Percent, Charging = t.Charging == 1 || (wired && t.Charging < 0 && t.Percent < 100), Cable = wired });
                }
            }
    }

    static Got Converse(Hid.Info d, Step[] steps, Talk t)
    {
        using (HidPipe pipe = new HidPipe(d))
            foreach (Step s in steps)
            {
                Got g = Got.Nothing;
                byte[] ask = s.Make != null ? s.Make(t) : s.Ask;
                if (s.Via == Via.Feature)
                {
                    ask = Fit(ask, d.Feature);
                    if (ask != null)
                        Hid.Features(d, ask, s.ReportId, s.Wait, s.Tries, delegate(byte[] f) { g = s.Parse(f, t); return g != Got.Nothing; });
                }
                else if (pipe.Ready)
                {
                    ask = Fit(ask, s.Via == Via.Report ? d.Out : d.Feature);
                    if (ask != null && (s.Via == Via.Report ? pipe.Send(ask) : Hid.SetFeature(d, ask)))
                        pipe.Wait(s.Timeout, delegate(byte[] f) { g = s.Parse(Bare(f), t); return g != Got.Nothing; });
                }
                if (g == Got.Ok || (s.Optional && (g == Got.Nothing || t.Percent >= 0))) continue;
                return g;
            }
        return t.Percent >= 0 ? Got.Ok : Got.Nothing;
    }

    // ---- Razer, myszy i klawiatury: wspólny raport 90 bajtów, znany z OpenRazer ----
    static void Razer(List<Battery> res)
    {
        foreach (string row in Catalog.Razer.Split('|'))
        {
            int pid = Convert.ToInt32(row.Substring(0, 4), 16);
            byte tid = Convert.ToByte(row.Substring(4, 2), 16);
            bool cable = row[6] == '*';
            string model = "Razer " + row.Substring(cable ? 7 : 6);
            List<Hid.Info> dev = HidNow().FindAll(delegate(Hid.Info d) { return d.Vid == 0x1532 && d.Pid == pid && d.Feature == 91; });
            if (dev.Count == 0) continue;
            dev.Sort(delegate(Hid.Info a, Hid.Info b) { int n = Iface(a) - Iface(b); return n != 0 ? n : (b.Page == 1 && b.Usage == 2 ? 1 : 0) - (a.Page == 1 && a.Usage == 2 ? 1 : 0); });
            int level = -1, charge = -1;
            foreach (Hid.Info d in dev)
            {
                level = AskRazer(d, tid, 0x80);
                if (level < 0) continue;
                if (level > 0) charge = AskRazer(d, tid, 0x84);
                break;
            }
            Note(model + ": " + (level < 0 ? "brak odpowiedzi" : level == 0 ? "uśpione" : "odczytane"));
            if (level <= 0) { missing = true; continue; }
            string id = "rz:" + model;
            res.RemoveAll(delegate(Battery o) { return o.Id == id; });
            res.Add(new Battery { Id = id, Name = model, Kind = pid >= 0x0200 ? "klawiatura" : "mysz", Percent = Math.Max(1, (int)Math.Round(level * 100 / 255.0)), Charging = charge > 0, Cable = cable });
        }
    }
    public static byte[] RazerFrame(byte tid, byte cmd)
    {
        byte[] r = new byte[91];                       // [0] numer raportu, dalej 90 bajtów
        r[2] = tid; r[6] = 2; r[7] = 7; r[8] = cmd;
        for (int i = 3; i < 89; i++) r[89] ^= r[i];
        return r;
    }
    static int AskRazer(Hid.Info d, byte tid, byte cmd)
    {
        int v = -1;
        for (int i = 0; i < 3 && v < 0; i++)
            Hid.Features(d, RazerFrame(tid, cmd), 0, 40, 5, delegate(byte[] f)
            {
                if (f.Length < 91 || f[1] <= 1 || f[7] != 7 || f[8] != cmd) return false; // zajęty albo odpowiedź dla Synapse
                if (f[1] == 2) v = f[10];
                return true;
            });
        return v;
    }

    // ---- myszy na odbiornikach CompX ----
    static void Compx(List<Battery> res)
    {
        Dictionary<int, List<Hid.Info>> devs = new Dictionary<int, List<Hid.Info>>();
        foreach (Hid.Info d in HidNow())
        {
            int key = d.Vid << 16 | d.Pid;
            if (!devs.ContainsKey(key)) devs[key] = new List<Hid.Info>();
            devs[key].Add(d);
        }
        foreach (List<Hid.Info> dev in devs.Values)
        {
            if (!Catalog.IsCompx(dev)) continue;
            Hid.Info cmd = dev.Find(delegate(Hid.Info d) { return d.Page == 0xFF02 && d.Usage == 2; }), back = dev.Find(delegate(Hid.Info d) { return d.Page == 0xFF01 && d.In >= 10; });
            Talk t = new Talk { Pid = cmd.Pid };
            bool asleep = false;
            Func<byte[], bool> take = delegate(byte[] f)
            {
                if (Catalog.CompxAwake(f) == 0) asleep = true;
                return Catalog.ParseCompx(f, t, cmd.Vid) == Got.Ok;
            };
            bool direct = cmd.In >= 10 && cmd.Out >= 17;
            if (direct || back != null)
            {
                using (HidPipe pipe = new HidPipe(direct ? cmd : back))
                using (HidPipe send = direct || cmd.Out < 17 ? null : new HidPipe(cmd))
                    for (int i = 0; i < 4 && pipe.Ready && t.Percent < 0; i++) // układ często pomija pierwsze pytanie
                        foreach (byte[] ask in new[] { Catalog.CompxStatus, Catalog.CompxBattery })
                        {
                            if (t.Percent >= 0) break;
                            if (direct) pipe.Send(Fit(ask, cmd.Out));
                            else if (cmd.Feature >= 17) Hid.SetFeature(cmd, Fit(ask, cmd.Feature));
                            else if (send != null) send.Send(Fit(ask, cmd.Out));
                            pipe.Wait(250, delegate(byte[] f) { return take(f); });
                        }
            }
            else if (cmd.Feature >= 17)
                for (int i = 0; i < 3 && t.Percent < 0; i++)
                    Hid.Features(cmd, Fit(Catalog.CompxBattery, cmd.Feature), 8, 150, 3, delegate(byte[] f) { return take(f); });

            string brand = cmd.Vid == 0x373B ? "ATK / VXE" : cmd.Vid == 0x3710 ? "Pulsar" : cmd.Vid == 0x391D ? "VGN" : cmd.Vid == 0x25A7 ? "Redragon" : cmd.Vid == 0x260D ? "DAREU" : "Mysz bezprzewodowa";
            Note(brand + " (CompX): " + (t.Percent >= 0 ? "odczytane" : asleep ? "uśpiona" : "brak odpowiedzi"));
            if (t.Percent < 0) { missing = true; continue; }
            string id = "cx:" + cmd.Vid.ToString("X4");
            bool ch = t.Charging == 1;
            Battery had = res.Find(delegate(Battery o) { return o.Id == id; });
            if (had != null && had.Charging) continue; // mysz na kablu ważniejsza od odbiornika
            res.Remove(had);
            res.Add(new Battery { Id = id, Name = Generic(cmd.Product) ? brand : cmd.Product, Kind = "mysz", Percent = t.Percent, Charging = ch });
        }
    }

    // ---- pady PlayStation: bateria jest w zwykłych raportach pada, o nic nie pytamy ----
    static void PlayStation(List<Battery> res)
    {
        int n = 0;
        foreach (Hid.Info d in HidNow())
        {
            bool dual = d.Pid == 0x0CE6 || d.Pid == 0x0DF2, four = d.Pid == 0x05C4 || d.Pid == 0x09CC || d.Pid == 0x0BA0;
            if (d.Vid != 0x054C || d.Page != 1 || d.Usage != 5 || (!dual && !four)) continue;
            bool bt = d.Path.IndexOf("00001124-0000-1000-8000-00805f9b34fb", StringComparison.OrdinalIgnoreCase) >= 0;
            Talk t = new Talk();
            Got g = Got.Nothing;
            using (HidPipe pipe = new HidPipe(d))
                if (pipe.Ready) pipe.Wait(600, delegate(byte[] f) { g = dual ? Catalog.ParseDualSense(f, bt, t) : Catalog.ParseDualShock(f, bt, d.Pid == 0x0BA0, t); return g != Got.Nothing; });
            string name = d.Pid == 0x0DF2 ? "DualSense Edge" : dual ? "DualSense" : "DualShock 4";
            Note(name + ": " + (g == Got.Ok ? "odczytane" : bt ? "przez Bluetooth nie podaje baterii w tym trybie" : "brak odczytu"));
            if (g == Got.Ok) res.Add(new Battery { Id = "ps:" + n++, Name = name, Kind = "pad", Percent = t.Percent, Charging = t.Charging == 1 });
        }
    }

    static readonly string[] KbIds = { "258A:0150", "3554:FA09", "41E4:2001", "41E4:2004", "3837:201B", "391D:2A01", "391D:2A02", "258A:027B", "258A:024F", "258A:027F", "379A:A006" };

    // ---- klawiatury na odbiorniku "Gaming KB" 258A:0150 (Royal Kludge, LEOBOG, Redragon i inne) ----
    // Pytanie takie, jakie wysyła program Royal Kludge. Nie każda klawiatura z tym odbiornikiem odpowiada.
    static void GamingKb(List<Battery> res)
    {
        foreach (Hid.Info d in HidNow())
        {
            if (Array.IndexOf(KbIds, d.Vid.ToString("X4") + ":" + d.Pid.ToString("X4")) < 0 || d.Page != 0xFF02 || d.Usage != 2 || d.Out != 20 || d.In != 20) continue;
            byte[][] asks = { KbFrame(0x05, 0x01), KbFrame(0x4A, 0x01), KbFrame(0x4A, 0x00) }; // sesja i dwa warianty pytania o baterię
            Battery b = null;
            bool any = false;
            using (HidPipe pipe = new HidPipe(d))
                for (int way = 0; way < 2 && b == null && pipe.Ready; way++) // zwykły zapis, potem HidD_SetOutputReport
                {
                    foreach (byte[] a in asks)
                    {
                        if (way == 0) pipe.Send(a); else Hid.OutputReport(d, a);
                        byte[] f = pipe.Wait(350, delegate(byte[] x)
                        {
                            int c = x.Length > 1 ? x[1] & 0x7F : 0;
                            if (x[0] != 0x13 || (c != 0x4A && c != 0x0A && c != 0x05)) return false; // w raporcie tylko odpowiedzi o baterii i łączu
                            any = true;
                            Note("Gaming KB: " + BitConverter.ToString(x));
                            return ParseKb(x) != null;
                        });
                        b = ParseKb(f);
                        if (b != null) break;
                    }
                }
            if (!any) Note("Gaming KB: brak odpowiedzi");
            if (b == null) { missing = true; continue; }
            b.Id = "kb:" + d.Vid.ToString("X4") + d.Pid.ToString("X4");
            if (!Generic(d.Product) && d.Pid != 0x0150) b.Name = d.Product;
            res.Add(b);
        }
    }

    public static byte[] KbFrame(byte cmd, byte arg)
    {
        byte[] f = new byte[20];
        f[0] = 0x13; f[1] = cmd; f[2] = arg;
        f[19] = KbSum(f);
        return f;
    }
    static byte KbSum(byte[] f) { int n = 0; for (int i = 0; i < 19; i++) n += f[i]; return (byte)n; }

    public static Battery ParseKb(byte[] f)
    {
        if (f == null || f.Length < 20 || f[0] != 0x13 || f[19] != KbSum(f)) return null;
        int level, flags;
        if ((f[1] & 0x7F) == 0x4A && f[2] == 1 && f[3] == 0 && f[4] == 2) { level = f[5]; flags = f[6]; }
        else if (f[1] == 0x0A && f[2] == 1 && f[4] == 4 && f[5] == 5) { level = f[6]; flags = f[7]; }
        else return null;
        if (level < 1 || level > 100) return null;
        return new Battery { Name = "Klawiatura", Kind = "klawiatura", Percent = level, Charging = (flags & 0xF0) != 0 && (flags & 0x0F) == 0 };
    }

    // ---- pady Xbox: Windows podaje tylko 4 poziomy ----
    [StructLayout(LayoutKind.Sequential)] struct XBAT { public byte Type, Level; }
    [DllImport("xinput1_4.dll")] static extern int XInputGetBatteryInformation(int user, byte dev, out XBAT b);
    static void Pads(List<Battery> res)
    {
        for (int i = 0; i < 4; i++)
        {
            XBAT b;
            if (XInputGetBatteryInformation(i, 0, out b) != 0) continue;
            Note("Pad " + (i + 1) + ": typ " + b.Type + " poziom " + b.Level);
            if (b.Type != 2 && b.Type != 3) continue; // kabel albo brak danych
            res.Add(new Battery { Id = "pad:" + i, Name = "Pad " + (i + 1) + " (ok.)", Kind = "pad", Percent = new[] { 5, 25, 60, 100 }[b.Level & 3] });
        }
    }
}

// Szacowanie czasu na baterii. Dla każdego urządzenia uczy się, ile minut używania schodzi na KAŻDY 1%
// (dół baterii zwykle leci szybciej niż góra), osobno poprawia to dla gry na pełnym ekranie
// i koryguje wynik, gdy ostatnio schodzi szybciej albo wolniej niż zwykle.
class Usage
{
    class Track
    {
        public double[] Min = new double[101];      // Min[p]: minuty na zejście z p% na (p-1)%, 0 = nieznane
        public bool[] Real = new bool[101];         // zmierzone na żywo (false = odtworzone z historii)
        public double[] Mode = { 1, 1 };            // mnożnik: [0] pulpit, [1] pełny ekran
        public double Recent = 1;                   // ostatnio w porównaniu do zwykłego
        public double DayHours; public DateTime DayStart = DateTime.Now; // do przeliczenia godzin na dni
        public int From = -1, Last = -1;            // From = -1: czekamy na pierwszy spadek
        public double Acc, AccGame;                 // godziny używania od ostatniego spadku
    }
    readonly Dictionary<string, Track> all = new Dictionary<string, Track>();
    public readonly List<string> Checks = new List<string>(); // co przewidział, a co wyszło (do pliku prognoza.txt)
    public bool Game;                               // czy teraz jest coś na pełnym ekranie

    static string Key(string name) { return name.Replace("|", " "); }
    Track Of(string name) { Track t; if (!all.TryGetValue(Key(name), out t)) all[Key(name)] = t = new Track(); return t; }
    static double Limit(double v, double a, double b) { return Math.Max(a, Math.Min(b, v)); }

    // czas, w którym to urządzenie faktycznie pracowało
    public void Add(string name, double hours)
    {
        Track t = Of(name);
        t.DayHours += hours;
        if (t.From < 0) return;
        t.Acc += hours;
        if (Game) t.AccGame += hours;
    }
    public void Break() { foreach (Track t in all.Values) { t.From = -1; t.Acc = t.AccGame = 0; } } // komputer spał: nie wiemy, co się działo

    // Zwraca true, gdy jest co zapisać.
    public bool Note(Battery b)
    {
        if (b.Percent < 0) return false;
        Track t = Of(b.Name);
        int last = t.Last;
        if (b.Charging || last < 0 || b.Percent > last + 2) { t.From = -1; t.Acc = t.AccGame = 0; t.Last = b.Percent; return last != b.Percent; }
        if (b.Percent >= last) return false;        // bez zmian albo drobne wahanie odczytu
        t.Last = b.Percent;
        bool learned = false;
        if (t.From >= 0)                            // liczymy od spadku do spadku, bo początek pierwszego procentu jest nieznany
        {
            int drop = t.From - b.Percent;
            double min = t.Acc * 60 / drop;
            if (drop <= 3 && min >= .5)             // większy skok to błąd odczytu, nie pomiar
                for (int p = t.From; p > b.Percent; p--) { Learn(b.Name, t, p, min, t.AccGame > t.Acc / 2); learned = true; }
        }
        t.From = b.Percent; t.Acc = t.AccGame = 0;
        return learned;
    }

    void Learn(string name, Track t, int p, double min, bool game)
    {
        if (p < 1 || p > 100) return;
        min = Limit(min, .5, 900);
        int mode = game ? 1 : 0;
        double known = t.Real[p] ? t.Min[p] : Typical(t, p);
        if (known > 0)
        {
            Checks.Add(DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "|" + Key(name) + "|" + p + "%|przewidywane min " + (known * t.Mode[mode] * t.Recent).ToString("0.0", CultureInfo.InvariantCulture)
                + "|było " + min.ToString("0.0", CultureInfo.InvariantCulture) + (game ? "|pełny ekran" : "|pulpit"));
            if (t.Real[p]) t.Mode[mode] = Limit(t.Mode[mode] + .15 * (Limit(min / known, .4, 2.5) - t.Mode[mode]), .5, 2);
            t.Recent = Limit(t.Recent + .3 * (Limit(min / (known * t.Mode[mode]), .3, 2.5) - t.Recent), .5, 1.6);
        }
        double plain = min / t.Mode[mode];
        t.Min[p] = t.Real[p] ? t.Min[p] + .4 * (plain - t.Min[p]) : plain; // nowsze pomiary ważą więcej
        t.Real[p] = true;
    }

    // nieznany procent: średnia z sąsiednich, a jak nie ma, to ze wszystkich
    static double Typical(Track t, int p)
    {
        if (t.Min[p] > 0) return t.Min[p];
        foreach (int near in new[] { 5, 15, 100 })
        {
            double sum = 0; int n = 0;
            for (int i = Math.Max(1, p - near); i <= Math.Min(100, p + near); i++) if (t.Min[i] > 0) { sum += t.Min[i]; n++; }
            if (n > 0) return sum / n;
        }
        return 0;
    }
    static int Measured(Track t, bool real) { int n = 0; for (int i = 1; i <= 100; i++) if (real ? t.Real[i] : t.Min[i] > 0) n++; return n; }

    public double HoursLeft(Battery b)              // -1 = jeszcze za mało danych
    {
        Track t;
        if (b.Percent < 0 || !all.TryGetValue(Key(b.Name), out t) || Measured(t, false) < 2) return -1;
        double min = 0;
        for (int p = 1; p <= Math.Min(100, b.Percent); p++) min += Typical(t, p);
        return min * t.Mode[Game ? 1 : 0] * t.Recent / 60;
    }

    bool Unsure(Track t, int percent)
    {
        int n = 0;
        for (int p = 1; p <= Math.Min(100, percent); p++) if (t.Real[p]) n++;
        return Measured(t, true) < 8 || n < percent / 2;
    }

    public double Rate(string name)                 // procent na godzinę przy obecnym poziomie, 0 = nieznane
    {
        Track t;
        if (!all.TryGetValue(Key(name), out t) || Measured(t, false) < 2) return 0;
        double min = Typical(t, (int)Limit(t.Last, 1, 100)) * t.Mode[Game ? 1 : 0] * t.Recent;
        return min > 0 ? 60 / min : 0;
    }

    static double Nice(double h) { return h < 10 ? Math.Max(1, Math.Round(h)) : h < 100 ? Math.Round(h / 5) * 5 : Math.Round(h / 10) * 10; }

    public string Text(Battery b, DateTime now)
    {
        if (b.Charging || b.Percent < 0) return "";
        double h = HoursLeft(b);
        Track t;
        all.TryGetValue(Key(b.Name), out t);
        if (h < 0) return "uczę się, potrzebuję jeszcze " + Math.Max(1, 3 - (t == null ? 0 : Measured(t, false))) + "% zużycia";
        bool unsure = Unsure(t, b.Percent);
        double low = unsure ? h * .65 : h, high = unsure ? h * 1.35 : h;
        string s;
        if (high < 1) s = "mniej niż godzina używania";
        else if (unsure && low < 1) s = "wstępnie do " + Nice(high) + " godz. używania";
        else if (unsure && Nice(low) != Nice(high)) s = "wstępnie ok. " + Nice(low) + "–" + Nice(high) + " godz. używania";
        else s = h < 1 ? "mniej niż godzina używania" : "ok. " + Nice(h) + " godz. używania";
        double days = (now - t.DayStart).TotalDays;
        if (!unsure && days >= 3 && t.DayHours > 1)
        {
            double d = h / (t.DayHours / days);
            if (d >= 1.5) s += " (ok. " + Math.Round(d) + " dni)";
        }
        return s;
    }

    // Na start odtwarzamy krzywą z zapisanej historii wykresu. To przybliżenie (historia nie wie, kiedy
    // urządzenie leżało), więc każdy pomiar na żywo od razu je zastępuje.
    public void Seed(string name, List<HistPoint> l)
    {
        Track t = Of(name);
        if (Measured(t, false) > 0) return;
        Dictionary<int, double> found = new Dictionary<int, double>();
        int low = -1, from = -1; double acc = 0;
        for (int i = 0; i < l.Count; i++)
        {
            double gap = i == 0 ? double.MaxValue : (l[i].T - l[i - 1].T).TotalMinutes;
            if (gap > 40 || l[i].C || l[i].P > low + 2) { low = l[i].P; from = -1; acc = 0; continue; }
            acc += gap;
            if (l[i].P >= low) continue;
            low = l[i].P;
            if (from >= 0 && from - low <= 3) for (int p = from; p > low; p--) found[p] = acc / (from - low);
            from = low; acc = 0;
        }
        if (found.Count < 2) return;
        List<double> sorted = new List<double>(found.Values);
        sorted.Sort();
        double cap = 2 * sorted[sorted.Count / 2];  // długie leżenie nie może zawyżać
        foreach (KeyValuePair<int, double> p in found)
            if (p.Key >= 1 && p.Key <= 100) t.Min[p.Key] = Limit(p.Value, .5, cap);
    }

    public string[] Save()
    {
        List<string> r = new List<string>();
        CultureInfo c = CultureInfo.InvariantCulture;
        foreach (KeyValuePair<string, Track> a in all)
        {
            Track t = a.Value;
            StringBuilder s = new StringBuilder("k|" + a.Key + "|" + t.Mode[0].ToString("0.###", c) + "|" + t.Mode[1].ToString("0.###", c) + "|" + t.Recent.ToString("0.###", c)
                + "|" + t.DayHours.ToString("0.###", c) + "|" + t.DayStart.ToString("s", c) + "|");
            for (int p = 1; p <= 100; p++) if (t.Min[p] > 0) s.Append(p).Append(t.Real[p] ? ':' : '~').Append(t.Min[p].ToString("0.##", c)).Append(' ');
            r.Add(s.ToString());
        }
        return r.ToArray();
    }

    public static Usage Load(string[] lines, DateTime now)
    {
        Usage u = new Usage();
        CultureInfo c = CultureInfo.InvariantCulture;
        foreach (string line in lines)
        {
            try
            {
                string[] f = line.Split('|');
                if (f[0] != "k") continue;          // starszy zapis (jedna średnia) pomijamy
                Track t = new Track { Recent = Limit(double.Parse(f[4], c), .5, 1.6), DayHours = double.Parse(f[5], c), DayStart = DateTime.Parse(f[6], c) };
                t.Mode[0] = Limit(double.Parse(f[2], c), .5, 2); t.Mode[1] = Limit(double.Parse(f[3], c), .5, 2);
                foreach (Match m in Regex.Matches(f[7], @"(\d{1,3})([:~])([\d.]+)"))
                {
                    int p = int.Parse(m.Groups[1].Value);
                    if (p < 1 || p > 100) continue;
                    t.Min[p] = Limit(double.Parse(m.Groups[3].Value, c), .5, 900);
                    t.Real[p] = m.Groups[2].Value == ":";
                }
                double days = (now - t.DayStart).TotalDays;
                if (days < 0 || days > 365) { t.DayStart = now; t.DayHours = 0; }
                else if (days > 14) { t.DayStart = t.DayStart.AddDays(days / 2); t.DayHours /= 2; }
                u.all[f[1]] = t;
            }
            catch (Exception) { } // uszkodzona linia: uczymy się od nowa
        }
        return u;
    }
}

interface ILink
{
    byte[] Ask(byte index, byte feature, byte func, params byte[] p); // parametry odpowiedzi albo null
}

// Protokół HID++ 2.0 (Logitech). Tylko odczyt, niczego nie zmienia w urządzeniu.
static class HidPP
{
    public static int[] VoltageCurve; // dokładna krzywa dla znanych słuchawek
    public static bool Answered; // urządzenie odpowiada, ale nie ma żadnej funkcji baterii
    public static Battery Read(ILink link, byte index, Action<string> note)
    {
        Answered = false;
        bool any = false;
        if (link.Ask(index, 0, 1, 0, 0, 0xAA) == null) return null; // ping
        Battery b = new Battery { Name = "Logitech" };

        byte f = Feature(link, index, 0x0005);
        if (f != 0)
        {
            byte[] r = link.Ask(index, f, 0);
            int len = r == null ? 0 : r[0];
            StringBuilder n = new StringBuilder();
            while (n.Length < len)
            {
                r = link.Ask(index, f, 1, (byte)n.Length);
                if (r == null) break;
                int before = n.Length;
                for (int i = 0; i < r.Length && n.Length < len && r[i] != 0; i++) n.Append((char)r[i]);
                if (n.Length == before) break;
            }
            if (n.Length > 0) b.Name = n.ToString().Trim();
            r = link.Ask(index, f, 2);
            int t = r == null ? -1 : r[0];
            b.Kind = t == 0 || t == 2 ? "klawiatura" : t == 3 || t == 4 || t == 5 ? "mysz" : t == 8 ? "sluchawki" : Batteries.KindFromName(b.Name);
        }

        if ((f = Feature(link, index, 0x1004)) != 0)
        {
            any = true;
            byte[] r = link.Ask(index, f, 1);
            if (r != null)
            {
                b.Percent = r[0] > 0 ? r[0] : (r[1] & 8) != 0 ? 100 : (r[1] & 4) != 0 ? 55 : (r[1] & 2) != 0 ? 20 : 5;
                b.Charging = r[2] >= 1 && r[2] <= 3;
                return Done(b, note, "1004");
            }
        }
        if ((f = Feature(link, index, 0x1000)) != 0)
        {
            any = true;
            byte[] r = link.Ask(index, f, 0);
            if (r != null)
            {
                b.Charging = r[2] >= 1 && r[2] <= 4;
                b.Percent = r[2] == 3 ? 100 : r[0];
                if (b.Percent > 0) return Done(b, note, "1000"); // 0 = nieznany w trakcie ładowania
            }
        }
        if ((f = Feature(link, index, 0x1001)) != 0)
        {
            any = true;
            byte[] r = link.Ask(index, f, 0);
            if (r != null)
            {
                b.Percent = FromVoltage(r[0] << 8 | r[1]);
                b.Charging = (r[2] & 0x80) != 0;
                return Done(b, note, "1001");
            }
        }
        if ((f = Feature(link, index, 0x1F20)) != 0)
        {
            any = true;
            byte[] r = link.Ask(index, f, 0);
            if (r != null && (r[2] & 1) != 0)
            {
                b.Percent = VoltageCurve != null ? Catalog.FromCurve(r[0] << 8 | r[1], VoltageCurve) : FromVoltage(r[0] << 8 | r[1]);
                b.Charging = (r[2] & 2) != 0;
                return Done(b, note, "1F20");
            }
        }
        Answered = !any && b.Name != "Logitech";
        note("Logitech: " + b.Name + " odpowiada, ale nie podaje baterii");
        return null;
    }

    static Battery Done(Battery b, Action<string> note, string how)
    {
        b.Percent = Math.Max(0, Math.Min(100, b.Percent));
        note("Logitech: " + b.Name + " | " + b.Percent + "% | funkcja " + how);
        return b;
    }

    static byte Feature(ILink link, byte index, int id)
    {
        byte[] r = link.Ask(index, 0, 0, (byte)(id >> 8), (byte)id);
        return r == null ? (byte)0 : r[0];
    }

    // przybliżona krzywa rozładowania ogniwa litowego
    public static int FromVoltage(int mv)
    {
        int[] v = { 3500, 3579, 3646, 3671, 3717, 3751, 3778, 3811, 3859, 3922, 3989, 4067, 4186 };
        int[] p = { 0, 2, 5, 10, 20, 30, 40, 50, 60, 70, 80, 90, 100 };
        if (mv <= v[0]) return 0;
        for (int i = 1; i < v.Length; i++)
            if (mv <= v[i]) return p[i - 1] + (p[i] - p[i - 1]) * (mv - v[i - 1]) / (v[i] - v[i - 1]);
        return 100;
    }
}

// ---------------------------------------------------------------------------------------------
// Protokoły urządzeń: przeniesione z projektu Battery Hub (github.com/battery-hub/battery-hub).
// Same zapytania o baterię, bez zmiany jakichkolwiek ustawień urządzeń.
// ---------------------------------------------------------------------------------------------
static class Licence
{
    public const string BatteryHub = "MIT License\n\nCopyright (c) 2026 Battery Hub contributors\n\nPermission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the \"Software\"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:\n\nThe above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.\n\nTHE SOFTWARE IS PROVIDED \"AS IS\", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.";
}

// Premium: szybkie odświeżanie odblokowuje kod podpisany kluczem autora i związany z numerem komputera.
// Kodu nie da się podrobić bez klucza prywatnego, a każdy działa tylko na jednym komputerze.
static class Premium
{
    static string id;
    public static string MachineId // krótki, stały numer tego komputera, np. 9F3A-1C77-20BE
    {
        get
        {
            if (id != null) return id;
            string seed = "";
            try { using (RegistryKey k = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64).OpenSubKey(@"SOFTWARE\Microsoft\Cryptography")) if (k != null) seed = k.GetValue("MachineGuid") as string ?? ""; }
            catch (Exception e) { Cfg.Log(e); }
            if (seed == "") seed = Environment.MachineName;
            using (SHA256Managed h = new SHA256Managed())
            {
                string x = BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes("FiveMWidget\n" + seed))).Replace("-", "").Substring(0, 12);
                return id = x.Substring(0, 4) + "-" + x.Substring(4, 4) + "-" + x.Substring(8, 4);
            }
        }
    }
    static byte[] Message(string machine, string expiry) { return Encoding.ASCII.GetBytes("FiveMWidget-premium\n" + machine + "\n" + expiry); }

    // Dla autora: tworzy kod dla podanego numeru komputera. expiry: "0" = na zawsze albo data RRRR-MM-DD.
    public static string Make(RSACryptoServiceProvider rsa, string machine, string expiry)
    {
        byte[] sig = rsa.SignData(Message(machine.Trim().ToUpperInvariant(), expiry), "SHA256");
        return expiry + "|" + Convert.ToBase64String(sig);
    }

    // Sprawdza kod na TYM komputerze. until = data ważności (MinValue gdy na zawsze).
    public static bool Check(string code, out DateTime until, out bool forever)
    {
        until = DateTime.MinValue; forever = false;
        if (string.IsNullOrEmpty(code) || Cfg.UpdateKey == "") return false;
        try
        {
            string raw = code.Trim();
            int bar = raw.IndexOf('|');
            if (bar < 0) return false;
            string expiry = raw.Substring(0, bar);
            byte[] sig = Convert.FromBase64String(raw.Substring(bar + 1));
            using (RSACryptoServiceProvider rsa = new RSACryptoServiceProvider())
            {
                rsa.PersistKeyInCsp = false;
                rsa.FromXmlString(Cfg.UpdateKey);
                if (!rsa.VerifyData(Message(MachineId, expiry), "SHA256", sig)) return false;
            }
            if (expiry == "0") { forever = true; return true; }
            if (!DateTime.TryParseExact(expiry, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out until)) return false;
            return DateTime.Now.Date <= until;
        }
        catch (FormatException) { return false; }
        catch (CryptographicException) { return false; }
    }

    static string lastCode; static DateTime lastDay; static bool active, forever; static DateTime until;
    static void Fresh()
    {
        if (lastCode == Cfg.PremiumCode && lastDay == DateTime.Now.Date) return; // sprawdzamy raz dziennie, nie co klatkę
        lastCode = Cfg.PremiumCode; lastDay = DateTime.Now.Date;
        active = Check(Cfg.PremiumCode, out until, out forever);
    }
    public static bool Active { get { Fresh(); return active; } }
    public static string Status
    {
        get
        {
            Fresh();
            if (!active) return Cfg.PremiumCode == "" ? "Nieaktywne" : "Kod nieważny lub z innego komputera";
            return forever ? "Aktywne na zawsze" : "Aktywne do " + until.ToString("d");
        }
    }
    // Zapisuje wklejony kod, jeśli jest ważny na tym komputerze.
    public static bool Activate(string code)
    {
        DateTime u; bool f;
        if (!Check(code, out u, out f)) return false;
        Cfg.PremiumCode = code.Trim(); Cfg.Save();
        lastCode = null;
        return true;
    }
}

enum Got { Nothing, Ok, Off }              // nie ta ramka / odczytane / urządzenie wyłączone
enum Via { Report, Feature, FeatureThenReport }

class Talk { public int Pid, Percent = -1, Charging = -1, Tag; } // Charging: -1 nieznane, 0 nie, 1 tak

class Step
{
    public byte[] Ask;
    public Func<Talk, byte[]> Make;        // zapytanie zależne od poprzedniej odpowiedzi
    public Func<byte[], Talk, Got> Parse;
    public Via Via = Via.Report;
    public byte ReportId;
    public int Wait = 50, Tries = 4, Timeout = 1200;
    public bool Optional;
}

class Chan { public int Page = -1, Usage = -1, Iface = -1; }

class Model
{
    public string Name, Family, Kind;
    public int Vid; public int[] Pids;
    public Chan[] Where;                   // null = każda kolekcja producenta
    public Step[] Steps, Fallback;
    public bool Wired;
}

static class Catalog
{
    // ---- pomocnicze ----
    static byte[] B(params int[] v) { byte[] r = new byte[v.Length]; for (int i = 0; i < v.Length; i++) r[i] = (byte)v[i]; return r; }
    static byte[] Pad(int n, params int[] v) { byte[] r = B(v); Array.Resize(ref r, Math.Max(n, r.Length)); return r; }
    static int[] P(params int[] v) { return v; }
    static Chan C(int page, int usage, int iface) { return new Chan { Page = page, Usage = usage, Iface = iface }; }
    static Step S(byte[] ask, Func<byte[], Talk, Got> parse) { return new Step { Ask = ask, Parse = parse }; }
    static Step Opt(Step s, int timeout) { s.Optional = true; s.Timeout = timeout; return s; }
    static Got Level(Talk t, int v) { t.Percent = Math.Max(0, Math.Min(100, v)); return Got.Ok; }
    static Got Level(Talk t, int v, bool charging) { t.Charging = charging ? 1 : 0; return Level(t, v); }
    static Got Charge(Talk t, bool on) { t.Charging = on ? 1 : 0; return Got.Ok; }
    static int Scale(int v, int min, int max) { return (int)Math.Floor(Math.Min(100.0, Math.Max(0.0, (v - min) * 100.0 / (max - min))) + .5); }
    static int Curve(int mv, params int[] p) // pary: napięcie, procent (malejąco)
    {
        if (mv >= p[0]) return p[1];
        for (int i = 2; i < p.Length; i += 2)
            if (mv >= p[i]) return (int)Math.Floor(p[i + 1] + (double)(mv - p[i]) * (p[i - 1] - p[i + 1]) / (p[i - 2] - p[i]) + .5);
        return 0;
    }
    static Model M(string name, string kind, int vid, int[] pids, Chan where, params Step[] steps)
    {
        return new Model { Name = name, Kind = kind, Vid = vid, Pids = pids, Where = where == null ? null : new[] { where }, Steps = steps };
    }
    static Model Cable(Model m, string family) { m.Wired = true; m.Family = family; return m; }
    static Model Again(Model m, params Step[] steps) { m.Fallback = steps; return m; }
    const string H = "sluchawki", Mo = "mysz", K = "klawiatura", G = "pad";

    // ---- SteelSeries ----
    static readonly Chan Nova = C(0xFFC0, 1, 3);
    static readonly int[] NovaSteps = P(0x2202, 0x2206, 0x220A, 0x223A, 0x227A, 0x22A4); // podają poziom 0-4
    static Got NovaWireless(byte[] f, Talk t)
    {
        if (f.Length < 5 || f[0] != 0xB0) return Got.Nothing;
        return f[1] != 3 ? Got.Off : Level(t, f[3], f[4] == 1);
    }
    static Got Nova7(byte[] f, Talk t)
    {
        if (f.Length < 4 || f[0] != 0xB0) return Got.Nothing;
        if (f[1] == 1 || f[1] == 2 || f[3] == 0) return Got.Off;
        return Level(t, Array.IndexOf(NovaSteps, t.Pid) >= 0 ? Scale(f[2], 0, 4) : f[2], f[3] == 1 || f[3] == 2);
    }
    static Step Arctis7()
    {
        return S(B(6, 0x18), delegate(byte[] f, Talk t) { return f.Length < 3 || f[0] != 6 || f[1] != 0x18 ? Got.Nothing : f[2] == 0 ? Got.Off : Level(t, f[2]); });
    }
    static Got Aerox(byte[] f, Talk t)
    {
        if (f.Length < 2) return Got.Nothing;
        int v = ((f[1] & 0x7F) - 1) * 5;
        return v < 0 || v > 100 ? Got.Off : Level(t, v, (f[1] & 0x80) != 0);
    }

    // ---- HyperX ----
    static Got HxCharge(Talk t, int s) { return s == 1 ? Charge(t, true) : s == 2 ? Charge(t, false) : Got.Nothing; }
    static int FlightLevel(int mv) { return Curve(mv, 3975, 100, 3900, 80, 3800, 50, 3700, 25, 3648, 8, 0, 0); }
    static Step[] Cloud3()
    {
        return new[] {
            S(Pad(52, 0x66, 0x89), delegate(byte[] f, Talk t) { return f.Length < 5 || f[0] != 0x66 || f[1] != 0x89 || (f[2] == 0 && f[3] == 0 && f[4] == 0) ? Got.Nothing : f[4] > 100 ? Got.Off : Level(t, f[4]); }),
            Opt(S(Pad(52, 0x66, 0x8A), delegate(byte[] f, Talk t) { return f.Length < 3 || f[0] != 0x66 || (f[1] != 0x8A && f[1] != 0x0C) ? Got.Nothing : HxCharge(t, f[2]); }), 400) };
    }
    static Step[] Cloud2(int len)
    {
        return new[] {
            S(Pad(len, 6, 0xFF, 0xBB, 2, 0), delegate(byte[] f, Talk t) { return f.Length < 8 || f[0] != 6 || f[1] != 0xFF || f[2] != 0xBB || f[3] != 2 || (f[5] == 0 && f[6] == 0 && f[7] == 0) || f[7] > 100 ? Got.Nothing : Level(t, f[7]); }),
            S(Pad(len, 6, 0xFF, 0xBB, 3, 0), delegate(byte[] f, Talk t) { return f.Length < 8 || f[0] != 6 || f[1] != 0xFF || f[2] != 0xBB || f[3] != 3 ? Got.Nothing : Charge(t, f[4] == 1); }) };
    }
    static Step Alpha(int cmd, Func<byte[], Talk, Got> parse)
    {
        return S(Pad(31, 0x21, 0xBB, cmd), delegate(byte[] f, Talk t) { return f.Length < 4 || f[0] != 0x21 || f[1] != 0xBB || f[2] != cmd ? Got.Nothing : parse(f, t); });
    }
    static Step Alpha2Link() { return S(Pad(64, 0x52, 1), delegate(byte[] f, Talk t) { return f.Length < 3 || f[0] != 0x53 || f[1] != 1 ? Got.Nothing : f[2] != 0 ? Got.Ok : Got.Off; }); }
    static Step Alpha2Level() { return S(Pad(64, 0x50, 2), delegate(byte[] f, Talk t) { return f.Length < 4 || f[0] != 0x51 || f[1] != 2 || f[2] < 1 || f[2] > 100 ? Got.Nothing : Level(t, f[2], f[3] == 1); }); }
    static Step Flight()
    {
        return S(Pad(20, 0x21, 0xFF, 5), delegate(byte[] f, Talk t)
        {
            if (f.Length != 15 && f.Length != 20) return Got.Nothing;
            int mv = f[3] << 8 | f[4];
            return mv < 3000 ? Got.Nothing : Level(t, FlightLevel(mv), mv > 0x100B);
        });
    }
    static Step Avnera(int wait, int tries, byte[] ask, Func<byte[], Talk, Got> parse)
    {
        Array.Resize(ref ask, 64);
        return new Step { Via = Via.Feature, Ask = ask, ReportId = 0xFF, Wait = wait, Tries = tries, Parse = parse };
    }
    static Step[] HxCore()
    {
        Step link = Avnera(20, 10, B(0xFF, 7, 0, 0xFD, 4, 0, 0, 2, 0x82, 3, 5, 0x29, 0x0F, 0, 0, 3, 0x68, 0x10), delegate(byte[] f, Talk t)
        { return f.Length < 13 || f[0] != 0xFF || f[1] != 0x0C || f[2] != 5 ? Got.Nothing : f[11] == 1 ? Got.Ok : f[11] == 3 ? Got.Off : Got.Nothing; });
        link.Optional = true;
        return new[] { link, Avnera(20, 8, B(0xFF, 7, 0, 0xFD, 4, 0x0C, 0xF1, 2, 1, 4, 0xF0, 0x0C), delegate(byte[] f, Talk t)
        {
            if (f.Length < 13 || f[0] != 0xFF || f[1] != 0x12 || f[3] != 0xFE) return Got.Nothing;
            int mv = f[11] | f[12] << 8;
            return mv < 2500 || mv > 4500 ? (mv == 0 ? Got.Off : Got.Nothing) : Level(t, FlightLevel(mv), f[9] == 5);
        }) };
    }
    static Step FlightS(int cmd, Func<byte[], Talk, Got> parse) { return S(Pad(62, 6, 0, 2, 0, 0x9A, 0, 0, 0x68, 0x4A, 0x8E, 0x0A, 0, 0, 0, 0xBB, cmd), parse); }

    // ---- Corsair ----
    static Got Tenths(int v, Talk t) { return v >= 10 && v <= 1000 ? Level(t, (int)Math.Floor(v / 10.0 + .5)) : Got.Nothing; }
    static Got Fine(int v, Talk t) { return Got.Ok; }
    static Step Bragi(bool prefix, int target, int prop, Func<int, Talk, Got> parse)
    {
        return S(prefix ? Pad(65, 0, 2, target, 2, prop, 0) : Pad(64, 2, target, 2, prop, 0), delegate(byte[] f, Talk t)
        {
            if (f.Length < 6 || f[0] != 1 || f[2] != 2) return Got.Nothing;
            if (f[1] != (target == 9 ? 1 : 0)) return f[3] == 5 ? Got.Off : Got.Nothing;
            return f[3] == 5 ? Got.Off : f[3] == 0 ? parse(f[4] | f[5] << 8, t) : Got.Nothing;
        });
    }
    static Step Olh(int target)
    {
        return S(Pad(65, 0, target, 2, 0x0F), delegate(byte[] f, Talk t)
        { return f.Length < 5 || f[0] != target - 8 || f[1] != 2 ? Got.Nothing : f[2] == 5 ? Got.Off : f[2] == 0 ? Tenths(f[3] | f[4] << 8, t) : Got.Nothing; });
    }
    static Step Slip(int len, int end, int prop, Func<int, Talk, Got> parse)
    {
        return S(Pad(len, 0, end, 1, 1, 2, prop), delegate(byte[] f, Talk t)
        { return f.Length < 7 || f[0] != end || f[2] != 1 || f[3] != 2 ? Got.Nothing : f[4] != 0 ? Got.Off : parse(f[5] | f[6] << 8, t); });
    }
    static Got BragiCharge(int v, Talk t) { return v == 1 ? Charge(t, true) : v == 2 || v == 3 ? Charge(t, false) : Got.Nothing; }

    // ---- Razer, słuchawki ----
    static byte[] RazerAsk(int cmd, int domain)
    {
        byte[] r = Pad(64, 2, 0, 0x60, 0, 0, 0, 4, 0, 0, domain, cmd);
        for (int i = 0; i < 62; i++) r[62] ^= r[i];
        return r;
    }
    static Step V3(int domain)
    {
        return S(RazerAsk(0x21, domain), delegate(byte[] f, Talk t)
        {
            return f.Length < 14 || f[0] != 2 || f[1] != 2 || f[2] != 0x60 || (f[9] != domain && f[9] != 0x80) || f[10] != 0x21 || (f[11] != 1 && f[11] != 2) || f[12] != 1
                ? Got.Nothing : f[13] == 0 || f[13] > 100 ? Got.Off : Level(t, f[13]);
        });
    }
    static Step Mtk(int domain)
    {
        return S(RazerAsk(0x21, domain), delegate(byte[] f, Talk t)
        {
            return f.Length < 14 || f[0] != 2 || (f[2] & 0xE0) != 0x60 || (f[9] != domain && f[9] != 0x80) || f[10] != 0x21 || (f[11] != 1 && f[11] != 2) || f[12] != 1
                ? Got.Nothing : f[13] == 0 || f[13] > 100 ? Got.Off : Level(t, f[13]);
        });
    }
    static Step RzCharge(int domain)
    {
        return Opt(S(RazerAsk(0x2A, domain), delegate(byte[] f, Talk t)
        {
            return f.Length < 14 || f[0] != 2 || (f[2] & 0xE0) != 0x60 || (f[9] != domain && f[9] != 0x80) || f[10] != 0x2A || (f[11] != 1 && f[11] != 2) || f[12] != 1 || f[13] > 1
                ? Got.Nothing : Charge(t, f[13] == 1);
        }), 600);
    }
    static int LiIon(int mv) { return Curve(mv, 4150, 100, 4000, 85, 3900, 70, 3800, 55, 3700, 35, 3600, 20, 3500, 8, 3320, 0); }
    static Step Nari(bool essential)
    {
        return Avnera(100, 5, B(0xFF, 0x0A, 0, 0xFD, 4, 0x12, 0xF1, 2, 5), delegate(byte[] f, Talk t)
        {
            if (f.Length < (essential ? 15 : 14) || f[0] != 0xFF || f[1] != 0x0F || f[3] != 0xFE) return Got.Nothing;
            int mv = f[12] << 8 | f[13];
            if (mv == 0) return Got.Off;
            bool nari = essential || t.Pid == 0x051C;
            if (f[11] == 6 || (nari && f[9] == 6)) return Level(t, 100, false);
            return Level(t, essential && f[14] >= 1 && f[14] <= 100 ? f[14] : LiIon(mv), f[11] == 9 || (nari && f[9] == 5));
        });
    }
    static Step V3x(int cmd, Func<int, Talk, Got> parse)
    {
        byte[] r = Pad(64, 7, 0, 3, 0, 0, 0, 2, 7, cmd);
        for (int i = 3; i < 61; i++) r[62] ^= r[i];
        return new Step { Via = Via.Feature, Ask = r, ReportId = 7, Parse = delegate(byte[] f, Talk t)
        {
            if (f.Length < 63 || f[0] != 7 || f[1] != 2 || f[2] != 3 || f[7] != 7 || f[8] != cmd) return Got.Nothing;
            byte x = 0;
            for (int i = 3; i < 61; i++) x ^= f[i];
            return x != f[62] ? Got.Nothing : parse(f[10], t);
        } };
    }

    // ---- ASUS ----
    static Got AsusMouse(byte[] f, Talk t)
    {
        int o = f[0] == 3 ? 1 : 0;
        if (f.Length > o + 1 && f[o] == 0xFF && f[o + 1] == 0xAA) return Got.Off;
        if (f.Length < 10 + o || f[o] != 0x12 || f[o + 1] != 7) return Got.Nothing;
        bool ch = f[o + 9] != 0;
        return f[o + 4] > 100 || (f[o + 4] == 0 && !ch) ? Got.Off : Level(t, f[o + 4], ch);
    }
    static Got AsusQuarters(byte[] f, Talk t)
    {
        Got g = AsusMouse(f, t);
        if (g != Got.Ok) return g;
        if (t.Percent > 4) { t.Percent = t.Charging = -1; return Got.Nothing; }
        t.Percent *= 25;
        return g;
    }
    static Got AsusKeys(byte[] f, Talk t, int at)
    {
        if (f.Length > 6 && ((f[0] == 0xFF && f[1] == 0xAA) || (f[0] == 0x12 && f[5] == 0xFF && f[6] == 0xAA))) return Got.Off;
        return f.Length < Math.Max(9, at + 1) || f[0] != 0x12 || f[1] != 1 || f[at] < 1 || f[at] > 100 ? Got.Nothing : Level(t, f[at], f[8] == 1);
    }

    // ---- Logitech, nowsze słuchawki ("Centurion") ----
    static readonly Chan Cent = C(0xFFA0, 1, 3);
    static bool CentOff(byte[] f) { return f[1] == 5 && f[4] == 0 && f[6] == 0; }

    static Step Fusion(int reg, Func<int, Talk, Got> parse)
    {
        byte[] r = new byte[65];
        r[2] = 8; r[3] = (byte)reg; r[4] = 1;
        int sum = 0;
        for (int i = 1; i < 63; i++) sum += r[i];
        r[63] = (byte)sum; r[64] = (byte)(sum >> 8);
        return new Step { Via = Via.Feature, Ask = r, Wait = 20, Tries = 25, Parse = delegate(byte[] f, Talk t)
        { return f.Length < 8 || f[2] != 8 || f[3] != reg ? Got.Nothing : f[1] == 5 ? Got.Off : f[1] != 1 ? Got.Nothing : parse(f[7], t); } };
    }

    public static readonly List<Model> All = Build();

    static List<Model> Build()
    {
        const int SS = 0x1038, HP = 0x03F0, KG = 0x0951, CO = 0x1B1C, RZ = 0x1532, AS = 0x0B05, LG = 0x046D;
        List<Model> l = new List<Model>();
        byte[] status = B(0, 0xB0);

        // SteelSeries, słuchawki
        l.Add(M("SteelSeries Arctis 1", H, SS, P(0x12B3, 0x12B6, 0x12D5, 0x12D7), C(0xFF43, 0x202, 3), S(B(6, 0x12), delegate(byte[] f, Talk t)
        { return f.Length < 4 || f[0] != 6 || f[1] != 0x12 ? Got.Nothing : f[2] == 1 ? Got.Off : Level(t, f[3]); })));
        l.Add(M("SteelSeries Arctis 7", H, SS, P(0x1252, 0x1260, 0x1280), C(0xFF43, 0x202, 5), Arctis7()));
        l.Add(M("SteelSeries Arctis 7", H, SS, P(0x12AD), C(0xFF43, 0x202, 5), Opt(S(B(6, 0x14), delegate(byte[] f, Talk t)
        { return f.Length < 3 || f[0] != 6 || f[1] != 0x14 ? Got.Nothing : f[2] == 3 ? Got.Ok : Got.Off; }), 600), Arctis7()));
        l.Add(M("SteelSeries Arctis 7+", H, SS, P(0x220E, 0x2212, 0x2216, 0x2236), Nova, S(status, delegate(byte[] f, Talk t)
        { return f.Length < 4 || f[0] != 0xB0 ? Got.Nothing : f[1] == 1 || f[1] == 2 ? Got.Off : Level(t, Scale(f[2], 0, 4), f[3] == 1); })));
        l.Add(M("SteelSeries Arctis 9", H, SS, P(0x12C2, 0x12C4), C(-1, -1, 0), S(B(0, 0x20), delegate(byte[] f, Talk t)
        { return f.Length < 5 ? Got.Nothing : f[0] == 0x55 || f[0] == 3 || (f[0] == 0xAA && f[1] != 1) ? Got.Off : f[0] != 0xAA ? Got.Nothing : f[4] == 0xFF ? Got.Off : Level(t, Scale(f[3], 0x64, 0x9A), f[4] == 1); })));
        l.Add(M("SteelSeries Arctis Nova 5", H, SS, P(0x2269, 0x226D, 0x2232, 0x2253, 0x2255, 0x2264), Nova, S(status, NovaWireless)));
        l.Add(M("SteelSeries Arctis Nova 7", H, SS, P(0x2202, 0x2206, 0x223A, 0x2258, 0x227A, 0x227E, 0x229E, 0x22A1, 0x22A4, 0x22A5, 0x22A9, 0x22AD, 0x220A, 0x22A7, 0x2298), Nova, S(status, Nova7)));
        Model pro = M("SteelSeries Arctis Nova Pro", H, SS, P(0x12E0, 0x12E5, 0x225D), C(0xFFC0, -1, 4), S(B(6, 0xB0), delegate(byte[] f, Talk t)
        { return f.Length < 16 || f[0] != 6 || f[1] != 0xB0 ? Got.Nothing : f[15] == 1 ? Got.Off : f[6] > 8 || (f[6] == 0 && f[15] == 0) ? Got.Nothing : Level(t, Scale(f[6], 0, 8), f[15] == 2); }));
        l.Add(pro);
        l.Add(M("SteelSeries Arctis Nova Pro Omni", H, SS, P(0x2290, 0x2244), Nova, S(Pad(64, 1, 0xB0), delegate(byte[] f, Talk t)
        {
            return f.Length < 16 || f[0] != 1 || f[1] != 0xB0 ? Got.Nothing : f[14] == 1 || (t.Pid == 0x2290 && (f[14] == 2 || f[14] == 4)) ? Got.Off
                : f[6] > 100 ? Got.Nothing : f[15] == 1 || f[6] == 0 ? Got.Off : Level(t, f[6], f[15] == 2);
        })));
        l.Add(M("SteelSeries Arctis GameBuds", H, SS, P(0x230A), Nova, S(status, delegate(byte[] f, Talk t)
        {
            if (f.Length < 7 || f[0] != 0xB0) return Got.Nothing;
            int v = 101;
            for (int i = 0; i < 2; i++) if (f[3 + i] == 3 && f[5 + i] >= 1 && f[5 + i] <= 100) v = Math.Min(v, f[5 + i]);
            return v > 100 ? Got.Off : Level(t, v, false);
        })));
        // SteelSeries, klawiatury i myszy (Aerox i Prime obsługuje osobna funkcja)
        l.Add(M("SteelSeries Apex Pro Wireless", K, SS, P(0x1644, 0x1624, 0x1630), Nova,
            S(Pad(65, 0, 0xBC), delegate(byte[] f, Talk t) { return f.Length < 2 || f[0] != 0xBC ? Got.Nothing : f[1] == 1 ? Got.Ok : Got.Off; }),
            S(Pad(65, 0, 0xD2), delegate(byte[] f, Talk t) { return f.Length < 2 || f[0] != 0xD2 ? Got.Nothing : Aerox(f, t); })));
        l.Add(Cable(M("SteelSeries Apex Pro Wireless", K, SS, P(0x1646, 0x1632), Nova, S(Pad(65, 0, 0x92), delegate(byte[] f, Talk t) { return f.Length < 2 || f[0] != 0x92 ? Got.Nothing : Aerox(f, t); })), null));
        l.Add(M("SteelSeries Rival 650", Mo, SS, P(0x1726), C(-1, -1, 0), S(B(0, 0xAA, 1), delegate(byte[] f, Talk t)
        { return f.Length < 3 ? Got.Nothing : f[0] == 0 || f[0] > 100 || (f[0] == 0x40 && f[1] == 0xFF) ? Got.Off : Level(t, f[0], f[2] != 0); })));
        l.Add(M("SteelSeries Rival 3 Wireless", Mo, SS, P(0x1830, 0x1872), C(-1, -1, 3), S(B(0, 0xAA, 1), delegate(byte[] f, Talk t)
        { return f.Length < 3 ? Got.Nothing : f[0] > 100 || f[1] == 0xFF ? Got.Off : f[0] == 0 || f[1] != 0 || (t.Pid == 0x1830 && f[2] > 1) ? Got.Nothing : Level(t, f[0], f[2] != 0); })));

        // HyperX
        l.Add(M("HyperX Cloud Alpha Wireless", H, HP, P(0x098D), null,
            Alpha(3, delegate(byte[] f, Talk t) { return f[3] == 1 ? Got.Off : Got.Ok; }),
            Alpha(0x0C, delegate(byte[] f, Talk t) { return Charge(t, f[3] == 1); }),
            Alpha(0x0B, delegate(byte[] f, Talk t) { return f[3] > 0 ? Level(t, f[3]) : t.Charging == 1 ? Got.Ok : Got.Off; })));
        l.Add(M("HyperX Cloud Flight", H, KG, P(0x16C4, 0x1723, 0x1749), null, Flight()));
        l.Add(M("HyperX Cloud Flight", H, HP, P(0x0E90), null, Flight()));
        l.Add(M("HyperX Cloud Flight S", H, KG, P(0x16EA, 0x16EB, 0x1718, 0x0B92), C(0xFF13, 1, -1),
            FlightS(2, delegate(byte[] f, Talk t) { return f.Length < 8 || f[0] == 0x0A || f[2] != 0xBB || f[3] != 2 ? Got.Nothing : f[7] == 0 || f[7] > 100 ? Got.Off : Level(t, f[7]); }),
            Opt(FlightS(3, delegate(byte[] f, Talk t) { return f.Length < 5 || f[0] == 0x0A || f[2] != 0xBB || f[3] != 3 ? Got.Nothing : HxCharge(t, f[4]); }), 400)));
        l.Add(M("HyperX Cloud III Wireless", H, HP, P(0x05B7, 0x0C9D, 0x0FCC), C(0xFF13, 1, -1), Cloud3()));
        l.Add(M("HyperX Cloud II Core Wireless", H, HP, P(0x0995, 0x0795, 0x069F), null, Cloud3()));
        l.Add(M("HyperX Cloud III S Wireless", H, HP, P(0x06BE, 0x02CC), C(0x01C0, 1, -1),
            S(Pad(52, 0x0C, 2, 3, 1, 0, 6), delegate(byte[] f, Talk t) { return f.Length < 9 || f[0] != 0x0C || f[5] != 6 || (f[6] == 0 && f[7] == 0 && f[8] == 0) ? Got.Nothing : f[6] > 100 ? Got.Off : Level(t, f[6]); }),
            Opt(S(Pad(52, 0x0C, 2, 3, 1, 0, 0x48), delegate(byte[] f, Talk t) { return f.Length < 7 || f[0] != 0x0C || f[5] != 0x48 ? Got.Nothing : HxCharge(t, f[6]); }), 400)));
        l.Add(M("HyperX Cloud II Wireless", H, HP, P(0x0696), C(0xFF90, 0x303, 0), Cloud2(52)));
        l.Add(M("HyperX Cloud II Wireless", H, HP, P(0x018B), C(0xFF90, 0x303, -1), Cloud2(20)));
        l.Add(M("HyperX Cloud Stinger 2 Wireless", H, HP, P(0x0D93), C(0xFF90, 0x303, -1), Cloud2(20)));
        l.Add(M("HyperX Cloud Flight 2 Wireless", H, HP, P(0x0AC1), C(0xFF90, 0xFF00, -1), S(B(0x50, 2), delegate(byte[] f, Talk t)
        {
            if (f.Length >= 4 && f[0] == 0x51 && f[1] == 2 && f[2] >= 1 && f[2] <= 100) return Level(t, f[2], f[3] == 1);
            return f.Length >= 4 && f[0] == 0xFB && f[1] == 0x13 && f[3] >= 1 && f[3] <= 100 ? Level(t, f[3]) : Got.Nothing;
        })));
        l.Add(M("HyperX Cloud Core Wireless", H, KG, P(0x173F, 0x1740), C(0xFF00, 1, -1), HxCore()));
        l.Add(M("HyperX Cloud Stinger Core Wireless", H, KG, P(0x170B), C(0xFF00, 1, -1), HxCore()));
        l.Add(M("HyperX Cloud Stinger Core Wireless", H, HP, P(0x0A93, 0x0A8E), C(0xFF00, 1, -1), HxCore()));
        l.Add(M("HyperX Cloud Alpha 2 Wireless", H, HP, P(0x08BE), C(0xFF13, 0xFF00, -1), Alpha2Link(), Alpha2Level()));
        l.Add(Again(M("HyperX Pulsefire Haste 2", Mo, HP, P(0x0F98, 0x0AB5), C(0xFF00, 1, -1), Alpha2Link(), Alpha2Level()), Alpha2Link(), Alpha2Level()));
        l.Add(Cable(M("HyperX Pulsefire Haste 2", Mo, HP, P(0x0D97), C(0xFF00, 1, -1), Alpha2Level()), null));

        // Corsair
        l.Add(M("Corsair Void Wireless v2", H, CO, P(0x2A08, 0x0A97, 0x2A02, 0x2A03, 0x2A0F, 0x2A0C, 0x2A05, 0x2A12), C(0xFF42, 1, -1),
            Bragi(false, 8, 0x13, Fine), Bragi(false, 8, 0x12, Fine), Bragi(false, 9, 0x12, Fine), Bragi(false, 9, 0x0F, Tenths)));
        l.Add(Again(M("Corsair, mysz", Mo, CO, P(0x1BDC, 0x1B7F, 0x1BA6, 0x1B81, 0x1B66, 0x1B65, 0x2B00, 0x1B94), C(0xFF42, -1, -1), Olh(9)), Bragi(true, 8, 0x12, Fine), Bragi(true, 9, 0x0F, Tenths)));
        l.Add(M("Corsair K65 PLUS Wireless", K, CO, P(0x2B07), C(0xFF42, 1, -1), Olh(9)));
        l.Add(Again(Cable(M("Corsair, mysz", Mo, CO, P(0x1BB5, 0x1BD6, 0x1B80, 0x1B7E, 0x1B4C, 0x1B5E, 0x1BB8, 0x1BDB, 0x2B22, 0x1BF1, 0x2B08, 0x1BF2, 0x1BB2, 0x2B32, 0x2B2E, 0x1B98), C(0xFF42, 1, -1), Olh(8)), null), Bragi(true, 8, 0x0F, Tenths)));
        l.Add(Again(Cable(M("Corsair, klawiatura", K, CO, P(0x2B02, 0x2B10, 0x2B11, 0x2B23, 0x1BAB, 0x1BB6, 0x2B04), C(0xFF42, 1, -1), Olh(8)), "Corsair K65 PLUS Wireless"), Bragi(true, 8, 0x0F, Tenths)));
        l.Add(M("Corsair Virtuoso / HS80", H, CO, P(0x0A3E, 0x0A3D, 0x0A40, 0x0A64, 0x0A6B, 0x0A3F), C(0xFF42, 1, -1), Bragi(false, 9, 0x0F, Tenths)));
        l.Add(Cable(M("Corsair Virtuoso / HS80", H, CO, P(0x0A69, 0x0A62), C(0xFF42, 1, -1), Bragi(false, 8, 0x0F, Tenths)), null));
        l.Add(M("Corsair Void / Virtuoso", H, CO, P(0x1B1C, 0x1B27, 0x0A14, 0x0A16, 0x0A17, 0x0A1D, 0x0A1A, 0x1B2A, 0x1B23, 0x1B29, 0x0A55, 0x0A51, 0x0A52, 0x0A38, 0x0A4F, 0x0A2B, 0x0A75, 0x0A56), C(0xFFC5, 1, 3), S(B(0xC9, 0x64), delegate(byte[] f, Talk t)
        { return f.Length < 5 || f[0] != 100 ? Got.Nothing : f[4] == 0 ? Got.Off : Level(t, f[2] & 0x7F, f[4] == 4 || f[4] == 5); })));
        l.Add(M("Corsair SABRE v3 PRO", Mo, CO, P(0x2B42), C(0xFF42, 1, -1), Slip(513, 1, 0x0F, Tenths), Opt(Slip(513, 1, 0x10, BragiCharge), 600)));
        l.Add(Cable(M("Corsair SABRE v3 PRO", Mo, CO, P(0x2B43), C(0xFF42, 1, -1), Slip(65, 0, 0x0F, Tenths), Opt(Slip(65, 0, 0x10, BragiCharge), 600)), null));

        // Razer, słuchawki (myszy i klawiatury Razer mają wspólny protokół w osobnej funkcji)
        Chan rz = C(0xFF14, 1, -1);
        l.Add(M("Razer BlackShark V3", H, RZ, P(0x0577, 0x057A, 0x101E), rz, V3(0x80), RzCharge(0x80)));
        l.Add(Again(Cable(M("Razer BlackShark V3", H, RZ, P(0x0576, 0x0579), rz, V3(0x80), RzCharge(0x80)), null), V3(0), RzCharge(0)));
        l.Add(M("Razer BlackShark V2 HyperSpeed / Kraken V4", H, RZ, P(0x0565, 0x056C), rz, Mtk(0x80), RzCharge(0x80)));
        l.Add(Cable(M("Razer BlackShark V2 HyperSpeed / Kraken V4", H, RZ, P(0x056E, 0x056B, 0x0567), rz, Mtk(0), RzCharge(0)), null));
        l.Add(M("Razer Barracuda X Chroma", H, RZ, P(0x0574), rz, Mtk(0x80), RzCharge(0x80)));
        l.Add(M("Razer BlackShark V2 Pro / Nari", H, RZ, P(0x0528, 0x051C, 0x0536), C(0xFF00, 1, -1), Nari(false)));
        l.Add(M("Razer Nari Essential", H, RZ, P(0x051E), C(0xFF00, 1, -1), Nari(true)));
        l.Add(M("Razer BlackShark V3 X HyperSpeed", H, RZ, P(0x057D, 0x057C), C(0xFF82, 1, -1),
            V3x(0x80, delegate(int v, Talk t) { return v >= 1 && v <= 100 ? Level(t, v) : Got.Off; }), V3x(0x84, delegate(int v, Talk t) { return Charge(t, v == 1); })));

        // ASUS ROG / TUF: odbiornik, kabel, nazwa, interfejs, kabel z raportem 64 B, poziom w ćwiartkach
        string[] asus = {
            "1a1a 1a18 0 ROG Chakram X", "18e5 18e3 0q ROG Chakram", "197f 197d 0 ROG Gladius III Wireless", "- 1a70 0 ROG Gladius III AimPoint", "1b0c 1b0a 0 ROG Gladius III AimPoint EVA-02",
            "1a94 1a92 0 ROG Harpe Ace Aim Lab", "- 1b67 0 ROG Harpe Ace Extreme", "- 1b63 0s ROG Harpe Ace Mini", "- 1c69 0s ROG Harpe II Ace", "- 1b16 0 ROG Keris II Ace", "- 1c0c 0s ROG Keris II Origin", "- 1d4c 0s ROG Keris II Origin",
            "1a68 1a66 0 ROG Keris Wireless AimPoint", "1a24 - 2 MD200", "1cd3 1cd5 3 ProArt MD301", "1979 1977 0 ROG Spatha X", "19f4 - 0 TUF Gaming M4 Wireless", "1a8d - 0 TX Gaming Mouse", "1af5 1af3 0 TX Gaming Mouse Mini", "1c57 1c56 0 TUF Gaming Mini Miku", "1949 - 0q ROG Strix Impact II Wireless" };
        foreach (string a in asus)
        {
            string[] p = a.Split(new[] { ' ' }, 4);
            int iface = p[2][0] - '0';
            bool small = p[2].EndsWith("s"), q = p[2].EndsWith("q");
            Func<byte[], Talk, Got> parse = q ? (Func<byte[], Talk, Got>)AsusQuarters : AsusMouse;
            Chan[] where = { C(0xFF01, -1, iface), C(-1, -1, iface) };
            if (p[0] != "-") l.Add(new Model { Name = "ASUS " + p[3], Kind = Mo, Vid = AS, Pids = P(Convert.ToInt32(p[0], 16)), Where = where, Steps = new[] { S(Pad(65, 0, 0x12, 7), parse) } });
            if (p[1] != "-") l.Add(new Model { Name = "ASUS " + p[3], Kind = Mo, Vid = AS, Pids = P(Convert.ToInt32(p[1], 16)), Where = where, Wired = true, Steps = new[] { S(Pad(small ? 64 : 65, 0, 0x12, 7), parse) } });
        }
        l.Add(M("ASUS ROG Harpe II Ace", Mo, AS, P(0x1AD0), C(0xFF01, -1, -1), S(Pad(64, 3, 0x12, 7), AsusMouse)));
        l.Add(M("ASUS ROG Raikiri II", G, AS, P(0x1C92), C(0xFF03, 1, -1), S(Pad(64, 0xB0, 0x12, 4), delegate(byte[] f, Talk t)
        {
            if (f.Length >= 3 && f[0] == 0xB0 && f[1] == 0xFF && f[2] == 0xAA) return Got.Off;
            return f.Length < 11 || f[0] != 0xB0 || f[1] != 0x12 || f[2] != 4 || f[5] < 1 || f[5] > 100 ? Got.Nothing : Level(t, f[5], f[10] == 1);
        })));
        l.Add(M("ASUS ROG Delta II / Pelta", H, AS, P(0x1AFA, 0x1D41, 0x1B84), C(0xFF00, 1, -1),
            S(Pad(64, 0xCC, 0x12, 7), delegate(byte[] f, Talk t)
            {
                if (f.Length < 9 || f[0] != 0xCC) return Got.Nothing;
                if ((f[1] == 0xFF && f[2] == 0xAA) || (f[1] == 0x12 && f[2] == 7 && f[5] == 0xFF && f[6] == 0xAA)) return Got.Off;
                return f[1] != 0x12 || f[2] != 7 || f[6] > 100 ? Got.Nothing : Level(t, f[6]);
            }),
            Opt(S(Pad(64, 0xCC, 0x12, 8), delegate(byte[] f, Talk t)
            { return f.Length < 6 || f[0] != 0xCC ? Got.Nothing : f[1] == 0xFF && f[2] == 0xAA ? Got.Ok : f[1] != 0x12 || f[2] != 8 ? Got.Nothing : f[5] == 0xFF ? Got.Ok : Charge(t, f[5] == 1); }), 600)));
        l.Add(M("ASUS ROG Strix Go 2.4", H, AS, P(0x18D6), null, Avnera(35, 3, B(0xFF, 8, 0, 0xFD, 4, 0x12, 0xF1, 3, 0x52, 1), delegate(byte[] f, Talk t)
        {
            if (f.Length < 13 || f[0] != 0xFF) return Got.Nothing;
            if (f[1] == 0) return Got.Off;
            if (f[1] != 0x1B) return Got.Nothing;
            bool ch = f[9] == 0x0A;
            int raw = f[11] | f[12] << 8;
            if (raw < 2500 || raw > 4500) return raw == 0 ? Got.Off : Got.Nothing;
            int mv = raw - (ch ? 160 : 0);
            return Level(t, mv >= 4100 ? 100 : mv >= 3800 ? 75 : mv >= 3700 ? 50 : mv >= 3500 ? 25 : 10, ch);
        })));

        // Logitech, słuchawki bez HID++
        l.Add(M("Logitech G325", H, LG, P(0x0B21), Cent, S(Pad(64, 0x50, 0x23, 0x0B, 0, 3, 0x1A, 0, 3, 0, 7, 0x0A), delegate(byte[] f, Talk t)
        { return f.Length < 14 || f[0] != 0x50 || f[1] != 0x23 || f[2] != 0x0B || f[5] != 0x10 || f[9] != 7 || f[12] < 1 || f[12] > 100 ? Got.Nothing : Level(t, f[12], f[13] == 2); })));
        l.Add(M("Logitech G522", H, LG, P(0x0B18), Cent,
            S(Pad(64, 0x50, 0x23, 0x0A, 0, 3, 0x1A, 0, 5, 0, 0, 0x0A, 1, 4), delegate(byte[] f, Talk t)
            { if (f.Length < 12 || f[0] != 0x50 || f[1] != 0x23 || f[4] != 3 || f[5] != 0x10 || f[9] != 0 || f[10] != 0x0A || f[11] == 0) return Got.Nothing; t.Tag = f[11]; return Got.Ok; }),
            new Step { Make = delegate(Talk t) { return Pad(64, 0x50, 0x23, 8, 0, 3, 0x1A, 0, 3, 0, t.Tag, 0x0A); }, Parse = delegate(byte[] f, Talk t)
            { return f.Length < 14 || f[0] != 0x50 || f[1] != 0x23 || f[4] != 3 || f[5] != 0x10 || f[9] != t.Tag || f[10] != 0x0A || f[11] < 1 || f[11] > 100 ? Got.Nothing : Level(t, f[11], f[13] == 1 || f[13] == 2); } }));
        l.Add(M("Logitech G PRO X 2", H, LG, P(0x0AF7), Cent,
            S(Pad(64, 0x51, 0x0A, 0, 3, 0x1A, 0, 5, 0, 0, 0x0A, 1, 4), delegate(byte[] f, Talk t)
            {
                if (f.Length < 11 || f[0] != 0x51) return Got.Nothing;
                if (CentOff(f)) return Got.Off;
                if (f[3] != 3 || f[4] != 0x10 || f[8] != 0 || f[9] != 0x0A || f[10] == 0) return Got.Nothing;
                t.Tag = f[10]; return Got.Ok;
            }),
            new Step { Make = delegate(Talk t) { return Pad(64, 0x51, 8, 0, 3, 0x1A, 0, 3, 0, t.Tag, 0x0A); }, Parse = delegate(byte[] f, Talk t)
            {
                if (f.Length < 13 || f[0] != 0x51) return Got.Nothing;
                if (CentOff(f)) return Got.Off;
                return f[3] != 3 || f[4] != 0x10 || f[8] != t.Tag || f[9] != 0x0A || f[10] < 1 || f[10] > 100 ? Got.Nothing : Level(t, f[10], f[12] == 1 || f[12] == 2);
            } }));
        l.Add(M("Logitech G321", H, LG, P(0x0B39), C(0xFF00, 0x212, 3), new Step { Via = Via.FeatureThenReport, Ask = Pad(67, 0x24, 0x2B, 0), Timeout = 800, Parse = delegate(byte[] f, Talk t)
        { return f.Length < 15 || f[0] != 0x27 || f[1] != 0x2B || f[2] != 0 || f[3] != 0x0B || f[14] < 1 || f[14] > 100 ? Got.Nothing : Level(t, f[14]); } }));

        // Pulsar Fusion2
        Step charge = Fusion(0x83, delegate(int v, Talk t) { return Charge(t, v == 1); });
        charge.Optional = true;
        l.Add(M("Pulsar", Mo, 0x3710, P(0x5402, 0x5403, 0x5404, 0x3401, 0x3409, 0x3410), C(-1, -1, 3),
            Fusion(0x81, delegate(int v, Talk t) { return v == 0xFF ? Got.Off : v >= 1 && v <= 100 ? Level(t, v) : Got.Nothing; }), charge));
        return l;
    }

    // Razer: numer produktu, numer transakcji, * = na kablu, nazwa
    public const string Razer = "001fffNaga Epic|0024ff*Mamba 2012|0025ffMamba 2012|0032ffOuroboros|003effNaga Epic Chroma|003fffNaga Epic Chroma Dock|0044ff*Mamba|0045ffMamba|00593f*Lancehead|005a3fLancehead|00621fAtheris|006f1fLancehead Wireless|00701f*Lancehead Wireless|00723fMamba Wireless|00733f*Mamba Wireless|00771fPro Click|007aff*Viper Ultimate|007bffViper Ultimate|007c3f*Deathadder V2 Pro|007d3fDeathadder V2 Pro|00801f*Pro Click|0083ffBasilisk X|00861f*Basilisk Ultimate|00881fBasilisk Ultimate|008f1f*Naga Pro|00901fNaga Pro|00941fOrochi V2|00951fOrochi V2|009a1fPro Click Mini|009c1fDeathadder V2 X|009e1f*Viper Mini Se|009f1fViper Mini Se|00a41fMouse Dock Pro|00a51f*Viper V2 Pro|00a61fViper V2 Pro|00a71f*Naga V2 Pro|00a81fNaga V2 Pro|00aa1f*Basilisk V3 Pro|00ab1fBasilisk V3 Pro|00af1f*Cobra Pro|00b01fCobra Pro|00b31fHyperpolling Wireless|00b41fNaga V2 Hyperspeed|00b61f*Deathadder V3 Pro|00b71fDeathadder V3 Pro|00b81fViper V3|00b91fBasilisk V3 X|00be1f*Deathadder V4 Pro|00bf1fDeathadder V4 Pro|00c01f*Viper V3 Pro|00c11fViper V3 Pro|00c21f*Deathadder V3 Pro|00c31fDeathadder V3 Pro|00c41f*Deathadder V3 Hyperspeed|00c51fDeathadder V3 Hyperspeed|00c71f*Pro Click V2 Vertical Edition|00c81fPro Click V2 Vertical Edition|00cc1f*Basilisk V3 Pro 35k|00cd1fBasilisk V3 Pro 35k|00d01f*Pro Click V2|00d11fPro Click V2|00d31f*Basilisk Mobile|00d41fBasilisk Mobile|00d61f*Basilisk V3 Pro 35k Phantom Green Edition|00d71fBasilisk V3 Pro 35k Phantom Green Edition|00da1f*Cobra Hyperspeed|00db1fCobra Hyperspeed|00de1f*Viper V3 Pro Se|00df1fViper V3 Pro Se|00e01fOrochi V2 (2026)|00e21f*Basilisk V4 Pro|00e31fBasilisk V4 Pro|00e71f*Naga V3 Pro|00e81fNaga V3 Pro|00ea1fBasilisk V4 Hyperspeed|00eb1f*Basilisk V4 Hyperspeed|00e51f*Viper V4 Pro|00e61fViper V4 Pro|02581f*Blackwidow V3 Mini Hyperspeed|025a3f*Blackwidow V3 Pro|025c9fBlackwidow V3 Pro|02719fBlackwidow V3 Mini Hyperspeed|02909fDeathstalker V2 Pro|02921f*Deathstalker V2 Pro|02969fDeathstalker V2 Pro Tkl|02981f*Deathstalker V2 Pro Tkl|02b91f*Blackwidow V4 Mini Hyperspeed|02ba9fBlackwidow V4 Mini Hyperspeed|02cd1fJoro|02d29fBlackwidow V4 Low Profile Tenkeyless Hyperspeed|02d41f*Blackwidow V4 Low Profile Tenkeyless Hyperspeed|02d59fBlackwidow V4 Tenkeyless Hyperspeed|02d71f*Blackwidow V4 Tenkeyless Hyperspeed";

    // Napięcie na procenty dla słuchawek Logitech z funkcją 1F20 (krzywe z G HUB).
    public static int[] LogitechCurve(int pid)
    {
        int[] v = pid == 0x0AFE ? P(3871, 3850, 3836, 3825, 3814, 3805, 3797, 3790, 3783, 3777, 3768, 3755, 3745, 3736, 3725, 3709, 3688, 3683, 3678, 3626, 3460)
            : pid == 0x0AB5 ? P(4175, 4127, 4086, 4054, 4001, 3968, 3944, 3914, 3875, 3840, 3818, 3800, 3783, 3771, 3759, 3744, 3725, 3695, 3675, 3630, 3341)
            : pid == 0x0B1F ? P(4107, 4063, 4024, 3978, 3961, 3934, 3902, 3860, 3837, 3819, 3804, 3791, 3780, 3769, 3752, 3734, 3719, 3693, 3681, 3640, 3309)
            : pid == 0x0ABA ? P(4102, 4046, 3993, 3950, 3916, 3877, 3838, 3809, 3789, 3772, 3759, 3747, 3736, 3722, 3707, 3687, 3661, 3644, 3549, 3427, 3293) : null;
        if (v == null) return null;
        int[] r = new int[v.Length * 2];
        for (int i = 0; i < v.Length; i++) { r[i * 2] = v[i]; r[i * 2 + 1] = 100 - i * 5; }
        return r;
    }
    public static int FromCurve(int mv, int[] c) { return Curve(mv, c); }

    // ---- myszy na układzie CompX: VXE, ATK, VGN, Pulsar, LAMZU, Redragon, Scyrox, Attack Shark i inne ----
    static readonly int[] Vgn = P(0x1005, 0x1A05, 0x101D, 0x1A1A, 0x1032, 0x102D, 0x1034, 0x1A2F, 0x1035, 0x1A30, 0x1036, 0x1A31, 0x1038, 0x1A32, 0x1039, 0x1A33);
    static readonly string[] OtherCompx = { "046A:0330", "046A:0332", "3710:5406", "3710:3414", "3710:3510", "3710:3527", "3710:5504", "3710:7507", "33E4:3854", "3367:1961", "14A5:C009", "14A5:C010", "35BB:D3FB" };
    static readonly int[] TenthsPid = P(0xFA3F, 0xFA07, 0xFA08, 0xFA4A, 0xFA55, 0xFA56);
    static readonly int[] VoltPid = P(0xF54C, 0xF54F, 0xF54D, 0xF517, 0xF5F4, 0xF5F7, 0xF515, 0xF5F6);
    public static readonly byte[] CompxBattery = Pad(17, 8, 4, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0x49), CompxStatus = Pad(17, 8, 3, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0x4A);

    public static bool IsCompx(List<Hid.Info> dev) // wszystkie kolekcje jednego urządzenia
    {
        int vid = dev[0].Vid, pid = dev[0].Pid;
        bool cmd = false, f4 = false, f1 = false;
        foreach (Hid.Info d in dev) { cmd |= d.Page == 0xFF02 && d.Usage == 2; f4 |= d.Page == 0xFF04 && d.Usage == 2; f1 |= d.Page == 0xFF01; }
        if (!cmd) return false;
        if (vid == 0x3554) return pid != 0xFA09 && pid != 0xFA0A && pid != 0xFC0A && pid != 0xFB40; // to klawiatury
        if (vid == 0x391D) return Array.IndexOf(Vgn, pid) >= 0;
        if (Array.IndexOf(OtherCompx, vid.ToString("X4") + ":" + pid.ToString("X4")) >= 0) return true;
        if (vid == 0x373B || vid == 0x260D || vid == 0x379A) return f4 && pid != 0xA006;
        return vid == 0x25A7 && (f4 || f1);
    }

    public static Got ParseCompx(byte[] f, Talk t, int vid)
    {
        if (f.Length < 10 || f[1] != 4) return Got.Nothing;
        bool tenths = Array.IndexOf(TenthsPid, t.Pid) >= 0;
        int v;
        if (f[0] == 8)
        {
            v = f[6];
            if (v < 1 || v > 100) return Got.Nothing;
            if (tenths && v <= 10) v *= 10;
            bool ch = v < 100 && (f[7] == 1 || (vid == 0x260D && f[7] == 2));
            if (vid == 0x3710 || (vid == 0x3554 && Array.IndexOf(VoltPid, t.Pid) >= 0)) { int p = PulsarLevel(f[8] << 8 | f[9], ch); if (p > 0) v = p; }
            return Level(t, v, ch);
        }
        if (f[0] != 9) return Got.Nothing;
        v = f[6] & 0x7F;
        if ((tenths || f[5] == 1 || f[4] == 0x0A) && v <= 10) v *= 10;
        return v < 1 || v > 100 ? Got.Nothing : Level(t, v, v < 100 && (f[7] != 0 || (f[6] & 0x80) != 0));
    }
    public static int CompxAwake(byte[] f) // 1 jest, 0 śpi, -1 to nie ta ramka
    {
        if (f.Length < 17 || (f[0] != 8 && f[0] != 9) || f[1] != 3 || f[6] > 1) return -1;
        int sum = 0;
        for (int i = 0; i < 16; i++) sum += f[i];
        return (byte)(0x55 - sum) == f[16] ? f[6] : -1;
    }
    static readonly int[] PulsarMv = P(3050, 3420, 3480, 3540, 3600, 3660, 3720, 3760, 3800, 3840, 3880, 3920, 3940, 3960, 3980, 4000, 4020, 4040, 4060, 4080, 4110);
    public static int PulsarLevel(int mv, bool charging)
    {
        if (mv <= 0) return 0;
        int s = Array.FindIndex(PulsarMv, delegate(int top) { return mv < top; });
        if (s < 0) return charging ? 99 : 100;
        if (s == 0) return 0;
        double v = (mv - PulsarMv[s - 1]) / ((PulsarMv[s] - PulsarMv[s - 1]) / 5.0) + 5 * (s - 1);
        if (v == 0 || v == 15) v += 1;
        return (int)Math.Floor(v + .5);
    }

    // ---- pady PlayStation ----
    public static Got ParseDualSense(byte[] f, bool bt, Talk t)
    {
        int at = bt ? 54 : 53;
        if (f.Length <= at || f[0] != (bt ? 0x31 : 1)) return Got.Nothing;
        int units = f[at] & 15, state = f[at] >> 4;
        return state == 0 ? Level(t, units * 10 + 5, false) : state == 1 ? Level(t, units * 10 + 5, true) : state == 2 ? Level(t, 100, true) : Got.Nothing;
    }
    public static Got ParseDualShock(byte[] f, bool bt, bool adapter, Talk t)
    {
        int at = bt ? 32 : 30;
        if (f.Length <= at + 1 || f[0] != (bt ? 0x11 : 1)) return Got.Nothing;
        if (adapter && !bt && (f[31] & 4) != 0) return Got.Off;
        int units = f[at] & 15;
        if (!bt && !adapter && f[at] == 0) return Got.Off;
        if ((f[at] & 16) == 0) return Level(t, Math.Min(units, 10) * 10 + 5, false);
        return units <= 10 ? Level(t, units * 10 + 5, true) : units == 11 ? Level(t, 100, true) : Got.Nothing;
    }
}

// Zwykła rozmowa z jednym urządzeniem HID: wyślij raport, poczekaj na pasującą odpowiedź.
class HidPipe : IDisposable
{
    readonly SafeFileHandle handle;
    readonly FileStream stream;
    readonly BlockingCollection<byte[]> inbox = new BlockingCollection<byte[]>();
    volatile bool closed;
    public bool Ready { get { return stream != null; } }

    public HidPipe(Hid.Info d)
    {
        handle = Hid.CreateFile(d.Path, 0xC0000000, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero);
        if (handle.IsInvalid) { handle.Dispose(); return; }
        stream = new FileStream(handle, FileAccess.ReadWrite, 1, true);
        Listen(Math.Max(d.In, (ushort)1));
    }

    void Listen(int size)
    {
        byte[] buf = new byte[size];
        try
        {
            stream.BeginRead(buf, 0, size, delegate(IAsyncResult ar)
            {
                try
                {
                    if (stream.EndRead(ar) <= 0 || closed) return;
                    inbox.Add(buf);
                    Listen(size);
                }
                catch (Exception) { } // zamknięcie albo odłączenie urządzenia
            }, null);
        }
        catch (Exception) { }
    }

    public bool Send(byte[] m)
    {
        try
        {
            IAsyncResult ar = stream.BeginWrite(m, 0, m.Length, null, null);
            if (!ar.AsyncWaitHandle.WaitOne(500)) return false;
            stream.EndWrite(ar);
            return true;
        }
        catch (Exception) { return false; }
    }

    public byte[] Wait(int ms, Predicate<byte[]> ok)
    {
        DateTime end = DateTime.UtcNow.AddMilliseconds(ms);
        while (true)
        {
            int left = (int)(end - DateTime.UtcNow).TotalMilliseconds;
            byte[] r;
            if (left <= 0 || !inbox.TryTake(out r, left)) return null;
            if (ok(r)) return r;
        }
    }

    public void Dispose()
    {
        closed = true;
        if (stream == null) return;
        try { Hid.CancelIoEx(handle, IntPtr.Zero); stream.Dispose(); }
        catch (Exception) { }
    }
}

class HidLink : ILink, IDisposable
{
    const byte SoftId = 0x0B; // po tym odróżniamy swoje odpowiedzi od odpowiedzi dla G HUB
    readonly SafeFileHandle[] handles = new SafeFileHandle[2];
    readonly FileStream[] streams = new FileStream[2];
    readonly BlockingCollection<byte[]> inbox = new BlockingCollection<byte[]>();
    volatile bool closed;

    public bool Ready { get { return streams[0] != null || streams[1] != null; } }

    public HidLink(Hid.Info small, Hid.Info big)
    {
        Hid.Info[] d = { small, big };
        for (int i = 0; i < 2; i++)
        {
            if (d[i] == null) continue;
            SafeFileHandle h = Hid.CreateFile(d[i].Path, 0xC0000000, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero);
            if (h.IsInvalid) { h.Dispose(); continue; }
            handles[i] = h;
            streams[i] = new FileStream(h, FileAccess.ReadWrite, 1, true);
            Listen(streams[i], Math.Max(d[i].In, (ushort)1));
        }
    }

    void Listen(FileStream s, int size)
    {
        byte[] buf = new byte[size];
        try
        {
            s.BeginRead(buf, 0, size, delegate(IAsyncResult ar)
            {
                try
                {
                    int n = s.EndRead(ar);
                    if (closed || n <= 0) return;
                    inbox.Add(buf);
                    Listen(s, size);
                }
                catch (Exception) { } // zamknięcie uchwytu albo odłączenie urządzenia
            }, null);
        }
        catch (Exception) { }
    }

    public byte[] Ask(byte index, byte feature, byte func, params byte[] p)
    {
        bool refused = false;
        for (int i = 1; i >= 0 && !refused; i--)
        {
            if (streams[i] == null) continue;
            byte[] m = new byte[i == 1 ? 20 : 7];
            m[0] = (byte)(i == 1 ? 0x11 : 0x10);
            m[1] = index; m[2] = feature; m[3] = (byte)(func << 4 | SoftId);
            Array.Copy(p, 0, m, 4, Math.Min(p.Length, m.Length - 4));
            byte[] old;
            while (inbox.TryTake(out old)) { }
            if (!Write(streams[i], m)) continue;
            byte[] r = Wait(m, out refused);
            if (r != null) return r;
        }
        return null;
    }

    static bool Write(FileStream s, byte[] m)
    {
        try
        {
            IAsyncResult ar = s.BeginWrite(m, 0, m.Length, null, null);
            if (!ar.AsyncWaitHandle.WaitOne(500)) return false;
            s.EndWrite(ar);
            return true;
        }
        catch (Exception) { return false; }
    }

    byte[] Wait(byte[] m, out bool refused)
    {
        refused = false;
        DateTime end = DateTime.UtcNow.AddMilliseconds(400);
        while (true)
        {
            int left = (int)(end - DateTime.UtcNow).TotalMilliseconds;
            byte[] r;
            if (left <= 0 || !inbox.TryTake(out r, left)) return null;
            if (r.Length < 7 || (r[0] != 0x10 && r[0] != 0x11) || r[1] != m[1]) continue;
            if ((r[2] == 0x8F || r[2] == 0xFF) && r[3] == m[2] && r[4] == m[3]) { refused = true; return null; }
            if (r[2] != m[2] || r[3] != m[3]) continue;
            byte[] data = new byte[16];
            Array.Copy(r, 4, data, 0, Math.Min(16, r.Length - 4));
            return data;
        }
    }

    public void Dispose()
    {
        closed = true;
        for (int i = 0; i < 2; i++)
        {
            if (streams[i] == null) continue;
            try { Hid.CancelIoEx(handles[i], IntPtr.Zero); streams[i].Dispose(); }
            catch (Exception) { }
        }
    }
}

static class Hid
{
    public class Info { public string Path, Product; public ushort Vid, Pid, Page, Usage, In, Out, Feature; }

    [StructLayout(LayoutKind.Sequential)] public struct DEVINFO
    {
        public int Size; public Guid Class; public int Inst; public IntPtr Res;
        public static DEVINFO Create() { DEVINFO d = new DEVINFO(); d.Size = Marshal.SizeOf(typeof(DEVINFO)); return d; }
    }
    [StructLayout(LayoutKind.Sequential)] struct IFACE { public int Size; public Guid Class; public int Flags; public IntPtr Res; }
    [StructLayout(LayoutKind.Sequential)] struct PROPKEY { public Guid Fmt; public int Pid; }
    [StructLayout(LayoutKind.Sequential)] struct ATTR { public int Size; public ushort Vid, Pid, Ver; }
    [StructLayout(LayoutKind.Sequential)] struct CAPS
    {
        public ushort Usage, Page, In, Out, Feature;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 27)] public ushort[] Rest;
    }

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, EntryPoint = "SetupDiGetClassDevsW")] public static extern IntPtr SetupDiGetClassDevs(ref Guid g, string e, IntPtr w, int f);
    [DllImport("setupapi.dll")] public static extern bool SetupDiEnumDeviceInfo(IntPtr s, int i, ref DEVINFO d);
    [DllImport("setupapi.dll")] public static extern bool SetupDiDestroyDeviceInfoList(IntPtr s);
    [DllImport("setupapi.dll")] static extern bool SetupDiEnumDeviceInterfaces(IntPtr s, IntPtr d, ref Guid g, int i, ref IFACE f);
    [DllImport("setupapi.dll", EntryPoint = "SetupDiGetDeviceInterfaceDetailW")] static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr s, ref IFACE f, IntPtr b, int n, out int need, IntPtr d);
    [DllImport("setupapi.dll", EntryPoint = "SetupDiGetDevicePropertyW")] static extern bool SetupDiGetDeviceProperty(IntPtr s, ref DEVINFO d, ref PROPKEY k, out int type, byte[] b, int n, out int need, int f);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "CreateFileW")] public static extern SafeFileHandle CreateFile(string p, uint a, int sh, IntPtr s, int c, int f, IntPtr t);
    [DllImport("kernel32.dll")] public static extern bool CancelIoEx(SafeFileHandle h, IntPtr o);
    [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid g);
    [DllImport("hid.dll")] static extern bool HidD_GetAttributes(SafeFileHandle h, ref ATTR a);
    [DllImport("hid.dll")] static extern bool HidD_GetProductString(SafeFileHandle h, byte[] b, int n);
    [DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr p);
    [DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(IntPtr p);
    [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr p, ref CAPS c);

    public static byte[] Prop(IntPtr set, ref DEVINFO d, string fmt, int pid)
    {
        PROPKEY k = new PROPKEY { Fmt = new Guid(fmt), Pid = pid };
        byte[] b = new byte[1024];
        int type, need;
        if (!SetupDiGetDeviceProperty(set, ref d, ref k, out type, b, b.Length, out need, 0) || need > b.Length) return null;
        Array.Resize(ref b, need);
        return b;
    }

    [DllImport("hid.dll")] static extern bool HidD_SetFeature(SafeFileHandle h, byte[] b, int n);
    [DllImport("hid.dll")] static extern bool HidD_GetFeature(SafeFileHandle h, byte[] b, int n);

    [DllImport("hid.dll")] static extern bool HidD_SetOutputReport(SafeFileHandle h, byte[] b, int n);
    public static bool OutputReport(Info d, byte[] m)
    {
        using (SafeFileHandle h = CreateFile(d.Path, 0xC0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero))
            return !h.IsInvalid && HidD_SetOutputReport(h, m, m.Length);
    }

    static SafeFileHandle OpenPlain(Info d)
    {
        SafeFileHandle h = CreateFile(d.Path, 0xC0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
        if (!h.IsInvalid) return h;
        h.Dispose();
        return CreateFile(d.Path, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero); // mysz i klawiaturę Windows trzyma na wyłączność
    }
    public static bool SetFeature(Info d, byte[] ask)
    {
        using (SafeFileHandle h = OpenPlain(d)) return !h.IsInvalid && HidD_SetFeature(h, ask, ask.Length);
    }
    public static void Features(Info d, byte[] ask, byte id, int wait, int tries, Predicate<byte[]> take)
    {
        using (SafeFileHandle h = OpenPlain(d))
        {
            if (h.IsInvalid || !HidD_SetFeature(h, ask, ask.Length)) return;
            for (int i = 0; i < tries; i++)
            {
                Thread.Sleep(wait);
                byte[] f = new byte[d.Feature];
                f[0] = id;
                if (!HidD_GetFeature(h, f, f.Length)) return;
                if (take(f)) return;
            }
        }
    }

    public static byte[] FeatureQuery(Info d, byte[] ask)
    {
        SafeFileHandle h = CreateFile(d.Path, 0xC0000000, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
        if (h.IsInvalid) { h.Dispose(); h = CreateFile(d.Path, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero); }
        using (h)
        {
            if (h.IsInvalid || !HidD_SetFeature(h, ask, ask.Length)) return null;
            Thread.Sleep(15);
            byte[] f = new byte[ask.Length];
            return HidD_GetFeature(h, f, f.Length) ? f : null;
        }
    }

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, EntryPoint = "CM_Get_Device_Interface_List_SizeW")] static extern int ListSize(out int n, ref Guid g, string id, int f);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, EntryPoint = "CM_Get_Device_Interface_ListW")] static extern int ListGet(ref Guid g, string id, [Out] char[] b, int n, int f);
    public static string Present()
    {
        try
        {
            Guid g;
            int n;
            HidD_GetHidGuid(out g);
            if (ListSize(out n, ref g, null, 0) != 0 || n <= 0) return null;
            char[] b = new char[n];
            return ListGet(ref g, null, b, n, 0) == 0 ? new string(b) : null;
        }
        catch (EntryPointNotFoundException) { return null; }
    }

    public static List<Info> List()
    {
        List<Info> res = new List<Info>();
        Guid g;
        HidD_GetHidGuid(out g);
        IntPtr set = SetupDiGetClassDevs(ref g, null, IntPtr.Zero, 0x2 | 0x10); // obecne, z interfejsem HID
        if (set == new IntPtr(-1)) return res;
        try
        {
            IFACE f = new IFACE { Size = Marshal.SizeOf(typeof(IFACE)) };
            for (int i = 0; SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref g, i, ref f); i++)
            {
                int need;
                SetupDiGetDeviceInterfaceDetail(set, ref f, IntPtr.Zero, 0, out need, IntPtr.Zero);
                if (need <= 0) continue;
                IntPtr mem = Marshal.AllocHGlobal(need);
                try
                {
                    Marshal.WriteInt32(mem, IntPtr.Size == 8 ? 8 : 6);
                    if (!SetupDiGetDeviceInterfaceDetail(set, ref f, mem, need, out need, IntPtr.Zero)) continue;
                    Info d = Describe(Marshal.PtrToStringUni(new IntPtr(mem.ToInt64() + 4)));
                    if (d != null) res.Add(d);
                }
                finally { Marshal.FreeHGlobal(mem); }
            }
        }
        finally { SetupDiDestroyDeviceInfoList(set); }
        return res;
    }

    static Info Describe(string path)
    {
        using (SafeFileHandle h = CreateFile(path, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero)) // bez prawa odczytu, tylko opis
        {
            if (h.IsInvalid) return null;
            ATTR a = new ATTR { Size = Marshal.SizeOf(typeof(ATTR)) };
            IntPtr pre;
            if (!HidD_GetAttributes(h, ref a) || !HidD_GetPreparsedData(h, out pre)) return null;
            CAPS c = new CAPS();
            HidP_GetCaps(pre, ref c);
            HidD_FreePreparsedData(pre);
            byte[] n = new byte[254];
            string name = HidD_GetProductString(h, n, n.Length) ? Encoding.Unicode.GetString(n) : "";
            int z = name.IndexOf('\0');
            return new Info { Path = path, Vid = a.Vid, Pid = a.Pid, Page = c.Page, Usage = c.Usage, In = c.In, Out = c.Out, Feature = c.Feature, Product = z >= 0 ? name.Substring(0, z) : name };
        }
    }
}

// Animacje: krótkie, tylko przy zmianie. Gdy nic się nie dzieje, żaden zegar nie chodzi.
static class Motion
{
    public const int Frame = 15, RollMs = 380, FlashMs = 1100, SlideMs = 170, ToastMs = 240;
    public static bool Allowed { get { return Native.AnimationsOn() && !SystemInformation.TerminalServerSession; } } // ustawienie Windowsa ma pierwszeństwo
    public static bool On { get { return Cfg.Animate && Allowed; } }
    public static float Part(int start, int ms) { return Math.Max(0, Math.Min(1, (Environment.TickCount - start) / (float)ms)); }
    public static float Ease(float t) { return 1 - (1 - t) * (1 - t) * (1 - t); } // szybki start, miękkie zatrzymanie
    public static Color Mix(Color a, Color b, float t)
    {
        t = Math.Max(0, Math.Min(1, t));
        return Color.FromArgb((int)(a.A + (b.A - a.A) * t), (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
    }
}
// Zmiana liczby graczy: cyfry się przewijają, a liczba na chwilę zmienia kolor.
class Roll
{
    public string Old; public bool Up;
    public readonly int Start = Environment.TickCount;
    public bool Rolling { get { return Motion.Part(Start, Motion.RollMs) < 1; } }
    public bool Alive { get { return Motion.Part(Start, Motion.FlashMs) < 1; } }
}
// Wartość, która płynnie dojeżdża do celu (przełączniki i podświetlenia w panelu).
class Glide
{
    float from, to; int start; bool moving;
    public Glide(float v) { from = to = v; }
    public bool Moving { get { return moving; } }
    public float To(float target)
    {
        if (target != to)
        {
            from = Now(); to = target;
            if (Motion.On) { start = Environment.TickCount; moving = true; } else from = target;
        }
        return Now();
    }
    float Now()
    {
        if (!moving) return to;
        float t = Motion.Part(start, Motion.SlideMs);
        if (t >= 1) { moving = false; return to; }
        return from + (to - from) * Motion.Ease(t);
    }
}

class View
{
    public Roll Roll;
    public string Big = "", Small = "", Bottom = "";
    public float Fill;             // zapełnienie serwera 0..1, dla karty
    public bool Off, Wait, Full;
    public bool NoServer;          // serwer FiveM wyłączony w panelu
    public List<Battery> Bats = new List<Battery>();
    public int Width, WidthSize; public float WidthK; // zapamiętany wynik mierzenia tekstu
    public bool NoVoice, NoDots;   // kawałek bez awatarów; bez kropek zastępczych, gdy pusty

    // Jeden kawałek rozdzielonego widgetu: 0 całość, 1 serwer, 2 baterie, 3 osoby z Discorda
    public View Only(int part)
    {
        if (part == 0) return this;
        View v = (View)MemberwiseClone();
        v.Width = 0;
        if (part != 2) v.Bats = new List<Battery>(); else v.NoServer = true;
        if (part == 3) v.NoServer = true; else v.NoVoice = true;
        // kropki tylko wtedy, gdy żaden kawałek nie ma nic do pokazania (inaczej nie byłoby w co kliknąć)
        v.NoDots = part != 1 || Bats.Count > 0 || DcView.Count > 0 || !NoServer;
        return v;
    }
    public string Sign()
    {
        string t = Cfg.Zoom + "|" + Cfg.Style + "|" + Cfg.Face + "|" + Big + "|" + Small + "|" + Off + Wait + Full + NoServer;
        foreach (Battery b in Bats) t += "|" + b.Kind + b.Percent + b.Charging;
        return t;
    }
}

// Wspólne kolory menu, karty i okna ustawień.
class Look
{
    public readonly bool Light;
    public readonly Color Back, Ink, Dim, Line, Hover, Field;
    public static readonly Color Accent = Color.FromArgb(38, 200, 172), Danger = Color.FromArgb(235, 87, 87);
    public Look(bool light)
    {
        Light = light;
        Back = light ? Color.FromArgb(250, 250, 251) : Color.FromArgb(36, 39, 46);
        Ink = light ? Color.FromArgb(26, 28, 32) : Color.White;
        Dim = light ? Color.FromArgb(105, 108, 115) : Color.FromArgb(172, 176, 184);
        Line = light ? Color.FromArgb(222, 224, 228) : Color.FromArgb(62, 66, 75);
        Hover = light ? Color.FromArgb(236, 238, 241) : Color.FromArgb(52, 56, 66);
        Field = light ? Color.White : Color.FromArgb(25, 27, 33);
    }
}

static class Glyphs
{
    // Proste ikony rysowane liniami, środek w (0,0), wielkość ok. 14.
    public static void Draw(Graphics g, string n, Pen p, Brush b)
    {
        if (n == "voice")
        {
            g.DrawArc(p, -5.5f, -6, 11, 12, 180, 180);
            g.FillRectangle(b, -6.4f, -.5f, 3.4f, 6); g.FillRectangle(b, 3, -.5f, 3.4f, 6);
            return;
        }
        if (n == "server")
        {
            foreach (float y in new[] { -5.6f, .8f })
            {
                using (GraphicsPath q = Painter.Round(new RectangleF(-6, y, 12, 4.8f), 1.4f)) g.DrawPath(p, q);
                g.FillEllipse(b, -4.2f, y + 1.5f, 1.8f, 1.8f);
            }
        }
        else if (n == "play") g.DrawPolygon(p, new[] { new PointF(-4, -5.5f), new PointF(5.5f, 0), new PointF(-4, 5.5f) });
        else if (n == "refresh")
        {
            g.DrawArc(p, -5.5f, -5.5f, 11, 11, -20, 290);
            g.DrawLines(p, new[] { new PointF(5.8f, -5.6f), new PointF(5.4f, -1.8f), new PointF(1.8f, -2.4f) });
        }
        else if (n == "settings")
        {
            g.DrawLine(p, -6, -3, -1.2f, -3); g.DrawLine(p, 3.2f, -3, 6, -3); g.DrawEllipse(p, -1.2f, -5.2f, 4.4f, 4.4f);
            g.DrawLine(p, -6, 3, -3.4f, 3); g.DrawLine(p, 1, 3, 6, 3); g.DrawEllipse(p, -3.4f, .8f, 4.4f, 4.4f);
        }
        else if (n == "battery")
        {
            using (GraphicsPath q = Painter.Round(new RectangleF(-6.5f, -3.8f, 11.5f, 7.6f), 1.8f)) g.DrawPath(p, q);
            g.FillRectangle(b, -4.6f, -1.9f, 5, 3.8f);
            g.DrawLine(p, 6.8f, -1.2f, 6.8f, 1.2f);
        }
        else if (n == "size")
        {
            g.DrawLine(p, -5, 5, 5, -5);
            g.DrawLines(p, new[] { new PointF(.8f, -5), new PointF(5, -5), new PointF(5, -.8f) });
            g.DrawLines(p, new[] { new PointF(-.8f, 5), new PointF(-5, 5), new PointF(-5, .8f) });
        }
        else if (n == "screens")
        {
            using (GraphicsPath q = Painter.Round(new RectangleF(-6.5f, -5.5f, 13, 8.5f), 1.5f)) g.DrawPath(p, q);
            g.DrawLine(p, 0, 3, 0, 5.8f); g.DrawLine(p, -3, 5.8f, 3, 5.8f);
        }
        else if (n == "power") { g.DrawArc(p, -5.5f, -4.8f, 11, 11, -55, 290); g.DrawLine(p, 0, -6.2f, 0, -.8f); }
        else if (n == "position")
        {
            g.DrawEllipse(p, -4, -4, 8, 8);
            g.DrawLine(p, 0, -6.5f, 0, -4); g.DrawLine(p, 0, 6.5f, 0, 4); g.DrawLine(p, -6.5f, 0, -4, 0); g.DrawLine(p, 6.5f, 0, 4, 0);
            g.FillEllipse(b, -1.2f, -1.2f, 2.4f, 2.4f);
        }
        else if (n == "plus") { g.DrawLine(p, 0, -5, 0, 5); g.DrawLine(p, -5, 0, 5, 0); }
        else if (n == "star")
        {
            PointF[] pts = new PointF[10];
            for (int si = 0; si < 10; si++) { double a = -Math.PI / 2 + si * Math.PI / 5; float rr = si % 2 == 0 ? 6f : 2.6f; pts[si] = new PointF((float)(Math.Cos(a) * rr), (float)(Math.Sin(a) * rr)); }
            g.FillPolygon(b, pts);
        }
        else if (n == "lock")
        {
            using (GraphicsPath q = Painter.Round(new RectangleF(-4.5f, -1.2f, 9, 7.5f), 1.4f)) g.DrawPath(p, q);
            g.DrawArc(p, -3, -6.5f, 6, 7.5f, 180, 180);
            g.FillEllipse(b, -1, 1.2f, 2, 2);
        }
        else if (n == "minimize") g.DrawLine(p, -4.2f, 0, 4.2f, 0);
        else if (n == "close") { g.DrawLine(p, -4.2f, -4.2f, 4.2f, 4.2f); g.DrawLine(p, 4.2f, -4.2f, -4.2f, 4.2f); }
        else Painter.Icon(g, n, p, b); // ikona urządzenia
    }
}

// Pole tekstowe z zaokrągloną ramką; podświetla się, gdy jest aktywne.
class Field : Panel
{
    public readonly TextBox Box = new TextBox();
    readonly Look look; readonly float k;
    public Field(Look l, float scale, string text, int max)
    {
        look = l; k = scale;
        DoubleBuffered = true;
        BackColor = l.Back;
        Box.BorderStyle = BorderStyle.None;
        Box.BackColor = l.Field; Box.ForeColor = l.Ink;
        Box.Font = new Font("Segoe UI", 14 * k, FontStyle.Regular, GraphicsUnit.Pixel);
        Box.MaxLength = max; Box.Text = text;
        Box.GotFocus += delegate { Invalidate(); };
        Box.LostFocus += delegate { Invalidate(); };
        Click += delegate { Box.Focus(); };
        Box.KeyDown += delegate(object o, KeyEventArgs e)
        {
            if (e.KeyData != (Keys.Control | Keys.A)) return;
            Box.SelectAll();
            e.SuppressKeyPress = true;
        };
        Controls.Add(Box);
    }
    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (Box != null) Box.SetBounds((int)(11 * k), (Height - Box.PreferredHeight) / 2 + 1, Width - (int)(22 * k), Box.PreferredHeight);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (GraphicsPath p = Painter.Round(new RectangleF(.5f + k / 2, .5f + k / 2, Width - 1 - k, Height - 1 - k), 6 * k))
        using (Brush b = new SolidBrush(look.Field))
        using (Pen o = new Pen(Box.Focused ? Look.Accent : look.Line, Box.Focused ? 1.6f * k : k)) { e.Graphics.FillPath(b, p); e.Graphics.DrawPath(o, p); }
    }
}

class FlatButton : Button
{
    readonly Look look; readonly float k; readonly bool main;
    bool hot;
    public FlatButton(Look l, float scale, string text, bool primary)
    {
        look = l; k = scale; main = primary; Text = text;
        Font = new Font("Segoe UI Semibold", 13 * k, FontStyle.Regular, GraphicsUnit.Pixel);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hot = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hot = false; Invalidate(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(look.Back);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        Color fill = main ? (hot ? Color.FromArgb(58, 218, 190) : Look.Accent) : hot ? look.Hover : look.Back;
        using (GraphicsPath p = Painter.Round(new RectangleF(1, 1, Width - 3, Height - 3), 6 * k))
        using (Brush b = new SolidBrush(fill))
        using (Pen o = new Pen(Focused && !main ? Look.Accent : main ? fill : look.Line, k)) { g.FillPath(b, p); g.DrawPath(o, p); }
        using (StringFormat f = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
        using (Brush b = new SolidBrush(main ? Color.FromArgb(8, 32, 30) : look.Ink)) g.DrawString(Text, Font, b, new RectangleF(0, 0, Width, Height), f);
    }
}

// Przełącznik albo wiersz w panelu.
class PanelRow { public string Icon = "", Name = "", Note = "", Act = "", ActLabel = ""; public bool On; public MethodInvoker Flip; }

// Okno zarządzania: zakładki po lewej, u góry prawdziwy podgląd widgetu. Rysujemy je sami, zwykłe są tylko pola tekstowe.
class PanelWindow : Form
{
    const int Wide = 780, High = 562, Nav = 210, Head = 138, Pad = 26;
    static readonly string[] Tabs = { "Serwer", "Wygląd", "Baterie", "System", "Discord" }, TabIcons = { "server", "size", "battery", "power", "voice" }, Paces = { "Na żywo", "15 s", "30 s", "1 min", "5 min" };
    static readonly StringFormat Mid = new StringFormat(StringFormatFlags.NoWrap) { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter };
    static readonly StringFormat MidCenter = new StringFormat(StringFormatFlags.NoWrap) { LineAlignment = StringAlignment.Center, Alignment = StringAlignment.Center };
    static readonly StringFormat MidRight = new StringFormat(StringFormatFlags.NoWrap) { LineAlignment = StringAlignment.Center, Alignment = StringAlignment.Far };
    static int tab = 1;                         // ostatnio otwarta zakładka

    readonly App app; readonly Look look; readonly float k;
    readonly Field server, label, dcId, dcSecret;
    readonly List<KeyValuePair<RectangleF, string>> hits = new List<KeyValuePair<RectangleF, string>>();
    List<PanelRow> rows = new List<PanelRow>();
    string hot = "", focus = "", error = "";    // focus: element wybrany klawiaturą
    RectangleF slider;                          // tor suwaka wielkości
    bool sliding;
    void Zoom(int z)
    {
        z = Math.Max(Cfg.ZoomMin, Math.Min(Cfg.ZoomMax, z));
        if (z != Cfg.Zoom) { Cfg.Zoom = z; app.PanelAction("size"); }
        Invalidate();
    }
    void Slid(float x)
    {
        int z = Cfg.ZoomMin + (int)Math.Round((x - slider.Left) / slider.Width * (Cfg.ZoomMax - Cfg.ZoomMin));
        Zoom(Math.Abs(z - 100) <= 2 ? 100 : z); // lekko „łapie” na domyślnym
    }
    bool framed;
    readonly Dictionary<string, Glide> glides = new Dictionary<string, Glide>();
    readonly System.Windows.Forms.Timer motion = new System.Windows.Forms.Timer { Interval = Motion.Frame };
    float Slide(string id, float target)
    {
        Glide a;
        if (!glides.TryGetValue(id, out a)) glides[id] = a = new Glide(target); // pierwsze rysowanie od razu na miejscu
        return a.To(target);
    }
    static float Near(float at, int i) { return Math.Max(0, 1 - Math.Abs(at - i)); }
    public void PreviewChanged() { Invalidate(Rectangle.Round(R(Nav + Pad, 52, Wide - Nav - 2 * Pad, 62))); }
    protected override void Dispose(bool d) { if (d) motion.Dispose(); base.Dispose(d); }

    public PanelWindow(App a, Look l, float scale, Rectangle screen, int open)
    {
        app = a; look = l;
        k = Math.Min(scale, Math.Min(screen.Width / (Wide + 20f), screen.Height / (High + 20f)));
        if (open >= 0) tab = open;
        Text = "FiveMWidget";
        AppIcon.Set(this);
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        DoubleBuffered = true; KeyPreview = true;
        BackColor = l.Back;
        Size = new Size(S(Wide), S(High));
        Location = new Point(screen.X + (screen.Width - Width) / 2, screen.Y + (screen.Height - Height) / 2);
        server = new Field(l, k, Cfg.Server, 200);
        label = new Field(l, k, Cfg.Name, 60);
        server.SetBounds(S(Nav + Pad), S(212), S(Wide - Nav - 2 * Pad), S(40));
        label.SetBounds(S(Nav + Pad), S(290), S(Wide - Nav - 2 * Pad), S(40));
        server.Box.TextChanged += delegate { if (error != "") { error = ""; Invalidate(); } };
        server.Box.GotFocus += delegate { focus = "f0"; Invalidate(); };
        label.Box.GotFocus += delegate { focus = "f1"; Invalidate(); };
        dcId = new Field(l, k, DcStore.Id, 40);
        dcSecret = new Field(l, k, DcStore.Secret, 100);
        dcSecret.Box.UseSystemPasswordChar = true;
        dcId.SetBounds(S(Nav + Pad), S(250), S(Wide - Nav - 2 * Pad), S(40));
        dcSecret.SetBounds(S(Nav + Pad), S(314), S(Wide - Nav - 2 * Pad), S(40));
        dcId.Box.GotFocus += delegate { focus = "f2"; Invalidate(); };
        dcSecret.Box.GotFocus += delegate { focus = "f3"; Invalidate(); };
        Controls.Add(server); Controls.Add(label); Controls.Add(dcId); Controls.Add(dcSecret);
        motion.Tick += delegate { if (WindowState == FormWindowState.Minimized) motion.Stop(); else Invalidate(); };
        ShowTab(tab);
    }
    int S(float v) { return (int)Math.Round(v * k); }

    public void ShowTab(int t)
    {
        tab = t;
        server.Visible = label.Visible = t == 0 && Cfg.ShowServer;
        dcId.Visible = dcSecret.Visible = t == 4;
        error = "";
        if (t == 0 && Cfg.ShowServer && Cfg.Server == "") server.Box.Select(); else ActiveControl = null;
        focus = "";
        Invalidate();
    }

    void Do(string id)
    {
        if (id == "" || id == "z") return;
        if (id == "save") { SaveServer(); Invalidate(); return; }
        if (id == "srvoff" || id == "srvon") { app.PanelAction(id); ShowTab(0); return; }
        if (id == "dcgo")
        {
            string a = dcId.Box.Text.Trim(), b = dcSecret.Box.Text.Trim();
            if (!Regex.IsMatch(a, "^[0-9]{15,22}$")) error = "ID aplikacji to same cyfry";
            else if (b.Length < 20) error = "Wklej tajny klucz (Client Secret)";
            else
            {
                DcStore.Access = DcStore.Refresh = ""; // „Połącz” zawsze pyta od nowa, tak dochodzą nowe uprawnienia
                error = ""; DcStore.Id = a; DcStore.Secret = b; DcStore.Show = true; DcStore.Save();
                app.StartVoice(true);
            }
            Invalidate(); return;
        }
        if (id == "dckeys") { using (KeysWindow w = new KeysWindow(look, k)) w.ShowDialog(this); app.KeysChanged(); Invalidate(); return; }
        if (id == "dchelp")
        {
            using (Notice guide = new Notice(look, k, "Jak włączyć Discorda",
                "1. Kliknij „Otwórz stronę Discorda” i zaloguj się tym samym kontem, którego używasz w Discordzie.\n\n" +
                "2. New Application (w prawym górnym rogu), wpisz dowolną nazwę i potwierdź.\n\n" +
                "3. Po lewej OAuth2. W polu Redirects dodaj http://localhost i kliknij Save Changes.\n\n" +
                "4. Tam samo skopiuj Client ID do pierwszego pola w widgecie.\n\n" +
                "5. Kliknij Reset Secret, skopiuj Client Secret do drugiego pola. Nikomu go nie wysyłaj.\n\n" +
                "6. Kliknij „Połącz” i zaakceptuj okienko w Discordzie. Potem wejdź na kanał głosowy.", "OK", null, false))
            { guide.TopMost = false; guide.ShowDialog(); } // nie zasłania przeglądarki
            return;
        }
        if (id == "dcshow") { DcStore.Show = !DcStore.Show; DcStore.Save(); app.StartVoice(false); Invalidate(); return; }
        if (id == "dcpage") { try { using (Process.Start(new ProcessStartInfo("https://discord.com/developers/applications") { UseShellExecute = true })) { } } catch (Exception e) { Cfg.Log(e); } return; }
        char c = id[0];
        int n = id.Length > 1 && char.IsDigit(id[1]) ? id[1] - '0' : 0;
        if (c == 't') ShowTab(n);
        else if (c == 'r') { if (n < rows.Count && rows[n].Flip != null) rows[n].Flip(); }
        else if (c == 'c')
        {
            if (n == Faces.Custom && (!Faces.HasCustom || Cfg.Face == Faces.Custom)) app.PickCustomFont();
            else { Cfg.Face = n; Cfg.Save(); app.PanelAction("size"); }
        }
        else if (c == 'y') { Cfg.Style = n; Cfg.Save(); app.PanelAction("size"); }
        else if (c == 'm') { DcStore.Max = new[] { 3, 5, 8 }[n]; DcStore.Save(); app.PanelAction("size"); }
        else if (id == "exit") { Close(); return; }
        else if (id == "low") { hot = focus = ""; WindowState = FormWindowState.Minimized; return; }
        else if (c == 'e') app.SetRefresh(n);
        else if (c == 'f') new[] { server, label, dcId, dcSecret }[n].Box.Focus();
        else { app.PanelAction(id.Substring(1)); return; } // "!join" i podobne; okno mogło się przy tym zamknąć
        Invalidate();
    }
    void SaveServer()
    {
        string n = null;
        try { n = Fetcher.Normalize(server.Box.Text); error = n == null ? "To nie wygląda na adres serwera" : ""; }
        catch (Exception e) { Cfg.Log(e); error = "Błąd: " + e.Message; }
        if (n == null) { server.Box.Focus(); return; }
        Cfg.Server = n; Cfg.Name = label.Box.Text.Trim(); Cfg.Save();
        server.Box.Text = n; label.Box.Text = Cfg.Name;
        app.PanelAction("server");
    }

    string At(PointF p) { for (int i = hits.Count - 1; i >= 0; i--) if (hits[i].Key.Contains(p)) return hits[i].Value; return ""; }
    protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (sliding) Slid(e.X); else Hot(At(e.Location)); }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left && At(e.Location) == "z") { sliding = true; Capture = true; Slid(e.X); }
    }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); Hot(""); }
    void Hot(string id) { if (id == hot) return; hot = id; Cursor = id == "" ? Cursors.Default : Cursors.Hand; Invalidate(); }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left) return;
        if (sliding) { sliding = false; Cfg.Save(); Invalidate(); return; }
        string id = At(e.Location);
        if (id != "" && id != "z") { focus = ""; ActiveControl = null; Do(id); }
    }
    protected override bool ProcessCmdKey(ref Message m, Keys key)
    {
        bool typing = focus.Length == 2 && focus[0] == 'f';
        if (key == Keys.Escape) { Close(); return true; }
        if (focus == "z" && (key == Keys.Left || key == Keys.Right)) { Zoom(Cfg.Zoom + (key == Keys.Left ? -5 : 5)); Cfg.Save(); return true; }
        if (key == Keys.Tab || key == (Keys.Tab | Keys.Shift))
        {
            int i = hits.FindIndex(delegate(KeyValuePair<RectangleF, string> h) { return h.Value == focus; });
            if (hits.Count == 0) return true;
            i = key == Keys.Tab ? (i + 1) % hits.Count : (Math.Max(i, 0) + hits.Count - 1) % hits.Count;
            string next = hits[i].Value;
            if (next[0] == 'f') Do(next); else { ActiveControl = null; focus = next; }
            Invalidate();
            return true;
        }
        if (key == Keys.Enter && typing) { Do(tab == 4 ? "dcgo" : "save"); return true; }
        if ((key == Keys.Enter || key == Keys.Space) && !typing && focus != "") { string id = focus; Do(id); if (!IsDisposed) { focus = id; Invalidate(); } return true; }
        return base.ProcessCmdKey(ref m, key);
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); framed = Native.RoundCorners(Handle, look.Line); }
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg != 0x84 || m.Result.ToInt64() != 1) return;
        long p = m.LParam.ToInt64();
        if (At(PointToClient(new Point((short)(p & 0xFFFF), (short)((p >> 16) & 0xFFFF)))) == "") m.Result = new IntPtr(2); // przeciąganie okna za tło
    }

    // Zwykłe okno: da się je przykryć innymi, zminimalizować i przełączać kliknięciem na pasku zadań.
    protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.Style |= 0x20000 | 0x80000; return c; } } // MINIMIZEBOX | SYSMENU

    // ---- rysowanie ----
    Font F(float px, bool bold) { return new Font(bold ? "Segoe UI Semibold" : "Segoe UI", px * k, FontStyle.Regular, GraphicsUnit.Pixel); }
    RectangleF R(float x, float y, float w, float h) { return new RectangleF(x * k, y * k, w * k, h * k); }
    void T(Graphics g, string s, float px, bool bold, Color c, RectangleF r, StringFormat f) { using (Font n = F(px, bold)) using (Brush b = new SolidBrush(c)) g.DrawString(s, n, b, r, f); }
    float W(Graphics g, string s, float px, bool bold) { using (Font n = F(px, bold)) return g.MeasureString(s, n).Width / k; }
    void Fill(Graphics g, RectangleF r, float a, Color c) { using (GraphicsPath p = Painter.Round(r, a * k)) using (Brush b = new SolidBrush(c)) g.FillPath(b, p); }
    void Hit(Graphics g, RectangleF r, string id)
    {
        hits.Add(new KeyValuePair<RectangleF, string>(r, id));
        if (focus != id || id[0] == 'f') return; // pola tekstowe mają własną ramkę
        r.Inflate(2 * k, 2 * k);
        using (GraphicsPath p = Painter.Round(r, 9 * k)) using (Pen o = new Pen(Color.FromArgb(95, 240, 214), 1.6f * k)) g.DrawPath(o, p);
    }
    float Button(Graphics g, string s, string id, float x, float y, bool main)
    {
        float w = W(g, s, 14, true) + 34;
        RectangleF r = R(x, y, w, 40);
        Fill(g, r, 8, main ? hot == id ? Color.FromArgb(58, 218, 190) : Look.Accent : hot == id ? look.Hover : look.Back);
        if (!main) using (GraphicsPath p = Painter.Round(r, 8 * k)) using (Pen o = new Pen(look.Line, k)) g.DrawPath(o, p);
        T(g, s, 14, true, main ? Color.FromArgb(8, 32, 30) : look.Ink, r, MidCenter);
        Hit(g, r, id);
        return x + w + 10;
    }
    void Glyph(Graphics g, string icon, float x, float y, Color c)
    {
        GraphicsState st = g.Save();
        g.TranslateTransform(x * k, y * k);
        g.ScaleTransform(k * 1.1f, k * 1.1f);
        using (Pen p = new Pen(c, 1.35f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
        using (Brush b = new SolidBrush(c)) Glyphs.Draw(g, icon, p, b);
        g.Restore(st);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        hits.Clear();
        bool l = look.Light;
        Color picked = l ? Color.FromArgb(203, 238, 231) : Color.FromArgb(31, 74, 71), red = l ? Color.FromArgb(196, 43, 43) : Color.FromArgb(255, 138, 138);

        // lewa strona
        using (Brush b = new SolidBrush(l ? Color.FromArgb(242, 243, 245) : Color.FromArgb(30, 33, 39))) g.FillRectangle(b, 0, 0, Nav * k, Height);
        Painter.PutLogo(g, 43 * k, 39 * k, S(40), false);
        T(g, "FiveMWidget", 16, true, look.Ink, R(70, 19, 136, 40), Mid);
        for (int i = 0; i < Tabs.Length; i++) if (tab != i && hot == "t" + i) Fill(g, R(12, 78 + i * 46, Nav - 24, 42), 8, look.Hover);
        Fill(g, R(12, 78 + Slide("tab", tab) * 46, Nav - 24, 42), 8, picked);
        for (int i = 0; i < Tabs.Length; i++)
        {
            RectangleF r = R(12, 78 + i * 46, Nav - 24, 42);
            Glyph(g, TabIcons[i], 32, 99 + i * 46, look.Ink);
            T(g, Tabs[i], 14, tab == i, look.Ink, R(48, 78 + i * 46, 140, 42), Mid);
            Hit(g, r, "t" + i);
        }
        RectangleF join = R(12, 412, Nav - 24, 42);
        bool can = Cfg.ShowServer && Cfg.Server != "";
        Fill(g, join, 8, !can ? look.Hover : hot == "!join" ? Color.FromArgb(58, 218, 190) : Look.Accent);
        T(g, "Dołącz do serwera", 14, true, can ? Color.FromArgb(8, 32, 30) : look.Dim, join, MidCenter);
        if (can) Hit(g, join, "!join");
        RectangleF close = R(12, 462, Nav - 24, 38);
        if (hot == "!close") Fill(g, close, 8, look.Hover);
        T(g, "Wyłącz widget", 14, false, red, close, MidCenter);
        Hit(g, close, "!close");
        T(g, "Wersja " + Updater.Current, 12, false, look.Dim, R(12, 504, Nav - 24, 24), MidCenter);

        // podgląd na pasku
        using (Brush b = new SolidBrush(l ? Color.FromArgb(226, 236, 239) : Color.FromArgb(26, 42, 50))) g.FillRectangle(b, Nav * k, 0, Width - Nav * k, Head * k);
        T(g, "Tak widget wygląda teraz na pasku", 13, false, l ? Color.FromArgb(60, 74, 80) : Color.FromArgb(197, 210, 214), R(Nav + Pad - 2, 14, 400, 28), Mid);
        RectangleF bar = R(Nav + Pad, 52, Wide - Nav - 2 * Pad, 62);
        Fill(g, bar, 8, l ? Color.FromArgb(243, 246, 249) : Color.FromArgb(20, 27, 36));
        float clock = 82 * k;
        T(g, DateTime.Now.ToString("t") + "\n" + DateTime.Now.ToString("d"), 12, false, look.Ink, new RectangleF(bar.Right - clock - 12 * k, bar.Y, clock, bar.Height), new StringFormat { LineAlignment = StringAlignment.Center, Alignment = StringAlignment.Far });
        using (Bitmap b = Painter.Draw(S(48), k, l, false, app.View))
        {
            float room = bar.Width - clock - 32 * k, z = Math.Min(1, room / b.Width);
            g.DrawImage(b, new RectangleF((float)Math.Round(bar.Right - clock - 18 * k - b.Width * z), (float)Math.Round(bar.Y + (bar.Height - b.Height * z) / 2), b.Width * z, b.Height * z));
        }
        RectangleF x = R(Wide - 46, 10, 34, 34);
        if (hot == "exit") Fill(g, x, 6, look.Hover);
        Glyph(g, "close", Wide - 29, 27, look.Ink);
        RectangleF low = R(Wide - 82, 10, 34, 34);
        if (hot == "low") Fill(g, low, 6, look.Hover);
        Glyph(g, "minimize", Wide - 65, 27, look.Ink);
        if (app.IsPremium)
        {
            Color gold = Color.FromArgb(224, 178, 85);
            float pw = W(g, "Premium", 12.5f, true);
            T(g, "Premium", 12.5f, true, gold, R(Wide - 90 - pw, 10, pw + 4, 34), Mid);
            Glyph(g, "star", Wide - 90 - pw - 11, 27, gold);
        }

        // prawa strona
        using (Pen p = new Pen(look.Line, Math.Max(1, k)))
        {
            g.DrawLine(p, Nav * k, 0, Nav * k, Height);
            g.DrawLine(p, Nav * k, Head * k, Width, Head * k);
            if (!framed) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        }
        if (app.IsPremium) using (Brush gb = new SolidBrush(Color.FromArgb(224, 178, 85))) g.FillRectangle(gb, 0, 0, Width, 3 * k);
        float left = Nav + Pad, right = Wide - Pad, y = Head + 18;
        T(g, Tabs[tab], 20, true, look.Ink, R(left - 3, y - 4, 300, 32), Mid);
        rows = app.PanelRows(tab);
        if (tab == 0 && !Cfg.ShowServer)
        {
            T(g, "Serwer FiveM jest wyłączony", 16, true, look.Ink, R(left - 2, 200, 500, 30), Mid);
            T(g, "Widget pokazuje tylko baterie i Discorda, z żadnym serwerem się nie łączy.", 13, false, look.Dim, R(left - 2, 234, 510, 22), Mid);
            Button(g, "Pokazuj serwer FiveM", "srvon", left, 280, true);
        }
        else if (tab == 0)
        {
            T(g, "Adres serwera", 13, true, look.Ink, R(left - 2, 187, 120, 22), Mid);
            T(g, error == "" ? "link cfx.re, kod albo IP:port" : error, 12, false, error == "" ? look.Dim : red, R(right - 300, 187, 302, 22), MidRight);
            T(g, "Nazwa", 13, true, look.Ink, R(left - 2, 265, 120, 22), Mid);
            T(g, "puste = nazwa z serwera", 12, false, look.Dim, R(right - 300, 265, 302, 22), MidRight);
            Hit(g, new RectangleF(server.Left, server.Top, server.Width, server.Height), "f0");
            Hit(g, new RectangleF(label.Left, label.Top, label.Width, label.Height), "f1");
            float bx = Button(g, "Zapisz", "save", left, 350, true);
            Button(g, "Odśwież teraz", "!refresh", bx, 350, false);
            string no = Cfg.Server == "" ? "Nie gram na FiveM" : "Wyłącz serwer";
            Button(g, no, "srvoff", right - W(g, no, 14, true) - 34, 350, false);
            T(g, app.PanelStatus(), 14, false, look.Dim, R(left - 2, 398, 500, 28), Mid);
            using (Pen p = new Pen(look.Line, Math.Max(1, k))) g.DrawLine(p, left * k, 436 * k, right * k, 436 * k);
            Row(g, left, right, 440, 62, "Odświeżanie graczy", app.PaceNote(), true);
            float[] ws = { 76, 52, 52, 58, 58 };
            float ex = right - 302;
            Fill(g, R(ex, 449, 302, 44), 8, l ? Color.FromArgb(232, 234, 238) : look.Field);
            int now = app.PaceIndex;
            float paceX = ex + 3, pace;
            for (int i = 0; i < now; i++) paceX += ws[i];
            for (int i = 0; i < Paces.Length; i++) if (i != now && app.PaceAllowed(i) && hot == "e" + i) { float hx = ex + 3; for (int j = 0; j < i; j++) hx += ws[j]; Fill(g, R(hx, 452, ws[i], 38), 6, look.Hover); }
            Fill(g, R(Slide("paceX", paceX), 452, Slide("paceW", ws[now]), 38), 6, Look.Accent);
            pace = Slide("pace", now);
            for (int i = 0; i < Paces.Length; ex += ws[i++])
            {
                RectangleF q = R(ex + 3, 452, ws[i], 38);
                bool on = now == i, may = app.PaceAllowed(i), locked = app.PaceLocked(i);
                T(g, Paces[i], 13, on, Motion.Mix(may ? look.Ink : Color.FromArgb(110, look.Dim), Color.FromArgb(8, 32, 30), Near(pace, i)), q, MidCenter);
                if (locked) Hit(g, q, "!premium"); // zablokowane są przygaszone; wyjaśnienie jest w pasku niżej
                else if (may) Hit(g, q, "e" + i);
            }
            if (app.PaceLocked(0))
            {
                RectangleF pb = R(left - 2, 500, right - left + 2, 34);
                Fill(g, pb, 8, l ? Color.FromArgb(236, 238, 241) : Color.FromArgb(46, 50, 60));
                Glyph(g, "lock", left + 16, 517, look.Dim);
                T(g, "Szybsze odświeżanie dostępne w wersji premium", 12.5f, false, look.Dim, R(left + 32, 500, 360, 34), Mid);
                string act = "Aktywuj";
                float aw = W(g, act, 13, true);
                RectangleF ar = R(right - aw - 26, 500, aw + 24, 34);
                T(g, act, 13, true, hot == "!premium" ? Color.FromArgb(58, 218, 190) : Look.Accent, ar, MidCenter);
                Hit(g, ar, "!premium");
            }
        }
        if (tab == 4)
        {
            T(g, "1. Na stronie Discorda: New Application, dowolna nazwa", 13, false, look.Ink, R(left - 2, 185, 500, 20), Mid);
            T(g, "2. OAuth2, Redirects: dodaj  http://localhost  i zapisz", 13, false, look.Ink, R(left - 2, 204, 500, 20), Mid);
            T(g, "ID aplikacji (Client ID)", 13, true, look.Ink, R(left - 2, 228, 250, 20), Mid);
            T(g, error, 12, false, red, R(right - 300, 228, 302, 20), MidRight);
            T(g, "Tajny klucz (Client Secret)", 13, true, look.Ink, R(left - 2, 294, 250, 20), Mid);
            T(g, "zostaje tylko na tym komputerze", 12, false, look.Dim, R(right - 300, 294, 302, 20), MidRight);
            Hit(g, new RectangleF(dcId.Left, dcId.Top, dcId.Width, dcId.Height), "f2");
            Hit(g, new RectangleF(dcSecret.Left, dcSecret.Top, dcSecret.Width, dcSecret.Height), "f3");
            float bx = Button(g, "Połącz", "dcgo", left, 364, true);
            float gx = Button(g, "Otwórz stronę Discorda", "dcpage", bx, 364, false);
            float ix = Button(g, "Instrukcja", "dchelp", gx, 364, false);
            Button(g, "Skróty", "dckeys", ix, 364, false);
            T(g, DcView.Status == "" ? "Niepołączony" : DcView.Status, 12.5f, false, look.Dim, R(left - 2, 408, right - left, 24), Mid);
            using (Pen p = new Pen(look.Line, Math.Max(1, k))) g.DrawLine(p, left * k, 434 * k, right * k, 434 * k);
            T(g, "Pokazuj kanał głosowy na pasku", 14, false, look.Ink, R(left - 2, 442, 300, 34), Mid);
            string onoff = DcStore.Show ? "Włączone" : "Wyłączone";
            float ow = W(g, onoff, 13, true) + 28;
            RectangleF ob = R(right - ow, 442, ow, 34);
            Fill(g, ob, 8, DcStore.Show ? picked : look.Hover);
            T(g, onoff, 13, true, look.Ink, ob, MidCenter);
            Hit(g, ob, "dcshow");
            T(g, "Ile osób na pasku", 14, false, look.Ink, R(left - 2, 486, 300, 34), Mid);
            int[] most = { 3, 5, 8 };
            for (int i = 0; i < 3; i++)
            {
                RectangleF r = R(right - 3 * 52 + i * 52, 486, 48, 34);
                bool on = DcStore.Max == most[i];
                Fill(g, r, 7, on ? Look.Accent : hot == "m" + i ? look.Hover : l ? Color.FromArgb(232, 234, 238) : look.Field);
                T(g, most[i].ToString(), 14, on, on ? Color.FromArgb(8, 32, 30) : look.Ink, r, MidCenter);
                Hit(g, r, "m" + i);
            }
        }
        y = 190;
        if (tab == 1)
        {
            Row(g, left, right, y, 56, "Rozmiar", "Przeciągnij, od razu widać na pasku", true);
            float tx = right - 222, tw = 160, cy = y + 28;
            float at = tx + tw * (Cfg.Zoom - Cfg.ZoomMin) / (Cfg.ZoomMax - Cfg.ZoomMin);
            Fill(g, R(tx, cy - 3, tw, 6), 3, l ? Color.FromArgb(222, 225, 230) : look.Field);
            Fill(g, R(tx, cy - 3, Math.Max(6, at - tx), 6), 3, Look.Accent);
            float dot = hot == "z" || focus == "z" || sliding ? 11 : 9;
            using (Brush b = new SolidBrush(Look.Accent)) g.FillEllipse(b, R(at - dot, cy - dot, 2 * dot, 2 * dot));
            using (Brush b = new SolidBrush(Color.White)) g.FillEllipse(b, R(at - dot + 3, cy - dot + 3, 2 * dot - 6, 2 * dot - 6));
            T(g, Cfg.Zoom + "%", 14, true, look.Ink, R(right - 56, y + 16, 58, 24), MidRight);
            slider = R(tx, cy - 16, tw, 32);
            Hit(g, R(tx - 12, cy - 16, tw + 24, 32), "z");
            y += 56;
            using (Pen p = new Pen(look.Line, Math.Max(1, k))) g.DrawLine(p, left * k, y * k, right * k, y * k);
            T(g, "Styl na pasku", 15, false, look.Ink, R(left - 2, y + 11, 200, 24), Mid);
            string[] styles = { "Czysty", "Kapsułki", "Paski" };
            float sw = 90, sx = right - 3 * sw - 6;
            Fill(g, R(sx, y + 5, 3 * sw + 6, 36), 8, l ? Color.FromArgb(232, 234, 238) : look.Field);
            if (hot.Length == 2 && hot[0] == 'y' && hot[1] - '0' != Cfg.Style) Fill(g, R(sx + 3 + (hot[1] - '0') * sw, y + 8, sw, 30), 6, look.Hover);
            float style = Slide("style", Cfg.Style);
            Fill(g, R(sx + 3 + style * sw, y + 8, sw, 30), 6, Look.Accent);
            for (int i = 0; i < 3; i++)
            {
                RectangleF r = R(sx + 3 + i * sw, y + 8, sw, 30);
                T(g, styles[i], 13, Cfg.Style == i, Motion.Mix(look.Ink, Color.FromArgb(8, 32, 30), Near(style, i)), r, MidCenter);
                Hit(g, r, "y" + i);
            }
            y += 46;
            using (Pen p = new Pen(look.Line, Math.Max(1, k))) g.DrawLine(p, left * k, y * k, right * k, y * k);
            T(g, "Czcionka", 15, false, look.Ink, R(left - 2, y + 8, 200, 24), Mid);
            T(g, "Skąd wziąć czcionki?", 12.5f, false, hot == "!fonts" ? Look.Accent : look.Dim, R(right - 220, y + 9, 222, 22), MidRight);
            Hit(g, R(right - 222, y + 6, 224, 24), "!fonts");
            float cw = (right - left - 10) / 3;
            int faceN = Faces.Names.Length + 1; // + kafelek własnej czcionki
            for (int i = 0; i < faceN; i++)
            {
                bool custom = i == Faces.Custom, empty = custom && !Faces.HasCustom;
                RectangleF r = R(left + i % 3 * (cw + 5), y + 36 + i / 3 * 41, cw, 37);
                bool on = Cfg.Face == i && !empty;
                Fill(g, r, 7, on ? picked : hot == "c" + i ? look.Hover : l ? Color.FromArgb(242, 243, 245) : Color.FromArgb(30, 33, 39));
                using (GraphicsPath p = Painter.Round(r, 7 * k)) using (Pen o = new Pen(on ? Look.Accent : look.Line, (on ? 1.5f : 1) * k)) g.DrawPath(o, p);
                if (empty)
                {
                    Glyph(g, "plus", r.X / k + r.Width / (2 * k), r.Y / k + 13, look.Dim);
                    T(g, "Wgraj własną", 11, false, look.Dim, new RectangleF(r.X, r.Y + 21 * k, r.Width, 15 * k), MidCenter);
                }
                else
                {
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; // tak samo jak na pasku
                    Painter.Sample(g, i, k, look.Ink, new RectangleF(r.X, r.Y + k, r.Width, 20 * k));
                    g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                    T(g, custom ? "Własna" : Faces.Names[i], 11, false, look.Dim, new RectangleF(r.X, r.Y + 21 * k, r.Width, 15 * k), MidCenter);
                }
                Hit(g, r, "c" + i);
            }
            y += 162;
        }
        float h = Math.Min(62, (High - 14 - (tab == 3 || tab == 1 ? 56 : 0) - y) / Math.Max(1, rows.Count));
        for (int i = 0; i < rows.Count; i++, y += h)
        {
            PanelRow r = rows[i];
            float tx = left;
            if (r.Icon != "") { Glyph(g, r.Icon, left + 10, y + h / 2, look.Ink); tx += 32; }
            Row(g, tx, r.Flip == null ? right : right - 60, y, h, r.Name, r.Note, r.Flip != null || i > 0);
            if (i > 0 || tab == 1) using (Pen p = new Pen(look.Line, Math.Max(1, k))) g.DrawLine(p, left * k, y * k, right * k, y * k);
            if (r.Act != "")
            {
                float bw = W(g, r.ActLabel, 13, true) + 28;
                RectangleF ab = R(right - bw, y + h / 2 - 17, bw, 34);
                Fill(g, ab, 8, hot == "!" + r.Act ? look.Hover : look.Back);
                using (GraphicsPath p = Painter.Round(ab, 8 * k)) using (Pen o = new Pen(look.Line, k)) g.DrawPath(o, p);
                T(g, r.ActLabel, 13, true, look.Ink, ab, MidCenter);
                Hit(g, ab, "!" + r.Act);
                continue;
            }
            if (r.Flip == null) continue;
            RectangleF t = R(right - 42, y + h / 2 - 11, 42, 22);
            float v = Slide(tab + r.Name, r.On ? 1 : 0), d = 14 * k;
            using (GraphicsPath p = Painter.Round(t, 10.9f * k))
            {
                if (v < 1) using (Pen o = new Pen(Color.FromArgb((int)(255 * (1 - v)), look.Dim), 1.3f * k)) g.DrawPath(o, p);
                if (v > 0) using (Brush b = new SolidBrush(Color.FromArgb((int)(255 * v), Look.Accent))) g.FillPath(b, p);
            }
            using (Brush b = new SolidBrush(Motion.Mix(look.Dim, Color.White, v))) g.FillEllipse(b, t.X + 4 * k + v * (t.Width - d - 8 * k), t.Y + (t.Height - d) / 2, d, d);
            Hit(g, R(left - 6, y + 3, right - left + 12, h - 6), "r" + i); // cały wiersz jest klikalny
        }
        if (tab == 1)
        {
            float bx = Button(g, "Przywróć położenie", "!position", left, y + 12, false);
            Button(g, Cfg.Split ? "Złącz w jedno" : "Rozdziel elementy", "!split", bx, y + 12, false);
        }
        if (tab == 3 && Updater.Ready) Button(g, "Sprawdź aktualizację", "!update", left, y + 12, false);
        Hit(g, low, "low");
        Hit(g, x, "exit");
        bool moving = false;
        foreach (Glide a in glides.Values) moving |= a.Moving;
        if (moving != motion.Enabled) motion.Enabled = moving;
    }
    void Row(Graphics g, float x, float right, float y, float h, string name, string note, bool strong)
    {
        bool two = note != "" && h >= 44;
        T(g, name, 15, false, strong ? look.Ink : look.Dim, R(x - 2, y + (two ? h / 2 - 21 : 0), right - x, two ? 22 : h), Mid);
        if (two) T(g, note, 13, false, look.Dim, R(x - 2, y + h / 2 + 1, right - x, 20), Mid);
    }
}

// Ikona okien na pasku zadań i w Alt+Tab. Ikonę samego pliku .exe wstawia kompilator (/win32icon).
static class AppIcon
{
    static Icon icon;
    public static void Set(Form f)
    {
        try
        {
            if (icon == null) using (Stream s = typeof(AppIcon).Assembly.GetManifestResourceStream("okna.ico")) icon = new Icon(s, 48, 48);
            f.Icon = icon;
        }
        catch (Exception e) { Cfg.Log(e); } // bez ikony okno i tak ma działać
    }
}

// Komunikat albo pytanie w stylu widgetu. Zwraca true po kliknięciu głównego przycisku.
class Notice : Form
{
    readonly Look look; readonly float k; readonly string title, text;
    readonly bool bad; readonly int textH;
    bool framed;

    public static bool Show(Look look, string title, string text, string yes, string no, bool bad)
    {
        using (Notice n = new Notice(look, Native.Scale(Native.FindWindow("Shell_TrayWnd", null)), title, text, yes, no, bad))
            return n.ShowDialog() == DialogResult.OK;
    }

    public Notice(Look l, float scale, string head, string body, string yes, string no, bool error)
    {
        look = l; k = scale; title = head; text = body; bad = error;
        AppIcon.Set(this);
        Text = "FiveM Widget";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ShowInTaskbar = true; TopMost = true; DoubleBuffered = true; KeyPreview = true;
        BackColor = l.Back;
        using (Bitmap b = new Bitmap(1, 1))
        using (Graphics g = Graphics.FromImage(b))
        using (Font f = BodyFont()) textH = (int)Math.Ceiling(g.MeasureString(text, f, S(360)).Height);
        ClientSize = new Size(S(400), S(72) + textH + S(74));
        int y = ClientSize.Height - S(54), right = S(380);
        FlatButton ok = Add(yes, true, ref right, y);
        AcceptButton = CancelButton = ok;
        if (no != null) CancelButton = Add(no, false, ref right, y);
        ActiveControl = ok;
    }
    FlatButton Add(string s, bool main, ref int right, int y)
    {
        FlatButton b = new FlatButton(look, k, s, main) { DialogResult = main ? DialogResult.OK : DialogResult.Cancel };
        int w = Math.Max(S(98), TextRenderer.MeasureText(s, b.Font).Width + S(32));
        b.SetBounds(right - w, y, w, S(36));
        right -= w + S(12);
        Controls.Add(b);
        return b;
    }
    int S(float v) { return (int)Math.Round(v * k); }
    Font BodyFont() { return new Font("Segoe UI", 13.5f * k, FontStyle.Regular, GraphicsUnit.Pixel); }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); framed = Native.RoundCorners(Handle, look.Line); }
    protected override void OnShown(EventArgs e) { base.OnShown(e); Activate(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        if (!framed) using (Pen p = new Pen(look.Line)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1); // Windows 10
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Painter.PutLogo(g, S(41), S(34), S(40), false);
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        using (Font f = new Font("Segoe UI Semibold", 16 * k, FontStyle.Regular, GraphicsUnit.Pixel))
        using (Brush b = new SolidBrush(bad ? Look.Danger : look.Ink)) g.DrawString(title, f, b, 74 * k, 23 * k, StringFormat.GenericTypographic);
        using (Font f = BodyFont())
        using (Brush b = new SolidBrush(look.Ink)) g.DrawString(text, f, b, new RectangleF(S(18), S(68), S(364), textH + S(4)));
    }
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == 0x84 && m.Result.ToInt64() == 1) m.Result = new IntPtr(2); // przeciąganie okna za tło
    }
}

// Skróty klawiszowe: zapis, nazwy i sprawdzanie, czy są wciśnięte.
static class Hotkeys
{
    public const int Ctrl = 0x100, Shift = 0x200, Alt = 0x400;
    public static bool Setting; // trwa ustawianie, skróty nie działają
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
    public static bool Down(int vk) { return (GetAsyncKeyState(vk) & 0x8000) != 0; }
    public static int Mods() { return (Down(17) ? Ctrl : 0) | (Down(16) ? Shift : 0) | (Down(18) ? Alt : 0); }
    public static bool Held(int key) { return key != 0 && Down(key & 0xFF) && (Mods() & key & 0x700) == (key & 0x700); }
    public static bool Usable(int vk) // bez lewego i prawego przycisku myszy i bez samych Ctrl, Shift, Alt, Windows
    {
        return vk > 3 && !(vk >= 16 && vk <= 18) && vk != 0x5B && vk != 0x5C && !(vk >= 0xA0 && vk <= 0xA5);
    }
    public static string Label(int key)
    {
        if (key == 0) return "Brak";
        int vk = key & 0xFF, at = Array.IndexOf(new[] { 4, 5, 6, 186, 187, 188, 189, 190, 191, 192, 219, 220, 221, 222 }, vk);
        string n = at >= 0 ? new[] { "Środkowy myszy", "Boczny myszy 1", "Boczny myszy 2", ";", "=", ",", "-", ".", "/", "`", "[", "\\", "]", "'" }[at]
            : vk >= 48 && vk <= 57 ? ((char)vk).ToString() : vk >= 96 && vk <= 105 ? "Num " + (vk - 96) : ((Keys)vk).ToString();
        return ((key & Ctrl) != 0 ? "Ctrl + " : "") + ((key & Shift) != 0 ? "Shift + " : "") + ((key & Alt) != 0 ? "Alt + " : "") + n;
    }
}

class KeysWindow : Form
{
    readonly Look look; readonly float k;
    readonly FlatButton[] set = new FlatButton[2];
    readonly System.Windows.Forms.Timer listen = new System.Windows.Forms.Timer { Interval = 30 };
    readonly bool[] was = new bool[256]; // wciśnięte już wcześniej: czekamy, aż zostaną puszczone
    int which = -1;
    bool framed;
    int S(float v) { return (int)Math.Round(v * k); }

    public KeysWindow(Look l, float scale)
    {
        look = l; k = scale;
        AppIcon.Set(this);
        Text = "Skróty";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterParent;
        ShowInTaskbar = false; TopMost = true; DoubleBuffered = true; KeyPreview = true;
        BackColor = l.Back;
        ClientSize = new Size(S(420), S(304));
        for (int i = 0; i < 2; i++)
        {
            int n = i;
            set[i] = new FlatButton(look, k, Hotkeys.Label(i == 0 ? Cfg.KeyMic : Cfg.KeyHead), false);
            set[i].SetBounds(S(188), S(70 + 50 * i), S(212), S(38));
            set[i].Click += delegate { Listen(n); };
            Controls.Add(set[i]);
        }
        FlatButton ok = new FlatButton(look, k, "Gotowe", true) { DialogResult = DialogResult.OK };
        ok.SetBounds(S(302), S(250), S(98), S(36));
        Controls.Add(ok);
        AcceptButton = CancelButton = ok;
        listen.Tick += delegate { Poll(); };
    }
    void Listen(int n)
    {
        Stop();
        which = n; Hotkeys.Setting = true;
        set[n].Text = "Naciśnij klawisz…"; set[n].Invalidate();
        for (int i = 0; i < 256; i++) was[i] = Hotkeys.Down(i);
        ActiveControl = null;
        listen.Start();
    }
    void Poll()
    {
        for (int vk = 4; vk < 255; vk++)
        {
            bool down = Hotkeys.Down(vk);
            if (!down) { was[vk] = false; continue; }
            if (was[vk] || !Hotkeys.Usable(vk)) continue;
            if (vk == 27) Stop();                                   // Esc: bez zmian
            else Take(vk == 8 || vk == 46 ? 0 : vk | Hotkeys.Mods()); // Backspace i Delete czyszczą
            return;
        }
    }
    void Take(int key)
    {
        if (which == 0) { Cfg.KeyMic = key; if (key != 0 && Cfg.KeyHead == key) Cfg.KeyHead = 0; }
        else { Cfg.KeyHead = key; if (key != 0 && Cfg.KeyMic == key) Cfg.KeyMic = 0; }
        Cfg.Save();
        Stop();
    }
    void Stop()
    {
        listen.Stop(); which = -1; Hotkeys.Setting = false;
        for (int i = 0; i < 2; i++) { set[i].Text = Hotkeys.Label(i == 0 ? Cfg.KeyMic : Cfg.KeyHead); set[i].Invalidate(); }
    }
    protected override bool ProcessCmdKey(ref Message m, Keys key) { return which >= 0 || base.ProcessCmdKey(ref m, key); }
    protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); if (which >= 0) Stop(); }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); framed = Native.RoundCorners(Handle, look.Line); }
    protected override void OnFormClosed(FormClosedEventArgs e) { Stop(); listen.Dispose(); base.OnFormClosed(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        if (!framed) using (Pen p = new Pen(look.Line)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        using (Font head = new Font("Segoe UI Semibold", 16 * k, FontStyle.Regular, GraphicsUnit.Pixel))
        using (Font body = new Font("Segoe UI", 13.5f * k, FontStyle.Regular, GraphicsUnit.Pixel))
        using (Font small = new Font("Segoe UI", 12 * k, FontStyle.Regular, GraphicsUnit.Pixel))
        using (Brush ink = new SolidBrush(look.Ink))
        using (Brush dim = new SolidBrush(look.Dim))
        {
            g.DrawString("Skróty w Discordzie", head, ink, S(18), S(22));
            g.DrawString("Mikrofon", body, ink, S(18), S(79));
            g.DrawString("Słuchawki i mikrofon", body, ink, S(18), S(129));
            g.DrawString("Kliknij pole i naciśnij klawisz albo boczny przycisk myszy. Można z Ctrl, Shift lub Alt. Backspace usuwa, Esc anuluje.\n\n" +
                "Klawisz działa też normalnie w grze, więc wybierz taki, którego nie używasz.", small, dim, new RectangleF(S(18), S(170), S(384), S(74)));
        }
    }
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == 0x84 && m.Result.ToInt64() == 1) m.Result = new IntPtr(2);
    }
}

// Ręczna aktualizacja: widać, co się dzieje, od sprawdzania po ponowne uruchomienie.
class UpdateWindow : Form
{
    readonly Look look; readonly float k;
    string title = "", text = "";
    int percent = -1;       // pasek: -2 brak, -1 trwa bez procentów, 0..100 postęp
    bool bad, locked, framed;
    readonly System.Windows.Forms.Timer spin = new System.Windows.Forms.Timer { Interval = 30 };

    public UpdateWindow(Look l, float scale)
    {
        look = l; k = scale;
        AppIcon.Set(this);
        Text = "FiveM Widget";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ShowInTaskbar = true; TopMost = true; DoubleBuffered = true; KeyPreview = true;
        BackColor = l.Back;
        ClientSize = new Size(S(400), S(200));
        spin.Tick += delegate { if (percent == -1) Invalidate(); };
        spin.Start();
    }
    int S(float v) { return (int)Math.Round(v * k); }

    // busy: okna nie da się zamknąć, dopóki trwa pobieranie i restart
    public void Step(string head, string body, int bar, bool busy, bool error = false, string yes = null, MethodInvoker onYes = null, string no = null)
    {
        title = head; text = body; percent = bar; locked = busy; bad = error;
        while (Controls.Count > 0) Controls[0].Dispose();
        AcceptButton = CancelButton = null;
        int right = S(380);
        if (yes != null) { FlatButton b = Add(yes, true, ref right); b.Click += delegate { if (onYes != null) onYes(); else Close(); }; AcceptButton = b; CancelButton = b; ActiveControl = b; }
        if (no != null) { FlatButton b = Add(no, false, ref right); b.Click += delegate { Close(); }; CancelButton = b; }
        Invalidate();
    }
    FlatButton Add(string s, bool main, ref int right)
    {
        FlatButton b = new FlatButton(look, k, s, main);
        int w = Math.Max(S(98), TextRenderer.MeasureText(s, b.Font).Width + S(32));
        b.SetBounds(right - w, ClientSize.Height - S(54), w, S(36));
        right -= w + S(12);
        Controls.Add(b);
        return b;
    }
    protected override void OnFormClosing(FormClosingEventArgs e) { if (locked && e.CloseReason == CloseReason.UserClosing) e.Cancel = true; base.OnFormClosing(e); }
    public void Unlock() { locked = false; }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); framed = Native.RoundCorners(Handle, look.Line); }
    protected override void OnShown(EventArgs e) { base.OnShown(e); Activate(); }
    protected override void Dispose(bool d) { if (d) spin.Dispose(); base.Dispose(d); }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        if (!framed) using (Pen p = new Pen(look.Line)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Painter.PutLogo(g, S(41), S(34), S(40), false);
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        using (Font f = new Font("Segoe UI Semibold", 16 * k, FontStyle.Regular, GraphicsUnit.Pixel))
        using (Brush b = new SolidBrush(bad ? Look.Danger : look.Ink)) g.DrawString(title, f, b, 74 * k, 23 * k, StringFormat.GenericTypographic);
        using (Font f = new Font("Segoe UI", 13.5f * k, FontStyle.Regular, GraphicsUnit.Pixel))
        using (Brush b = new SolidBrush(look.Ink)) g.DrawString(text, f, b, new RectangleF(S(18), S(68), S(364), S(48)));
        if (percent == -2) return;
        RectangleF r = new RectangleF(20 * k, 122 * k, 360 * k, 8 * k);
        using (GraphicsPath p = Painter.Round(r, 4 * k))
        using (Brush b = new SolidBrush(look.Line)) g.FillPath(b, p);
        float from = 0, to = percent / 100f;
        if (percent < 0) // kawałek jeżdżący w tę i z powrotem
        {
            float at = (Environment.TickCount % 1600) / 800f;
            from = (at < 1 ? at : 2 - at) * .7f; to = from + .3f;
        }
        if (to - from <= 0) return;
        RectangleF done = new RectangleF(r.X + r.Width * from, r.Y, Math.Max(r.Height, r.Width * (to - from)), r.Height);
        using (GraphicsPath p = Painter.Round(done, 4 * k))
        using (Brush b = new SolidBrush(Look.Accent)) g.FillPath(b, p);
        if (percent >= 0)
            using (Font f = new Font("Segoe UI", 12 * k, FontStyle.Regular, GraphicsUnit.Pixel))
            using (Brush b = new SolidBrush(look.Dim))
            using (StringFormat end = new StringFormat { Alignment = StringAlignment.Far }) g.DrawString(percent + "%", f, b, new RectangleF(20 * k, 134 * k, 360 * k, 18 * k), end);
    }
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == 0x84 && m.Result.ToInt64() == 1) m.Result = new IntPtr(2);
    }
}

// ---- Discord: kto siedzi na kanale głosowym i kto mówi ----
// Łączy się z aplikacją Discorda włączoną na tym komputerze (jej oficjalne łącze lokalne, RPC),
// przez własną aplikację użytkownika. Klucz i przepustki leżą tylko u niego, zaszyfrowane przez Windows.
class DcUser
{
    public string Id = "", Name = "", Avatar = "";
    public bool Muted, Deaf, Talking;
    public int Volume = 100; // jak głośno słyszę tę osobę, 0..200
    public int Joined, Left, Spoke; // Environment.TickCount; 0 = brak
}

static class DcStore
{
    [StructLayout(LayoutKind.Sequential)] struct Blob { public int Size; public IntPtr Data; }
    [DllImport("crypt32.dll", SetLastError = true)] static extern bool CryptProtectData(ref Blob src, string desc, IntPtr entropy, IntPtr res, IntPtr prompt, int flags, ref Blob dst);
    [DllImport("crypt32.dll", SetLastError = true)] static extern bool CryptUnprotectData(ref Blob src, IntPtr desc, IntPtr entropy, IntPtr res, IntPtr prompt, int flags, ref Blob dst);
    [DllImport("kernel32.dll")] static extern IntPtr LocalFree(IntPtr h);

    static byte[] Run(byte[] data, bool protect)
    {
        Blob a = new Blob { Size = data.Length, Data = Marshal.AllocHGlobal(data.Length) }, b = new Blob();
        try
        {
            Marshal.Copy(data, 0, a.Data, data.Length);
            bool ok = protect ? CryptProtectData(ref a, "FiveMWidget", IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 1, ref b)
                              : CryptUnprotectData(ref a, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, 1, ref b);
            if (!ok) throw new CryptographicException("Windows nie zaszyfrował danych");
            byte[] r = new byte[b.Size];
            Marshal.Copy(b.Data, r, 0, b.Size);
            return r;
        }
        finally { Marshal.FreeHGlobal(a.Data); if (b.Data != IntPtr.Zero) LocalFree(b.Data); }
    }

    public static string Id = "", Secret = "", Access = "", Refresh = "";
    public static bool Show = true;
    public static int Max = 5;
    static string Dir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FiveMWidget"); } }

    public static void Load()
    {
        try
        {
            string f = Path.Combine(Dir, "discord.dat");
            if (!File.Exists(f)) return;
            string[] l = Encoding.UTF8.GetString(Run(File.ReadAllBytes(f), false)).Split('\n');
            if (l.Length < 6) return;
            Id = l[0]; Secret = l[1]; Access = l[2]; Refresh = l[3]; Show = l[4] != "0";
            int m;
            if (int.TryParse(l[5], out m) && (m == 3 || m == 5 || m == 8)) Max = m;
        }
        catch (Exception e) { Cfg.Log("Discord, odczyt ustawień: " + e.Message); }
    }
    public static void Save()
    {
        try
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllBytes(Path.Combine(Dir, "discord.dat"), Run(Encoding.UTF8.GetBytes(string.Join("\n", new[] { Id, Secret, Access, Refresh, Show ? "1" : "0", Max.ToString() })), true));
        }
        catch (Exception e) { Cfg.Log("Discord, zapis ustawień: " + e.Message); }
    }
}

class DcState
{
    public string Status = "", Channel = "", Me = "";
    public List<DcUser> People;
    public bool SelfMute, SelfDeaf, CanControl;
}

class DcLink
{
    public const string TokenUrl = "https://discord.com/api/oauth2/token";
    public const string CdnUrl = "https://cdn.discordapp.com/avatars/";

    readonly Action<DcState> push;
    readonly ManualResetEvent stop = new ManualResetEvent(false);
    readonly Queue<string[]> outbox = new Queue<string[]>(); // polecenia z okien, wysyła je wątek łącza
    readonly AutoResetEvent posted = new AutoResetEvent(false);
    bool selfMute, selfDeaf, canControl, ready;
    string me = "";
    readonly Dictionary<string, DcUser> users = new Dictionary<string, DcUser>();
    NamedPipeClientStream pipe;
    string status = "", channel = "", channelName = "";
    bool mayAsk;      // tylko po kliknięciu „Połącz” wolno wyświetlić okno zgody w Discordzie
    bool refreshed, giveUp;
    int nonce;

    public DcLink(bool byHand, Action<DcState> report)
    {
        push = report; mayAsk = byHand;
        Thread t = new Thread(Run) { IsBackground = true };
        t.Start();
    }
    public void Stop() { stop.Set(); }

    void Post(params string[] c) // polecenie, argumenty i ewentualnie czyja głośność
    {
        lock (outbox) outbox.Enqueue(c);
        posted.Set();
    }
    public void Mute(bool mute, bool deaf) { Post("SET_VOICE_SETTINGS", "\"mute\":" + (mute ? "true" : "false") + ",\"deaf\":" + (deaf ? "true" : "false")); }
    public void Volume(string id, int percent) { Post("SET_USER_VOICE_SETTINGS", "\"user_id\":" + Q(id) + ",\"volume\":" + percent, id, percent.ToString()); }
    void SendPosted()
    {
        while (ready)
        {
            string[] c;
            lock (outbox) { if (outbox.Count == 0) return; c = outbox.Dequeue(); }
            Send(c[0], c[1], null);
            DcUser u;
            if (c.Length == 4 && users.TryGetValue(c[2], out u)) u.Volume = int.Parse(c[3]); // następny obraz listy ma już nową głośność
        }
    }

    void Report()
    {
        if (stop.WaitOne(0)) return;
        List<DcUser> l = new List<DcUser>();
        foreach (DcUser u in users.Values) l.Add(new DcUser { Id = u.Id, Name = u.Name, Avatar = u.Avatar, Muted = u.Muted, Deaf = u.Deaf, Talking = u.Talking, Joined = u.Joined, Spoke = u.Spoke, Volume = u.Volume });
        push(new DcState { Status = status, Channel = channelName, People = l, Me = me, SelfMute = selfMute, SelfDeaf = selfDeaf, CanControl = canControl });
    }
    void Say(string s) { status = s; Report(); }

    void Run()
    {
        while (!stop.WaitOne(0) && !giveUp)
        {
            try { Session(); }
            catch (Exception e) { if (!stop.WaitOne(0)) Cfg.Log("Discord: " + e.Message); }
            finally { if (pipe != null) { pipe.Dispose(); pipe = null; } }
            users.Clear(); channel = channelName = ""; ready = canControl = false;
            lock (outbox) outbox.Clear();
            if (giveUp) break;
            Say("Czekam na aplikację Discorda");
            if (stop.WaitOne(5000)) break;
        }
    }

    void Session()
    {
        for (int i = 0; i < 10 && pipe == null; i++)
        {
            NamedPipeClientStream p = new NamedPipeClientStream(".", "discord-ipc-" + i, PipeDirection.InOut, PipeOptions.Asynchronous);
            try { p.Connect(200); pipe = p; }
            catch (Exception) { p.Dispose(); }
        }
        if (pipe == null) throw new IOException("Discord nie jest włączony");
        Write(0, "{\"v\":1,\"client_id\":" + Q(DcStore.Id) + "}");
        byte[] head = new byte[8];
        while (true)
        {
            if (!Read(head, 8)) return;
            int op = BitConverter.ToInt32(head, 0), len = BitConverter.ToInt32(head, 4);
            if (len < 0 || len > 4 * 1024 * 1024) throw new IOException("zła ramka");
            byte[] body = new byte[len];
            if (!Read(body, len)) return;
            string text = Encoding.UTF8.GetString(body);
            if (op == 3) { Write(4, text); continue; }
            Dictionary<string, object> m = MiniJson.Parse(text);
            if (m == null) continue;
            if (op == 2) // Discord zamyka połączenie, np. złe ID aplikacji
            {
                giveUp = true;
                Say("Discord odrzucił: " + Str(m, "message") + ". Sprawdź ID aplikacji.");
                return;
            }
            Handle(m);
            if (giveUp) return;
        }
    }

    bool Read(byte[] b, int n)
    {
        int got = 0;
        while (got < n)
        {
            IAsyncResult r = pipe.BeginRead(b, got, n - got, null, null);
            while (true)
            {
                int w = WaitHandle.WaitAny(new[] { stop, r.AsyncWaitHandle, posted });
                if (w == 0) return false;
                if (w == 1) break;
                SendPosted();
            }
            int read = pipe.EndRead(r);
            if (read <= 0) throw new IOException("Discord się rozłączył");
            got += read;
        }
        return true;
    }
    void Write(int op, string json)
    {
        byte[] body = Encoding.UTF8.GetBytes(json), all = new byte[8 + body.Length];
        BitConverter.GetBytes(op).CopyTo(all, 0);
        BitConverter.GetBytes(body.Length).CopyTo(all, 4);
        body.CopyTo(all, 8);
        pipe.Write(all, 0, all.Length);
        pipe.Flush();
    }
    void Send(string cmd, string args, string evt)
    {
        Write(1, "{\"cmd\":\"" + cmd + "\",\"nonce\":\"" + (++nonce) + "\",\"args\":{" + args + "}" + (evt == null ? "" : ",\"evt\":\"" + evt + "\"") + "}");
    }

    static string Q(string s)
    {
        StringBuilder b = new StringBuilder("\"");
        foreach (char c in s ?? "")
            if (c == '"' || c == '\\') b.Append('\\').Append(c);
            else if (c < ' ') b.Append(' ');
            else b.Append(c);
        return b.Append('"').ToString();
    }
    static object Get(Dictionary<string, object> d, string k) { object v; return d != null && d.TryGetValue(k, out v) ? v : null; }
    static Dictionary<string, object> Obj(Dictionary<string, object> d, string k) { return Get(d, k) as Dictionary<string, object>; }
    static string Str(Dictionary<string, object> d, string k) { return Get(d, k) as string ?? ""; }
    static bool Flag(Dictionary<string, object> d, string k) { object v = Get(d, k); return v is bool && (bool)v; }

    void Login()
    {
        if (DcStore.Access != "") { Send("AUTHENTICATE", "\"access_token\":" + Q(DcStore.Access), null); return; }
        if (!refreshed && DcStore.Refresh != "")
        {
            refreshed = true;
            if (Token("grant_type=refresh_token&refresh_token=" + Uri.EscapeDataString(DcStore.Refresh))) { Login(); return; }
        }
        if (!mayAsk) { giveUp = true; Say("Kliknij „Połącz”, żeby zalogować się ponownie"); return; }
        mayAsk = false;
        Say("Zaakceptuj okno, które pokazało się w Discordzie");
        Send("AUTHORIZE", "\"client_id\":" + Q(DcStore.Id) + ",\"scopes\":[\"rpc\",\"rpc.voice.read\",\"rpc.voice.write\",\"identify\"]", null);
    }

    bool Token(string grant)
    {
        string basic = grant + "&client_id=" + Uri.EscapeDataString(DcStore.Id) + "&client_secret=" + Uri.EscapeDataString(DcStore.Secret);
        string[] tries = grant.StartsWith("grant_type=authorization_code") ? new[] { basic + "&redirect_uri=" + Uri.EscapeDataString("http://localhost"), basic } : new[] { basic };
        string problem = "";
        foreach (string body in tries)
        {
            try
            {
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
                HttpWebRequest q = (HttpWebRequest)WebRequest.Create(TokenUrl);
                q.Method = "POST"; q.ContentType = "application/x-www-form-urlencoded"; q.Timeout = 15000; q.UserAgent = "FiveMWidget";
                byte[] data = Encoding.ASCII.GetBytes(body);
                using (Stream s = q.GetRequestStream()) s.Write(data, 0, data.Length);
                using (WebResponse a = q.GetResponse())
                using (StreamReader r = new StreamReader(a.GetResponseStream()))
                {
                    Dictionary<string, object> j = MiniJson.Parse(r.ReadToEnd());
                    DcStore.Access = Str(j, "access_token"); DcStore.Refresh = Str(j, "refresh_token");
                    DcStore.Save();
                    return DcStore.Access != "";
                }
            }
            catch (WebException e)
            {
                problem = e.Message;
                try { if (e.Response != null) using (StreamReader r = new StreamReader(e.Response.GetResponseStream())) problem = r.ReadToEnd(); }
                catch (Exception) { }
            }
        }
        Cfg.Log("Discord, logowanie: " + (problem.Length > 300 ? problem.Substring(0, 300) : problem));
        return false;
    }

    void Handle(Dictionary<string, object> m)
    {
        string cmd = Str(m, "cmd"), evt = Str(m, "evt");
        Dictionary<string, object> d = Obj(m, "data");
        if (cmd == "DISPATCH")
        {
            if (evt == "READY") Login();
            else if (evt == "VOICE_SETTINGS_UPDATE") Mine(d);
            else if (evt == "VOICE_CHANNEL_SELECT") Send("GET_SELECTED_VOICE_CHANNEL", "", null);
            else if (evt == "VOICE_STATE_CREATE" || evt == "VOICE_STATE_UPDATE") { if (Put(d, true)) Report(); }
            else if (evt == "VOICE_STATE_DELETE") { if (users.Remove(Str(Obj(d, "user"), "id"))) Report(); }
            else if (evt == "SPEAKING_START" || evt == "SPEAKING_STOP")
            {
                DcUser u;
                if (!users.TryGetValue(Str(d, "user_id"), out u)) return;
                u.Talking = evt == "SPEAKING_START";
                if (u.Talking) u.Spoke = Environment.TickCount;
                Report();
            }
            return;
        }
        if (cmd == "GET_VOICE_SETTINGS" || cmd == "SET_VOICE_SETTINGS")
        {
            if (evt != "ERROR") Mine(d);
            else Cfg.Log("Discord, ustawienia głosu: " + Str(d, "message"));
        }
        else if (cmd == "SET_USER_VOICE_SETTINGS") { if (evt == "ERROR") Cfg.Log("Discord, głośność: " + Str(d, "message")); }
        else if (cmd == "AUTHORIZE")
        {
            string code = Str(d, "code");
            if (evt == "ERROR" || code == "")
            {
                giveUp = true;
                Say("Discord odmówił: " + Str(d, "message") + ". Sprawdź, czy to Twoja aplikacja.");
            }
            else if (Token("grant_type=authorization_code&code=" + Uri.EscapeDataString(code))) Login();
            else { giveUp = true; Say("Zły tajny klucz albo brak adresu http://localhost w aplikacji"); }
        }
        else if (cmd == "AUTHENTICATE")
        {
            if (evt == "ERROR") { DcStore.Access = ""; Login(); return; } // przepustka wygasła
            refreshed = false;
            me = Str(Obj(d, "user"), "id");
            List<object> scopes = Get(d, "scopes") as List<object>;
            canControl = scopes != null && scopes.Contains("rpc.voice.write");
            ready = true;
            Send("SUBSCRIBE", "", "VOICE_SETTINGS_UPDATE");
            Send("GET_VOICE_SETTINGS", "", null);
            status = "Połączono jako " + Str(Obj(d, "user"), "username");
            Send("SUBSCRIBE", "", "VOICE_CHANNEL_SELECT");
            Send("GET_SELECTED_VOICE_CHANNEL", "", null);
            Report();
        }
        else if (cmd == "GET_SELECTED_VOICE_CHANNEL")
        {
            string id = Str(d, "id");
            if (id != channel)
            {
                if (channel != "") Listen("UNSUBSCRIBE", channel);
                users.Clear();
                channel = id;
                if (id != "") Listen("SUBSCRIBE", id);
            }
            channelName = id == "" ? "" : Clean(Str(d, "name"), "Rozmowa");
            List<object> states = Get(d, "voice_states") as List<object>;
            if (states != null) foreach (object o in states) Put(o as Dictionary<string, object>, false);
            Report();
        }
    }
    void Mine(Dictionary<string, object> d) // mój mikrofon i słuchawki
    {
        if (Get(d, "mute") is bool) selfMute = Flag(d, "mute");
        if (Get(d, "deaf") is bool) selfDeaf = Flag(d, "deaf");
        Report();
    }
    void Listen(string cmd, string id)
    {
        foreach (string e in new[] { "VOICE_STATE_CREATE", "VOICE_STATE_UPDATE", "VOICE_STATE_DELETE", "SPEAKING_START", "SPEAKING_STOP" })
            Send(cmd, "\"channel_id\":" + Q(id), e);
    }
    // emotek rysować nie umiemy (wychodzą kwadraciki), ozdobne litery zamieniamy na zwykłe
    public static string Clean(string s, string spare)
    {
        try { s = s.Normalize(NormalizationForm.FormKC); } catch (ArgumentException) { }
        StringBuilder b = new StringBuilder();
        foreach (char c in s)
            if (!char.IsSurrogate(c) && !(c >= '\u2300' && c <= '\u2BFF') && !(c >= '\uFE00' && c <= '\uFE0F') && c != '\u200D' && c != '\u20E3') b.Append(c);
        string r = b.ToString().Trim().Trim('\u30FB', '\u2022', '\u00B7', '|', '\u2503', '\u2502', '\uFF5C', '\u4E28', '-', '\u2013', ' ');
        return r == "" ? spare : r;
    }
    bool Put(Dictionary<string, object> d, bool joined)
    {
        Dictionary<string, object> who = Obj(d, "user"), v = Obj(d, "voice_state");
        string id = Str(who, "id");
        if (id == "") return false;
        DcUser u;
        if (!users.TryGetValue(id, out u)) users[id] = u = new DcUser { Id = id, Joined = joined ? Environment.TickCount | 1 : 0 };
        u.Name = Clean(Str(d, "nick") != "" ? Str(d, "nick") : Str(who, "global_name") != "" ? Str(who, "global_name") : Str(who, "username"), Str(who, "username"));
        u.Avatar = Str(who, "avatar");
        object vol = Get(d, "volume");
        if (vol != null)
            try { u.Volume = Math.Max(0, Math.Min(200, (int)Math.Round(Convert.ToDouble(vol, System.Globalization.CultureInfo.InvariantCulture)))); }
            catch (Exception) { }
        u.Muted = Flag(v, "mute") || Flag(v, "self_mute") || Flag(v, "suppress") || Flag(d, "mute");
        u.Deaf = Flag(v, "deaf") || Flag(v, "self_deaf");
        if (u.Muted) u.Talking = false;
        return true;
    }
}

// Ludzie na kanale po stronie okien: kolejność, animacje, awatary i rysowanie.
static class DcView
{
    const int InMs = 280, OutMs = 320;
    public static string Status = "", Channel = "", Me = "";
    public static bool SelfMute, SelfDeaf, CanControl;
    public static string Dragged = ""; // czyj suwak właśnie ciągnę: echo z Discorda go nie rusza
    public static int DraggedTo;
    public static readonly List<DcUser> People = new List<DcUser>(); // wychodzący zostają na chwilę z ustawionym Left
    static readonly Dictionary<string, Bitmap> faces = new Dictionary<string, Bitmap>();
    static readonly Dictionary<string, bool> wanted = new Dictionary<string, bool>();
    public static MethodInvoker AvatarArrived;
    static readonly Color[] Colors = { Color.FromArgb(127, 119, 221), Color.FromArgb(216, 90, 48), Color.FromArgb(212, 83, 126), Color.FromArgb(55, 138, 221), Color.FromArgb(99, 153, 34), Color.FromArgb(186, 117, 23), Color.FromArgb(15, 110, 86) };

    public static void Set(DcState st)
    {
        Status = st.Status; Channel = st.Channel; Me = st.Me;
        SelfMute = st.SelfMute; SelfDeaf = st.SelfDeaf; CanControl = st.CanControl;
        List<DcUser> now = st.People;
        foreach (DcUser u in now) if (u.Id == Dragged) u.Volume = DraggedTo;
        int t = Environment.TickCount | 1;
        foreach (DcUser old in People)
            if (old.Left == 0 && !now.Exists(delegate(DcUser u) { return u.Id == old.Id; })) old.Left = t;
        foreach (DcUser u in now)
        {
            int i = People.FindIndex(delegate(DcUser o) { return o.Id == u.Id; });
            if (i < 0) People.Add(u);
            else { if (u.Joined == 0) u.Joined = People[i].Joined; People[i] = u; }
            Want(u);
        }
        if (!Motion.On) People.RemoveAll(delegate(DcUser u) { return u.Left != 0; });
    }
    public static void Clear() { People.Clear(); Status = Channel = Me = Dragged = ""; CanControl = false; }

    public static int Count { get { int n = 0; foreach (DcUser u in People) if (u.Left == 0) n++; return n; } }

    // czy trzeba jeszcze rysować kolejne klatki
    public static bool Sliding() // trwa wchodzenie albo wychodzenie awatara
    {
        return People.Exists(delegate(DcUser u) { return u.Left != 0 || u.Joined != 0 && Environment.TickCount - u.Joined < InMs; });
    }
    public static bool Moving()
    {
        People.RemoveAll(delegate(DcUser u) { return u.Left != 0 && Environment.TickCount - u.Left >= OutMs; });
        foreach (DcUser u in People)
            if (u.Left != 0 || (u.Talking && Motion.On) || (u.Joined != 0 && Environment.TickCount - u.Joined < InMs)) return true;
        return false;
    }

    static float Shown(DcUser u) // 0..1: jak bardzo awatar jest już na miejscu
    {
        if (!Motion.On) return u.Left != 0 ? 0 : 1;
        if (u.Left != 0) return 1 - Motion.Ease(Motion.Part(u.Left, OutMs));
        return u.Joined == 0 ? 1 : Motion.Ease(Motion.Part(u.Joined, InMs));
    }

    // kto jest na pasku: pierwsi z listy, ale mówiący schowany pod „+N” wskakuje na miejsce milczącego
    static List<DcUser> OnBar()
    {
        List<DcUser> vis = new List<DcUser>(), rest = new List<DcUser>();
        int n = 0;
        foreach (DcUser u in People)
            if (u.Left != 0) vis.Add(u);
            else if (n < DcStore.Max) { vis.Add(u); n++; }
            else rest.Add(u);
        foreach (DcUser u in rest)
        {
            if (!u.Talking && !(u.Spoke != 0 && Environment.TickCount - u.Spoke < 1500)) continue;
            for (int i = vis.Count - 1; i >= 0; i--)
                if (vis[i].Left == 0 && !vis[i].Talking) { vis[i] = u; break; }
        }
        return vis;
    }

    static float Size(float k) { return 24f * Cfg.Zoom / 100 * k; }

    public static int Width(float k)
    {
        if (People.Count == 0) return 0;
        float d = Size(k), w = 0;
        foreach (DcUser u in OnBar()) w += (d + 5 * k) * Shown(u);
        int hidden = Count - DcStore.Max;
        if (hidden > 0) w += 24 * k;
        return (int)Math.Ceiling(w + 10 * k);
    }

    // pasek zadań z boku: awatary jeden pod drugim
    static float TallSize(int w, float k) { return Math.Min(Size(k), w - 10 * k); }
    public static int Height(int w, float k)
    {
        if (People.Count == 0) return 0;
        float d = TallSize(w, k), h = 0;
        foreach (DcUser u in OnBar()) h += (d + 5 * k) * Shown(u);
        if (Count - DcStore.Max > 0) h += 18 * k;
        return (int)Math.Ceiling(h + 8 * k);
    }
    public static void DrawColumn(Graphics g, int w, float k, Color ink)
    {
        if (People.Count == 0) return;
        float d = TallSize(w, k), y = 5 * k, cx = w / 2f;
        foreach (DcUser u in OnBar())
        {
            float s = Shown(u);
            if (s > .02f) Avatar(g, u, cx, y + d * s / 2, d * s, k);
            y += (d + 5 * k) * s;
        }
        int hidden = Count - DcStore.Max;
        if (hidden > 0)
            using (Font f = new Font("Segoe UI Semibold", 12 * k, FontStyle.Regular, GraphicsUnit.Pixel))
            using (StringFormat mid = new StringFormat { Alignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            using (Brush b = new SolidBrush(Color.FromArgb(175, ink))) g.DrawString("+" + hidden, f, b, new RectangleF(0, y - k, w, 18 * k), mid);
    }

    public static void DrawBar(Graphics g, int h, float k, Color ink)
    {
        if (People.Count == 0) return;
        float d = Size(k), x = 6 * k, cy = h / 2f;
        foreach (DcUser u in OnBar())
        {
            float s = Shown(u);
            if (s > .02f) Avatar(g, u, x + d * s / 2, cy + (1 - s) * 10 * k, d * s, k);
            x += (d + 5 * k) * s;
        }
        int hidden = Count - DcStore.Max;
        if (hidden > 0)
            using (Font f = new Font("Segoe UI Semibold", 12 * k, FontStyle.Regular, GraphicsUnit.Pixel))
            using (Brush b = new SolidBrush(Color.FromArgb(175, ink))) g.DrawString("+" + hidden, f, b, x - 2 * k, cy - 8 * k);
    }

    static void Avatar(Graphics g, DcUser u, float cx, float cy, float d, float k, bool badge = true)
    {
        RectangleF r = new RectangleF(cx - d / 2, cy - d / 2, d, d);
        Bitmap pic;
        if (faces.TryGetValue(u.Id + "/" + u.Avatar, out pic))
        {
            using (TextureBrush b = new TextureBrush(pic))
            {
                b.TranslateTransform(r.X, r.Y);
                b.ScaleTransform(r.Width / pic.Width, r.Height / pic.Height);
                g.FillEllipse(b, r);
            }
        }
        else
        {
            using (Brush b = new SolidBrush(Colors[(u.Id.GetHashCode() & 0x7fffffff) % Colors.Length])) g.FillEllipse(b, r);
            string two = u.Name.Length > 2 ? u.Name.Substring(0, 2) : u.Name;
            if (d > 8)
                using (Font f = new Font("Segoe UI Semibold", d * .4f, FontStyle.Regular, GraphicsUnit.Pixel))
                using (StringFormat mid = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
                using (Brush b = new SolidBrush(Color.White)) g.DrawString(two, f, b, r, mid);
        }
        if (u.Talking)
        {
            float beat = Motion.On ? (float)(Math.Sin(Environment.TickCount / 160.0) + 1) / 2 : 0;
            using (Pen glow = new Pen(Color.FromArgb((int)(40 + 70 * beat), Look.Accent), (2.5f + 2 * beat) * k)) g.DrawEllipse(glow, RectangleF.Inflate(r, 1.5f * k, 1.5f * k));
            using (Pen p = new Pen(Look.Accent, 2 * k)) g.DrawEllipse(p, RectangleF.Inflate(r, k, k));
        }
        else if (badge && (u.Muted || u.Deaf)) // plakietka w rogu: słuchawki (także gdy wyłączone jedno i drugie) albo sam mikrofon
        {
            float size = d * .48f, bx = r.Right - size * .28f, by = r.Bottom - size * .28f;
            using (Brush b = new SolidBrush(Color.FromArgb(28, 30, 36))) g.FillEllipse(b, bx - size / 2, by - size / 2, size, size);
            StateIcon(g, u.Deaf, bx, by, size / 17f, Color.FromArgb(28, 30, 36));
        }
    }

    // przekreślone słuchawki albo mikrofon, rysowane w polu ok. 14 x 14 wokół (x, y)
    static void StateIcon(Graphics g, bool deaf, float x, float y, float scale, Color back)
    {
        GraphicsState st = g.Save();
        g.TranslateTransform(x, y);
        g.ScaleTransform(scale, scale);
        using (Pen p = new Pen(Color.FromArgb(225, 228, 235), 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        using (Brush b = new SolidBrush(Color.FromArgb(225, 228, 235)))
        {
            if (deaf)
            {
                g.DrawArc(p, -5.5f, -6, 11, 12, 180, 180);
                using (GraphicsPath q = Painter.Round(new RectangleF(-6.6f, -.8f, 4, 6.8f), 1.5f)) g.FillPath(b, q);
                using (GraphicsPath q = Painter.Round(new RectangleF(2.6f, -.8f, 4, 6.8f), 1.5f)) g.FillPath(b, q);
            }
            else
            {
                using (GraphicsPath q = Painter.Round(new RectangleF(-2.8f, -7, 5.6f, 9.5f), 2.7f)) g.FillPath(b, q);
                g.DrawArc(p, -5, -4, 10, 9, 0, 180);
                g.DrawLine(p, 0, 5, 0, 7);
            }
        }
        using (Pen gap = new Pen(back, 3.4f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(gap, -6.5f, -6.5f, 6.5f, 6.5f);
        using (Pen red = new Pen(Look.Danger, 1.7f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(red, -6.5f, -6.5f, 6.5f, 6.5f);
        g.Restore(st);
    }

    // ---- lista po najechaniu: przyciski w nagłówku, przy każdym suwak głośności ----
    const float MenuW = 312, Shadow = 14, RowH = 38, Head = 48, TrackX = 142, TrackW = 112;

    // hits: "mic", "head" albo "v<id>" (cały obszar suwaka)
    public static Bitmap DrawMenu(float k, bool light, string hot, List<KeyValuePair<RectangleF, string>> hits)
    {
        Look look = new Look(light);
        List<DcUser> l = People.FindAll(delegate(DcUser u) { return u.Left == 0; });
        int rows = Math.Min(l.Count, 14);
        float body = Head + rows * RowH + (l.Count > rows ? 24 : 0) + (CanControl ? 8 : 34); // Shadow jak w karcie, bo Painter.CardOffset liczy z niego
        Bitmap bmp = new Bitmap((int)Math.Ceiling((MenuW + 2 * Shadow) * k), (int)Math.Ceiling((body + 2 * Shadow) * k), PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            RectangleF box = new RectangleF(Shadow * k, Shadow * k, MenuW * k, body * k);
            for (int i = 6; i >= 1; i--)
                using (GraphicsPath p = Painter.Round(RectangleF.Inflate(new RectangleF(box.X, box.Y + 3 * k, box.Width, box.Height), i * 1.7f * k, i * 1.7f * k), (12 + i * 1.7f) * k))
                using (Brush b = new SolidBrush(Color.FromArgb(light ? 7 : 15, 0, 0, 0))) g.FillPath(b, p);
            using (GraphicsPath p = Painter.Round(box, 12 * k))
            using (Brush b = new SolidBrush(look.Back))
            using (Pen pn = new Pen(look.Line, Math.Max(1, k))) { g.FillPath(b, p); g.DrawPath(pn, p); }

            using (Font head = new Font("Segoe UI", 12 * k, FontStyle.Regular, GraphicsUnit.Pixel))
            using (Font name = new Font("Segoe UI Semibold", 13 * k, FontStyle.Regular, GraphicsUnit.Pixel))
            using (Font title = new Font("Segoe UI Semibold", 14 * k, FontStyle.Regular, GraphicsUnit.Pixel))
            using (StringFormat one = new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap, Trimming = StringTrimming.EllipsisCharacter })
            using (StringFormat end = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap })
            using (Brush dim = new SolidBrush(look.Dim))
            using (Brush ink = new SolidBrush(look.Ink))
            using (Brush green = new SolidBrush(look.Light ? Color.FromArgb(0, 120, 100) : Look.Accent))
            using (Pen split = new Pen(look.Line, Math.Max(1, k)))
            {
                float textW = (CanControl ? MenuW - 100 : MenuW - 28) * k;
                g.DrawString(Channel, title, ink, new RectangleF(box.X + 14 * k, box.Y + 5 * k, textW, 22 * k), one);
                g.DrawString(l.Count == 1 ? "1 osoba" : l.Count + (l.Count % 10 >= 2 && l.Count % 10 <= 4 && (l.Count % 100 < 12 || l.Count % 100 > 14) ? " osoby" : " osób"),
                    head, dim, new RectangleF(box.X + 14 * k, box.Y + 24 * k, textW, 18 * k), one);
                if (CanControl)
                    for (int i = 0; i < 2; i++)
                    {
                        bool ears = i == 1, off = ears ? SelfDeaf : SelfMute || SelfDeaf;
                        string id = ears ? "head" : "mic";
                        RectangleF r = new RectangleF(box.Right - (ears ? 44 : 82) * k, box.Y + 8 * k, 32 * k, 32 * k);
                        using (GraphicsPath p = Painter.Round(r, 9 * k))
                        using (Brush b = new SolidBrush(off ? Color.FromArgb(hot == id ? 90 : 55, Look.Danger) : hot == id ? look.Hover : light ? Color.FromArgb(232, 234, 238) : look.Field))
                            g.FillPath(b, p);
                        Symbol(g, ears, off, r.X + r.Width / 2, r.Y + r.Height / 2, 1.2f * k, off ? Look.Danger : look.Ink);
                        if (hits != null) hits.Add(new KeyValuePair<RectangleF, string>(r, id));
                    }
                g.DrawLine(split, box.X + 10 * k, box.Y + (Head - 3) * k, box.Right - 10 * k, box.Y + (Head - 3) * k);

                float y = box.Y + Head * k;
                for (int i = 0; i < rows; i++, y += RowH * k)
                {
                    DcUser u = l[i];
                    float mid = y + RowH * k / 2;
                    Avatar(g, u, box.X + 26 * k, mid, 26 * k, k);
                    bool mine = u.Id == Me, slider = CanControl && !mine;
                    g.DrawString(u.Name, name, u.Talking ? green : u.Muted || u.Deaf ? dim : ink,
                        new RectangleF(box.X + 46 * k, y, (slider ? TrackX - 56 : MenuW - 100) * k, RowH * k), one);
                    if (mine && CanControl) g.DrawString("to Ty", head, dim, new RectangleF(box.Right - 90 * k, y, 78 * k, RowH * k), end);
                    if (!slider) continue;
                    float x = box.X + TrackX * k, w = TrackW * k, at = x + w * u.Volume / 200f;
                    bool active = hot == "v" + u.Id || Dragged == u.Id;
                    Line(g, look.Light ? Color.FromArgb(214, 217, 223) : Color.FromArgb(62, 66, 76), x, mid, x + w, 4 * k);
                    if (u.Volume > 0) Line(g, Look.Accent, x, mid, at, 4 * k);
                    using (Brush tick = new SolidBrush(Color.FromArgb(110, look.Ink))) g.FillRectangle(tick, x + w / 2 - .5f * k, mid + 5 * k, Math.Max(1, k), 3 * k); // 100%
                    float rad = (active ? 7 : 6) * k;
                    using (Brush b = new SolidBrush(Color.White)) g.FillEllipse(b, at - rad, mid - rad, 2 * rad, 2 * rad);
                    using (Pen p = new Pen(Look.Accent, 2 * k)) g.DrawEllipse(p, at - rad, mid - rad, 2 * rad, 2 * rad);
                    g.DrawString(u.Volume + "%", head, active ? ink : dim, new RectangleF(box.Right - 52 * k, y, 44 * k, RowH * k), end);
                    if (hits != null) hits.Add(new KeyValuePair<RectangleF, string>(new RectangleF(x - 9 * k, y, w + 18 * k, RowH * k), "v" + u.Id));
                }
                if (l.Count > rows) { g.DrawString("i jeszcze " + (l.Count - rows), head, dim, box.X + 14 * k, y + 4 * k); y += 24 * k; }
                if (!CanControl) g.DrawString("Sterowanie: zakładka Discord, „Połącz”", head, dim, new RectangleF(box.X + 14 * k, y + 2 * k, box.Width - 28 * k, 24 * k), one);
            }
        }
        return bmp;
    }

    // ustawienie suwaka z miejsca kliknięcia
    public static int VolumeAt(float mouseX, float k)
    {
        int v = (int)Math.Round((mouseX - (Shadow + TrackX) * k) / (TrackW * k) * 200);
        if (Math.Abs(v - 100) <= 5) return 100; // łatwo wrócić na zwykłą głośność
        return Math.Max(0, Math.Min(200, v));
    }

    static void Line(Graphics g, Color c, float x1, float y, float x2, float width)
    {
        using (Pen p = new Pen(c, width) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawLine(p, x1, y, x2, y);
    }

    // mikrofon albo słuchawki, przekreślone gdy wyłączone
    static void Symbol(Graphics g, bool ears, bool off, float x, float y, float scale, Color c)
    {
        GraphicsState st = g.Save();
        g.TranslateTransform(x, y);
        g.ScaleTransform(scale, scale);
        using (Pen p = new Pen(c, 1.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        using (Brush b = new SolidBrush(c))
        {
            if (ears)
            {
                g.DrawArc(p, -6, -6.5f, 12, 13, 180, 180);
                using (GraphicsPath q = Painter.Round(new RectangleF(-6.8f, -.5f, 3.8f, 6.8f), 1.6f)) g.FillPath(b, q);
                using (GraphicsPath q = Painter.Round(new RectangleF(3, -.5f, 3.8f, 6.8f), 1.6f)) g.FillPath(b, q);
            }
            else
            {
                using (GraphicsPath q = Painter.Round(new RectangleF(-2.6f, -7, 5.2f, 9.5f), 2.5f)) g.FillPath(b, q);
                g.DrawArc(p, -5, -4, 10, 9, 0, 180);
                g.DrawLine(p, 0, 5, 0, 7);
                g.DrawLine(p, -2.5f, 7, 2.5f, 7);
            }
            if (off) g.DrawLine(p, -7, -7, 7, 7);
        }
        g.Restore(st);
    }

    static void Want(DcUser u)
    {
        string key = u.Id + "/" + u.Avatar;
        if (u.Avatar == "" || wanted.ContainsKey(key) || !Regex.IsMatch(key, "^[0-9]+/[0-9a-z_]+$")) return;
        wanted[key] = true;
        MethodInvoker done = AvatarArrived;
        ThreadPool.QueueUserWorkItem(delegate
        {
            try
            {
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
                HttpWebRequest q = (HttpWebRequest)WebRequest.Create(DcLink.CdnUrl + key + ".png?size=64");
                q.Timeout = 10000; q.UserAgent = "FiveMWidget";
                using (WebResponse a = q.GetResponse())
                using (Stream s = a.GetResponseStream())
                {
                    MemoryStream m = new MemoryStream();
                    byte[] buf = new byte[8192];
                    for (int n; m.Length < 1024 * 1024 && (n = s.Read(buf, 0, buf.Length)) > 0; ) m.Write(buf, 0, n);
                    m.Position = 0;
                    using (Bitmap raw = new Bitmap(m))
                    {
                        Bitmap small = new Bitmap(raw, 64, 64);
                        App.Current.Post(delegate { faces[key] = small; if (done != null) done(); });
                    }
                }
            }
            catch (Exception e) { Cfg.Log("Discord, awatar: " + e.Message); }
        });
    }
}

// Proste okno z jednym polem tekstowym (narzędzia autora).
class PromptWindow : Form
{
    readonly Look look = new Look(false); readonly float k; readonly string title, text; readonly Field box;
    public static string Ask(string title, string text, string hint)
    {
        using (PromptWindow w = new PromptWindow(title, text, hint)) return w.ShowDialog() == DialogResult.OK ? w.box.Box.Text.Trim() : null;
    }
    PromptWindow(string head, string body, string hint)
    {
        title = head; text = body;
        k = Native.Scale(Native.FindWindow("Shell_TrayWnd", null));
        AppIcon.Set(this);
        Text = "FiveM Widget";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        TopMost = true; DoubleBuffered = true;
        BackColor = look.Back;
        ClientSize = new Size(S(420), S(188));
        box = new Field(look, k, "", 200);
        box.Box.Text = hint; box.Box.ForeColor = look.Dim;
        bool touched = false;
        box.Box.GotFocus += delegate { if (!touched) { touched = true; box.Box.Text = ""; box.Box.ForeColor = look.Ink; } };
        box.SetBounds(S(20), S(104), S(380), S(40));
        Controls.Add(box);
        FlatButton ok = new FlatButton(look, k, "Dalej", true) { DialogResult = DialogResult.OK }, no = new FlatButton(look, k, "Anuluj", false) { DialogResult = DialogResult.Cancel };
        ok.SetBounds(S(420 - 20 - 110), ClientSize.Height - S(50), S(110), S(36));
        no.SetBounds(S(420 - 20 - 110 - 98), ClientSize.Height - S(50), S(88), S(36));
        Controls.Add(ok); Controls.Add(no);
        AcceptButton = ok; CancelButton = no;
    }
    int S(float v) { return (int)Math.Round(v * k); }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Native.RoundCorners(Handle, look.Line); }
    protected override void OnShown(EventArgs e) { base.OnShown(e); Activate(); box.Box.Focus(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        Painter.PutLogo(g, S(41), S(34), S(40), false);
        using (Pen p = new Pen(look.Line)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        using (Font f = new Font("Segoe UI Semibold", 16 * k, FontStyle.Regular, GraphicsUnit.Pixel))
        using (Brush b = new SolidBrush(look.Ink)) g.DrawString(title, f, b, 74 * k, 23 * k, StringFormat.GenericTypographic);
        using (Font f = new Font("Segoe UI", 13 * k, FontStyle.Regular, GraphicsUnit.Pixel))
        using (Brush b = new SolidBrush(look.Ink)) g.DrawString(text, f, b, new RectangleF(S(18), S(66), S(384), S(40)));
    }
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == 0x84 && m.Result.ToInt64() == 1) m.Result = new IntPtr(2);
    }
}

// Pytanie o hasło do klucza autora; przy ustawianiu dwa pola.
class PasswordWindow : Form
{
    const int Shortest = 10;
    readonly Look look = new Look(false); readonly float k; readonly string title;
    string text; readonly bool set; readonly Field one, two; readonly int top;
    bool bad;

    public static string Ask(string title, string text, bool set)
    {
        using (PasswordWindow w = new PasswordWindow(title, text, set)) return w.ShowDialog() == DialogResult.OK ? w.one.Box.Text : null;
    }
    PasswordWindow(string head, string body, bool twice)
    {
        title = head; text = body; set = twice;
        k = Native.Scale(Native.FindWindow("Shell_TrayWnd", null));
        AppIcon.Set(this);
        Text = "FiveM Widget";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        TopMost = true; DoubleBuffered = true;
        BackColor = look.Back;
        top = S(set ? 176 : 124);
        ClientSize = new Size(S(420), top + S(set ? 168 : 104));
        one = Add(top); two = set ? Add(top + S(64)) : null;
        FlatButton ok = new FlatButton(look, k, set ? "Ustaw hasło" : "Podpisz", true), no = new FlatButton(look, k, "Anuluj", false) { DialogResult = DialogResult.Cancel };
        ok.SetBounds(S(420 - 20 - 120), ClientSize.Height - S(54), S(120), S(36));
        no.SetBounds(S(420 - 20 - 120 - 110), ClientSize.Height - S(54), S(98), S(36));
        ok.Click += delegate
        {
            string p = one.Box.Text;
            text = set && p.Length < Shortest ? "Hasło musi mieć co najmniej " + Shortest + " znaków." : set && p != two.Box.Text ? "Hasła nie są takie same." : null;
            if (text == null) { Cursor = Cursors.WaitCursor; DialogResult = DialogResult.OK; return; }
            bad = true;
            Invalidate();
        };
        Controls.Add(ok); Controls.Add(no);
        AcceptButton = ok; CancelButton = no;
    }
    Field Add(int y)
    {
        Field f = new Field(look, k, "", 200);
        f.Box.UseSystemPasswordChar = true;
        f.SetBounds(S(20), y, S(380), S(38));
        Controls.Add(f);
        return f;
    }
    int S(float v) { return (int)Math.Round(v * k); }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Native.RoundCorners(Handle, look.Line); }
    protected override void OnShown(EventArgs e) { base.OnShown(e); Activate(); one.Box.Focus(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        Painter.PutLogo(g, S(41), S(34), S(40), false);
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        using (Pen p = new Pen(look.Line)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        using (Font f = new Font("Segoe UI Semibold", 16 * k, FontStyle.Regular, GraphicsUnit.Pixel))
        using (Brush b = new SolidBrush(look.Ink)) g.DrawString(title, f, b, 74 * k, 23 * k, StringFormat.GenericTypographic);
        using (Font f = new Font("Segoe UI", 13 * k, FontStyle.Regular, GraphicsUnit.Pixel))
        using (Brush b = new SolidBrush(bad ? Color.FromArgb(255, 138, 138) : look.Ink))
        {
            g.DrawString(text, f, b, new RectangleF(S(18), S(68), S(384), top - S(70)));
            if (set) using (Brush d = new SolidBrush(look.Dim)) g.DrawString("Powtórz hasło", f, d, S(18), top + S(42));
        }
    }
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == 0x84 && m.Result.ToInt64() == 1) m.Result = new IntPtr(2);
    }
}

// Okno aktywacji premium: pokazuje numer tego komputera (do wysłania autorowi) i pole na kod.
class PremiumWindow : Form
{
    readonly Look look = new Look(false); readonly float k;
    readonly Field code;
    string note = "Wyślij ten numer autorowi, a otrzymany kod wklej poniżej."; bool bad;

    public static bool Show(Look ignore)
    {
        using (PremiumWindow w = new PremiumWindow()) return w.ShowDialog() == DialogResult.OK;
    }
    PremiumWindow()
    {
        k = Native.Scale(Native.FindWindow("Shell_TrayWnd", null));
        AppIcon.Set(this);
        Text = "FiveM Widget";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        DoubleBuffered = true;
        BackColor = look.Back;
        ClientSize = new Size(S(440), S(286));
        code = new Field(look, k, "", 1000);
        code.SetBounds(S(20), S(196), S(400), S(40));
        Controls.Add(code);
        FlatButton copy = new FlatButton(look, k, "Kopiuj numer", false);
        copy.SetBounds(S(20), S(150), S(150), S(34));
        copy.Click += delegate { try { Clipboard.SetText(Premium.MachineId); } catch (Exception e) { Cfg.Log(e); } };
        FlatButton ok = new FlatButton(look, k, "Aktywuj", true), no = new FlatButton(look, k, "Zamknij", false) { DialogResult = DialogResult.Cancel };
        ok.SetBounds(S(440 - 20 - 120), ClientSize.Height - S(50), S(120), S(36));
        no.SetBounds(S(440 - 20 - 120 - 108), ClientSize.Height - S(50), S(96), S(36));
        ok.Click += delegate
        {
            if (App.Current != null && App.Current.ActivatePremium(code.Box.Text)) { DialogResult = DialogResult.OK; return; }
            note = "Ten kod jest nieważny albo wystawiony na inny komputer."; bad = true; Invalidate();
        };
        Controls.Add(copy); Controls.Add(ok); Controls.Add(no);
        AcceptButton = ok; CancelButton = no;
    }
    int S(float v) { return (int)Math.Round(v * k); }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Native.RoundCorners(Handle, look.Line); }
    protected override void OnShown(EventArgs e) { base.OnShown(e); Activate(); code.Box.Focus(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        Painter.PutLogo(g, S(41), S(34), S(40), false);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        using (Pen p = new Pen(look.Line)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        using (Font f = new Font("Segoe UI Semibold", 16 * k, FontStyle.Regular, GraphicsUnit.Pixel))
        using (Brush b = new SolidBrush(look.Ink)) g.DrawString("Premium", f, b, 74 * k, 23 * k, StringFormat.GenericTypographic);
        using (Font f = new Font("Segoe UI", 13 * k, FontStyle.Regular, GraphicsUnit.Pixel))
        using (Brush b = new SolidBrush(bad ? Color.FromArgb(255, 138, 138) : look.Ink))
            g.DrawString(note, f, b, new RectangleF(S(18), S(68), S(404), S(44)));
        using (Font f = new Font("Segoe UI", 12 * k, FontStyle.Regular, GraphicsUnit.Pixel))
        using (Brush d = new SolidBrush(look.Dim)) g.DrawString("Numer tego komputera", f, d, S(176), S(120));
        using (Font f = new Font("Segoe UI Semibold", 17 * k, FontStyle.Regular, GraphicsUnit.Pixel))
        using (Brush b = new SolidBrush(look.Ink)) g.DrawString(Premium.MachineId, f, b, S(176) - S(2), S(138));
    }
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == 0x84 && m.Result.ToInt64() == 1) m.Result = new IntPtr(2);
    }
}

// Powiadomienie w prawym dolnym rogu po aktualizacji: co się zmieniło. Znika samo albo po kliknięciu X.
class Toast : Form
{
    readonly Look look; readonly float k; readonly string title; readonly string[] items; readonly int[] tops;
    readonly System.Windows.Forms.Timer tick = new System.Windows.Forms.Timer { Interval = 250 };
    readonly System.Windows.Forms.Timer motion = new System.Windows.Forms.Timer { Interval = Motion.Frame };
    readonly bool lively = Motion.On;
    int left = Cfg.ToastSeconds * 1000, moveAt, home;
    bool hot, leaving;

    public Toast(Look l, float scale, string head, string[] list)
    {
        look = l; k = scale; title = head; items = list; tops = new int[list.Length];
        Text = "FiveM Widget";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false; DoubleBuffered = true;
        BackColor = l.Back;
        int y = S(66);
        using (Bitmap b = new Bitmap(1, 1))
        using (Graphics g = Graphics.FromImage(b))
        using (Font f = BodyFont())
            for (int i = 0; i < items.Length; i++) { tops[i] = y; y += (int)Math.Ceiling(g.MeasureString(items[i], f, S(300)).Height) + S(5); }
        Rectangle a = Screen.PrimaryScreen.WorkingArea;
        Bounds = new Rectangle(a.Right - S(352), a.Bottom - y - S(23), S(340), y + S(11));
        tick.Tick += delegate
        {
            if (!Bounds.Contains(Cursor.Position)) left -= tick.Interval; // pod myszą czas stoi, żeby zdążyć przeczytać
            if (Native.FullScreenApp()) Close();
            else if (left <= 0) GoAway();
        };
        tick.Start();
        home = Left;
        if (!lively) return;
        // wsuwa się tylko kawałek, żeby nie wchodzić na drugi monitor
        Opacity = 0; Left = home + S(36);
        motion.Tick += delegate { Slide(); };
    }
    protected override void OnShown(EventArgs e) { base.OnShown(e); if (lively) { moveAt = Environment.TickCount; motion.Start(); } }
    void Slide()
    {
        float t = Motion.Part(moveAt, Motion.ToastMs), e = Motion.Ease(t);
        if (leaving) e = 1 - t * t;
        Left = home + (int)Math.Round(S(36) * (1 - e));
        Opacity = e;
        if (t < 1) return;
        motion.Stop();
        if (leaving) Close();
    }
    void GoAway()
    {
        if (!lively) { Close(); return; }
        if (leaving) return;
        leaving = true; moveAt = Environment.TickCount;
        motion.Start();
    }
    int S(float v) { return (int)Math.Round(v * k); }
    Font BodyFont() { return new Font("Segoe UI", 13 * k, FontStyle.Regular, GraphicsUnit.Pixel); }
    Rectangle Cross { get { return new Rectangle(Width - S(38), S(10), S(28), S(28)); } }

    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.ExStyle |= 0x8 | 0x80 | 0x08000000; return c; } } // TOPMOST | TOOLWINDOW | NOACTIVATE
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Native.RoundCorners(Handle, look.Line); }
    protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); Hot(Cross.Contains(e.Location)); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); Hot(false); }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); if (Cross.Contains(e.Location)) GoAway(); }
    void Hot(bool on) { if (on == hot) return; hot = on; Cursor = on ? Cursors.Hand : Cursors.Default; Invalidate(); }
    protected override void Dispose(bool d) { if (d) { tick.Dispose(); motion.Dispose(); } base.Dispose(d); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Painter.PutLogo(g, S(36), S(33), S(36), false);
        Rectangle c = Cross;
        if (hot)
            using (GraphicsPath p = Painter.Round(c, 6 * k))
            using (Brush b = new SolidBrush(look.Hover)) g.FillPath(b, p);
        using (Pen p = new Pen(hot ? look.Ink : look.Dim, 1.5f * k))
        {
            float x = c.X + c.Width / 2f, y = c.Y + c.Height / 2f, d = 4.5f * k;
            g.DrawLine(p, x - d, y - d, x + d, y + d);
            g.DrawLine(p, x + d, y - d, x - d, y + d);
        }
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        using (Font f = new Font("Segoe UI Semibold", 15 * k, FontStyle.Regular, GraphicsUnit.Pixel))
        using (Brush b = new SolidBrush(look.Ink)) g.DrawString(title, f, b, 66 * k, 23 * k, StringFormat.GenericTypographic);
        using (Font f = BodyFont())
        using (Brush b = new SolidBrush(look.Ink))
        using (Brush dot = new SolidBrush(Look.Accent))
            for (int i = 0; i < items.Length; i++)
            {
                g.FillEllipse(dot, 18 * k, tops[i] + 7 * k, 5 * k, 5 * k);
                g.DrawString(items[i], f, b, new RectangleF(S(28), tops[i], S(300), Height));
            }
    }
}

class CardRow { public Battery Bat; public string Note = ""; }

// Historia baterii do wykresu: punkt przy każdej zmianie, a bez zmian co pół godziny. Trzymamy 14 dni.
class HistPoint { public DateTime T; public int P; public bool C; }
class BatHistory
{
    readonly Dictionary<string, List<HistPoint>> all = new Dictionary<string, List<HistPoint>>();
    static readonly DateTime Zero = new DateTime(2020, 1, 1);

    public List<HistPoint> Of(string name) { List<HistPoint> l; return all.TryGetValue(name, out l) ? l : new List<HistPoint>(); }

    public bool Note(Battery b, DateTime now)
    {
        if (b.Percent < 0 || (!b.Cable && (now - b.Seen).TotalMinutes > 2)) return false; // stary odczyt uśpionego urządzenia to nie pomiar
        List<HistPoint> l;
        if (!all.TryGetValue(b.Name, out l)) all[b.Name] = l = new List<HistPoint>();
        HistPoint last = l.Count > 0 ? l[l.Count - 1] : null;
        if (last != null && last.P == b.Percent && last.C == b.Charging && (now - last.T).TotalMinutes < 30) return false;
        l.Add(new HistPoint { T = now, P = b.Percent, C = b.Charging });
        l.RemoveAll(delegate(HistPoint p) { return (now - p.T).TotalDays > 14; });
        return true;
    }

    public string[] Save()
    {
        List<string> r = new List<string>();
        foreach (KeyValuePair<string, List<HistPoint>> d in all)
        {
            StringBuilder s = new StringBuilder(d.Key.Replace("|", " ") + "|");
            foreach (HistPoint p in d.Value) s.Append((long)(p.T - Zero).TotalMinutes).Append(p.C ? "+" : ":").Append(p.P).Append(' ');
            r.Add(s.ToString());
        }
        return r.ToArray();
    }
    public static BatHistory Load(string[] lines, DateTime now)
    {
        BatHistory h = new BatHistory();
        foreach (string line in lines)
        {
            int bar = line.IndexOf('|');
            if (bar < 1) continue;
            List<HistPoint> l = new List<HistPoint>();
            foreach (Match m in Regex.Matches(line.Substring(bar), @"(\d{1,9})([:+])(\d{1,3})"))
            {
                DateTime t = Zero.AddMinutes(int.Parse(m.Groups[1].Value));
                int p = int.Parse(m.Groups[3].Value);
                if (p <= 100 && t <= now && (now - t).TotalDays <= 14) l.Add(new HistPoint { T = t, P = p, C = m.Groups[2].Value == "+" });
            }
            h.all[line.Substring(0, bar)] = l;
        }
        return h;
    }

    public static int Used(List<HistPoint> l, DateTime from) // suma spadków, bez doładowań
    {
        int n = 0;
        for (int i = 1; i < l.Count; i++) if (l[i].T >= from && l[i].P < l[i - 1].P && !l[i].C) n += l[i - 1].P - l[i].P;
        return n;
    }
    public static string LastCharge(List<HistPoint> l, DateTime now)
    {
        for (int i = l.Count - 1; i >= 0; i--)
            if (l[i].C || (i > 0 && l[i].P > l[i - 1].P + 2))
            {
                DateTime t = l[i].T;
                return t.Date == now.Date ? "dziś " + t.ToString("HH:mm") : t.Date == now.Date.AddDays(-1) ? "wczoraj" : t.ToString("dd.MM");
            }
        return "brak danych";
    }
}

class CardState
{
    public bool Pinned;
    public string Open = "", Hot = "";     // rozwinięte urządzenie i element pod myszą
    public int Hours = 24;
    public List<HistPoint> Points = new List<HistPoint>();
    public string[] Facts = new string[0]; // pary: opis, wartość
    public DateTime Now;
    public readonly List<KeyValuePair<RectangleF, string>> Hits = new List<KeyValuePair<RectangleF, string>>();
    public string At(PointF p) { foreach (KeyValuePair<RectangleF, string> h in Hits) if (h.Key.Contains(p)) return h.Value; return ""; }
}

// Karta z danymi nad widgetem. Po najechaniu mysz przez nią przechodzi; po kliknięciu widgetu
// zostaje na ekranie, reaguje na mysz i znika dopiero po kliknięciu gdzie indziej.
class Card : Form
{
    readonly bool pinned;
    public Action<PointF> Moved, Clicked, Pressed;
    public bool Touchable; // podgląd po najechaniu, w który można klikać bez zabierania fokusu
    public MethodInvoker Lost;
    public Card(bool stay)
    {
        pinned = stay;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        Text = "FiveM Widget";
        KeyPreview = true;
    }
    protected override bool ShowWithoutActivation { get { return !pinned; } }
    protected override CreateParams CreateParams
    {
        get { CreateParams c = base.CreateParams; c.ExStyle |= 0x80000 | 0x80 | 0x8 | (pinned ? 0 : 0x08000000 | (Touchable ? 0 : 0x20)); return c; } // podgląd: NOACTIVATE | TRANSPARENT
    }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x21 && Touchable && !pinned) { m.Result = (IntPtr)3; return; } // WM_MOUSEACTIVATE: nie aktywuj
        base.WndProc(ref m);
    }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left && Pressed != null) Pressed(e.Location); }
    protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (Moved != null) Moved(e.Location); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); if (Moved != null) Moved(new PointF(-1, -1)); }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); if (e.Button == MouseButtons.Left && Clicked != null) Clicked(e.Location); }
    protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); if (Lost != null) Lost(); }
    protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (e.KeyCode == Keys.Escape && Lost != null) Lost(); }
}

// Czcionki do wyboru na pasku. Zerowa to systemowa, reszta jest wbudowana w program (licencja OFL, tylko znaki ASCII).
static class Faces
{
    public static readonly string[] Names = { "Windows", "Inter", "Barlow", "Rajdhani", "Orbitron", "Chakra Petch", "Russo One", "Teko" };
    static readonly float[] Digit = { .7f, .728f, .7f, .643f, .72f, .7f, .7f, .631f }; // wysokość cyfr, żeby wszystkie wyglądały na równe
    static readonly Dictionary<string, FontFamily> loaded = new Dictionary<string, FontFamily>();
    static readonly List<PrivateFontCollection> keep = new List<PrivateFontCollection>(); // muszą żyć tak długo jak czcionki

    public static int Custom { get { return Names.Length; } } // indeks własnej czcionki użytkownika
    public static string CustomPath { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "FiveMWidget", "czcionka.ttf"); } }
    public static bool HasCustom { get { return File.Exists(CustomPath); } }
    public static void ReloadCustom() { customFrom = null; } // po wgraniu nowego pliku
    public static bool CustomOk() { return CustomFamily() != null; }

    // null: nie ma takiej czcionki albo się nie wczytała, wtedy rysujemy systemową
    public static Font Get(int face, float px, bool bold)
    {
        if (face <= 0) return null;
        bool custom = face == Custom;
        FontFamily f = custom ? CustomFamily() : face < Names.Length ? Family("f" + face + (bold ? "b" : "s") + ".ttf") : null;
        if (f == null) return null;
        float d = custom ? customDigit : Digit[face];
        return new Font(f, px * Digit[0] / d, FontStyle.Regular, GraphicsUnit.Pixel);
    }

    static FontFamily customFam; static string customFrom; static float customDigit = .7f;
    static FontFamily CustomFamily()
    {
        string path = CustomPath;
        if (!File.Exists(path)) { customFam = null; customFrom = null; return null; }
        string stamp = path + "|" + File.GetLastWriteTimeUtc(path).Ticks;
        if (customFrom == stamp) return customFam;
        customFrom = stamp; customFam = null;
        try
        {
            byte[] b = File.ReadAllBytes(path);
            IntPtr p = Marshal.AllocCoTaskMem(b.Length); // celowo bez zwalniania, GDI+ czyta stąd cały czas
            Marshal.Copy(b, 0, p, b.Length);
            PrivateFontCollection c = new PrivateFontCollection();
            c.AddMemoryFont(p, b.Length);
            keep.Add(c);
            if (c.Families.Length > 0 && c.Families[0].IsStyleAvailable(FontStyle.Regular)) { customFam = c.Families[0]; customDigit = DigitRatio(customFam); }
        }
        catch (Exception e) { Cfg.Log(e); }
        return customFam;
    }
    // wysokość cyfry względem rozmiaru, żeby własna czcionka pasowała wielkością do pozostałych
    static float DigitRatio(FontFamily fam)
    {
        try
        {
            using (GraphicsPath gp = new GraphicsPath())
            {
                gp.AddString("8", fam, 0, 100, new PointF(0, 0), StringFormat.GenericTypographic);
                RectangleF b = gp.GetBounds();
                if (b.Height > 1) return b.Height / 100f;
            }
        }
        catch (Exception e) { Cfg.Log(e); }
        return .7f;
    }
    static FontFamily Family(string file)
    {
        FontFamily f;
        if (loaded.TryGetValue(file, out f)) return f;
        try
        {
            using (Stream s = typeof(Faces).Assembly.GetManifestResourceStream(file))
            {
                byte[] b = new byte[s.Length];
                for (int n = 0, got; n < b.Length && (got = s.Read(b, n, b.Length - n)) > 0; n += got) { }
                IntPtr p = Marshal.AllocCoTaskMem(b.Length); // celowo bez zwalniania: GDI+ czyta stąd przez cały czas
                Marshal.Copy(b, 0, p, b.Length);
                PrivateFontCollection c = new PrivateFontCollection();
                c.AddMemoryFont(p, b.Length);
                keep.Add(c);
                if (c.Families.Length > 0 && c.Families[0].IsStyleAvailable(FontStyle.Regular)) f = c.Families[0];
            }
        }
        catch (Exception e) { Cfg.Log(e); }
        return loaded[file] = f;
    }
}

static class Painter
{
    static int face;                            // czcionka używana w tej chwili; 0 poza rysowaniem paska

    static readonly Graphics Meter = Graphics.FromImage(new Bitmap(1, 1));
    static readonly StringFormat Tight = new StringFormat(StringFormat.GenericTypographic) { FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.MeasureTrailingSpaces, Trimming = StringTrimming.EllipsisCharacter };

    static Font F(float px, bool bold) { return Faces.Get(face, px, bold) ?? new Font(bold ? "Segoe UI" : "Segoe UI Semibold", px, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel); }
    // próbka do panelu, wyśrodkowana w ramce
    public static void Sample(Graphics g, int f, float k, Color c, RectangleF r)
    {
        int was = face;
        face = f;
        try
        {
            float a = W("123", 15 * k, true), b = W("/ 256", 12 * k, false), x = r.X + (r.Width - a - b - 4 * k) / 2, line = r.Y + r.Height / 2 + 15 * .357f * k;
            Text(g, "123", 15 * k, true, c, x, line, r.Width);
            Text(g, "/ 256", 12 * k, false, c, x + a + 4 * k, line, r.Width);
        }
        finally { face = was; }
    }
    static float W(string s, float px, bool bold)
    {
        using (Font f = F(px, bold)) return s == "" ? 0 : Meter.MeasureString(s, f, 9999, Tight).Width;
    }
    static string clockText; static float clockK; static int clockW;
    public static int ClockWidth(float k)
    {
        DateTimeFormatInfo f = CultureInfo.CurrentCulture.DateTimeFormat;
        string date = DateTime.Now.ToString(f.ShortDatePattern), time = "00:00" + (f.ShortTimePattern.Contains("t") ? " " + f.PMDesignator : "");
        if (clockText != date + time || clockK != k)
        {
            clockText = date + time; clockK = k;
            clockW = (int)Math.Ceiling(Math.Max(W(date, 12 * k, false), W(time, 12 * k, false)) + 18 * k); // 18 = marginesy zegara
        }
        return clockW;
    }
    static float Ascent(Font f) { return f.Size * f.FontFamily.GetCellAscent(f.Style) / f.FontFamily.GetEmHeight(f.Style); }
    // tekst ustawiany względem linii bazowej, żeby duże i małe cyfry stały równo
    static void Text(Graphics g, string s, float px, bool bold, Color c, float x, float baseline, float max)
    {
        using (Font f = F(px, bold))
        using (Brush b = new SolidBrush(c)) g.DrawString(s, f, b, new RectangleF(x, baseline - Ascent(f), max, px * 1.6f), Tight);
    }

    // wymiary: a przy 100% (jak zegar Windows), b przy 117%, c przy 133%; pomiędzy i poza płynnie
    static float Pick(float a, float b, float c)
    {
        float t = (Cfg.Zoom - 100) * 0.06f;
        return t <= 1 ? a + (b - a) * t : b + (c - b) * (t - 1);
    }
    static float LogoPx { get { return Pick(24, 28, 32); } }
    static float LogoBox { get { return LogoPx * 1.165f; } }
    static float TextX { get { return 6 + LogoBox + Pick(6, 7, 9); } }
    static float BigPx { get { return Pick(15, 18, 21); } }
    static float SmallPx { get { return Pick(12, 13, 14); } }
    static float BatPx { get { return Pick(13, 14.5f, 16); } }
    static float IconScale { get { return Pick(1, 1.15f, 1.3f); } }
    static float Gap { get { return Pick(8, 10, 12); } }

    const float EmptyW = 34; // sama ikonka, gdy nie ma czego pokazać, żeby dało się otworzyć panel
    static float MainWidth(View v, float k)
    {
        if (v.NoServer) return v.Bats.Count > 0 ? Gap * k : 0;
        return TextX * k + W(v.Big, BigPx * k, true) + (v.Small == "" ? 0 : 4 * k + W(v.Small, SmallPx * k, false)) + Gap * k + (Cfg.Style == 1 ? 4 * k : 0);
    }
    static float BatTextX { get { return Gap + 13 * IconScale + 6; } }
    static float BatWidth(Battery b, float k) { return BatTextX * k + W(b.Label, BatPx * k, true) + (Gap - 1) * k; }

    static int Voice(View v, float k) { return v.NoVoice ? 0 : DcView.Width(k); }
    public static int Measure(View v, float k)
    {
        if (v.Width > 0 && v.WidthK == k && v.WidthSize == Cfg.Zoom * 1000 + Cfg.Style * 100 + Cfg.Face) return v.Width + Voice(v, k);
        // NoServer bez baterii ma szerokość 0 i nie trafia do pamięci
        float w;
        int was = face;
        face = Cfg.Face;
        try
        {
            w = MainWidth(v, k);
            foreach (Battery b in v.Bats) w += BatWidth(b, k);
        }
        finally { face = was; }
        v.WidthK = k; v.WidthSize = Cfg.Zoom * 1000 + Cfg.Style * 100 + Cfg.Face;
        v.Width = (int)Math.Ceiling(w);
        int all = v.Width + Voice(v, k);
        return all > 0 || v.NoDots ? all : (int)Math.Ceiling(EmptyW * k);
    }

    public static Bitmap Draw(int h, float k, bool light, bool hover, View v)
    {
        int was = face;
        face = Cfg.Face;
        try { return DrawStrip(h, k, light, hover, v); }
        finally { face = was; }
    }
    // ---- pasek zadań z lewej albo prawej: to samo, tylko jedno pod drugim ----
    static float Fitted(string s, float px, bool bold, float max) { float w = W(s, px, bold); return w > max ? px * max / w : px; }
    static float TallLogo(int w, float k) { return Math.Min(LogoPx * k, (w - 6 * k) / 1.18f); }
    static float TallMain(View v, int w, float k)
    {
        if (v.NoServer) return 0;
        return 6 * k + TallLogo(w, k) + Fitted(v.Big, BigPx * k, true, w - 4 * k) * 1.15f + (v.Small == "" ? 0 : Fitted(v.Small, SmallPx * k, false, w - 4 * k) * 1.2f) + 6 * k;
    }
    static float TallBattery(float k) { return (10 + 14 * IconScale + BatPx * 1.25f + 4) * k; }
    public static int Length(View v, int w, float k) // wysokość kawałka na pionowym pasku
    {
        int was = face;
        face = Cfg.Face;
        try
        {
            float h = TallMain(v, w, k) + v.Bats.Count * TallBattery(k);
            if (!v.NoVoice) h += DcView.Height(w, k);
            return h > 0 || v.NoDots ? (int)Math.Ceiling(h) : (int)Math.Ceiling(EmptyW * k);
        }
        finally { face = was; }
    }
    public static Bitmap DrawTall(int w, float k, bool light, bool hover, View v)
    {
        int h = Length(v, w, k);
        int was = face;
        face = Cfg.Face;
        try
        {
            Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.FromArgb(1, 128, 128, 128));
                Color ink = light ? Color.FromArgb(24, 28, 34) : Color.White;
                if (hover)
                    using (GraphicsPath p = Round(new RectangleF(2 * k, .5f, w - 4 * k, h - 1), 6 * k))
                    using (Brush br = new SolidBrush(Color.FromArgb(light ? 24 : 26, ink))) g.FillPath(br, p);
                float y = 0;
                if (!v.NoVoice)
                {
                    int voice = DcView.Height(w, k);
                    if (Cfg.Style != 0 && voice > 0) Pill(g, new RectangleF(4 * k, k, w - 8 * k, voice - 2 * k), 12 * k, ink);
                    DcView.DrawColumn(g, w, k, ink); y = voice;
                }
                if (!v.NoServer)
                {
                    if (Cfg.Style == 1) Pill(g, new RectangleF(3 * k, y + 2 * k, w - 6 * k, TallMain(v, w, k) - 4 * k), 10 * k, ink);
                    float logo = TallLogo(w, k), big = Fitted(v.Big, BigPx * k, true, w - 4 * k);
                    PutLogo(g, w / 2f, y + 6 * k + logo / 2, (int)Math.Round(logo), v.Off || v.Wait);
                    float line = y + 6 * k + logo + big * .95f, bx = (w - W(v.Big, big, true)) / 2;
                    Color c = v.Off ? Cfg.Offline : v.Full ? Cfg.Full : ink;
                    Roll roll = v.Roll;
                    if (roll != null && roll.Alive) c = Motion.Mix(roll.Up ? Cfg.Online : Cfg.Offline, c, (Motion.Part(roll.Start, Motion.FlashMs) - .4f) / .6f);
                    if (roll != null && roll.Rolling) RollText(g, roll, v.Big, big, c, bx, line);
                    else Text(g, v.Big, big, true, c, bx, line, w);
                    if (v.Small != "")
                    {
                        float small = Fitted(v.Small, SmallPx * k, false, w - 4 * k);
                        Text(g, v.Small, small, false, ink, (w - W(v.Small, small, false)) / 2, line + small * 1.15f, w);
                    }
                    if (Cfg.Style == 2) Level(g, 7 * k, y + TallMain(v, w, k) - 5 * k, w - 14 * k, k, Filled(v), ink, v.Full ? Cfg.Full : Look.Accent);
                    y += TallMain(v, w, k);
                }
                else if (v.Bats.Count == 0 && y == 0 && !v.NoDots)
                    using (Brush br = new SolidBrush(Look.Accent))
                        for (int i = 0; i < 4; i++)
                            using (GraphicsPath p = Round(new RectangleF(w / 2f + (i % 2 == 0 ? -8 : 1) * k, h / 2f + (i < 2 ? -8 : 1) * k, 7 * k, 7 * k), 2 * k)) g.FillPath(br, p);
                foreach (Battery b in v.Bats)
                {
                    if (Cfg.Style == 1) Pill(g, new RectangleF(3 * k, y + 2 * k, w - 6 * k, TallBattery(k) - 4 * k), 10 * k, ink);
                    else if (Cfg.Style == 0) using (Pen sep = new Pen(Color.FromArgb(85, ink), Math.Max(1, (float)Math.Round(k)))) g.DrawLine(sep, w / 2f - 9 * k, y + 2 * k, w / 2f + 9 * k, y + 2 * k);
                    Color c = b.Charging || b.Percent < 0 || b.Percent > Cfg.BatteryMid ? ink : b.Percent > Cfg.BatteryLow ? Cfg.Full : Cfg.Offline;
                    BatteryIcon(g, b, w / 2f, y + (10 + 7 * IconScale) * k, k, ink);
                    float px = Fitted(b.Label, BatPx * k, true, w - 4 * k);
                    Text(g, b.Label, px, true, c, (w - W(b.Label, px, true)) / 2, y + (10 + 14 * IconScale) * k + px, w);
                    if (Cfg.Style == 2 && b.Percent >= 0) Level(g, 9 * k, y + TallBattery(k) - 3 * k, w - 18 * k, k, b.Percent / 100f, ink, LevelColor(b));
                    y += TallBattery(k);
                }
            }
            return bmp;
        }
        finally { face = was; }
    }

    // kapsułki: jasne tło pod każdą grupą
    static void Pill(Graphics g, RectangleF r, float round, Color ink)
    {
        if (r.Width < 2 || r.Height < 2) return;
        using (GraphicsPath p = Round(r, Math.Min(round, Math.Min(r.Width, r.Height) / 2 - .01f)))
        using (Brush b = new SolidBrush(Color.FromArgb(ink.R > 128 ? 34 : 22, ink))) g.FillPath(b, p);
    }
    // paski: ile serwer jest zapełniony i ile zostało baterii
    static void Level(Graphics g, float x, float y, float w, float k, float part, Color ink, Color fill)
    {
        Bar(g, new RectangleF(x, y, w, 3 * k), part, ink, fill, fill);
    }
    static float Filled(View v) // 0..1: gracze / miejsca
    {
        int now, max;
        return !v.Off && !v.Wait && int.TryParse(v.Big, out now) && int.TryParse(Regex.Replace(v.Small, "[^0-9]", ""), out max) && max > 0 ? (float)now / max : 0;
    }
    static Color LevelColor(Battery b) { return b.Percent > Cfg.BatteryMid || b.Charging ? Look.Accent : b.Percent > Cfg.BatteryLow ? Cfg.Full : Cfg.Offline; }

    static Bitmap DrawStrip(int h, float k, bool light, bool hover, View v)
    {
        int w = Measure(v, k);
        Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.FromArgb(1, 128, 128, 128)); // alfa 1, żeby cały widget łapał mysz
            Color ink = light ? Color.FromArgb(24, 28, 34) : Color.White;
            float cy = h / 2f;

            if (hover) // delikatne podświetlenie jak przy ikonach Windows
                using (GraphicsPath p = Round(new RectangleF(.5f, cy - 20 * k, w - 1, 40 * k), 6 * k))
                using (Brush br = new SolidBrush(Color.FromArgb(light ? 24 : 26, ink))) g.FillPath(br, p);

            float tallPill = Math.Min(h - 6 * k, Pick(30, 34, 38) * k);
            if (Cfg.Style != 0 && Voice(v, k) > 0) Pill(g, new RectangleF(k, cy - tallPill / 2, Voice(v, k) - 6 * k, tallPill), tallPill / 2, ink);
            if (!v.NoVoice) DcView.DrawBar(g, h, k, ink);
            g.TranslateTransform(Voice(v, k), 0); // reszta widgetu za awatarami
            if (Cfg.Style == 1)
            {
                if (!v.NoServer) Pill(g, new RectangleF(2 * k, cy - tallPill / 2, MainWidth(v, k) - 4 * k, tallPill), tallPill / 2, ink);
                float at = MainWidth(v, k);
                foreach (Battery b in v.Bats) { Pill(g, new RectangleF(at + 2 * k, cy - tallPill / 2, BatWidth(b, k) - 4 * k, tallPill), tallPill / 2, ink); at += BatWidth(b, k); }
            }
            if (!v.NoServer)
            {
                DrawLogo(g, 6 * k, h, k, v.Off || v.Wait);
                float tx = TextX * k, line = cy + BigPx * .357f * k - (Cfg.Style == 2 ? 3 * k : 0); // wspólna linia bazowa
                Color big = v.Off ? Cfg.Offline : v.Full ? Cfg.Full : ink;
                Roll roll = v.Roll;
                if (roll != null && roll.Alive) big = Motion.Mix(roll.Up ? Cfg.Online : Cfg.Offline, big, (Motion.Part(roll.Start, Motion.FlashMs) - .4f) / .6f);
                if (roll != null && roll.Rolling) RollText(g, roll, v.Big, BigPx * k, big, tx, line);
                else Text(g, v.Big, BigPx * k, true, big, tx, line, 300 * k);
                Text(g, v.Small, SmallPx * k, false, ink, tx + W(v.Big, BigPx * k, true) + 4 * k, line, 100 * k);
                if (Cfg.Style == 2)
                    Level(g, tx, line + 4 * k, W(v.Big, BigPx * k, true) + (v.Small == "" ? 0 : 4 * k + W(v.Small, SmallPx * k, false)), k, Filled(v), ink, v.Full ? Cfg.Full : Look.Accent);
            }
            else if (v.Bats.Count == 0 && Voice(v, k) == 0 && !v.NoDots)
                using (Brush br = new SolidBrush(Look.Accent))
                    for (int i = 0; i < 4; i++)
                        using (GraphicsPath p = Round(new RectangleF(w / 2f + (i % 2 == 0 ? -8 : 1) * k, cy + (i < 2 ? -8 : 1) * k, 7 * k, 7 * k), 2 * k)) g.FillPath(br, p);

            float x = MainWidth(v, k);
            foreach (Battery b in v.Bats) { DrawBattery(g, b, x, cy, k, ink); x += BatWidth(b, k); }
        }
        return bmp;
    }

    // Cyfry, które się zmieniły, przesuwają się w górę (przybyło) albo w dół (ubyło); reszta stoi.
    static void RollText(Graphics g, Roll roll, string now, float px, Color c, float x, float line)
    {
        float t = Motion.Ease(Motion.Part(roll.Start, Motion.RollMs)), step = px * 1.1f, dir = roll.Up ? 1 : -1;
        string old = roll.Old.PadLeft(now.Length);
        old = old.Substring(old.Length - now.Length);
        GraphicsState all = g.Save();
        g.SetClip(new RectangleF(x - px, line - px * .95f, px * (now.Length + 2), px * 1.2f));
        g.TextRenderingHint = TextRenderingHint.AntiAlias; // bez dociągania do siatki ruch jest płynny
        for (int i = 0; i < now.Length; i++)
        {
            float at = x + W(now.Substring(0, i), px, true);
            if (old[i] == now[i]) { Text(g, now[i].ToString(), px, true, c, at, line, px * 2); continue; }
            Text(g, old[i].ToString(), px, true, Color.FromArgb((int)(255 * (1 - t)), c), at, line - dir * step * t, px * 2);
            Text(g, now[i].ToString(), px, true, Color.FromArgb((int)(255 * t), c), at, line + dir * step * (1 - t), px * 2);
        }
        g.Restore(all);
    }

    // logo.png zawiera to samo logo przygotowane osobno dla kilku wielkości, żeby było ostre przy każdej skali
    static readonly int[] LogoH = { 24, 28, 32, 36, 42, 48, 56, 64, 80 }, LogoW = { 28, 33, 37, 42, 49, 56, 65, 75, 93 };
    static readonly Bitmap[] Logos = CutLogo();
    static Bitmap[] CutLogo()
    {
        List<Bitmap> r = new List<Bitmap>();
        try
        {
            Stream s = typeof(Painter).Assembly.GetManifestResourceStream("logo.png"); // logo wbudowane w .exe
            if (s != null)
                using (Bitmap all = new Bitmap(s))
                    for (int i = 0, x = 0; i < LogoH.Length; x += LogoW[i++])
                        r.Add(all.Clone(new Rectangle(x, 0, LogoW[i], LogoH[i]), PixelFormat.Format32bppArgb));
        }
        catch (Exception e) { Cfg.Log(e); r.Clear(); }
        return r.ToArray();
    }

    static void DrawLogo(Graphics g, float x, int h, float k, bool faded)
    {
        PutLogo(g, x + LogoBox * k / 2, h / 2f, (int)Math.Min(h - 2, Math.Round(LogoPx * k)), faded);
    }

    public static void PutLogo(Graphics g, float cx, float cy, int want, bool faded)
    {
        if (Logos.Length == 0) return;
        int i = 0;
        while (i < LogoH.Length - 1 && LogoH[i] < want) i++;
        int w = (int)Math.Round((double)want * LogoW[i] / LogoH[i]);
        Rectangle to = new Rectangle((int)(cx - w / 2f), (int)(cy - want / 2f), w, want);
        if (w == LogoW[i]) g.InterpolationMode = InterpolationMode.NearestNeighbor; // 1:1, bez rozmywania
        using (ImageAttributes a = new ImageAttributes())
        {
            if (faded) a.SetColorMatrix(new ColorMatrix { Matrix33 = .45f });
            g.DrawImage(Logos[i], to, 0, 0, LogoW[i], LogoH[i], GraphicsUnit.Pixel, a);
        }
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
    }

    // ---- wykres baterii ----
    static void DrawChart(Graphics g, RectangleF r, CardState s, float k, Look look)
    {
        Color ink = look.Ink, dim = Color.FromArgb(150, ink);
        DateTime to = s.Now, from = to.AddHours(-s.Hours);
        float left = r.X + 26 * k, top = r.Y + 6 * k, bottom = r.Bottom - 18 * k, right = r.Right;
        Func<DateTime, float> X = delegate(DateTime t) { return left + (float)((t - from).TotalMinutes / (to - from).TotalMinutes) * (right - left); };
        Func<double, float> Y = delegate(double p) { return bottom - (float)(p / 100) * (bottom - top); };

        using (Pen grid = new Pen(Color.FromArgb(24, ink), Math.Max(1, k)))
            foreach (int p in new[] { 0, 50, 100 })
            {
                g.DrawLine(grid, left, Y(p), right, Y(p));
                string t = p.ToString();
                Text(g, t, 10 * k, false, dim, left - 6 * k - W(t, 10 * k, false), Y(p) + 3.5f * k, 30 * k);
            }
        // opisy czasu: co 6 godzin albo co dzień
        if (s.Hours <= 24)
        {
            for (DateTime t = from.Date; t <= to; t = t.AddHours(6)) Tick(g, t, t.ToString("HH:mm"), X, left, right, r.Bottom, k, dim);
        }
        else
        {
            string[] days = { "nd", "pn", "wt", "śr", "cz", "pt", "sb" };
            for (DateTime t = from.Date.AddHours(12); t <= to; t = t.AddDays(1)) Tick(g, t, days[(int)t.DayOfWeek], X, left, right, r.Bottom, k, dim);
        }

        List<HistPoint> l = s.Points.FindAll(delegate(HistPoint p) { return p.T >= from; });
        int first = s.Points.Count - l.Count;
        if (first > 0) l.Insert(0, s.Points[first - 1]); // ostatni punkt sprzed okna, żeby linia zaczynała się od brzegu
        if (l.Count == 0 || (l.Count == 1 && (to - l[0].T).TotalMinutes < 10))
        {
            string t = "Zbieram dane, wykres pojawi się wkrótce";
            Text(g, t, 12 * k, false, dim, left + (right - left - W(t, 12 * k, false)) / 2, (top + bottom) / 2 - 6 * k, 300 * k);
            return;
        }

        GraphicsState st = g.Save();
        g.SetClip(new RectangleF(left, top - 4 * k, right - left, bottom - top + 6 * k));
        for (int i = 0; i < l.Count; i++)
        {
            HistPoint a = l[i];
            DateTime bt = i + 1 < l.Count ? l[i + 1].T : to;
            int bp = i + 1 < l.Count ? l[i + 1].P : a.P;
            bool gap = (bt - a.T).TotalMinutes > 45, charge = a.C || bp > a.P + 2;
            Color c = charge ? Color.FromArgb(255, 190, 30) : Look.Accent;
            PointF p1 = new PointF(X(a.T), Y(a.P)), p2 = new PointF(X(bt), Y(bp));
            if (p2.X <= p1.X) continue;
            if (!gap)
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(left, top - 1, right - left, bottom - top + 2), Color.FromArgb(70, c), Color.FromArgb(6, c), 90f))
                {
                    SmoothingMode was = g.SmoothingMode;
                    g.SmoothingMode = SmoothingMode.None; // sąsiednie pola bez widocznych szczelin
                    g.FillPolygon(b, new[] { p1, p2, new PointF(p2.X, bottom), new PointF(p1.X, bottom) });
                    g.SmoothingMode = was;
                }
            using (Pen p = new Pen(gap ? Color.FromArgb(110, c) : c, (gap ? 1.3f : 2) * k) { StartCap = LineCap.Round, EndCap = LineCap.Round })
            {
                if (gap) p.DashPattern = new[] { 1f, 3f }; // komputer był wyłączony albo urządzenie spało
                g.DrawLine(p, p1, p2);
            }
        }
        g.Restore(st);
        HistPoint end = l[l.Count - 1];
        using (Brush b = new SolidBrush(look.Back)) g.FillEllipse(b, right - 5 * k, Y(end.P) - 5 * k, 10 * k, 10 * k);
        using (Brush b = new SolidBrush(end.C ? Color.FromArgb(255, 190, 30) : Look.Accent)) g.FillEllipse(b, right - 3.2f * k, Y(end.P) - 3.2f * k, 6.4f * k, 6.4f * k);
    }
    static void Tick(Graphics g, DateTime t, string s, Func<DateTime, float> X, float left, float right, float bottom, float k, Color c)
    {
        float w = W(s, 10 * k, false), x = X(t) - w / 2;
        if (x >= left && x + w <= right + 2 * k) Text(g, s, 10 * k, false, c, x, bottom - 3 * k, 60 * k);
    }

    const float ChartH = 214;
    static void DrawDetails(Graphics g, float x, float right, float y, CardState s, float k, Look look)
    {
        // przełącznik zakresu
        string[] names = { "24 godz.", "7 dni" };
        int[] hours = { 24, 168 };
        float bx = x;
        for (int i = 0; i < 2; i++)
        {
            float w = W(names[i], 11.5f * k, false) + 20 * k;
            RectangleF b = new RectangleF(bx, y, w, 24 * k);
            bool on = s.Hours == hours[i], hot = s.Hot == "h" + hours[i];
            using (GraphicsPath p = Round(b, 6 * k))
            using (Brush f = new SolidBrush(on ? Color.FromArgb(look.Light ? 60 : 48, Look.Accent) : hot ? look.Hover : Color.FromArgb(look.Light ? 12 : 14, look.Ink))) g.FillPath(f, p);
            Text(g, names[i], 11.5f * k, false, on && !look.Light ? Color.FromArgb(120, 240, 218) : on ? Color.FromArgb(0, 110, 92) : look.Ink, bx + 10 * k, y + 16 * k, w);
            s.Hits.Add(new KeyValuePair<RectangleF, string>(b, "h" + hours[i]));
            bx += w + 6 * k;
        }
        DrawChart(g, new RectangleF(x, y + 32 * k, right - x, 118 * k), s, k, look);
        // trzy liczby pod wykresem
        float cw = (right - x) / 3;
        for (int i = 0; i + 1 < s.Facts.Length && i < 6; i += 2)
        {
            Text(g, s.Facts[i], 10.5f * k, false, Color.FromArgb(160, look.Ink), x + i / 2 * cw, y + 170 * k, cw);
            Text(g, s.Facts[i + 1], 13 * k, true, look.Ink, x + i / 2 * cw, y + 187 * k, cw);
        }
    }

    // ---- karta pokazywana po najechaniu ----
    const float CardW = 300, CardPad = 16, Shadow = 14;
    static float Row(CardRow c) { return c.Note == "" ? 46 : 62; }
    static float RowAll(CardRow c, CardState s) { return Row(c) + (s.Open == c.Bat.Name ? ChartH : 0); }

    public static Bitmap DrawCard(View v, List<CardRow> rows, string title, string status, float k, bool light, CardState s)
    {
        Look look = new Look(light);
        s.Hits.Clear();
        float body = v.NoServer ? 0 : CardPad + 42 + 14 + 5 + CardPad;
        foreach (CardRow c in rows) body += RowAll(c, s);
        if (rows.Count > 0) body += 14;
        Bitmap bmp = new Bitmap((int)Math.Ceiling((CardW + 2 * Shadow) * k), (int)Math.Ceiling((body + 2 * Shadow) * k), PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            Color ink = light ? Color.FromArgb(26, 28, 32) : Color.White, dim = Color.FromArgb(light ? 150 : 165, ink);
            Color back = light ? Color.FromArgb(250, 250, 251) : Color.FromArgb(36, 39, 46);
            RectangleF box = new RectangleF(Shadow * k, Shadow * k, CardW * k, body * k);

            for (int i = 6; i >= 1; i--) // miękki cień
                using (GraphicsPath p = Round(RectangleF.Inflate(new RectangleF(box.X, box.Y + 3 * k, box.Width, box.Height), i * 1.7f * k, i * 1.7f * k), (10 + i * 1.7f) * k))
                using (Brush br = new SolidBrush(Color.FromArgb(light ? 7 : 15, 0, 0, 0))) g.FillPath(br, p);
            using (GraphicsPath p = Round(box, 10 * k))
            using (Brush br = new SolidBrush(back))
            using (Pen pn = new Pen(Color.FromArgb(light ? 32 : 38, ink), Math.Max(1, k))) { g.FillPath(br, p); g.DrawPath(pn, p); }

            float x = box.X + CardPad * k, right = box.Right - CardPad * k, y = box.Y + CardPad * k;

            if (v.NoServer) y = box.Y;
            else
            {
                // serwer
                PutLogo(g, x + 24 * k, y + 21 * k, (int)Math.Round(42 * k), v.Off || v.Wait);
                string big = v.Off || v.Wait ? "" : v.Big;
                float sw = W(v.Small, 14 * k, false), bw = W(big, 24 * k, true), num = big == "" ? 0 : bw + (v.Small == "" ? 0 : 5 * k + sw);
                float tx = x + 60 * k, room = right - num - tx - (num > 0 ? 10 * k : 0);
                Text(g, title, 15 * k, true, ink, tx, y + 18 * k, room);
                Color dot = v.Off ? Cfg.Offline : v.Wait ? Color.Gray : v.Full ? Cfg.Full : Cfg.Online;
                using (Brush br = new SolidBrush(dot)) g.FillEllipse(br, tx, y + 27.5f * k, 7 * k, 7 * k);
                Text(g, status, 12 * k, false, dim, tx + 12 * k, y + 35 * k, room - 12 * k);
                if (big != "")
                {
                    Text(g, big, 24 * k, true, v.Full ? Cfg.Full : ink, right - num, y + 29 * k, 200 * k);
                    Text(g, v.Small, 14 * k, false, dim, right - sw, y + 29 * k, 100 * k);
                }
                y += 56 * k;
                string part = v.Off || v.Wait || v.Small == "" ? "" : Math.Floor(v.Fill * 100 + .001) + "%"; // 100% tylko przy pełnym serwerze
                float pr = part == "" ? 0 : W("100%", 12 * k, false) + 8 * k; // stałe miejsce, żeby pasek nie zmieniał długości
                if (part != "") Text(g, part, 12 * k, false, v.Full ? Cfg.Full : ink, right - W(part, 12 * k, false), y + 6.8f * k, 60 * k);
                Bar(g, new RectangleF(x, y, right - x - pr, 5 * k), v.Off || v.Wait ? 0 : v.Fill, ink, v.Full ? Cfg.Full : Color.FromArgb(46, 230, 196), v.Full ? Cfg.Full : Color.FromArgb(40, 130, 230));
                y += 5 * k + CardPad * k;
            }

            // urządzenia
            if (rows.Count > 0 && !v.NoServer)
                using (Pen sep = new Pen(Color.FromArgb(28, ink), Math.Max(1, k))) g.DrawLine(sep, box.X, y, box.Right, y);
            y += 5 * k;
            foreach (CardRow c in rows)
            {
                Battery b = c.Bat;
                Color col = b.Charging || b.Percent < 0 || b.Percent > Cfg.BatteryMid ? Cfg.Online : b.Percent > Cfg.BatteryLow ? Cfg.Full : Cfg.Offline;
                RectangleF rowBox = new RectangleF(box.X + 7 * k, y + 3 * k, box.Width - 14 * k, (Row(c) - 5) * k);
                if (s.Pinned)
                {
                    s.Hits.Add(new KeyValuePair<RectangleF, string>(rowBox, "b" + b.Name));
                    if (s.Hot == "b" + b.Name)
                        using (GraphicsPath p = Round(rowBox, 7 * k))
                        using (Brush br = new SolidBrush(look.Hover)) g.FillPath(br, p);
                }
                using (Brush br = new SolidBrush(Color.FromArgb(light ? 14 : 20, ink))) g.FillEllipse(br, x, y + 10 * k, 34 * k, 34 * k);
                GraphicsState st = g.Save();
                g.TranslateTransform(x + 17 * k, y + 27 * k);
                g.ScaleTransform(1.2f * k, 1.2f * k);
                using (Pen p = new Pen(ink, 1.35f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                using (Brush br = new SolidBrush(ink)) Icon(g, b.Kind, p, br);
                g.Restore(st);

                float lx = x + 46 * k, pw = W(b.Label, 14 * k, true);
                if (b.Charging) Bolt(g, right - pw - 13 * k, y + 11 * k, k);
                Text(g, b.Label, 14 * k, true, ink, right - pw, y + 23 * k, 80 * k);
                Text(g, b.Name, 13 * k, false, ink, lx, y + 23 * k, right - pw - (b.Charging ? 20 : 8) * k - lx);
                Bar(g, new RectangleF(lx, y + 31 * k, right - lx, 4 * k), Math.Max(0, b.Percent) / 100f, ink, col, col);
                if (c.Note != "") Text(g, c.Note, 12 * k, false, dim, lx, y + 52 * k, right - lx - (s.Pinned ? 16 * k : 0));
                if (s.Pinned) // strzałka: tu się rozwija wykres
                {
                    float ay = y + (c.Note == "" ? 40 : 48) * k, up = s.Open == b.Name ? -1 : 1;
                    using (Pen p = new Pen(dim, 1.5f * k) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                        g.DrawLines(p, new[] { new PointF(right - 10 * k, ay - 2 * up * k), new PointF(right - 6 * k, ay + 2 * up * k), new PointF(right - 2 * k, ay - 2 * up * k) });
                }
                if (s.Open == b.Name) DrawDetails(g, x, right, y + (Row(c) + 4) * k, s, k, look);
                y += RowAll(c, s) * k;
            }
        }
        return bmp;
    }

    static void Bolt(Graphics g, float x, float y, float k)
    {
        PointF[] p = { new PointF(5, 0), new PointF(0, 7.5f), new PointF(3.6f, 7.5f), new PointF(2.4f, 13), new PointF(8, 5), new PointF(4.4f, 5) };
        for (int i = 0; i < p.Length; i++) p[i] = new PointF(x + p[i].X * k, y + p[i].Y * k);
        using (Brush b = new SolidBrush(Color.FromArgb(255, 190, 30))) g.FillPolygon(b, p);
    }

    static void Bar(Graphics g, RectangleF r, float part, Color ink, Color from, Color to)
    {
        using (GraphicsPath p = Round(r, r.Height / 2 - .01f))
        using (Brush b = new SolidBrush(Color.FromArgb(32, ink))) g.FillPath(b, p);
        part = Math.Max(0, Math.Min(1, part));
        if (part <= 0) return;
        using (GraphicsPath p = Round(new RectangleF(r.X, r.Y, Math.Max(r.Height, r.Width * part), r.Height), r.Height / 2 - .01f))
        using (LinearGradientBrush b = new LinearGradientBrush(RectangleF.Inflate(r, 1, 1), from, to, 0f)) g.FillPath(b, p);
    }

    public static Point CardOffset(Size s, Rectangle strip, Rectangle screen, float k) // nad widgetem, w granicach ekranu
    {
        int sh = (int)(Shadow * k), gap = (int)(10 * k);
        int x = strip.X + strip.Width / 2 - s.Width / 2;
        x = Math.Max(screen.Left + gap - sh, Math.Min(x, screen.Right - gap + sh - s.Width));
        int y = strip.Top - gap + sh - s.Height;
        if (y < screen.Top) y = strip.Bottom + gap - sh; // pasek na górze ekranu
        bool left = strip.Left <= screen.Left + 2, right = strip.Right >= screen.Right - 2;
        if ((left || right) && strip.Top > screen.Top + 2 && strip.Bottom < screen.Bottom - 2) // pasek z boku
        {
            x = left ? strip.Right + gap - sh : strip.Left - gap + sh - s.Width;
            y = Math.Max(screen.Top + gap - sh, Math.Min(strip.Top + strip.Height / 2 - s.Height / 2, screen.Bottom - gap + sh - s.Height));
        }
        return new Point(x, y);
    }

    static void DrawBattery(Graphics g, Battery b, float x, float cy, float k, Color ink)
    {
        if (Cfg.Style != 1) using (Pen sep = new Pen(Color.FromArgb(85, ink), Math.Max(1, (float)Math.Round(k)))) g.DrawLine(sep, x, cy - Pick(8, 9.5f, 11) * k, x, cy + Pick(8, 9.5f, 11) * k);
        Color c = b.Charging || b.Percent < 0 || b.Percent > Cfg.BatteryMid ? ink : b.Percent > Cfg.BatteryLow ? Cfg.Full : Cfg.Offline; // kolor tylko, gdy bateria słaba

        BatteryIcon(g, b, x + (Gap + 6.5f * IconScale) * k, cy, k, ink);
        float line = cy + BatPx * .36f * k - (Cfg.Style == 2 ? 3 * k : 0);
        Text(g, b.Label, BatPx * k, true, c, x + BatTextX * k, line, 80 * k);
        if (Cfg.Style == 2 && b.Percent >= 0) Level(g, x + BatTextX * k, line + 4 * k, W(b.Label, BatPx * k, true), k, b.Percent / 100f, ink, LevelColor(b));
    }

    static void BatteryIcon(Graphics g, Battery b, float cx, float cy, float k, Color ink)
    {
        GraphicsState st = g.Save();
        g.TranslateTransform(cx, cy);
        g.ScaleTransform(IconScale * k, IconScale * k); // dalej współrzędne względem środka ikony
        using (Pen p = new Pen(ink, 1.35f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        using (Brush br = new SolidBrush(ink)) Icon(g, b.Kind, p, br);
        if (b.Charging)
        {
            PointF[] bolt = { new PointF(6, -1), new PointF(1.8f, 4.4f), new PointF(4.6f, 4.4f), new PointF(3.5f, 9), new PointF(8.2f, 2.9f), new PointF(5.4f, 2.9f) };
            using (Pen edge = new Pen(Color.FromArgb(30, 34, 40), 1.8f) { LineJoin = LineJoin.Round }) g.DrawPolygon(edge, bolt);
            using (Brush y = new SolidBrush(Color.FromArgb(255, 205, 50))) g.FillPolygon(y, bolt);
        }
        g.Restore(st);
    }

    public static void Icon(Graphics g, string kind, Pen p, Brush br)
    {
        if (kind == "mysz")
        {
            using (GraphicsPath q = Round(new RectangleF(-4, -6, 8, 12), 3.9f)) g.DrawPath(p, q);
            g.DrawLine(p, 0, -3.4f, 0, -1.4f);
        }
        else if (kind == "klawiatura")
        {
            using (GraphicsPath q = Round(new RectangleF(-6.5f, -4, 13, 8), 1.6f)) g.DrawPath(p, q);
            for (int i = 0; i < 4; i++) g.FillRectangle(br, -4.6f + i * 2.6f, -1.9f, 1.4f, 1.4f);
            g.DrawLine(p, -2.4f, 1.7f, 2.4f, 1.7f);
        }
        else if (kind == "sluchawki")
        {
            g.DrawArc(p, -5.5f, -6, 11, 12, 180, 180);
            using (GraphicsPath q = Round(new RectangleF(-6.4f, -.5f, 3.4f, 6), 1.3f)) g.FillPath(br, q);
            using (GraphicsPath q = Round(new RectangleF(3, -.5f, 3.4f, 6), 1.3f)) g.FillPath(br, q);
        }
        else if (kind == "pad")
        {
            using (GraphicsPath q = Round(new RectangleF(-6.8f, -4, 13.6f, 8), 3.9f)) g.DrawPath(p, q);
            g.DrawLine(p, -4.4f, 0, -1.8f, 0);
            g.DrawLine(p, -3.1f, -1.3f, -3.1f, 1.3f);
            g.FillEllipse(br, 2, -1.1f, 2.2f, 2.2f);
        }
        else // ogólna ikona baterii
        {
            using (GraphicsPath q = Round(new RectangleF(-3.4f, -4.4f, 6.8f, 10), 1.4f)) g.DrawPath(p, q);
            g.FillRectangle(br, -1.4f, -6.6f, 2.8f, 1.6f);
        }
    }

    public static GraphicsPath Round(RectangleF r, float a)
    {
        GraphicsPath p = new GraphicsPath();
        float d = a * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
}

// Jedno okienko nad jednym paskiem zadań. Każdy ekran z paskiem ma własne.
// Co już zajmuje miejsce na pasku: Start, przypięte programy, pogoda, ikonki przy zegarze.
// Windows 11 nie ma dla nich okienek, więc pytamy o przyciski przez ułatwienia dostępu (UI Automation).
// Biblioteki ładujemy w locie: gdy się nie da, widget działa jak dawniej.
static class Obstacles
{
    static readonly Dictionary<IntPtr, List<Rectangle>> found = new Dictionary<IntPtr, List<Rectangle>>();
    static int busy;
    static bool broken;
    static int timed;
    static string logged = "";
    const string Token = ", Version=4.0.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35";

    public static List<Rectangle> Of(IntPtr bar)
    {
        List<Rectangle> l;
        lock (found) return found.TryGetValue(bar, out l) ? l : new List<Rectangle>();
    }
    // w tle, bo odpytanie paska potrafi chwilę potrwać; changed tylko gdy coś się przesunęło
    public static void Refresh(IntPtr[] bars, MethodInvoker changed)
    {
        if (broken || Interlocked.Exchange(ref busy, 1) != 0) return;
        ThreadPool.QueueUserWorkItem(delegate
        {
            try
            {
                bool moved = false;
                System.Diagnostics.Stopwatch time = System.Diagnostics.Stopwatch.StartNew();
                foreach (IntPtr bar in bars)
                {
                    List<Rectangle> now = Scan(bar), old = Of(bar);
                    if (now.Count == old.Count && now.TrueForAll(old.Contains)) continue;
                    lock (found) found[bar] = now;
                    moved = true;
                }
                if (timed < 5) { timed++; Cfg.Log("Czytanie paska: " + time.ElapsedMilliseconds + " ms"); } // kilka pomiarów na start
                if (moved)
                {
                    string all = "";
                    foreach (IntPtr bar in bars)
                    {
                        Native.RECT b;
                        bool tall = Native.GetWindowRect(bar, out b) && b.R - b.L < b.B - b.T; // na pasku z boku liczy się wysokość
                        foreach (Rectangle r in Of(bar)) all += tall ? " y" + r.Y + "+" + r.Height : " " + r.X + "+" + r.Width;
                    }
                    if (all != logged) Cfg.Log("Zajęte miejsca na pasku:" + (logged = all));
                    changed();
                }
            }
            catch (Exception e) { broken = true; Cfg.Log("Nie da się odczytać ikon paska: " + e.Message); }
            finally { busy = 0; }
        });
    }
    static List<Rectangle> Scan(IntPtr bar)
    {
        System.Reflection.Assembly client = System.Reflection.Assembly.Load("UIAutomationClient" + Token), types = System.Reflection.Assembly.Load("UIAutomationTypes" + Token);
        Type element = client.GetType("System.Windows.Automation.AutomationElement", true), condition = client.GetType("System.Windows.Automation.Condition", true);
        Type scope = types.GetType("System.Windows.Automation.TreeScope", true);
        object button = types.GetType("System.Windows.Automation.ControlType", true).GetField("Button").GetValue(null);
        object root = element.GetMethod("FromHandle").Invoke(null, new object[] { bar });
        object all = element.GetMethod("FindAll").Invoke(root, new[] { Enum.ToObject(scope, 4), condition.GetField("TrueCondition").GetValue(null) }); // 4 = wszystkie w środku
        List<Rectangle> r = new List<Rectangle>();
        Native.RECT rb;
        if (!Native.GetWindowRect(bar, out rb)) return r;
        bool tall = rb.R - rb.L < rb.B - rb.T;
        foreach (object e in (System.Collections.IEnumerable)all)
        {
            try
            {
                object info = element.GetProperty("Current").GetValue(e, null);
                if (!ReferenceEquals(info.GetType().GetProperty("ControlType").GetValue(info, null), button)) continue;
                object box = info.GetType().GetProperty("BoundingRectangle").GetValue(info, null);
                double x = Number(box, "X"), y = Number(box, "Y"), w = Number(box, "Width"), h = Number(box, "Height");
                if (!(w > 0 && h > 0 && (tall ? h < (rb.B - rb.T) / 3 && y >= rb.T && y + h <= rb.B && x < rb.R && x + w > rb.L : w < (rb.R - rb.L) / 3 && x >= rb.L && x + w <= rb.R && y < rb.B && y + h > rb.T))) continue;
                r.Add(tall ? new Rectangle(rb.L, (int)y, rb.R - rb.L, (int)Math.Ceiling(h)) : new Rectangle((int)x, rb.T, (int)Math.Ceiling(w), rb.B - rb.T));
            }
            catch (System.Reflection.TargetInvocationException) { } // ikona zniknęła w trakcie
        }
        return r;
    }
    static double Number(object o, string name) { return (double)o.GetType().GetProperty(name).GetValue(o, null); }

    // Najbliższe wolne miejsce na kawałek o szerokości w, w przedziale [min, max] dla lewej krawędzi.
    // Tuż obok czegoś (do snap pikseli) przykleja się do tego. Gdy nigdzie się nie mieści, zostaje tam, gdzie chciał.
    public static int Fit(int want, int w, int min, int max, List<Rectangle> taken, int gap, int snap)
    {
        Predicate<int> free = delegate(int x) { return !taken.Exists(delegate(Rectangle t) { return x < t.Right + gap && x + w + gap > t.Left; }); };
        bool ok = free(want);
        int best = want, dist = ok ? snap + 1 : int.MaxValue;
        foreach (Rectangle t in taken)
            foreach (int x in new[] { t.Left - gap - w, t.Right + gap })
                if (x >= min && x <= max && Math.Abs(x - want) < dist && free(x)) { best = x; dist = Math.Abs(x - want); }
        return best;
    }
}

class Strip : Form
{
    readonly App app;
    public readonly IntPtr Bar;
    public readonly bool Main;
    public readonly int Part;   // 0 całość, 1 serwer, 2 baterie, 3 osoby
    public View Mine { get { return app.View.Only(Part); } }
    bool empty;                 // kawałek nie ma teraz czego pokazać
    readonly System.Windows.Forms.Timer rest = new System.Windows.Forms.Timer { Interval = 350 }; // karta po chwili postoju myszy
    public bool Hidden { get { return hidden || !ready; } }
    public Rectangle Where { get { return last; } }
    bool hover, light, hidden, dragging, moved, ready;
    int dragX, dragOffset, minOffset, maxOffset;
    Rectangle last;
    int edge;               // prawa granica: stąd liczy się przesunięcie
    public int Rank { get { return dragging ? 0 : Part == 2 ? 3 : Part == 1 ? 2 : 1; } } // kto komu ustępuje: przeciągany wszystkim
    float k = 1;

    public Strip(App a, IntPtr bar, bool main, int part)
    {
        app = a; Bar = bar; Main = main; Part = part;
        rest.Tick += delegate { ShowCard(); };
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        Text = "FiveM Widget";
    }

    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams c = base.CreateParams;
            c.ExStyle |= 0x80000 | 0x80 | 0x8 | 0x08000000; // LAYERED | TOOLWINDOW | TOPMOST | NOACTIVATE
            return c;
        }
    }
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (Main && Part <= 1 && m.Msg == 0x219 && m.WParam.ToInt64() == 7) app.DevicesChanged(); // coś podłączono albo odłączono
    }
    protected override void OnShown(EventArgs e) { base.OnShown(e); ready = true; Reposition(); }
    bool overVoice; // mysz nad awatarami z Discorda
    bool tall;      // pasek zadań z lewej albo prawej
    Rectangle Spot { get { return !overVoice ? last : tall ? new Rectangle(last.X, last.Y, last.Width, DcView.Height(last.Width, k)) : new Rectangle(last.X, last.Y, DcView.Width(k), last.Height); } }
    bool OverVoice(Point p) { return Part == 3 || Part == 0 && (tall ? p.Y < DcView.Height(last.Width, k) : p.X < DcView.Width(k)); }
    int Length(View v, float dpi)
    {
        Native.RECT rb;
        return tall && Native.GetWindowRect(Bar, out rb) ? Painter.Length(v, rb.R - rb.L, dpi) : Painter.Measure(v, dpi);
    }
    void ShowCard() { rest.Stop(); if (hover && !hidden && !dragging) app.ShowCard(this, Spot, k, light, overVoice); }

    int Joined { get { return Main ? Cfg.Offset : Cfg.Offset2; } }
    int Slot { get { return (Main ? 0 : 3) + Part - 1; } }
    int Offset
    {
        get
        {
            if (Part == 0) return Joined;
            if (Cfg.Places[Slot] != Cfg.Auto) return Cfg.Places[Slot];
            int at = Joined; // jak w całości: od prawej baterie, serwer, osoby
            float dpi = Native.Scale(Bar);
            if (Part != 2) at += Length(app.View.Only(2), dpi);
            if (Part == 3) at += Length(app.View.Only(1), dpi);
            return at;
        }
        set { if (Part != 0) Cfg.Places[Slot] = value; else if (Main) Cfg.Offset = value; else Cfg.Offset2 = value; }
    }

    public void Reposition()
    {
        Native.RECT rb, rt;
        if (!ready || IsDisposed || !Native.GetWindowRect(Bar, out rb)) return;
        float dpi = Native.Scale(Bar);
        tall = rb.R - rb.L < rb.B - rb.T;
        int across = tall ? rb.R - rb.L : rb.B - rb.T;
        int w = Length(Mine, dpi); // długość wzdłuż paska
        empty = w == 0;
        bool hide = empty || !Native.IsWindowVisible(Bar) || Covered(rb);
        if (hide != hidden) { hidden = hide; last = Rectangle.Empty; app.HideCard(this); Native.ShowWindow(Handle, hide ? 0 : 4); }
        if (hidden) return; // w grze kończymy tutaj

        // Windows 11 nie zdradza położenia zegara na dodatkowych paskach, więc liczymy jego szerokość z daty i godziny
        int start = tall ? rb.T : rb.L, finish = tall ? rb.B : rb.R;
        int end = finish - (Main ? (int)(200 * dpi) : tall ? (int)(60 * dpi) : Painter.ClockWidth(dpi));
        IntPtr tray = Native.FindWindowEx(Bar, IntPtr.Zero, Main ? "TrayNotifyWnd" : "ClockButton", null);
        if (tray != IntPtr.Zero && Native.GetWindowRect(tray, out rt) && (tall ? rt.T : rt.L) > start && (tall ? rt.T : rt.L) < finish) end = tall ? rt.T : rt.L;

        int gap = (int)(Cfg.GapPx * dpi);
        maxOffset = Math.Max(0, end - w - gap - start);
        minOffset = 0; // nigdy na zegar
        int off = Math.Max(minOffset, Math.Min(Offset, maxOffset));
        List<Rectangle> taken = new List<Rectangle>(Obstacles.Of(Bar));
        app.Neighbours(this, taken); // inne kawałki widgetu, którym ten ustępuje
        if (tall) taken = taken.ConvertAll(delegate(Rectangle t) { return new Rectangle(t.Y, t.X, t.Height, t.Width); });
        edge = end - gap;
        int at = Obstacles.Fit(edge - w - off, w, start, edge - w, taken, (int)(4 * dpi), (int)(12 * dpi));
        Rectangle r = tall ? new Rectangle(rb.L, at, across, w) : new Rectangle(at, rb.T, w, across);

        bool l = app.LightTaskbar();
        if (r != last || l != light || dpi != k) { last = r; light = l; k = dpi; Render(); }
        // okno przestawiamy tylko, gdy pasek faktycznie na nie wszedł
        Native.PT mid = new Native.PT { X = r.X + r.Width / 2, Y = r.Y + r.Height / 2 };
        if (Native.GetAncestor(Native.WindowFromPoint(mid), 2) != Handle) Raise();
    }
    public void Raise() // na wierzch, bez fokusu
    {
        if (ready && !hidden && !IsDisposed) Native.SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x1 | 0x2 | 0x10);
    }

    // Widget jest częścią paska: gdy paska nie widać (gra, film, autoukrywanie), jego też nie.
    // Sprawdzamy kilka punktów paska i pytamy Windows, czyje okno jest tam na wierzchu.
    bool Covered(Native.RECT rb)
    {
        int w = rb.R - rb.L, h = rb.B - rb.T;
        for (int i = 0; i < 5; i++)
        {
            int along = Math.Min((w < h ? h : w) * i / 4 + 2, (w < h ? h : w) - 3);
            Native.PT p = w < h ? new Native.PT { X = rb.L + w / 2, Y = rb.T + along } : new Native.PT { X = rb.L + along, Y = rb.T + h / 2 };
            if (Native.GetAncestor(Native.WindowFromPoint(p), 2) == Bar) return false;
        }
        return true;
    }

    public void Render()
    {
        if (last.Height <= 0 || !IsHandleCreated || IsDisposed) return;
        View v = Mine;
        if (Length(v, k) == 0) return;
        using (Bitmap b = tall ? Painter.DrawTall(last.Width, k, light, hover, v) : Painter.Draw(last.Height, k, light, hover, v)) Native.Push(Handle, b, last.Location);
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); overVoice = OverVoice(PointToClient(Cursor.Position)); hover = true; Render(); rest.Stop(); rest.Start(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; Render(); rest.Stop(); app.LeaveCard(); }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        rest.Stop();
        if (e.Button == MouseButtons.Right) app.HideCard();
        if (e.Button != MouseButtons.Left) return;
        dragging = true; moved = false; dragX = tall ? Cursor.Position.Y : Cursor.Position.X;
        dragOffset = Math.Max(minOffset, Math.Min(Offset, maxOffset));
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        bool voice = OverVoice(e.Location);
        if (!dragging && voice != overVoice) { overVoice = voice; app.LeaveCard(); rest.Stop(); rest.Start(); }
        if (!dragging) return;
        int d = dragX - (tall ? Cursor.Position.Y : Cursor.Position.X);
        if (!moved && Math.Abs(d) < 5) return;
        if (!moved) app.HideCard();
        moved = true;
        Offset = Math.Max(minOffset, Math.Min(dragOffset + d, maxOffset));
        Reposition();
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button == MouseButtons.Left)
        {
            dragging = false;
            if (moved) { Offset = edge - (tall ? last.Bottom : last.Right); Cfg.Save(); Reposition(); } // zapamiętujemy to miejsce, które widać
            else app.Click(this, Spot, k, light, overVoice);
        }
        else if (e.Button == MouseButtons.Right)
        {
            app.OpenPanel(last, k, -1);
        }
    }
    protected override void Dispose(bool d) { if (d) { rest.Dispose(); app.HideCard(this); } base.Dispose(d); }
}

// Dane, menu i lista okienek na wszystkich ekranach.
// Szyfrowanie klucza autora hasłem: PBKDF2, AES-256-CBC i HMAC-SHA256.
static class Vault
{
    const int Rounds = 200000;
    static byte[] Join(params byte[][] parts) { using (MemoryStream m = new MemoryStream()) { foreach (byte[] p in parts) m.Write(p, 0, p.Length); return m.ToArray(); } }
    static byte[] Cut(byte[] b, int from, int n) { byte[] r = new byte[n]; Array.Copy(b, from, r, 0, n); return r; }
    static byte[] Stretch(string pass, byte[] salt) { using (Rfc2898DeriveBytes d = new Rfc2898DeriveBytes(pass, salt, Rounds)) return d.GetBytes(64); }
    static byte[] Seal(byte[] keys, byte[] data) { using (HMACSHA256 h = new HMACSHA256(Cut(keys, 32, 32))) return h.ComputeHash(data); }

    public static string Close(string text, string pass)
    {
        byte[] salt = new byte[16], iv = new byte[16];
        using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider()) { rng.GetBytes(salt); rng.GetBytes(iv); }
        byte[] keys = Stretch(pass, salt), plain = Encoding.UTF8.GetBytes(text), body;
        using (RijndaelManaged a = new RijndaelManaged { KeySize = 256, BlockSize = 128, Mode = CipherMode.CBC, Padding = PaddingMode.PKCS7 })
        using (ICryptoTransform t = a.CreateEncryptor(Cut(keys, 0, 32), iv)) body = Join(salt, iv, t.TransformFinalBlock(plain, 0, plain.Length));
        return Convert.ToBase64String(Join(body, Seal(keys, body)));
    }
    public static string Open(string data, string pass) // null = złe hasło albo zmieniony plik
    {
        byte[] all;
        try { all = Convert.FromBase64String(data.Trim()); }
        catch (FormatException) { throw new InvalidOperationException("Plik z kluczem jest uszkodzony. Użyj kopii."); }
        if (all.Length < 80) throw new InvalidOperationException("Plik z kluczem jest uszkodzony. Użyj kopii.");
        byte[] body = Cut(all, 0, all.Length - 32), keys = Stretch(pass, Cut(all, 0, 16)), seal = Seal(keys, body);
        int diff = 0;
        for (int i = 0; i < 32; i++) diff |= seal[i] ^ all[body.Length + i];
        if (diff != 0) return null;
        using (RijndaelManaged a = new RijndaelManaged { KeySize = 256, BlockSize = 128, Mode = CipherMode.CBC, Padding = PaddingMode.PKCS7 })
        using (ICryptoTransform t = a.CreateDecryptor(Cut(keys, 0, 32), Cut(body, 16, 16))) return Encoding.UTF8.GetString(t.TransformFinalBlock(body, 32, body.Length - 32));
    }
}

// ---- aktualizacje ----
// Nowa wersja leży w repozytorium na GitHubie: FiveMWidget.exe i wersja.txt (numer, skrót SHA-256, podpis).
// Instalujemy wyłącznie plik podpisany kluczem autora i nowszy od obecnego.
class Release { public Version Number; public string Hash; }
static class Updater
{
    const string FileName = "FiveMWidget.exe", AfterUpdate = "--po-aktualizacji", RolledBack = "--wycofano=", Signal = "FiveMWidget_dziala";
    const int MaxBytes = 30 * 1024 * 1024, StartWaitMs = 45000;
    public static bool Ready { get { return Cfg.UpdateUrl != "" && Cfg.UpdateKey != ""; } }
    public static Version Current { get { Version v = typeof(Updater).Assembly.GetName().Version; return new Version(v.Major, v.Minor, v.Build); } }
    public static bool JustUpdated;
    static string exe, fresh;                       // plik programu i pobrana, sprawdzona nowa wersja
    static string Old { get { return exe + ".poprzedni"; } }

    static byte[] Message(string version, string hash) { return Encoding.ASCII.GetBytes("FiveMWidget\n" + version + "\n" + hash); }
    static string Hash(byte[] data) { using (SHA256Managed h = new SHA256Managed()) return BitConverter.ToString(h.ComputeHash(data)).Replace("-", "").ToLowerInvariant(); }

    // Zwraca null, jeśli podpis się nie zgadza albo plik jest uszkodzony.
    public static Release Parse(string text, string key)
    {
        Dictionary<string, string> v = new Dictionary<string, string>();
        foreach (string line in text.Split('\n'))
        {
            int eq = line.IndexOf('=');
            if (eq > 0) v[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
        }
        string ver, hash, sig;
        Version n;
        if (!v.TryGetValue("wersja", out ver) || !v.TryGetValue("sha256", out hash) || !v.TryGetValue("podpis", out sig) || !Version.TryParse(ver, out n) || n.ToString() != ver || n.Build < 0 || n.Revision >= 0) return null;
        try
        {
            using (RSACryptoServiceProvider rsa = new RSACryptoServiceProvider())
            {
                rsa.PersistKeyInCsp = false;
                rsa.FromXmlString(key);
                return rsa.VerifyData(Message(ver, hash), "SHA256", Convert.FromBase64String(sig)) ? new Release { Number = n, Hash = hash } : null;
            }
        }
        catch (FormatException) { return null; }
        catch (CryptographicException) { return null; }
    }

    static byte[] Download(string file, int max, Action<int> progress = null)
    {
        HttpWebRequest q = (HttpWebRequest)WebRequest.Create(Cfg.UpdateUrl + file);
        q.Timeout = q.ReadWriteTimeout = 30000;
        q.UserAgent = "FiveMWidget/" + Current;
        using (WebResponse a = q.GetResponse())
        using (Stream s = a.GetResponseStream())
        {
            if (progress == null || a.ContentLength <= 0 || a.ContentLength > max) return Fetcher.ReadLimited(s, max, 300000);
            byte[] all = new byte[a.ContentLength], part = new byte[16384];
            int got = 0, shown = -1;
            System.Diagnostics.Stopwatch t = System.Diagnostics.Stopwatch.StartNew();
            while (got < all.Length)
            {
                int n = s.Read(part, 0, Math.Min(part.Length, all.Length - got));
                if (n <= 0) throw new IOException("Pobieranie przerwane");
                if (t.ElapsedMilliseconds > 300000) throw new IOException("Odpowiedź trwa za długo");
                Array.Copy(part, 0, all, got, n);
                got += n;
                int now = (int)(100L * got / all.Length);
                if (now != shown) progress(shown = now);
            }
            return all;
        }
    }

    // Oba w tle. Check: jest coś nowszego? Zwraca null, gdy nie ma. Get: pobiera i sprawdza plik.
    public static Release Check(bool byHand)
    {
        Release r = Parse(Encoding.UTF8.GetString(Download("wersja.txt", 8192)), Cfg.UpdateKey);
        if (r == null) throw new InvalidOperationException("Aktualizacja odrzucona: zły podpis");
        return r.Number <= Current || (!byHand && r.Number.ToString() == Cfg.SkipVersion) ? null : r;
    }
    public static void Get(Release r, Action<int> progress = null)
    {
        exe = Application.ExecutablePath;
        string file = exe + ".nowy";
        byte[] data = Download(FileName, MaxBytes, progress);
        if (Hash(data) != r.Hash) throw new InvalidOperationException("Pobrany plik nie zgadza się z podpisem. Spróbuj za kilka minut");
        File.WriteAllBytes(file, data);
        fresh = file;
    }

    // Po zamknięciu okien: podmiana pliku, start nowej wersji i powrót do starej, jeśli nowa nie ruszy.
    public static void Finish()
    {
        if (fresh == null) return;
        string version = "";
        bool swapped = false;
        try
        {
            version = System.Reflection.AssemblyName.GetAssemblyName(fresh).Version.ToString(3);
            Retry(delegate { File.Delete(Old); });
            Retry(delegate { File.Move(exe, Old); });
            swapped = true;
            Retry(delegate { File.Move(fresh, exe); });
            using (EventWaitHandle ok = new EventWaitHandle(false, EventResetMode.ManualReset, Signal))
            using (Process p = Start(AfterUpdate))
            {
                for (int t = 0; t < StartWaitMs && !p.HasExited; t += 250)
                    if (ok.WaitOne(250)) return;
                if (!p.HasExited) { p.Kill(); p.WaitForExit(5000); }
            }
            Cfg.Log("Wersja " + version + " nie uruchomiła się, wracam do poprzedniej");
        }
        catch (Exception e) { Cfg.Log("Aktualizacja nieudana: " + e.Message); }
        try
        {
            if (swapped)
            {
                Retry(delegate { File.Delete(exe); });
                Retry(delegate { File.Move(Old, exe); });
            }
        }
        catch (Exception e) { Cfg.Log(e); }
        try { using (Start(RolledBack + version)) { } }
        catch (Exception e) { Cfg.Log(e); }
    }
    static Process Start(string args) { return Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(exe) }); }
    static void Retry(MethodInvoker act) // antywirus potrafi na chwilę zablokować świeży plik
    {
        for (int i = 0; ; i++)
            try { act(); return; }
            catch (Exception e) { if (i >= 10 || !(e is IOException || e is UnauthorizedAccessException)) throw; Thread.Sleep(300); }
    }

    public static void ReadArgs(string[] args)
    {
        foreach (string a in args)
        {
            if (a == AfterUpdate) { JustUpdated = true; Cfg.Log("Zaktualizowano do wersji " + Current); }
            if (a.StartsWith(RolledBack)) { Cfg.SkipVersion = a.Substring(RolledBack.Length); Cfg.Save(); }
        }
    }
    public static void TellItWorks()
    {
        try { using (EventWaitHandle ok = EventWaitHandle.OpenExisting(Signal)) ok.Set(); }
        catch (WaitHandleCannotBeOpenedException) { }
        catch (Exception e) { Cfg.Log(e); }
    }
    public static void CleanUp()
    {
        foreach (string f in new[] { ".poprzedni", ".nowy" })
            try { File.Delete(Application.ExecutablePath + f); }
            catch (Exception) { } // jeszcze zajęty, usuniemy następnym razem
    }

    // ---- dla autora: FiveMWidget.exe --klucz oraz --podpisz ----
    static string KeyFile { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "FiveMWidget-klucz", "klucz-prywatny.dat"); } }
    static string OpenKeyFile { get { return Path.Combine(Path.GetDirectoryName(KeyFile), "KLUCZ PRYWATNY - nie wysylaj nikomu.xml"); } } // dawny plik bez hasła
    public static bool AuthorTools(string[] args)
    {
        bool key = Array.IndexOf(args, "--klucz") >= 0, sign = Array.IndexOf(args, "--podpisz") >= 0, prem = Array.IndexOf(args, "--premium") >= 0;
        if (!key && !sign && !prem) return false;
        Native.DpiAware();
        if (prem) { MakePremium(); return true; }
        try
        {
            using (RSACryptoServiceProvider rsa = new RSACryptoServiceProvider(3072))
            {
                rsa.PersistKeyInCsp = false;
                if (File.Exists(KeyFile)) // istniejącego klucza nigdy nie nadpisujemy
                {
                    if (!Unlock(rsa)) return true;
                }
                else if (File.Exists(OpenKeyFile))
                {
                    rsa.FromXmlString(File.ReadAllText(OpenKeyFile));
                    if (!Protect(rsa)) return true;
                    File.Delete(OpenKeyFile); // dopiero gdy zaszyfrowany plik da się odczytać
                }
                else if (sign) throw new InvalidOperationException("Nie ma klucza. Najpierw uruchom klucz.bat.");
                else { Directory.CreateDirectory(Path.GetDirectoryName(KeyFile)); if (!Protect(rsa)) return true; }
                string open = rsa.ToXmlString(false);
                if (key)
                {
                    string f = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "klucz-publiczny.txt");
                    File.WriteAllText(f, open);
                    Say("Klucz jest gotowy", "Plik klucz-publiczny.txt (obok programu) możesz wysyłać każdemu.\n\nKlucz prywatny leży w folderze Dokumenty\\FiveMWidget-klucz. Nie wysyłaj go nikomu i zrób jego kopię, np. na pendrive.");
                    return true;
                }
                if (Cfg.UpdateKey != "" && Cfg.UpdateKey != open) throw new InvalidOperationException("Ten klucz nie pasuje do klucza wpisanego w programie. Widgety odrzuciłyby taką aktualizację.");
                string hash = Hash(File.ReadAllBytes(Application.ExecutablePath)), ver = Current.ToString();
                string text = "wersja=" + ver + "\nsha256=" + hash + "\npodpis=" + Convert.ToBase64String(rsa.SignData(Message(ver, hash), "SHA256")) + "\n";
                if (Parse(text, open) == null) throw new InvalidOperationException("Podpis się nie zgadza.");
                File.WriteAllText(Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "wersja.txt"), text);
                Say("Wersja " + ver + " podpisana", "Podpis jest w pliku wersja.txt. Na GitHub trafiają dwa pliki: FiveMWidget.exe i wersja.txt.");
            }
        }
        catch (Exception e) { Say("Nie udało się", e.Message); }
        return true;
    }
    // Dla autora: wystawienie kodu premium dla numeru komputera podanego przez znajomego.
    static void MakePremium()
    {
        try
        {
            string machine = PromptWindow.Ask("Kod premium", "Wklej numer komputera, który przysłał Ci znajomy.", "9F3A-1C77-20BE");
            if (machine == null) return;
            string days = PromptWindow.Ask("Na jak długo", "Ile dni ma działać? Wpisz 0, żeby kod był na zawsze.", "30");
            if (days == null) return;
            int d;
            if (!int.TryParse(days.Trim(), out d) || d < 0) { Say("Nie udało się", "Podaj liczbę dni (0 = na zawsze)."); return; }
            using (RSACryptoServiceProvider rsa = new RSACryptoServiceProvider(3072))
            {
                rsa.PersistKeyInCsp = false;
                if (!File.Exists(KeyFile)) throw new InvalidOperationException("Nie ma klucza. Najpierw uruchom klucz.bat.");
                if (!Unlock(rsa, "Podaj hasło do klucza, żeby wystawić kod premium.")) return;
                string expiry = d == 0 ? "0" : DateTime.Now.Date.AddDays(d).ToString("yyyy-MM-dd");
                string code = Premium.Make(rsa, machine, expiry);
                string f = Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "kod-premium.txt");
                File.WriteAllText(f, "Numer komputera: " + machine.Trim().ToUpperInvariant() + "\nWazny: " + (d == 0 ? "na zawsze" : "do " + expiry) + "\n\n" + code + "\n");
                try { Clipboard.SetText(code); } catch (Exception e) { Cfg.Log(e); }
                Say("Kod premium gotowy", "Kod jest w schowku i w pliku kod-premium.txt obok programu.\n\nWyślij go osobie o numerze " + machine.Trim().ToUpperInvariant() + ".");
            }
        }
        catch (Exception e) { Say("Nie udało się", e.Message); }
    }
    static bool Unlock(RSACryptoServiceProvider rsa) { return Unlock(rsa, "Podaj hasło do klucza, żeby podpisać wersję " + Current + "."); }
    static bool Unlock(RSACryptoServiceProvider rsa, string note)
    {
        string data = File.ReadAllText(KeyFile);
        for (; ; )
        {
            string pass = PasswordWindow.Ask("Hasło do klucza", note, false);
            if (pass == null) return false;
            string xml = Vault.Open(data, pass);
            if (xml != null) { rsa.FromXmlString(xml); return true; }
            note = "Złe hasło. Spróbuj jeszcze raz.";
        }
    }
    static bool Protect(RSACryptoServiceProvider rsa)
    {
        string pass = PasswordWindow.Ask("Ustaw hasło do klucza", "Od teraz podpisywanie będzie wymagać tego hasła. Zapisz je w bezpiecznym miejscu: nie da się go odzyskać, a bez niego nie wydasz kolejnej aktualizacji.", true);
        if (pass == null) return false;
        string xml = rsa.ToXmlString(true), part = KeyFile + ".nowy";
        File.WriteAllText(part, Vault.Close(xml, pass));
        if (Vault.Open(File.ReadAllText(part), pass) != xml) throw new InvalidOperationException("Nie udało się zapisać klucza z hasłem. Dawny plik zostaje bez zmian.");
        File.Move(part, KeyFile);
        return true;
    }
    static void Say(string title, string s) { Notice.Show(new Look(false), title, s, "OK", null, title == "Nie udało się"); }
}

class App : ApplicationContext
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    readonly System.Windows.Forms.Timer place = new System.Windows.Forms.Timer { Interval = Slow };
    readonly System.Windows.Forms.Timer poll = new System.Windows.Forms.Timer { Interval = Cfg.Refresh * 1000 };
    readonly System.Windows.Forms.Timer power = new System.Windows.Forms.Timer { Interval = Cfg.BatterySeconds * 1000 };
    readonly System.Windows.Forms.Timer mouse = new System.Windows.Forms.Timer { Interval = Cfg.UsbSeconds * 1000 };
    readonly System.Windows.Forms.Timer plug = new System.Windows.Forms.Timer { Interval = 500 };
    List<Battery> bats = new List<Battery>();
    int scanning;
    readonly Native.WinEvent hook; // referencja, żeby GC nie zwolnił delegata
    Status st;
    int fails, request;
    readonly Control ui = new Control();        // do powrotu na wątek okien
    readonly List<Strip> strips = new List<Strip>();
    public View View = new View();
    public static App Current;

    public App()
    {
        ui.CreateControl();
        IntPtr force = ui.Handle;

        place.Tick += delegate
        {
            if (place.Interval != Slow && Environment.TickCount - fastUntil > 0) place.Interval = Slow;
            Sync();
        };
        poll.Tick += delegate { if (Active) Poll(); };
        motion.Tick += delegate { MotionTick(); };
        power.Tick += delegate { if (Active) ScanBatteries(); };
        mouse.Tick += delegate { CountUsage(); if (Active) CheckMouse(); };
        plug.Tick += delegate { if (scanning == 0) { plug.Stop(); CheckMouse(); } };
        hook = OnWindowsEvent;
        Native.SetWinEventHook(3, 3, IntPtr.Zero, hook, 0, 0, 0); // zmiana aktywnego okna

        FirstAutostart();
        RepairAutostart();
        DcStore.Load();
        DcView.AvatarArrived = VoiceDraw;
        voiceMotion.Tick += delegate { VoiceTick(); };
        voiceAway.Tick += delegate { VoiceAway(); };
        Changed();
        StartVoice(false);
        place.Start();
        look.Tick += delegate
        {
            if (!lookSoon && Environment.TickCount - lookedAt < 15000) return; // bez zmiany okna wystarczy raz na jakiś czas
            LookAround();
        };
        look.Start();
        keys.Tick += delegate { Shortcuts(); };
        KeysChanged();
        poll.Start();
        power.Start();
        mouse.Start();
        ScanBatteries();
        if (Cfg.ShowServer && Cfg.Server == "") ui.BeginInvoke((MethodInvoker)AskServer); else Poll();

        updates.Tick += delegate
        {
            if (updates.Interval == 5000) {
                Updater.TellItWorks();
                updates.Interval = 25000;
                if (Updater.JustUpdated && Cfg.Changes.Length > 0) new Toast(new Look(LightTaskbar()), Native.Scale(Native.FindWindow("Shell_TrayWnd", null)), "Zaktualizowano do " + Updater.Current, Cfg.Changes).Show();
                return;
            } // działamy od 5 sekund
            Updater.CleanUp();
            updates.Interval = Cfg.UpdateMinutes * 60000;
            if (Cfg.AutoUpdate) CheckUpdate(false);
        };
        updates.Start();
        install.Tick += delegate { if (!Busy) { install.Stop(); SaveUsage(); HideCard(); ExitThread(); } }; // resztę robi Updater.Finish
    }

    // ---- aktualizacje ----
    readonly System.Windows.Forms.Timer updates = new System.Windows.Forms.Timer { Interval = 5000 };
    readonly System.Windows.Forms.Timer install = new System.Windows.Forms.Timer { Interval = 2000 };
    readonly int startedAt = Environment.TickCount;
    bool checking;
    // nie przerywamy gry, otwartego panelu, pytania ani oglądanej karty
    bool Busy { get { return !Visible || Native.FullScreenApp() || asking || updateWindow != null || (panel != null && panel.WindowState != FormWindowState.Minimized) || card != null || scanning != 0; } }
    DateTime later = DateTime.MinValue;       // po „Później” samoczynna aktualizacja czeka dobę
    void CheckUpdate(bool byHand)
    {
        if (byHand) { ManualUpdate(); return; }
        if (!Updater.Ready || checking || install.Enabled || updateWindow != null || DateTime.Now < later) return;
        Release found = null;
        Background(delegate { found = Updater.Check(false); if (found != null) Updater.Get(found); }, delegate(string error)
        {
            if (error == null && found != null) install.Start(); // samoczynnie: bez pytania
        });
    }

    UpdateWindow updateWindow;
    void ManualUpdate()
    {
        if (!Updater.Ready) return;
        if (updateWindow != null) { updateWindow.Activate(); return; }
        UpdateWindow w = updateWindow = new UpdateWindow(new Look(LightTaskbar()), Native.Scale(Native.FindWindow("Shell_TrayWnd", null)));
        w.FormClosed += delegate { updateWindow = null; w.Dispose(); };
        if (install.Enabled) { install.Stop(); Restart(w); w.Show(); return; } // już pobrana w tle
        if (checking) { w.Step("Chwila", "Właśnie sprawdzam w tle. Spróbuj za kilka sekund.", -2, false, false, "OK"); w.Show(); return; }
        w.Step("Sprawdzam", "Pytam GitHuba o nową wersję.", -1, false, false, null, null, "Anuluj");
        w.Show();
        Release found = null;
        Background(delegate { found = Updater.Check(true); }, delegate(string error)
        {
            if (w.IsDisposed) return; // zamknięte w trakcie
            if (error != null) w.Step("Nie udało się sprawdzić", error, -2, false, true, "OK");
            else if (found == null) w.Step("Wszystko aktualne", "Masz najnowszą wersję " + Updater.Current + ".", -2, false, false, "OK");
            else w.Step("Jest nowa wersja " + found.Number, "Masz " + Updater.Current + ". Widget zniknie na chwilę i uruchomi się ponownie. Ustawienia zostaną.", -2, false, false,
                "Aktualizuj teraz", delegate { Download(w, found); }, "Później");
        });
    }
    void Download(UpdateWindow w, Release r)
    {
        if (checking) return;
        const string body = "Nie wyłączaj komputera. Stara wersja zostaje, dopóki nowa nie ruszy.";
        w.Step("Pobieram " + r.Number, body, 0, true);
        Background(delegate
        {
            Updater.Get(r, delegate(int percent)
            {
                Post(delegate { if (w.IsDisposed || !checking) return; if (percent < 100) w.Step("Pobieram " + r.Number, body, percent, true); else w.Step("Sprawdzam plik", body, 100, true); });
            });
        }, delegate(string error)
        {
            if (error != null) w.Step("Aktualizacja się nie udała", error + ". Zostaje obecna wersja.", -2, false, true, "OK");
            else Restart(w);
        });
    }
    // Zapisujemy, co trzeba, zamykamy okna; podmianę pliku i powrót do starej wersji robi Updater.Finish.
    void Restart(UpdateWindow w)
    {
        w.Step("Uruchamiam ponownie", "Za chwilę widget wróci w nowej wersji.", -1, true);
        System.Windows.Forms.Timer go = new System.Windows.Forms.Timer { Interval = 1800 };
        go.Tick += delegate
        {
            go.Dispose();
            w.Unlock(); w.Close();
            ClosePanel(); HideCard(); SaveUsage(); ExitThread();
        };
        go.Start();
    }
    void Tell(string title, string text, bool bad = true)
    {
        if (asking) return;
        asking = true;
        try { Notice.Show(new Look(LightTaskbar()), title, text, "OK", null, bad); }
        finally { asking = false; }
    }
    void Background(MethodInvoker work, Action<string> done)
    {
        checking = true;
        ThreadPool.QueueUserWorkItem(delegate
        {
            string error = null;
            try { work(); }
            catch (Exception e) { error = e.Message; Cfg.Log("Aktualizacja: " + e.Message); }
            ui.BeginInvoke((MethodInvoker)delegate { checking = false; done(error); });
        });
    }

    // ---- oszczędzanie: zwykle czekamy na zdarzenia Windows, a sami zaglądamy raz na sekundę ----
    const int Slow = 1000, Fast = 150;
    int fastUntil, lastSync, lastPoll, lastScan;
    readonly List<IntPtr> barHooks = new List<IntPtr>();
    bool wasVisible = true;
    bool Visible { get { return strips.Exists(delegate(Strip s) { return !s.Hidden; }); } }

    bool Active { get { return Cfg.InGame || Visible; } } // czy w tej chwili pobierać dane

    void OnWindowsEvent(IntPtr h, uint ev, IntPtr hwnd, int obj, int child, uint thread, uint time)
    {
        if (ev != 3 && (obj != 0 || !strips.Exists(delegate(Strip s) { return s.Bar == hwnd; }))) return;
        // przez chwilę po zmianie okna sprawdzamy częściej, bo gra najpierw się pojawia, a potem rozciąga na ekran
        fastUntil = Environment.TickCount + 1500;
        if (ev == 3) lookSoon = true;
        if (place.Interval != Fast) place.Interval = Fast;
        if (Environment.TickCount - lastSync > 40) Sync();
    }

    // zdarzenia samych pasków zadań: pokazanie, ukrycie, przesunięcie
    void HookBars()
    {
        foreach (IntPtr h in barHooks) Native.UnhookWinEvent(h);
        barHooks.Clear();
        List<uint> seen = new List<uint>();
        foreach (Strip s in strips)
        {
            uint pid, tid = Native.GetWindowThreadProcessId(s.Bar, out pid);
            if (tid == 0 || seen.Contains(tid)) continue;
            seen.Add(tid);
            barHooks.Add(Native.SetWinEventHook(0x8002, 0x8004, IntPtr.Zero, hook, pid, tid, 0));
            barHooks.Add(Native.SetWinEventHook(0x800B, 0x800B, IntPtr.Zero, hook, pid, tid, 0));
        }
    }

    bool light; int lightAt; bool lightKnown;
    public bool LightTaskbar() // jasny czy ciemny motyw, sprawdzany co 5 sekund
    {
        if (lightKnown && Environment.TickCount - lightAt < 5000) return light;
        lightKnown = true; lightAt = Environment.TickCount;
        try
        {
            object v = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "SystemUsesLightTheme", 0);
            light = v is int && (int)v == 1;
        }
        catch (Exception) { light = false; }
        return light;
    }

    // ---- okienka: po jednym na każdy pasek zadań ----
    bool syncing;
    public void Neighbours(Strip self, List<Rectangle> taken)
    {
        foreach (Strip s in strips)
            if (s != self && s.Bar == self.Bar && !s.Hidden && s.Rank > self.Rank) taken.Add(s.Where);
    }
    readonly System.Windows.Forms.Timer look = new System.Windows.Forms.Timer { Interval = 3000 };
    bool lookSoon = true; // zmieniło się aktywne okno: na pasku mogła przybyć albo ubyć ikona
    int lookedAt;
    void LookAround() // gdzie są ikony paska
    {
        if (!Visible || Native.FullScreenApp()) return;
        lookSoon = false; lookedAt = Environment.TickCount;
        List<IntPtr> bars = new List<IntPtr>();
        foreach (Strip s in strips) if (!bars.Contains(s.Bar)) bars.Add(s.Bar);
        Obstacles.Refresh(bars.ToArray(), delegate { Post(Sync); });
    }

    void Sync()
    {
        if (syncing) return; // tworzenie okna potrafi wywołać Sync ponownie
        syncing = true;
        lastSync = Environment.TickCount;
        bool changed = false;
        try
        {
            IntPtr main = Native.FindWindow("Shell_TrayWnd", null);
            List<IntPtr> bars = new List<IntPtr>();
            if (main != IntPtr.Zero) bars.Add(main);
            IntPtr b = IntPtr.Zero;
            while (Cfg.AllScreens && bars.Count < 16 && (b = Native.FindWindowEx(IntPtr.Zero, b, "Shell_SecondaryTrayWnd", null)) != IntPtr.Zero) bars.Add(b);

            int[] parts = Cfg.Split ? new[] { 1, 2, 3 } : new[] { 0 };
            foreach (Strip s in strips.ToArray())
                if (s.IsDisposed || !bars.Contains(s.Bar) || Array.IndexOf(parts, s.Part) < 0) { strips.Remove(s); s.Dispose(); changed = true; } // odłączony monitor albo restart explorera
            foreach (IntPtr bar in bars)
                foreach (int part in parts)
                    if (!strips.Exists(delegate(Strip s) { return s.Bar == bar && s.Part == part; }))
                    {
                        Strip s = new Strip(this, bar, bar == main, part);
                        strips.Add(s);
                        s.Show();
                        changed = true;
                    }
            if (changed) HookBars();
            List<Strip> order = new List<Strip>(strips);
            order.Sort(delegate(Strip a, Strip c) { return c.Rank - a.Rank; });
            foreach (Strip s in order) s.Reposition();

            // w grze nic nie pobieramy (chyba że włączono „Odświeżaj też w grze”); po powrocie odświeżamy, jeśli dane są stare
            bool vis = Visible;
            if (vis && !wasVisible)
            {
                if (Environment.TickCount - lastPoll > RefreshNow * 1000) Poll();
                if (Environment.TickCount - lastScan > Cfg.BatterySeconds * 1000) ScanBatteries();
            }
            wasVisible = vis;
        }
        finally { syncing = false; }
    }

    readonly System.Windows.Forms.Timer motion = new System.Windows.Forms.Timer();
    void StartRoll(View was, View v)
    {
        int a, b;
        if (was.Big == v.Big) { v.Roll = was.Roll; return; } // np. zmiana baterii w trakcie animacji
        if (!Motion.On || !Visible || Native.FullScreenApp() || !int.TryParse(was.Big, out a) || !int.TryParse(v.Big, out b)) return;
        v.Roll = new Roll { Old = was.Big, Up = b > a };
        motion.Interval = Motion.Frame;
        motion.Start();
    }
    void MotionTick()
    {
        Roll r = View.Roll;
        if (r == null || !r.Alive) { motion.Stop(); View.Roll = null; }
        else if (!r.Rolling) motion.Interval = 2 * Motion.Frame; // sam kolor nie potrzebuje tylu klatek
        foreach (Strip s in strips) if (!s.Hidden) s.Render();
        if (panel != null) panel.PreviewChanged();
    }

    void Changed()
    {
        Current = this;
        View v = MakeView(Cfg.Server, st, Shown());
        bool same = v.Sign() == View.Sign();
        StartRoll(View, v);
        View = v;
        PaintCard();
        if (panel != null) panel.Invalidate();
        if (same && strips.Count > 0) return; // te same liczby, nie ma co rysować
        Sync();
        foreach (Strip s in strips) if (!s.Hidden) s.Render();
    }

    // ---- Discord ----
    DcLink voiceLink; int voiceGen;
    readonly System.Windows.Forms.Timer voiceMotion = new System.Windows.Forms.Timer { Interval = 45 };
    public void StartVoice(bool byHand)
    {
        StopVoice();
        if (!DcStore.Show || DcStore.Id == "" || DcStore.Secret == "") return;
        int gen = ++voiceGen;
        DcView.Status = "Łączę z Discordem";
        voiceLink = new DcLink(byHand, delegate(DcState st)
        {
            Post(delegate
            {
                if (gen != voiceGen) return;
                DcView.Set(st);
                VoiceDraw();
                if (DcView.Moving()) voiceMotion.Start();
                if (panel != null) panel.Invalidate();
            });
        });
    }
    void StopVoice()
    {
        voiceGen++;
        if (voiceLink != null) { voiceLink.Stop(); voiceLink = null; }
        DcView.Clear();
        VoiceDraw();
    }
    void VoiceDraw()
    {
        foreach (Strip s in strips) if (!s.Hidden) { s.Reposition(); s.Render(); }
        if (card != null && cardVoice) PaintCard();
    }
    void VoiceTick()
    {
        bool more = DcView.Moving(), sliding = DcView.Sliding();
        if (sliding || wasSliding) VoiceDraw(); // ktoś wchodzi albo wychodzi: zmienia się szerokość
        else // samo pulsowanie obwódki: tylko przerysowanie w miejscu
        {
            foreach (Strip s in strips) if (!s.Hidden) s.Render();
            if (card != null && cardVoice) PaintCard();
        }
        wasSliding = sliding;
        if (!more) voiceMotion.Stop();
    }
    bool wasSliding;

    // lista z Discorda: przyciski i suwaki
    readonly System.Windows.Forms.Timer voiceAway = new System.Windows.Forms.Timer { Interval = 120 };
    int awayTicks, sentAt;
    bool? micBeforeDeaf; // stan mikrofonu sprzed wyciszenia słuchawek z widgetu
    void ToggleMic() // jak w Discordzie: przy wyłączonych słuchawkach mikrofon włącza jedno i drugie
    {
        micBeforeDeaf = null;
        voiceLink.Mute(DcView.SelfDeaf ? false : !DcView.SelfMute, false);
    }
    void ToggleHead()
    {
        if (!DcView.SelfDeaf) { micBeforeDeaf = DcView.SelfMute; voiceLink.Mute(true, true); } // słuchawki wyciszają też mikrofon
        else { voiceLink.Mute(micBeforeDeaf ?? DcView.SelfMute, false); micBeforeDeaf = null; } // wraca to, co było
    }
    // Skróty tylko podglądamy (nie przejmujemy klawisza), więc w grze działa on nadal jak zwykle.
    readonly System.Windows.Forms.Timer keys = new System.Windows.Forms.Timer { Interval = 30 };
    bool micDown, headDown;
    public void KeysChanged() { keys.Enabled = Cfg.KeyMic != 0 || Cfg.KeyHead != 0; } // bez skrótów nic nie sprawdzamy
    void Shortcuts()
    {
        bool mic = Hotkeys.Held(Cfg.KeyMic), head = Hotkeys.Held(Cfg.KeyHead);
        if (mic && head) // „M” i „Ctrl+M” naraz: liczy się dokładniejszy
        {
            if (Cfg.KeyMic >> 8 > 0 && Cfg.KeyHead >> 8 == 0) head = false;
            if (Cfg.KeyHead >> 8 > 0 && Cfg.KeyMic >> 8 == 0) mic = false;
        }
        if (voiceLink != null && DcView.CanControl && !Hotkeys.Setting)
        {
            if (mic && !micDown) ToggleMic();
            if (head && !headDown) ToggleHead();
        }
        micDown = mic; headDown = head;
    }
    void VoiceMouse()
    {
        card.Pressed = delegate(PointF p)
        {
            string hit = state.At(p);
            if (voiceLink == null || hit == "") return;
            if (hit == "mic") ToggleMic();
            else if (hit == "head") ToggleHead();
            else { DcView.Dragged = hit.Substring(1); SetVolume(p, true); }
        };
        card.Moved = delegate(PointF p)
        {
            if (card == null) return;
            if (DcView.Dragged != "") { SetVolume(p, false); return; }
            string hot = state.At(p);
            if (hot == state.Hot) return;
            state.Hot = hot;
            card.Cursor = hot == "" ? Cursors.Default : Cursors.Hand;
            PaintCard();
        };
        card.Clicked = delegate(PointF p)
        {
            if (DcView.Dragged == "") return;
            SetVolume(p, true);
            DcView.Dragged = "";
            PaintCard();
        };
        awayTicks = 0;
        voiceAway.Start();
    }
    void SetVolume(PointF p, bool now)
    {
        int v = DcView.VolumeAt(p.X, cardK);
        DcView.DraggedTo = v;
        DcUser u = DcView.People.Find(delegate(DcUser o) { return o.Id == DcView.Dragged; });
        if (u == null) return;
        u.Volume = v;
        if (voiceLink != null && (now || Environment.TickCount - sentAt > 90)) { sentAt = Environment.TickCount; voiceLink.Volume(u.Id, v); }
        PaintCard();
    }
    void VoiceAway() // zamyka listę, gdy mysz odjedzie i od awatarów, i od listy
    {
        if (card == null || !cardVoice) { voiceAway.Stop(); return; }
        if (state.Pinned || DcView.Dragged != "") { awayTicks = 0; return; }
        Point m = Cursor.Position;
        Rectangle list = card.Bounds, bar = Rectangle.Inflate(cardAt, 4, 14);
        if (list.Contains(m) || bar.Contains(m)) awayTicks = 0;
        else if (++awayTicks >= 3) HideCard();
    }

    // ---- panel zarządzania ----
    PanelWindow panel;
    void OpenPanel(int tab) { OpenPanel(Screen.PrimaryScreen.Bounds, Native.Scale(Native.FindWindow("Shell_TrayWnd", null)), tab); }
    public void OpenPanel(Rectangle at, float k, int tab)
    {
        HideCard();
        if (panel == null)
        {
            panel = new PanelWindow(this, new Look(LightTaskbar()), k, Screen.FromRectangle(at).WorkingArea, tab);
            // przy przełączaniu okien pasek zadań potrafi wejść na widget, więc od razu go podnosimy
            panel.Activated += delegate { RaiseStrips(); };
            panel.Deactivate += delegate { RaiseStrips(); };
            panel.FormClosed += delegate { RaiseStrips(); PanelWindow p = panel; panel = null; if (p != null) ui.BeginInvoke((MethodInvoker)p.Dispose); };
            panel.Show();
        }
        else
        {
            if (tab >= 0) panel.ShowTab(tab);
            if (panel.WindowState == FormWindowState.Minimized) panel.WindowState = FormWindowState.Normal;
        }
        Native.SetForegroundWindow(panel.Handle);
        panel.Activate();
    }
    void RaiseStrips() { Post(delegate { foreach (Strip s in strips) s.Raise(); }); }
    public void PickCustomFont()
    {
        try
        {
            using (OpenFileDialog d = new OpenFileDialog { Title = "Wybierz plik czcionki (.ttf lub .otf)", Filter = "Czcionki (*.ttf;*.otf)|*.ttf;*.otf" })
            {
                if (Faces.HasCustom) d.InitialDirectory = Path.GetDirectoryName(Faces.CustomPath);
                if (d.ShowDialog() != DialogResult.OK) return;
                string dst = Faces.CustomPath;
                Directory.CreateDirectory(Path.GetDirectoryName(dst));
                File.Copy(d.FileName, dst, true);
                Faces.ReloadCustom();
                if (!Faces.CustomOk()) { try { File.Delete(dst); } catch (Exception ex) { Cfg.Log(ex); } Faces.ReloadCustom(); Notice.Show(new Look(LightTaskbar()), "Nie udało się", "Tego pliku nie udało się wczytać jako czcionki. Spróbuj z innym plikiem .ttf lub .otf.", "OK", null, true); return; }
                Cfg.Face = Faces.Custom; Cfg.Save(); PanelAction("size");
            }
        }
        catch (Exception e) { Cfg.Log(e); Notice.Show(new Look(LightTaskbar()), "Nie udało się", "Nie udało się wczytać tej czcionki: " + e.Message, "OK", null, true); }
    }
    void OpenPremium()
    {
        if (PremiumWindow.Show(new Look(LightTaskbar()))) { if (panel != null) panel.Invalidate(); }
    }
    void ClosePanel() { if (panel != null) panel.Close(); }

    public string PanelStatus()
    {
        if (Cfg.Server == "") return "Wpisz adres i kliknij Zapisz";
        if (st == null) return "Łączenie z serwerem";
        return st.Ok ? "Online, " + st.Players + (st.Max > 0 ? " z " + st.Max : "") + " graczy" : st.NotFound ? "Offline, brak na liście serwerów" : "Serwer nie odpowiada";
    }
    public List<PanelRow> PanelRows(int tab)
    {
        List<PanelRow> r = new List<PanelRow>();
        if (tab == 1) r.Add(new PanelRow { Name = "Pokazuj na wszystkich ekranach", Note = "Na każdym pasku zadań", On = Cfg.AllScreens, Flip = delegate { Cfg.AllScreens = !Cfg.AllScreens; Cfg.Save(); Sync(); } });
        if (tab == 2)
        {
            r.Add(new PanelRow { Name = "Pokazuj baterie", Note = "Wszystkie naraz", On = Cfg.ShowBatteries, Flip = delegate { Cfg.ShowBatteries = !Cfg.ShowBatteries; Cfg.Save(); Changed(); ScanBatteries(); } });
            if (Cfg.ShowBatteries) r.Add(new PanelRow { Name = "Powiadamiaj o słabej baterii", Note = "Przy " + Cfg.WarnAt[0] + "% i " + Cfg.WarnAt[1] + "%, nie zasłania gry", On = Cfg.WarnLow, Flip = delegate { Cfg.WarnLow = !Cfg.WarnLow; Cfg.Save(); WarnLow(); } });
            if (bats.Count == 0) r.Add(new PanelRow { Name = "Nie wykryto urządzeń", Note = "Uśpione pojawią się po poruszeniu" });
            if (Cfg.ShowBatteries)
                foreach (Battery b in bats)
                {
                    string key = Key(b), note = Describe(b);
                    r.Add(new PanelRow { Icon = b.Kind, Name = b.Name, Note = b.Label + (note == "" ? "" : ", " + char.ToLower(note[0]) + note.Substring(1)), On = !Cfg.HiddenBatteries.Contains(key), Flip = delegate
                    {
                        if (!Cfg.HiddenBatteries.Remove(key)) Cfg.HiddenBatteries.Add(key);
                        Cfg.Save(); Changed();
                    } });
                }
        }
        if (tab == 3)
        {
            r.Add(new PanelRow { Name = "Uruchamiaj z Windowsem", Note = "Widget włącza się razem z komputerem", On = AutostartOn(), Flip = delegate { ToggleAutostart(); } });
            if (Updater.Ready) r.Add(new PanelRow { Name = "Aktualizuj automatycznie", Note = "Nowe wersje instalują się same", On = Cfg.AutoUpdate, Flip = delegate { Cfg.AutoUpdate = !Cfg.AutoUpdate; Cfg.Save(); if (Cfg.AutoUpdate) CheckUpdate(false); } });
            r.Add(new PanelRow { Name = "Odświeżaj też w grze", Note = "Po wyjściu z gry liczby są od razu aktualne", On = Cfg.InGame, Flip = delegate { Cfg.InGame = !Cfg.InGame; Cfg.Save(); } });
            r.Add(new PanelRow { Name = "Animacje", Note = Motion.Allowed ? "Krótkie, tylko przy zmianach" : "Wyłączone w ustawieniach Windowsa", On = Cfg.Animate, Flip = delegate { Cfg.Animate = !Cfg.Animate; Cfg.Save(); } });
            r.Add(new PanelRow { Icon = "lock", Name = "Premium", Note = PremiumStatus, Act = "premium", ActLabel = IsPremium ? "Zmień kod" : "Mam kod" });
        }
        return r;
    }
    public void PanelAction(string what)
    {
        if (what == "join") { ClosePanel(); Join(); }
        else if (what == "refresh") { Poll(); ScanBatteries(); }
        else if (what == "server") { st = null; fails = 0; Changed(); Poll(); }
        else if (what == "srvoff" || what == "srvon")
        {
            Cfg.ShowServer = what == "srvon";
            Cfg.Save();
            request++; st = null; fails = 0; // odpowiedź z wcześniejszego pytania już nas nie obchodzi
            HideCard(); Changed(); Poll();
        }
        else if (what == "size") Changed();
        else if (what == "position" || what == "split")
        {
            if (what == "split") Cfg.Split = !Cfg.Split;
            Cfg.Offset = what == "position" ? 0 : Cfg.Offset; Cfg.Offset2 = what == "position" ? 0 : Cfg.Offset2;
            for (int i = 0; i < Cfg.Places.Length; i++) Cfg.Places[i] = Cfg.Auto;
            Cfg.Save(); HideCard(); Sync();
            foreach (Strip s in strips) if (!s.Hidden) s.Render();
        }
        else if (what == "update") CheckUpdate(true);
        else if (what == "premium") OpenPremium();
        else if (what == "fonts") { try { using (Process.Start(new ProcessStartInfo("https://fonts.google.com/?categories=Display") { UseShellExecute = true })) { } } catch (Exception e) { Cfg.Log(e); } }
        else if (what == "close") { ClosePanel(); SaveUsage(); ExitThread(); }
    }
    // Kliknięcie widgetu: karta zostaje na ekranie, drugie kliknięcie ją zamyka. Przy okazji odświeżamy dane.
    public void Click(Strip s, Rectangle at, float k, bool isLight, bool voice)
    {
        View mine = s.Mine;
        if (!voice && !mine.NoServer && Cfg.Server == "") { AskServer(); return; }
        if (!voice && mine.NoServer && mine.Bats.Count == 0) { OpenPanel(at, k, -1); return; }
        if ((card != null && state.Pinned && cardFor == s && cardVoice == voice) || Environment.TickCount - closedAt < 250) { HideCard(); return; }
        ShowCard(s, at, k, isLight, true, voice);
        if (voice) return;
        Poll();
        ScanBatteries();
    }

    // ---- dane ----
    void Poll()
    {
        string server = Cfg.Server;
        if (server == "" || !Cfg.ShowServer) return;
        lastPoll = Environment.TickCount;
        int id = ++request;
        ThreadPool.QueueUserWorkItem(delegate
        {
            Status s = null;
            try { s = Fetcher.Get(server); }
            catch (Exception e) { Cfg.Log(e); }
            Post(delegate { if (id == request) Apply(s); });
        });
    }
    public void Post(MethodInvoker f)
    {
        try { ui.BeginInvoke(f); }
        catch (InvalidOperationException) { } // program zamknięty w trakcie
    }

    // ---- jak często pytać o graczy ----
    int RefreshNow
    {
        get
        {
            int r = Cfg.Server.Contains(":") ? Cfg.Refresh : Math.Max(Cfg.Refresh, Cfg.CodeSeconds);
            if (r < 60 && !Premium.Active) r = 60; // szybkie odświeżanie tylko dla premium
            return r;
        }
    }
    void SetPace()
    {
        int every = RefreshNow;
        if (fails > 0 && neverOk && fails <= 6) every = 10;                       // po starcie Windows sieć bywa jeszcze niegotowa
        else if (fails > 0 && every < 60) every = Math.Min(60, every << Math.Min(fails, 4)); // serwer nie odpowiada: pytamy coraz rzadziej
        if (poll.Interval != every * 1000) poll.Interval = every * 1000;
    }
    public int PaceIndex { get { return Array.IndexOf(Cfg.RefreshChoices, RefreshNow); } }
    public bool PaceAllowed(int i)
    {
        int sec = Cfg.RefreshChoices[i];
        if (sec < Cfg.CodeSeconds && !Cfg.Server.Contains(":")) return false; // kod cfx: lista się spóźnia
        if (sec < 60 && !Premium.Active) return false;                        // szybkie = premium
        return true;
    }
    public bool PaceLocked(int i) { return Cfg.RefreshChoices[i] < 60 && Cfg.Server.Contains(":") && !Premium.Active; } // zablokowane, ale do odblokowania kodem
    public bool IsPremium { get { return Premium.Active; } }
    public string PremiumStatus { get { return Premium.Status; } }
    public string MachineId { get { return Premium.MachineId; } }
    public bool ActivatePremium(string code) { if (!Premium.Activate(code)) return false; SetPace(); Poll(); return true; }
    public string PaceNote()
    {
        if (Cfg.Server != "" && !Cfg.Server.Contains(":")) return "Kod cfx.re: od 1 min";
        return "Na żywo = co " + Cfg.RefreshChoices[0] + " sekund";
    }
    public void SetRefresh(int i)
    {
        if (!PaceAllowed(i)) return;
        Cfg.Refresh = Cfg.RefreshChoices[i];
        Cfg.Save();
        SetPace();
        Poll();
    }

    bool neverOk = true;
    void Apply(Status s)
    {
        if (s != null && s.Ok) neverOk = false;
        if (s != null) { fails = 0; st = s; }
        else if (++fails >= Cfg.FailsBeforeOffline || st == null) st = new Status();
        SetPace();
        Changed();
    }

    public static View MakeView(string server, Status s, List<Battery> bats)
    {
        View v = new View { Bats = bats };
        if (!Cfg.ShowServer) { v.NoServer = true; return v; }
        if (server == "") { v.Big = "Ustaw serwer"; v.Bottom = "Ustaw serwer"; v.Wait = true; return v; }
        string name = Cfg.Name != "" ? Cfg.Name : s != null && s.Name != "" ? s.Name : "";
        if (s == null) { v.Big = "..."; v.Bottom = name == "" ? "Łączenie" : name; v.Wait = true; return v; }
        if (!s.Ok) { v.Big = "Offline"; v.Bottom = name != "" ? name : s.NotFound ? "Brak na liście" : "Brak odpowiedzi"; v.Off = true; return v; }
        v.Big = s.Players.ToString();
        v.Small = s.Max > 0 ? "/ " + s.Max : "";
        v.Bottom = name == "" ? "graczy" : name;
        v.Fill = s.Max > 0 ? (float)s.Players / s.Max : 0;
        v.Full = s.Max > 0 && s.Players >= s.Max;
        return v;
    }

    // ---- karta po najechaniu ----
    Card card; Strip cardFor; Rectangle cardAt; float cardK; bool cardLight;
    readonly CardState state = new CardState();
    readonly BatHistory history = Cfg.LoadHistory();
    int closedAt = Environment.TickCount - 1000;
    public void ShowCard(Strip s, Rectangle at, float k, bool isLight, bool voice) { if (card == null || !state.Pinned) ShowCard(s, at, k, isLight, false, voice); }
    bool cardVoice; // zamiast karty serwera: lista osób z Discorda
    void ShowCard(Strip s, Rectangle at, float k, bool isLight, bool pin, bool voice)
    {
        if (voice && !pin && card != null && cardVoice && cardFor == s) return; // już otwarta, nie mrugamy i nie gubimy suwaka
        HideCard();
        View mine = s.Mine;
        if (voice ? DcView.Count == 0 : mine.NoServer ? mine.Bats.Count == 0 : Cfg.Server == "") return;
        cardVoice = voice;
        cardFor = s; cardAt = at; cardK = k; cardLight = isLight;
        state.Pinned = pin; state.Hot = "";
        if (!pin) state.Open = "";
        card = new Card(pin) { Touchable = voice };
        if (voice) VoiceMouse();
        else if (pin)
        {
            card.Moved = delegate(PointF p)
            {
                string hot = state.At(p);
                if (hot == state.Hot || card == null) return;
                state.Hot = hot;
                card.Cursor = hot == "" ? Cursors.Default : Cursors.Hand;
                PaintCard();
            };
            card.Clicked = delegate(PointF p)
            {
                string hit = state.At(p);
                if (hit == "h24") state.Hours = 24;
                else if (hit == "h168") state.Hours = 168;
                else if (hit.StartsWith("b")) state.Open = state.Open == hit.Substring(1) ? "" : hit.Substring(1);
                else return;
                PaintCard();
            };
            card.Lost = delegate { closedAt = Environment.TickCount; HideCard(); };
        }
        if (voice && pin) card.Lost = delegate { closedAt = Environment.TickCount; HideCard(); };
        PaintCard();
        Native.ShowWindow(card.Handle, pin ? 5 : 4);
        if (pin) { Native.SetForegroundWindow(card.Handle); card.Activate(); }
    }
    public void LeaveCard() { if (!state.Pinned && !(card != null && cardVoice)) HideCard(); } // listę z Discorda zamyka licznik voiceAway // przypięta karta nie znika po zabraniu myszy
    public void HideCard(Strip s) { if (s == cardFor) HideCard(); }
    public void HideCard()
    {
        if (card == null) return;
        Card c = card; card = null; cardFor = null;
        state.Pinned = false;
        c.Lost = null; c.Moved = null; c.Clicked = null; c.Pressed = null;
        voiceAway.Stop(); DcView.Dragged = "";
        c.Hide();
        ui.BeginInvoke((MethodInvoker)c.Dispose); // możemy być w środku obsługi zdarzenia tego okna
    }
    void PaintCard()
    {
        if (card == null) return;
        View cv = cardFor != null ? cardFor.Mine : View; // karta pokazuje to, co kawałek pod myszą
        if (!cardVoice && cv.NoServer && cv.Bats.Count == 0) { HideCard(); return; }
        if (cardVoice)
        {
            if (DcView.Count == 0) { HideCard(); return; }
            state.Hits.Clear();
            using (Bitmap b = DcView.DrawMenu(cardK, cardLight, state.Hot, state.Hits))
                Native.Push(card.Handle, b, Painter.CardOffset(b.Size, cardAt, Screen.FromRectangle(cardAt).Bounds, cardK));
            return;
        }
        List<CardRow> rows = new List<CardRow>();
        foreach (Battery b in cv.Bats) rows.Add(new CardRow { Bat = b, Note = Describe(b) });
        string status = st == null ? "Łączenie" : st.Ok ? (cv.Full ? "Serwer pełny" : "Online") : st.NotFound ? "Offline, brak na liście" : "Offline";
        if (Updater.JustUpdated && Environment.TickCount - startedAt < 600000) status += ", nowa wersja " + Updater.Current;
        state.Now = DateTime.Now;
        Battery open = cv.Bats.Find(delegate(Battery b) { return b.Name == state.Open; });
        if (open == null) state.Open = "";
        else
        {
            state.Points = history.Of(open.Name);
            double rate = usage.Rate(open.Name);
            state.Facts = new[] {
                "Dziś zużyte", BatHistory.Used(state.Points, state.Now.Date) + "%",
                "Tempo teraz", rate > 0 ? rate.ToString("0.0") + "% / godz." : "uczę się",
                "Ładowanie", open.Charging ? "teraz" : BatHistory.LastCharge(state.Points, state.Now) };
        }
        using (Bitmap b = Painter.DrawCard(cv, rows, cv.Bottom, status, cardK, cardLight, state))
            Native.Push(card.Handle, b, Painter.CardOffset(b.Size, cardAt, Screen.FromRectangle(cardAt).Bounds, cardK));
    }
    string Describe(Battery b)
    {
        if (b.Cable && b.Id.StartsWith("ry:")) return "Ładuje się, poziom sprzed podłączenia";
        if (b.Charging) return "Ładuje się";
        string t = usage.Text(b, DateTime.Now);
        if ((DateTime.Now - b.Seen).TotalMinutes > 6) t = "Uśpione, odczyt z " + b.Seen.ToString("HH:mm");
        return t == "" ? "" : char.ToUpper(t[0]) + t.Substring(1);
    }

    // ---- baterie ----
    List<Battery> Shown()
    {
        List<Battery> r = new List<Battery>();
        if (Cfg.ShowBatteries)
            foreach (Battery b in bats)
                if (r.Count < Cfg.BatteryMax && !Cfg.HiddenBatteries.Contains(Key(b))) r.Add(b);
        return r;
    }
    static string Key(Battery b) { return b.Name.Replace("|", " "); }

    readonly Usage usage = Cfg.LoadUsage();
    int usageAt = Environment.TickCount, savedAt = Environment.TickCount;
    Point lastCursor; int movedAt = Environment.TickCount - 600000;
    void CountUsage()
    {
        int now = Environment.TickCount, passed = now - usageAt;
        usageAt = now;
        if (passed > 60000 || passed < 0) usage.Break(); // komputer spał
        if (passed > 0 && passed < 15000)
        {
            usage.Game = Native.FullScreenApp();
            Point at = Cursor.Position;
            if (at != lastCursor || Hotkeys.Down(1)) movedAt = now;
            lastCursor = at;
            uint idle = Native.IdleMs();
            foreach (Battery b in bats)
            {
                if (b.Charging || b.Cable || b.Asleep || (DateTime.Now - b.Seen).TotalMinutes > 6) continue;
                // myszka: gdy się rusza (w grze kursor bywa przyklejony, więc też gdy coś robisz); klawiatura: gdy piszesz lub klikasz;
                // słuchawki i pad: cały czas, gdy są włączone, bo wtedy zużywają prąd
                bool works = b.Kind == "mysz" ? now - movedAt < 60000 || (usage.Game && idle < 60000)
                    : b.Kind == "sluchawki" || b.Kind == "pad" || idle < 120000;
                if (works) usage.Add(b.Name, passed / 3600000.0);
            }
        }
        if (now - savedAt > 900000) SaveUsage();
    }
    void SaveUsage() { savedAt = Environment.TickCount; Cfg.SaveUsage(usage); }

    // Windows zgłasza podłączenie kabla kilkoma komunikatami naraz, więc chwilę czekamy i sprawdzamy raz.
    public void DevicesChanged()
    {
        if (!Cfg.ShowBatteries) return;
        plug.Stop();
        if (Visible) plug.Start();
        else lastScan = Environment.TickCount - Cfg.BatterySeconds * 1000 - 1; // w grze: sprawdzimy po powrocie
    }

    void ScanBatteries() { lastScan = Environment.TickCount; InBackground(Batteries.Scan); }
    void CheckMouse() { InBackground(Batteries.Watch); }

    void InBackground(Func<List<Battery>> work)
    {
        if (!Cfg.ShowBatteries || Interlocked.Exchange(ref scanning, 1) == 1) return;
        ThreadPool.QueueUserWorkItem(delegate
        {
            List<Battery> r = null;
            try { r = work(); }
            catch (Exception e) { Cfg.Log(e); }
            finally { Interlocked.Exchange(ref scanning, 0); }
            if (r != null) Post(delegate
            {
                bats = r;
                bool save = false;
                foreach (Battery b in r) { usage.Seed(b.Name, history.Of(b.Name)); save |= usage.Note(b); }
                if (save) SaveUsage();
                save = false;
                foreach (Battery b in r) save |= history.Note(b, DateTime.Now);
                if (save) Cfg.SaveHistory(history);
                WarnLow();
                Changed();
            });
        });
    }

    // Jedno powiadomienie na próg. Po naładowaniu progi liczą się od nowa.
    Toast lowToast;
    void WarnLow()
    {
        // okienko wyskakuje na głównym ekranie; gdy jest tam gra (także w oknie bez ramek), powiemy po powrocie
        if (!Cfg.WarnLow || Native.FullScreenApp() || !strips.Exists(delegate(Strip x) { return x.Main && !x.Hidden; })) return;
        List<string> tell = new List<string>();
        bool save = false;
        foreach (Battery b in bats)
        {
            string key = Key(b);
            int before;
            bool known = Cfg.Warned.TryGetValue(key, out before);
            if (b.Percent < 0 || Cfg.HiddenBatteries.Contains(key)) continue;
            if (b.Charging || b.Percent > Cfg.WarnAt[0] + 5) { if (known) save |= Cfg.Warned.Remove(key); continue; } // +5: skaczący odczyt nie powtarza powiadomienia
            if ((DateTime.Now - b.Seen).TotalMinutes > 6) continue; // stary odczyt uśpionego urządzenia
            int level = 0;
            foreach (int p in Cfg.WarnAt) if (b.Percent <= p) level = p;
            if (level == 0 || (known && before <= level)) continue;
            Cfg.Warned[key] = level;
            save = true;
            string time = usage.HoursLeft(b) < 0 ? "" : usage.Text(b, DateTime.Now);
            tell.Add(b.Name + ": " + b.Label + (time == "" ? "" : ", " + time));
        }
        if (save) Cfg.Save();
        if (tell.Count == 0) return;
        if (lowToast != null && !lowToast.IsDisposed) lowToast.Close();
        lowToast = new Toast(new Look(LightTaskbar()), Native.Scale(Native.FindWindow("Shell_TrayWnd", null)), "Słaba bateria", tell.ToArray());
        lowToast.Show();
    }

    // ---- akcje ----
    void Join()
    {
        // Cfg.Server przeszedł przez Normalize, więc zawiera tylko [a-z0-9.:-]
        string product = st != null && st.RedM ? "RedM" : "FiveM";
        string url = product.ToLowerInvariant() + "://connect/" + (Cfg.Server.Contains(":") ? Cfg.Server : "cfx.re/join/" + Cfg.Server);
        string exe = FindGame(product);
        Cfg.Log("Dołączanie: " + (exe ?? "link systemowy") + " " + url);
        Native.Humble(false); // gra dziedziczy priorytet po widgecie, a ma działać na pełnych obrotach
        try
        {
            // FiveM pozwala się uruchomić tylko z Eksploratora Windows albo przeglądarki, dlatego robimy to,
            // co skrót na pulpicie: zapisujemy skrót do gry z adresem serwera i otwieramy go Eksploratorem.
            string open = exe == null ? url : Cfg.Shortcut(exe, "\"" + url + "\"");
            ProcessStartInfo i = new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"), "\"" + open + "\"") { UseShellExecute = false };
            using (Process.Start(i)) { }
        }
        catch (Exception e)
        {
            Cfg.Log(e);
            Tell("Nie udało się uruchomić " + product, e.Message.Trim() + "\n\nUruchom grę raz ręcznie i spróbuj ponownie.");
        }
        finally { Native.Humble(true); }
    }

    // Link fivem:// bywa zapisany z plikiem pomocniczym z cache\subprocess, który zamyka się bez słowa.
    // Dlatego szukamy właściwego pliku gry, a z linku korzystamy dopiero, gdy go nie ma.
    static string FindGame(string product)
    {
        List<string> dirs = new List<string>();
        try
        {
            using (RegistryKey r = Registry.CurrentUser.OpenSubKey(@"Software\CitizenFX\" + product))
            {
                string last = r == null ? null : r.GetValue("Last Run Location") as string;
                if (!string.IsNullOrEmpty(last)) { last = last.TrimEnd(new[] { '\\', '/' }); dirs.Add(last); dirs.Add(Path.GetDirectoryName(last)); }
            }
            using (RegistryKey r = Registry.CurrentUser.OpenSubKey(@"Software\Classes\" + product + @".ProtocolHandler\shell\open\command"))
            {
                Match m = Regex.Match((r == null ? null : r.GetValue(null) as string) ?? "", "^\"([^\"]+)\"");
                for (string d = m.Success ? Path.GetDirectoryName(m.Groups[1].Value) : null; !string.IsNullOrEmpty(d); d = Path.GetDirectoryName(d)) dirs.Add(d);
            }
        }
        catch (Exception e) { Cfg.Log(e); }
        dirs.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), product));
        foreach (string d in dirs)
        {
            if (string.IsNullOrEmpty(d) || d.IndexOf(@"cache\subprocess", StringComparison.OrdinalIgnoreCase) >= 0) continue;
            string f = Path.Combine(d, product + ".exe");
            if (File.Exists(f)) return f;
        }
        return null;
    }

    bool asking;
    void AskServer() { OpenPanel(0); }

    // Windows trzyma osobno listę programów, a osobno to, czy użytkownik wyłączył je w Menedżerze zadań
    const string ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    static string AutostartLine { get { return "\"" + Application.ExecutablePath + "\" --autostart"; } }
    static bool AutostartOn()
    {
        using (RegistryKey r = Registry.CurrentUser.OpenSubKey(RunKey))
            if (r == null || r.GetValue("FiveMWidget") == null) return false;
        return !BlockedInTaskManager();
    }
    static bool BlockedInTaskManager()
    {
        using (RegistryKey r = Registry.CurrentUser.OpenSubKey(ApprovedKey))
        {
            byte[] v = r == null ? null : r.GetValue("FiveMWidget") as byte[];
            return v != null && v.Length > 0 && (v[0] & 1) == 1; // nieparzysty = wyłączony w Menedżerze zadań
        }
    }
    // Przy pierwszym uruchomieniu włączamy autostart sami. Kto go potem wyłączy, ma go wyłączony na stałe.
    static void FirstAutostart()
    {
        if (Cfg.AutostartSet) return;
        Cfg.AutostartSet = true;
        Cfg.Save();
        if (!AutostartOn() && !BlockedInTaskManager()) ToggleAutostart();
    }
    static void ToggleAutostart()
    {
        try
        {
            bool on = AutostartOn();
            using (RegistryKey r = Registry.CurrentUser.CreateSubKey(RunKey))
                if (on) r.DeleteValue("FiveMWidget", false);
                else r.SetValue("FiveMWidget", AutostartLine);
            if (!on)
                using (RegistryKey r = Registry.CurrentUser.OpenSubKey(ApprovedKey, true))
                    if (r != null) r.DeleteValue("FiveMWidget", false); // włączenie w menu cofa dawne wyłączenie
        }
        catch (Exception e) { Cfg.Log(e); }
    }
    // Plik przeniesiony albo pobrany pod inną nazwą: poprawiamy wpis, inaczej Windows szuka go w starym miejscu.
    static void RepairAutostart()
    {
        try
        {
            using (RegistryKey r = Registry.CurrentUser.OpenSubKey(RunKey, true))
            {
                string old = r == null ? null : r.GetValue("FiveMWidget") as string;
                if (old == null || old == AutostartLine) return;
                r.SetValue("FiveMWidget", AutostartLine);
                Cfg.Log("Poprawiony wpis autostartu: " + old + " -> " + AutostartLine);
            }
        }
        catch (Exception e) { Cfg.Log(e); }
    }
}

static class Native
{
    [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int state);
    public static bool FullScreenApp() { int s; return SHQueryUserNotificationState(out s) == 0 && (s == 2 || s == 3 || s == 4); } // gra, film lub prezentacja na pełnym ekranie

    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] public struct PT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLEND { public byte Op, Flags, Alpha, Format; }
    public delegate void WinEvent(IntPtr h, uint ev, IntPtr hwnd, int obj, int child, uint thread, uint time);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string c, string t);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string t);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [StructLayout(LayoutKind.Sequential)] struct LASTINPUT { public int Size; public uint Time; }
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LASTINPUT i);
    public static uint IdleMs() // ile czasu od ostatniego ruchu myszą lub klawisza (Windows nie mówi jakiego)
    {
        LASTINPUT i = new LASTINPUT { Size = 8 };
        return GetLastInputInfo(ref i) ? unchecked((uint)Environment.TickCount - i.Time) : 0;
    }

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
    public static bool RoundCorners(IntPtr h, Color border) // zaokrąglone rogi okna, działa od Windows 11
    {
        try
        {
            int round = 2, c = border.R | border.G << 8 | border.B << 16;
            if (DwmSetWindowAttribute(h, 33, ref round, 4) != 0) return false;
            DwmSetWindowAttribute(h, 34, ref c, 4);
            return true;
        }
        catch (Exception) { return false; }
    }

    [DllImport("user32.dll")] public static extern bool UnhookWinEvent(IntPtr h);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("kernel32.dll")] static extern bool SetProcessInformation(IntPtr h, int c, int[] v, int n);

    // niższy priorytet niż gra i tryb oszczędny Windows (na nowszych Intelach rdzenie E)
    public static void Humble() { Humble(true); }
    public static void Humble(bool on) // niski priorytet i tryb oszczędny
    {
        try
        {
            using (Process p = Process.GetCurrentProcess())
            {
                p.PriorityClass = on ? ProcessPriorityClass.BelowNormal : ProcessPriorityClass.Normal;
                SetProcessInformation(p.Handle, 4, new[] { 1, 1, on ? 1 : 0 }, 12);
            }
        }
        catch (Exception) { } // starszy Windows
    }

    [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(PT p);
    [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr h, uint f);
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr c);
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    public static void DpiAware() // osobna skala dla każdego monitora
    {
        try { if (SetProcessDpiAwarenessContext(new IntPtr(-4))) return; }
        catch (EntryPointNotFoundException) { }
        SetProcessDPIAware();
    }
    public static float Scale(IntPtr h)
    {
        try { uint d = GetDpiForWindow(h); if (d > 0) return d / 96f; }
        catch (EntryPointNotFoundException) { }
        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) return g.DpiX / 96f;
    }
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int w, int hh, uint f);
    [DllImport("user32.dll")] public static extern IntPtr SetWinEventHook(uint a, uint b, IntPtr m, WinEvent cb, uint p, uint t, uint f);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr d, ref PT p, ref PT s, IntPtr src, ref PT sp, int key, ref BLEND b, int f);
    [DllImport("user32.dll")] static extern bool SystemParametersInfo(int what, int p, out int value, int flags);
    public static bool AnimationsOn() { int on; return !SystemParametersInfo(0x1042, 0, out on, 0) || on != 0; } // SPI_GETCLIENTAREAANIMATION
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr h);
    [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr h);
    [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr h, IntPtr o);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);

    public static void Push(IntPtr wnd, Bitmap bmp, Point at)
    {
        IntPtr screen = GetDC(IntPtr.Zero), mem = CreateCompatibleDC(screen), h = IntPtr.Zero, old = IntPtr.Zero;
        try
        {
            h = bmp.GetHbitmap(Color.FromArgb(0));
            old = SelectObject(mem, h);
            PT p = new PT { X = at.X, Y = at.Y }, s = new PT { X = bmp.Width, Y = bmp.Height }, z = new PT();
            BLEND b = new BLEND { Alpha = 255, Format = 1 };
            UpdateLayeredWindow(wnd, screen, ref p, ref s, mem, ref z, 0, ref b, 2);
        }
        finally
        {
            if (h != IntPtr.Zero) { SelectObject(mem, old); DeleteObject(h); }
            DeleteDC(mem);
            ReleaseDC(IntPtr.Zero, screen);
        }
    }
}

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        if (Updater.AuthorTools(args)) return;
        bool first;
        using (Mutex m = new Mutex(true, "FiveMWidget_jedna_instancja", out first))
        {
            if (!first) return;
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2
            Native.Humble();
            Native.DpiAware();
            Application.EnableVisualStyles();
            Application.ThreadException += delegate(object o, ThreadExceptionEventArgs e) { Cfg.Log(e.Exception); };
            Cfg.Load();
            if (Array.IndexOf(args, "--autostart") >= 0) Cfg.Log("Start razem z Windowsem");
            Updater.ReadArgs(args);
            try { Application.Run(new App()); }
            catch (Exception e) { Cfg.Log("Program zatrzymany: " + e); throw; }
        }
        Updater.Finish(); // dopiero po zwolnieniu blokady jednej instancji
    }
}
