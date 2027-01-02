// Post-It Notes
// Copyright (c) 2026 Mario Lener
// SPDX-License-Identifier: Apache-2.0
//
// Developed with the assistance of Artificial Intelligence (AI).
//
// Licensed under the Apache License, Version 2.0.
// https://www.apache.org/licenses/LICENSE-2.0

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Xml.Linq;
using Microsoft.Win32;

[assembly: System.Reflection.AssemblyTitle("PostItNote")]
[assembly: System.Reflection.AssemblyProduct("PostItNote")]
[assembly: System.Reflection.AssemblyVersion("1.18.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.18.0.0")]

namespace PostItNote
{
    // ---------------------------------------------------------------------
    // Desktop post-it: tray bar icon + double click = new
    // yellow post-it on the desktop.
    // v0.2: fixed dragging, properties (pastel color,
    //       transparency, font) from the tray menu and from the single
    //       post-it menu.
    // v0.6: the window grows when the text (or the width) asks for it,
    //       "Adatta altezza al testo" menu item, always centered title and
    //       titlebold saved in the note properties.
    // v0.9: a new note is born at the center of the screen; the backup of the
    //       notes file becomes a stack of three copies every two minutes
    //       (notes_1_bck.xml = the newest, notes_3_bck.xml = the oldest);
    //       as soon as a note is born notes.xml and notes_1_bck.xml are
    //       rewritten instantly, without waiting for the periodic saves.
    // v1.0: notes.xml is written ATOMICALLY (first to a separate file, then
    //       swapped with the final one): a sudden shutdown in the middle
    //       of the write can no longer leave a notes.xml "half-written" or full
    //       of zeros, which is how the notes were lost on 29/11. If
    //       at startup notes.xml is unreadable the app restarts from the newest
    //       backup copy still intact and sets the corrupt file aside; a file
    //       that is not intact never enters the stack of three copies; and until
    //       the file has been read and no note is open, notes.xml
    //       is not rewritten (no "empty" saves).
    // v1.1: plus two content protections. (1) daily archive: one
    //       copy per day of notes.xml named notes_giorno-AAAAMMGG.xml (the last
    //       14 are kept), also used as a last resort if notes.xml
    //       and the three backup copies cannot be read; (2) history of
    //       closed notes in notes_cestino.xml: a closed note is not lost
    //       forever, from the tray bar menu "Note cancellate (storico: n)" it
    //       can be reopened, removed from the history, or the whole history can be emptied.
    // v1.2: the tray bar menu item is called "Note cancellate" (before
    //       "Biglietti chiusi") and the number in parentheses updates
    //       immediately: before it stayed at the value read at app startup,
    //       so it could differ from the list in the window.
    // v1.5: with the right button ON SELECTED TEXT the menu also has "Taglia",
    //       "Copia", "Incolla", "Elimina" and "Seleziona tutto" (before only
    //       the keys CTRL+X / CTRL+C / CTRL+V / CTRL+A could be used). Also:
    //       when the typed text does not fit in the note - automatic
    //       fitting off, or the window already as tall as the screen -
    //       the vertical scrollbar appears: no writing stays
    //       hidden at the bottom.
    // v1.6: in the tray bar menu the item "Informazioni (versione 1.6)" opens
    //       a window with the release number, the folder where the
    //       notes live and the current numbers: open notes, notes moved to
    //       the deleted history, backup copies and daily archives.
    //       The release number lives in the constant Program.Versione.
    // v1.16.1: undo (CTRL+Z) and redo (CTRL+Y) no longer depend
    //       on the internal memory of the text box, which empties by
    //       itself when the text is reassigned (for example when restoring
    //       a saved note) and with it the possibility of going
    //       back disappears. The undo stack belongs to the application: every
    //       change stores the previous state (full RTF, so fonts,
    //       colors and links are not lost) and CTRL+Z/CTRL+Y use it.

    // v1.16.7: RichEdit initialized before rolling the note up;
    // scrollbar update deferred and protected from re-entrance; saves
    // and backup rotation suspended until the notes are fully restored;
    // Win32 diagnostics with NativeErrorCode and explicit assembly version.
    // v1.16.9: code review fixes. A note saved on a second monitor now stays
    //       there (the "off screen" check looks at ALL the screens, before it
    //       only the primary one); the count of virtual desktops no longer
    //       freezes after ~25 days of PC uptime (TickCount wraparound); the
    //       history of deleted notes uses a stable identifier for each entry,
    //       so "Riapri"/"Togli" never act on the wrong row, and a note is
    //       removed from the history only after its window really opened;
    //       one unreadable note in notes.xml no longer blocks the start of the
    //       app (it is skipped and reported, the file stays preserved); the
    //       "start with Windows" checkbox is on only if the Run key really
    //       points to the running exe; the icon's HICON and the fonts created
    //       at runtime are now released; the test switches (--new, --desktest,
    //       ...) are compiled only into the test build (/define:DEBUG); the
    //       exe is DPI-aware (app.manifest) and the version number is read
    //       from the assembly, so it is no longer written in three places.
    // v1.16.10: "Duplica nota" in the menu of each post-it: the note is
    //       copied exactly as it is at that moment (text with formats and
    //       links, color, transparency, font, size, rolled state) and the
    //       copy opens next to the parent, slightly offset, on the same
    //       screen; the two notes are then completely independent.
    //       Also: a small "x" on the right of the title strip closes that
    //       post-it with one click, without opening the menu (same result as
    //       "Chiudi post-it": the content goes into the deleted-notes history).
    // v1.16.11: a note NEVER MOVES BY ITSELF. Before, when the text was taller
    //       than the screen the window was lifted to the top of the screen to
    //       make room (and that position was saved): now the top-left corner
    //       stays exactly where it was, the height stops at the space really
    //       available below it, and the vertical scrollbar takes over the text
    //       that does not fit. The saved height is limited the same way when a
    //       note is restored (so a note saved on a bigger screen no longer ends
    //       up with its bottom edge, and its resize grip, off screen), and the
    //       same limit is given to Windows while resizing by hand: the bottom
    //       edge always stays inside the screen, so the window can always be
    //       resized again.
    //       Also: the HEIGHT the user gives by hand is respected. Before, at the
    //       end of a manual resize the automatic fitting lengthened the note
    //       again: a note with a lot of text went back to the bottom edge of the
    //       screen as soon as the mouse was released, so reducing its height was
    //       impossible. Now the height chosen by hand stays, is saved in
    //       notes.xml (attribute "hman") and survives a restart; the vertical
    //       scrollbar takes over the text that no longer fits. The fitting takes
    //       over again when the text changes, when the width changes, or with
    //       "Adatta altezza al testo".
    // v1.17.0: code-review hardening. Recovery is attempted from backups and
    //       daily archives even when notes.xml is missing; incomplete or
    //       damaged XML is never silently overwritten; close/restore/exit
    //       operations check persistence failures; backup and archive copies
    //       are written atomically. Link schemes are restricted to HTTP,
    //       HTTPS and mailto. Formatting, mixed-monitor context menus,
    //       resize limits, topmost state and GDI+ resource cleanup are fixed.
    // v1.18.0: the protection of 1.17.0 no longer blocks the work: a note or a
    //       history entry that cannot be parsed is kept in the file verbatim and
    //       written back, so the saves continue and nothing is dropped; the
    //       saves are suspended only when the damaged original could not be put
    //       aside, and that is said once. A note closed from outside (Task
    //       Manager) is registered and goes to the history instead of coming back
    //       at the next start. Typing inside a linked word no longer breaks the
    //       link; bold/italic on a mixed selection is applied one run at a time
    //       with a single undo step. Restoring notes from a daily archive when
    //       notes.xml is missing is now asked. Test leftovers are recognised by a
    //       marker in the text. Old temporary files are cleaned at startup, the
    //       backup rotation never keeps a stale copy, the notes file is parsed
    //       once, links with a hidden "user@host" are refused.
    // ---------------------------------------------------------------------

    static class Program
    {
        /// <summary>Release number: shown in the tray bar menu
        /// ("Informazioni"), in the icon tooltip and in the
        /// information window. It is read from the assembly version
        /// (the AssemblyVersion/FileVersion attributes at the top of
        /// the file), so the number is written in only one place.</summary>
        public static readonly string Versione =
            System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString(3);

        /// <summary>Release date, day/month/year format.</summary>
        public const string VersioneData = "02/01/2027";

        [STAThread]
        static void Main()
        {
            // Prevents starting multiple copies of the application
            bool createdNew;
            using (var mutex = new Mutex(true, "PostItNote_SingleInstance", out createdNew))
            {
                if (!createdNew)
                {
                    // "--esci": a second start asks the already running
                    // instance to close properly (saving the notes), like the
                    // "Esci" command of the tray bar menu.
                    string[] a = Environment.GetCommandLineArgs();
                    if (a.Length > 1 && a[1] == "--esci")
                    {
                        try
                        {
                            using (var ev = new EventWaitHandle(false, EventResetMode.ManualReset, "PostItNote_ExitSignal"))
                                ev.Set();
                        }
                        catch { }
                    }
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                try
                {
                    // During restore WinForms may internally intercept
                    // a Win32Exception: catch it without proceeding blindly.
                    ThreadExceptionEventHandler restoreHandler = (sender, args) =>
                    {
                        Store.RestoreFault = true;
                        Store.LogException("eccezione UI durante avvio", args.Exception);
                    };
                    TrayContext context;
                    Application.ThreadException += restoreHandler;
                    try { context = new TrayContext(); }
                    finally { Application.ThreadException -= restoreHandler; }
                    if (Store.RestoreFault)
                    {
                        Store.RestoreInProgress = true;
                        throw new InvalidOperationException("Errore UI durante il ripristino: salvataggi sospesi.");
                    }
                    Application.Run(context);
                }
                catch (Exception ex)
                {
                    Store.LogException("avvio/applicazione", ex);
                    MessageBox.Show("Errore di PostItNote. Consultare debug.log.\n" + ex.Message,
                        "PostItNote", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }

    /// <summary>One of the pastel tones available for the post-its.</summary>
    sealed class NoteColor
    {
        public readonly string Name;
        public readonly Color Back;   // note background
        public readonly Color Strip;  // top strip ("adhesive")
        public readonly Color Border; // thin border

        public NoteColor(string name, Color back, Color strip, Color border)
        {
            Name = name; Back = back; Strip = strip; Border = border;
        }
    }

    static class Palette
    {
        public static readonly NoteColor Giallo  = new NoteColor("Giallo",
            Color.FromArgb(255, 246, 189), Color.FromArgb(255, 235, 130), Color.FromArgb(200, 190, 140));
        public static readonly NoteColor Verde   = new NoteColor("Verde",
            Color.FromArgb(223, 245, 209), Color.FromArgb(201, 232, 177), Color.FromArgb(170, 200, 150));
        public static readonly NoteColor Celeste = new NoteColor("Celeste",
            Color.FromArgb(208, 232, 248), Color.FromArgb(180, 214, 240), Color.FromArgb(150, 185, 210));
        public static readonly NoteColor Viola   = new NoteColor("Viola",
            Color.FromArgb(236, 220, 246), Color.FromArgb(219, 197, 236), Color.FromArgb(190, 165, 205));

        public static readonly NoteColor[] All = { Giallo, Verde, Celeste, Viola };
    }

    /// <summary>Set of shared options: color, transparency, font.</summary>
    sealed class NoteSettings
    {
        public NoteColor Color = Palette.Giallo;
        public double Opacity = 1.0;               // 1 = opaque
        public string FontFamily = "Segoe UI";
        public float FontSize = 10f;       // default size: 10 points
        public bool Bold = false;
        public bool Italic = false;
        public string Title = "";          // title of the single post-it
        public bool TitleBold = false;     // title written in bold
        public bool AutoFit = true;        // the height follows the text, by itself
        public bool OnTop = false;         // the post-it always stays on top

        public NoteSettings Clone()
        {
            var o = new NoteSettings();
            o.CopyFrom(this);
            return o;
        }

        public void CopyFrom(NoteSettings s)
        {
            Color = s.Color; Opacity = s.Opacity; FontFamily = s.FontFamily;
            FontSize = s.FontSize; Bold = s.Bold; Italic = s.Italic;
            Title = s.Title; TitleBold = s.TitleBold; AutoFit = s.AutoFit;
            OnTop = s.OnTop;
        }

        /// <summary>
        /// Copy used by the "Proprieta'" window: everything the
        /// window allows to change, NEVER "always on top", which is
        /// a choice made with the right button on the post-it and must not be
        /// undone by opening the settings.
        /// </summary>
        public void CopyEditsFrom(NoteSettings s)
        {
            bool keep = OnTop;
            CopyFrom(s);
            OnTop = keep;
        }

        public Font BuildFont()
        {
            var style = FontStyle.Regular;
            if (Bold) style |= FontStyle.Bold;
            if (Italic) style |= FontStyle.Italic;
            return new Font(FontFamily, FontSize, style);
        }
    }

    /// <summary>The default settings used for NEW windows.</summary>
    static class Settings
    {
        public static readonly NoteSettings Global = new NoteSettings();

        // "magnetic" windows: when dragging a post-it, the near side
        // snaps to the screen edge or to another post-it's edge
        public static bool Snap = true;

        // if on, the post-its are "attached" to the desktop window
        // (Progman) and so they appear on ALL virtual desktops. But
        // the virtual desktops must really exist: with only one, the
        // tray bar menu item stays gray and nothing happens.
        public static bool AllDesktops = true;

        // the diagnostics the app writes in debug.log: turned on and off
        // from the "Registro di debug" item of the tray bar menu
        public static bool DebugLog = true;

        // if the "Mantieni la trasparenza al riavvio" checkbox in the app
        // properties is off, the chosen transparency is valid only for the
        // current session: at restart the new windows go back to the default value.
        public static bool TraspPersist = true;

        public static readonly float[] FontSizes = { 8f, 9f, 10f, 11f, 12f, 14f, 16f, 20f };
        public static readonly double[] Opacities = { 0.25, 0.5, 0.75, 1.0 };

        public static List<string> FontFamilies()
        {
            var wanted = new[] { "Segoe UI", "Arial", "Verdana", "Tahoma", "Times New Roman",
                                 "Georgia", "Comic Sans MS", "Consolas", "Courier New",
                                 "Microsoft Sans Serif" };
            var families = FontFamily.Families;
            try
            {
                var installed = new HashSet<string>(families.Select(f => f.Name));
                var list = wanted.Where(w => installed.Contains(w)).ToList();
                if (list.Count == 0) list.Add("Microsoft Sans Serif");
                return list;
            }
            finally
            {
                foreach (var f in families) f.Dispose();
            }
        }
    }

    /// <summary>
    /// Virtual desktops. Windows offers no public function to list them,
    /// but their number can be read safely from the registry (the list of
    /// GUIDs of the active desktops) and a window can be made to appear on
    /// all of them by "attaching" it to the desktop window, Progman: it is
    /// a trick used for years, no external libraries nor internal Windows interfaces are needed.
    /// </summary>
    static class Desktops
    {
        private delegate bool EnumProc(IntPtr hwnd, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr FindWindow(string cls, string title);
        // Get/SetWindowLongPtrW exist only in the 64-bit user32.dll: on a
        // 32-bit process the same calls are made through Get/SetWindowLongW,
        // otherwise the entry point would not be found at runtime.
        [DllImport("user32.dll", SetLastError = true, EntryPoint = "GetWindowLongPtrW")]
        private static extern IntPtr GetWindowLongPtr64(IntPtr hwnd, int idx);
        [DllImport("user32.dll", SetLastError = true, EntryPoint = "SetWindowLongPtrW")]
        private static extern IntPtr SetWindowLongPtr64(IntPtr hwnd, int idx, IntPtr val);
        [DllImport("user32.dll", SetLastError = true, EntryPoint = "GetWindowLongW")]
        private static extern int GetWindowLong32(IntPtr hwnd, int idx);
        [DllImport("user32.dll", SetLastError = true, EntryPoint = "SetWindowLongW")]
        private static extern int SetWindowLong32(IntPtr hwnd, int idx, int val);
        private static readonly bool _x64 = IntPtr.Size == 8;
        private static IntPtr GetWindowLongPtr(IntPtr hwnd, int idx)
        { return _x64 ? GetWindowLongPtr64(hwnd, idx) : (IntPtr)GetWindowLong32(hwnd, idx); }
        private static IntPtr SetWindowLongPtr(IntPtr hwnd, int idx, IntPtr val)
        { return _x64 ? SetWindowLongPtr64(hwnd, idx, val) : (IntPtr)SetWindowLong32(hwnd, idx, val.ToInt32()); }
        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumProc cb, IntPtr lParam);
        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hwnd);

        private const int GWL_HWNDPARENT = -8, GWL_EXSTYLE = -20;
        public const long WS_EX_TOOLWINDOW = 0x80, WS_EX_APPWINDOW = 0x40000;
        private const uint SWP_NOSIZE = 0x1, SWP_NOMOVE = 0x2, SWP_NOACTIVATE = 0x10, SWP_FRAMECHANGED = 0x20;
        private static readonly IntPtr HWND_TOP = IntPtr.Zero;
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);

        private static IntPtr _progman = IntPtr.Zero;   // the "Program Manager" window
        private static int _cachedCount = -1;           // number of desktops read now
        private static uint _cacheUntil = 0;            // TickCount in uint (see Count)

        /// <summary>The desktop window (Progman), looked up only once.</summary>
        private static IntPtr Progman()
        {
            if (_progman == IntPtr.Zero) _progman = FindWindow("Progman", "Program Manager");
            return _progman;
        }

        /// <summary>
        /// How many virtual desktops there are now (1 = only one, so the
        /// choice is useless). The number comes from the Windows registry and
        /// is re-read at most every two seconds, so the app does not slow down.
        /// </summary>
        public static int Count()
        {
            // TickCount is an int that wraps around after about 25 days of
            // uptime: the comparison is done in uint, where the subtraction
            // "wraps" correctly, so the cache never freezes on a PC that is
            // always on.
            uint now = (uint)Environment.TickCount;
            if (_cachedCount >= 0 && now - _cacheUntil < 2000u) return _cachedCount;
            _cacheUntil = now;
            int n = 1;
            try
            {
                using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                           @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\VirtualDesktops", false))
                {
                    if (k != null)
                    {
                        byte[] ids = k.GetValue("VirtualDesktopIDs") as byte[];
                        if (ids != null && ids.Length >= 16) n = ids.Length / 16;
                    }
                }
            }
            catch (Exception ex) { Store.Dbg("desktop virtuali: lettura del registro fallita (" + ex.Message + ")"); }
            _cachedCount = n;
            return n;
        }

        /// <summary>The current "owner" of the window (0 = none).</summary>
        public static IntPtr OwnerOf(IntPtr hwnd)
        {
            return hwnd == IntPtr.Zero ? IntPtr.Zero : GetWindowLongPtr(hwnd, GWL_HWNDPARENT);
        }

        /// <summary>
        /// Tells whether a window is marked as a "tool" window (WS_EX_TOOLWINDOW):
        /// Windows in this way does not show it in the taskbar, nor in the
        /// ALT+TAB list, nor in the virtual desktops screen
        /// (WIN+TAB).
        /// </summary>
        public static bool IsToolWindow(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return false;
            return (GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64() & WS_EX_TOOLWINDOW) != 0;
        }

        /// <summary>
        /// Marks (or unmarks) the window as a "tool" window and tells Windows
        /// the window has changed, so it disappears from the taskbar and ALT+TAB.
        /// </summary>
        public static bool MakeToolWindow(IntPtr hwnd, bool on)
        {
            if (hwnd == IntPtr.Zero) return false;
            long ex = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
            long now = on ? ((ex | WS_EX_TOOLWINDOW) & ~WS_EX_APPWINDOW) : (ex & ~WS_EX_TOOLWINDOW);
            if (now == ex) return IsToolWindow(hwnd) == on;   // already in place
            SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(now));
            SetWindowPos(hwnd, HWND_TOP, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_FRAMECHANGED);
            bool ok = IsToolWindow(hwnd) == on;
            Store.Dbg("desktop: finestra " + hwnd + (on ? " marcata" : " smarcata") +
                      " come strumento (fuori da barra e ALT+TAB) verificato=" + ok);
            return ok;
        }

        /// <summary>
        /// Attaches the window to the desktop (on = true) so it appears on all
        /// virtual desktops, or detaches it (on = false) and the window goes
        /// back to belonging only to the desktop where it is.
        /// </summary>
        public static bool AttachToShell(IntPtr hwnd, bool on)
        {
            if (hwnd == IntPtr.Zero) return false;
            IntPtr shell = on ? Progman() : IntPtr.Zero;
            if (on && shell == IntPtr.Zero) { Store.Dbg("desktop: la finestra Progman non e' stata trovata"); return false; }
            if (GetWindowLongPtr(hwnd, GWL_HWNDPARENT) == shell) return true;   // already in place
            SetWindowLongPtr(hwnd, GWL_HWNDPARENT, shell);
            SetWindowPos(hwnd, HWND_TOP, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_FRAMECHANGED);
            bool ok = GetWindowLongPtr(hwnd, GWL_HWNDPARENT) == shell;
            Store.Dbg("desktop: finestra " + hwnd + (on ? " attaccata" : " staccata") +
                      " a Progman (" + shell + ") verificato=" + ok);
            return ok;
        }

        /// <summary>
        /// Raises the window above all the others and right after puts it back
        /// in the "normal" band: it stays above everything that was open, but
        /// it can still be covered like a common window.
        /// </summary>
        public static void RaiseToTopOfScreen(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return;
            SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
            SetWindowPos(hwnd, HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        }

        /// <summary>
        /// How many visible windows are above a window (0 = it is the topmost
        /// of all). Used to write the proof of the result in the logs.
        /// </summary>
        public static int VisibleAbove(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return -1;
            int above = 0;
            try
            {
                EnumWindows(delegate (IntPtr h, IntPtr l)
                {
                    if (h == hwnd) return false;
                    if (IsWindowVisible(h)) above++;
                    return true;
                }, IntPtr.Zero);
            }
            catch { }
            return above;
        }
    }

    /// <summary>
    /// Draws the "post-it" icon at runtime: yellow square with rounded
    /// corners, folded corner and a few lines of "writing".
    /// </summary>
    static class PostItIcon
    {
        // The icons are identical per size: they are kept in cache so every
        // request does not create a new GDI handle. Without cache every Create()
        // allocated an HICON that was never destroyed (resource leak).
        private static readonly object _gate = new object();
        private static readonly System.Collections.Generic.Dictionary<int, Icon> _cache =
            new System.Collections.Generic.Dictionary<int, Icon>();

        // The HICON made by GetHicon is owned by us: Icon.FromHandle does NOT
        // take it over and its Dispose does not free it, so the handle must be
        // destroyed by hand once the icon copy (self-contained) is made.
        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        public static Icon Create(int size = 32)
        {
            lock (_gate)
            {
                Icon cached;
                if (_cache.TryGetValue(size, out cached)) return cached;
                Icon made = CreateNew(size);
                _cache[size] = made;
                return made;
            }
        }

        public static void DisposeAll()
        {
            lock (_gate)
            {
                foreach (var icon in _cache.Values) icon.Dispose();
                _cache.Clear();
            }
        }

        private static Icon CreateNew(int size)
        {
            using (var bmp = new Bitmap(size, size))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                float s = size;
                float m = s * 0.08f;      // margin
                float fold = s * 0.30f;   // size of the folded corner
                float r = s * 0.10f;      // rounded corner radius

                using (var body = new GraphicsPath())
                {
                    body.AddLines(new[]
                    {
                        new PointF(m + r, m),
                        new PointF(s - m - r, m),
                        new PointF(s - m, m + r),
                        new PointF(s - m, s - m - fold),
                        new PointF(s - m - fold, s - m),
                        new PointF(m, s - m),
                        new PointF(m, m + r),
                        new PointF(m + r, m),
                    });
                    body.CloseFigure();

                    using (var yellow = new SolidBrush(Color.FromArgb(255, 224, 72)))
                        g.FillPath(yellow, body);

                    using (var darker = new SolidBrush(Color.FromArgb(222, 186, 38)))
                        g.FillPolygon(darker, new[]
                        {
                            new PointF(s - m, s - m - fold),
                            new PointF(s - m - fold, s - m - fold),
                            new PointF(s - m - fold, s - m),
                        });

                    using (var pen = new Pen(Color.FromArgb(170, 140, 20), Math.Max(1f, s / 16f)))
                    {
                        float x1 = m + s * 0.20f;
                        float x2 = s - m - s * 0.14f;
                        g.DrawLine(pen, x1, m + s * 0.32f, x2, m + s * 0.32f);
                        g.DrawLine(pen, x1, m + s * 0.52f, x2, m + s * 0.52f);
                    }
                }

                IntPtr hicon = bmp.GetHicon();
                try
                {
                    using (Icon borrowed = Icon.FromHandle(hicon))
                        return (Icon)borrowed.Clone();   // self-contained copy
                }
                finally { DestroyIcon(hicon); }
            }
        }
    }

    /// <summary>
    /// Application context: no main window,
    /// the app lives in the tray bar.
    /// </summary>
    sealed class TrayContext : ApplicationContext
    {
        private readonly NotifyIcon _tray;
        private EventWaitHandle _exitEvent;
        private System.Windows.Forms.Timer _exitTimer;
        private Microsoft.Win32.SessionEndingEventHandler _sessionEnding;
        private Microsoft.Win32.SessionEndedEventHandler _sessionEnded;

        public TrayContext()
        {
            try
            {
            Store.Init(); // periodic safety autosave
            Store.DbgAlways("avvio Post-it versione " + Program.Versione +
                            "  exe: " + Application.ExecutablePath);
            // The checked menu items are created here, before the notes are read:
            // without this preview the check would be the default one even if the
            // user had changed it (and the first click would re-enable the option
            // instead of disabling it).
            Store.PeekSettings();

            var menu = new ContextMenuStrip();
            menu.Items.Add("Nuovo post-it", null, (s, e) => NewNote());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Proprieta", null, (s, e) =>
            {
                using (var dlg = new PropertiesForm(Settings.Global,
                           "Proprieta - impostazioni per le nuove finestre",
                           res => { Settings.Global.CopyEditsFrom(res); Store.SaveAll(); }, false))
                {
                    dlg.ShowDialog();
                }
            });
            // "magnetic" windows: turns edge snapping on/off
            var snapItem = new ToolStripMenuItem("Finestre magnetiche (aggancio ai bordi)")
            {
                CheckOnClick = true,
                Checked = Settings.Snap,
            };
            snapItem.CheckedChanged += (s, e) =>
            {
                Settings.Snap = snapItem.Checked;
                Store.Dbg("finestre magnetiche = " + Settings.Snap);
                Store.SaveAll();
            };
            menu.Items.Add(snapItem);
            menu.Items.Add(new ToolStripSeparator());

            // post-its on all virtual desktops: the item can be used only
            // if the virtual desktops really exist, otherwise it stays gray
            var deskItem = new ToolStripMenuItem("Mostra i post-it su tutti i desktop")
            {
                CheckOnClick = true,
                Checked = Settings.AllDesktops,
            };
            deskItem.CheckedChanged += (s, e) =>
            {
                Settings.AllDesktops = deskItem.Checked;
                Store.Dbg("post-it su tutti i desktop = " + Settings.AllDesktops +
                          " (desktop virtuali: " + Desktops.Count() + ")");
                Store.SaveAll();
                foreach (StickyNote n in new List<StickyNote>(Store.OpenNotes)) n.ShowOnEveryDesktop();
            };
            menu.Opening += delegate
            {
                int nd = Desktops.Count();
                deskItem.Enabled = nd > 1;
                deskItem.ToolTipText = nd > 1
                    ? "i post-it compaiono su ognuno dei " + nd + " desktop virtuali"
                    : "su questo PC c'e' un solo desktop: l'opzione non serve";
                if (deskItem.Checked)
                    foreach (StickyNote n in new List<StickyNote>(Store.OpenNotes)) n.ShowOnEveryDesktop();
            };
            menu.Items.Add(deskItem);

            // debug log: turns the diagnostics written in debug.log on/off
            var logItem = new ToolStripMenuItem("Registro di debug")
            {
                CheckOnClick = true,
                Checked = Settings.DebugLog,
                ToolTipText = "la diagnostica viene scritta in " + Store.LogPath,
            };
            logItem.CheckedChanged += (s, e) =>
            {
                Settings.DebugLog = logItem.Checked;
                // this line is always written: so in the file one understands why
                // from a certain point on nothing appears anymore
                Store.DbgAlways("registro di debug = " + Settings.DebugLog + " (" + Store.LogPath + ")");
                Store.SaveAll();
            };
            menu.Items.Add(logItem);

            menu.Items.Add(new ToolStripSeparator());
            var trashItem = new ToolStripMenuItem();
            trashItem.Click += (s, e) => { using (var dlg = new TrashForm()) dlg.ShowDialog(); };
            // the number in parentheses must be the one seen when opening the
            // window: it updates on every delete/restore/purge (event
            // TrashChanged) and again as soon as the menu is opened
            Store.TrashChanged += delegate { trashItem.Text = TrashLabel(); };
            menu.Opening += delegate { trashItem.Text = TrashLabel(); };
            trashItem.Text = TrashLabel();
            menu.Items.Add(trashItem);

            // information about the app: the release number is already
            // in the item label, so it can be read at a glance
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Informazioni (versione " + Program.Versione + ")", null,
                           (s, e) => { using (var dlg = new AboutForm()) dlg.ShowDialog(); });

            menu.Items.Add("Esci", null, (s, e) => ExitFromTray());

            _tray = new NotifyIcon
            {
                Icon = PostItIcon.Create(),
                Text = "Post-it v" + Program.Versione + " - doppio clic per un nuovo biglietto",
                Visible = true,
                ContextMenuStrip = menu
            };
            _tray.MouseDoubleClick += (s, e) =>
            {
                if (e.Button == MouseButtons.Left) NewNote();
            };

            // "graceful" exit also from the command line (PostItNote.exe --esci):
            // a second start signals through a named system event;
            // we watch it from a timer on the UI itself (no
            // marshalling between threads: the exit already happens on the right thread)
            _exitEvent = new EventWaitHandle(false, EventResetMode.ManualReset, "PostItNote_ExitSignal");
            _exitTimer = new System.Windows.Forms.Timer();
            _exitTimer.Interval = 250;
            _exitTimer.Tick += (s, e) => { if (_exitEvent.WaitOne(0)) ExitFromTray(); };
            _exitTimer.Start();

            // Always saves: on normal exit, on the session closing
            // notification (logoff/shutdown) and when the session is already over.
            // In these cases the notes are NOT deleted from the file: the closing
            // of the windows is caused by the app exiting, not by the user.
            _sessionEnding = (s, e) => { Store.Exiting = true; Store.SaveAll(); };
            _sessionEnded = (s, e) => { Store.Exiting = true; Store.SaveAll(); };
            SystemEvents.SessionEnding += _sessionEnding;
            SystemEvents.SessionEnded += _sessionEnded;
            Application.ApplicationExit += (s, e) =>
            {
                Store.Exiting = true;
                Store.SaveAll();
                // Release what was hooked: after exiting no callbacks and no
                // handles left open (SystemEvents is a system-wide event: it
                // must be unhooked, and the tray icon disposed, so that the
                // icon does not remain "ghosted" in the tray bar).
                SystemEvents.SessionEnding -= _sessionEnding;
                SystemEvents.SessionEnded -= _sessionEnded;
                if (_exitTimer != null) { _exitTimer.Stop(); _exitTimer.Dispose(); _exitTimer = null; }
                if (_exitEvent != null) { _exitEvent.Close(); _exitEvent = null; }
                _tray.Visible = false;
                _tray.Dispose();
                PostItIcon.DisposeAll();
            };

            // Restores the notes that were open in the previous run
            Store.Load();
            Store.Dbg("ricostra: note da ripristinare = " + Store.Pending.Count);
            foreach (var d in Store.Pending)
            {
                var n = new StickyNote(d);
                n.Show();
                if (Store.RestoreFault || !n.RestoreCompleted || !n.IsHandleCreated)
                    throw new InvalidOperationException("Ripristino incompleto: salvataggi sospesi, note originali preservate.");
                Store.Dbg("ripristinata nota a (" + d.Left + "," + d.Top + ")");
            }
            if (Store.RestoreFault)
                throw new InvalidOperationException("Errore UI durante il ripristino: salvataggi sospesi.");
            Store.RestoreInProgress = false;
            Store.Pending.Clear();   // restore succeeded: the notes are now in OpenNotes, Pending is no longer needed
            Store.Dbg("ripristino completato: " + Store.OpenNotes.Count + " note");

            // If the notes file was unreadable the user must know right away:
            // the notice is sent as soon as the app message loop is running.
            if (Store.LoadProblem != null) Store.ShowLoadProblem(Store.LoadProblem);

#if DEBUG
            // ---- Test switches: compiled ONLY into the test build ----
            // (csc /define:DEBUG). The production exe does not contain them.

            // test switch: "PostItNote.exe --new" immediately opens a
            // note (lets you test saving and restoring)
            string[] cmd = Environment.GetCommandLineArgs();
            if (cmd.Length > 1 && cmd[1] == "--new") NewNote();

            // test switch: "--desktest" writes in the log what can really
            // be done with virtual desktops on this PC: how many there are, whether
            // Progman exists, whether the note attaches/detaches and in what
            // stacking order it ends up when opened
            if (cmd.Length > 1 && cmd[1] == "--desktest")
            {
                Store.Dbg("desktest: desktop virtuali nel registro = " + Desktops.Count());
                var n = NewNote();
                n.SetText("prova desktop");
                Store.Dbg("desktest: nota#" + n.NoteId + " proprietario finestra = " + Desktops.OwnerOf(n.Handle) +
                          " (Progman = " + (Desktops.OwnerOf(n.Handle) != IntPtr.Zero) + ")");
                Store.Dbg("desktest: attacco a Progman riuscito = " + Desktops.AttachToShell(n.Handle, true) +
                          "  proprietario adesso = " + Desktops.OwnerOf(n.Handle));
                Store.Dbg("desktest: finestre visibili sopra il biglietto dopo l'alzata = " +
                          (Desktops.VisibleAbove(n.Handle)));
                n.RaiseAboveEverything();
                Store.Dbg("desktest: attacco tolto, riuscito = " + Desktops.AttachToShell(n.Handle, false) +
                          "  proprietario adesso = " + Desktops.OwnerOf(n.Handle));
                var killer = new System.Windows.Forms.Timer();
                killer.Interval = 2500;
                killer.Tick += (s, e) => { killer.Stop(); ExitFromTray(); };
                killer.Start();
            }

            // test switch: "--dumpmenu" opens a note and writes
            // in the log the items of its right-button menu, then simulates the click
            // on the "Sempre in primo piano" item
            if (cmd.Length > 1 && cmd[1] == "--dumpmenu")
            {
                var n = NewNote();
                n.TestMenu();
            }

            // test switch: "--testclose" opens an empty note, checks the "x"
            // on the right of its strip (position, pointer test, also when
            // rolled) and simulates the click: the note closes and, being
            // empty, does not go into the history of deleted notes
            if (cmd.Length > 1 && cmd[1] == "--testclose")
            {
                var n = NewNote();
                n.TestCloseButton();
            }

            // test switch: "--testbig" opens a note, puts it near the bottom of
            // the screen and fills it with much more text than the space
            // available: the note must NOT move, its bottom edge must stay on
            // screen and the scrollbar must take over. The note is then closed
            // without leaving any trace (not even in the history)
            if (cmd.Length > 1 && cmd[1] == "--testbig")
            {
                var n = NewNote();
                n.TestBigText();
            }

            // test switch: "--testresize" opens an empty note at a known
            // position and keeps it open 20 seconds: the test script drags its
            // bottom edge far below the screen, and the note must stop at the
            // edge of the work area (its grip must never get lost). Then the
            // note is closed without leaving any trace
            if (cmd.Length > 1 && cmd[1] == "--testresize")
            {
                var n = NewNote();
                n.TestResizeHelper();
            }

            // test switch: "--testshrink" opens a note filled with a lot of text
            // (the automatic fitting takes it to the maximum height available)
            // and keeps it open 20 seconds: the script drags its bottom edge up.
            // The height must stay where the user left it, with the vertical
            // scrollbar taking over the text. Then the note is closed without
            // leaving any trace
            if (cmd.Length > 1 && cmd[1] == "--testshrink")
            {
                var n = NewNote();
                // "--testshrink keep": the note is NOT closed automatically, the
                // script checks it in notes.xml and restarts the app to see that
                // the height chosen by hand survives
                n.TestShrinkHelper(cmd.Length > 2 && cmd[2] == "keep");
            }

            // test switch: "--droptest" closes without leaving any trace the
            // notes left open by the tests (they contain only the filler text
            // "riga di prova numero ..."): used to clean up after a test run
            if (cmd.Length > 1 && cmd[1] == "--droptest")
            {
                var junk = new List<StickyNote>();
                foreach (StickyNote n in Store.OpenNotes)
                    if (n.IsTestContent()) junk.Add(n);
                foreach (StickyNote n in junk) n.CloseForTest();
                Store.Dbg("droptest: note di prova chiuse = " + junk.Count +
                          ", note rimaste = " + Store.OpenNotes.Count);
            }

            // test switch: "--top 1|0" opens a note and
            // turns "always on top" on/off (tests the
            // right-button menu item, the window and the save to file)
            if (cmd.Length > 2 && cmd[1] == "--top")
            {
                var n = NewNote();
                n.SetText("prova primo piano");
                n.SetOnTop(cmd[2] == "1");
            }

            // automatic save/restore test: writes the text into
            // a new note (with the same mechanisms as typing) and
            // after a second closes the app like "Esci" from the tray menu would
            if (cmd.Length > 2 && cmd[1] == "--testtext")
            {
                var n = NewNote();
                n.SetText(cmd[2]);
                if (cmd.Length > 3 && cmd[3] == "--rich") n.TestFormat();
                var killer = new System.Windows.Forms.Timer();
                killer.Interval = 1500;
                killer.Tick += (s, e) => { killer.Stop(); ExitFromTray(); };
                killer.Start();
            }

            // automatic "fit height" and title re-centering test:
            // --testfit <text> [width1] [width2] ... [--then <text2>] [--fit]
            // in the text: "|" = newline, "_" = space (the command line does not
            // accept arguments with spaces). Creates a note with a bold
            // title, writes the text, then changes the width in sequence
            // (900 ms, 1300 ms, ...): the title must re-center and the height
            // must change BY ITSELF according to the lines needed. With --then
            // it replaces the text with a shorter one (the window must
            // shrink without manual commands); with --fit it invokes the
            // "Adatta altezza al testo" menu item.
            if (cmd.Length > 2 && cmd[1] == "--testfit")
            {
                var n = NewNote();
                n.Location = new Point(1400, 700);
                n.ClientSize = new Size(320, 140);
                n.SetTitle("TITOLO CENTRO", !cmd.Any(a => a == "--nobold"));
                n.Opacity = 1.0;   // without transparency the pixel test is clean
                n.SetText(cmd[2].Replace("|", "\n").Replace("_", " "));

                int dummy;
                var widths = cmd.Skip(3).Where(a => int.TryParse(a, out dummy) && dummy >= 140)
                                .Select(int.Parse).ToList();
                for (int i = 0; i < widths.Count; i++)
                {
                    int w = widths[i];
                    var shrink = new System.Windows.Forms.Timer();
                    shrink.Interval = 900 + 400 * i;
                    shrink.Tick += (s, e) =>
                    {
                        shrink.Stop();
                        Store.Dbg("TESTFIT: larghezza -> " + w + " (h prima " + n.ClientSize.Height + ")");
                        n.ClientSize = new Size(w, n.ClientSize.Height);
                        Store.Dbg("TESTFIT: rect " + n.Left + "," + n.Top + " " +
                                  n.ClientSize.Width + "x" + n.ClientSize.Height);
                    };
                    shrink.Start();
                }

                int tEnd = 900 + 400 * widths.Count;

                // "--then <text2>": shorter text, to see the window
                // shrinking by itself
                int ti = Array.IndexOf(cmd, "--then");
                if (ti >= 0 && ti + 1 < cmd.Length)
                {
                    string then = cmd[ti + 1];
                    var replacer = new System.Windows.Forms.Timer();
                    replacer.Interval = tEnd + 700;
                    replacer.Tick += (s, e) =>
                    {
                        replacer.Stop();
                        Store.Dbg("TESTFIT: testo sostituito (h prima " + n.ClientSize.Height + ")");
                        n.SetText(then.Replace("|", "\n").Replace("_", " "));
                        Store.Dbg("TESTFIT: rect dopo il testo corto " + n.Left + "," + n.Top + " " +
                                  n.ClientSize.Width + "x" + n.ClientSize.Height);
                    };
                    replacer.Start();
                    tEnd += 700;
                }

                // "--fit": shrinks the window flush with the last line of text
                if (cmd.Any(a => a == "--fit"))
                {
                    var fitter = new System.Windows.Forms.Timer();
                    fitter.Interval = tEnd + 800;
                    fitter.Tick += (s, e) =>
                    {
                        fitter.Stop();
                        Store.Dbg("TESTFIT: fit da h=" + n.ClientSize.Height);
                        n.FitHeightToText();
                        Store.Dbg("TESTFIT: rect dopo il fit " + n.Left + "," + n.Top + " " +
                                  n.ClientSize.Width + "x" + n.ClientSize.Height);
                    };
                    fitter.Start();
                    tEnd += 800;
                }
                var killer2 = new System.Windows.Forms.Timer();
                killer2.Interval = tEnd + 1200;
                killer2.Tick += (s, e) => { killer2.Stop(); ExitFromTray(); };
                killer2.Start();
            }

            // automatic test of PASTE (Ctrl+V), the real case where the
            // text arrives all at once and the cursor stays at the end:
            // --testpaste <text>  ("|" = newline, "_" = space)
            // opens a 320x120 note, pastes, and the window must grow
            // BY ITSELF until all the text is shown (view back on top)
            if (cmd.Length > 2 && cmd[1] == "--testpaste")
            {
                var n = NewNote();
                n.Location = new Point(1200, 260);
                n.ClientSize = new Size(320, 120);
                n.Opacity = 1.0;
                n.Diag("biglietto nuovo, prima dell'incolla");

                var paster = new System.Windows.Forms.Timer();
                paster.Interval = 700;
                paster.Tick += (s, e) =>
                {
                    paster.Stop();
                    n.TestPaste(cmd[2].Replace("|", "\n").Replace("_", " "));
                    n.Diag("subito dopo l'incolla");
                };
                paster.Start();

                var check = new System.Windows.Forms.Timer();
                check.Interval = 2000;
                check.Tick += (s, e) => { check.Stop(); n.Diag("dopo 1,3 secondi"); };
                check.Start();

                // the text is shortened: the window must shrink flush with the
                // remaining line, even if the box was scrolled to the bottom
                var shorter = new System.Windows.Forms.Timer();
                shorter.Interval = 2800;
                shorter.Tick += (s, e) =>
                {
                    shorter.Stop();
                    n.Diag("prima di accorciare");
                    n.SetText("Una_riga_corta_sola".Replace("_", " "));
                    n.Diag("dopo accorciato");
                };
                shorter.Start();

                // text twice as long as the screen: the window
                // stops at the screen edge and the box stays scrolled; the
                // following measurements must still be correct
                var huge = new System.Windows.Forms.Timer();
                huge.Interval = 3600;
                huge.Tick += (s, e) =>
                {
                    huge.Stop();
                    n.TestPaste(cmd[2].Replace("|", "\n").Replace("_", " "));
                    n.TestPaste(cmd[2].Replace("|", "\n").Replace("_", " "));
                    n.Diag("dopo il doppio incolla ( oltre lo schermo)");
                };
                huge.Start();

                var killer3 = new System.Windows.Forms.Timer();
                killer3.Interval = 5200;
                killer3.Tick += (s, e) => { killer3.Stop(); ExitFromTray(); };
                killer3.Start();
            }
#endif
            }
            catch
            {
                Cleanup();
                throw;
            }
        }

        private void Cleanup()
        {
            if (_sessionEnding != null) SystemEvents.SessionEnding -= _sessionEnding;
            if (_sessionEnded != null) SystemEvents.SessionEnded -= _sessionEnded;
            if (_exitTimer != null) { _exitTimer.Stop(); _exitTimer.Dispose(); _exitTimer = null; }
            if (_exitEvent != null) { _exitEvent.Close(); _exitEvent = null; }
            if (_tray != null)
            {
                _tray.Visible = false;
                _tray.Dispose();
            }
            PostItIcon.DisposeAll();
        }

        /// <summary>
        /// New post-it: born AT THE CENTER of the screen (and not at the top). On PCs
        /// with more monitors the screen where the pointer is used, so the
        /// note appears where the work is happening. A note that follows the
        /// text (automatic fitting) "shrinks" right away to the first line:
        /// for this it is fitted and THEN re-centered, so the real center of the
        /// note is truly the center of the screen.
        /// </summary>
        /// <summary>Label of the "Note cancellate" item in the tray
        /// bar menu: the number in parentheses is always the one that will be seen
        /// when opening the history window.</summary>
        private static string TrashLabel()
        {
            return "Note cancellate (storico: " + Store.TrashCount + ")";
        }

        private StickyNote NewNote()
        {
            var wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            int x = wa.Left + (wa.Width - StickyNote.NoteWidth) / 2;
            int y = wa.Top + (wa.Height - StickyNote.NoteHeight) / 2;

            var note = new StickyNote(new Point(x, y));
            note.Show();
            if (note.FitsAutomatically) note.FitHeightToText();
            note.CenterOnScreen();
            // besides the center, the new note must also BE SEEN right away: it goes
            // in front of all the windows open on the desktop
            note.ShowOnEveryDesktop();
            note.RaiseAboveEverything();

            // the new note must appear right away in the notes file and
            // in the newest backup copy, without waiting for the 600 ms of
            // calm or the 8-second periodic save
            if (!Store.SaveNow())
                MessageBox.Show(null,
                    "La nota e' aperta, ma non e' stato possibile salvarla in notes.xml.\n" +
                    "Il file precedente e' stato preservato.",
                    "Post-it - salvataggio", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            Store.BackupNow();
            return note;
        }

        /// <summary>Normal application shutdown (like "Esci" from the menu).</summary>
        private void ExitFromTray()
        {
            if (!Store.SaveAll())
            {
                var answer = MessageBox.Show(null,
                    "Il salvataggio delle note non e' riuscito.\n" +
                    "Esci comunque senza salvare le modifiche recenti?\n" +
                    "Il file precedente non verra' cancellato.",
                    "Post-it - uscita", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (answer != DialogResult.Yes) return;
            }
            Store.Exiting = true;   // the windows close, the notes stay
            _tray.Visible = false;
            ExitThread();
        }
    }

    /// <summary>
    /// Properties window: pastel color, transparency,
    /// font family/size/style.
    /// The changes are passed to the caller through onAccept.
    /// </summary>
    sealed class PropertiesForm : Form
    {
        private readonly NoteSettings _cur;
        private readonly Action<NoteSettings> _onAccept;

        private readonly List<RadioButton> _colorRadios = new List<RadioButton>();
        private TrackBar _track;
        private Label _trackLabel;
        private ComboBox _familyCombo;
        private ComboBox _sizeCombo;
        private CheckBox _boldCheck;
        private CheckBox _italicCheck;
        private Label _preview;
        private Font _previewFont;          // the preview font, released at every change
        private TextBox _titleBox;          // only in the post-it properties
        private CheckBox _titleBoldCheck;   // bold title (note only)
        private CheckBox _autoStartCheck;   // only in the app properties
        private CheckBox _traspPersistCheck;   // only in the app properties

        public PropertiesForm(NoteSettings current, string title, Action<NoteSettings> onAccept, bool noteScoped)
        {
            _cur = current.Clone();
            _onAccept = onAccept;
            // in the app properties the transparency group is taller to
            // host the "Mantieni la trasparenza al riavvio" checkbox: everything
            // that comes after moves down by 24 pixels. In the post-it
            // properties (noteScoped) the shift stays 0 and the layout does not change.
            int shift = noteScoped ? 0 : 24;

            Text = title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(404, 434 + shift);
            Font = new Font("Segoe UI", 9f);

            // ---- Color Group ----
            var gCol = new GroupBox { Text = "Colore del post-it", Location = new Point(12, 8), Size = new Size(380, 92) };
            for (int i = 0; i < Palette.All.Length; i++)
            {
                var pc = Palette.All[i];
                int x = 16 + (i % 2) * 190;
                int y = 22 + (i / 2) * 30;
                var rb = new RadioButton { Text = pc.Name, Location = new Point(x, y), AutoSize = true, Checked = pc.Name == _cur.Color.Name, Tag = pc };
                rb.CheckedChanged += (s, e) => UpdatePreview();
                _colorRadios.Add(rb);
                gCol.Controls.Add(rb);
                // the colored square can be clicked: it does the same job as the
                // radio button, so the color can be chosen without aiming at the radio
                var swatch = new Panel
                {
                    Location = new Point(x + 70, y + 2),
                    Size = new Size(34, 16),
                    BackColor = pc.Back,
                    BorderStyle = BorderStyle.FixedSingle,
                    Cursor = Cursors.Hand,
                };
                swatch.Click += (s, e) => rb.Checked = true;
                gCol.Controls.Add(swatch);
            }
            Controls.Add(gCol);

            // ---- Transparency Group ----
            var gTr = new GroupBox { Text = "Trasparenza della finestra", Location = new Point(12, 108), Size = new Size(380, 92 + shift) };
            _track = new TrackBar
            {
                Location = new Point(12, 20),
                Size = new Size(355, 42),
                Minimum = 0,
                Maximum = 90,
                SmallChange = 5,
                LargeChange = 15,
                TickStyle = TickStyle.BottomRight,
                Value = (int)Math.Round((1.0 - _cur.Opacity) * 100.0),
            };
            _track.Scroll += (s, e) => UpdateTrackLabel();
            _trackLabel = new Label { Location = new Point(16, 68), Size = new Size(340, 18) };
            gTr.Controls.Add(_track);
            gTr.Controls.Add(_trackLabel);
            // in the app properties (not of the single post-it) the checkbox
            // decides whether the chosen transparency stays valid also after restart
            if (!noteScoped)
            {
                _traspPersistCheck = new CheckBox
                {
                    Text = "Mantieni la trasparenza al riavvio",
                    Location = new Point(16, 90),
                    AutoSize = true,
                    Checked = Settings.TraspPersist,
                };
                gTr.Controls.Add(_traspPersistCheck);
            }
            Controls.Add(gTr);

            // ---- Extra row: title (for the note) or auto-start (for the app) ----
            if (noteScoped)
            {
                Controls.Add(new Label { Text = "Titolo:", Location = new Point(12, 213), AutoSize = true });
                _titleBox = new TextBox { Location = new Point(60, 210), Size = new Size(238, 23), Text = _cur.Title ?? "" };
                Controls.Add(_titleBox);
            // bold checkbox for the title:
            // off = normal title, on = bold title
                _titleBoldCheck = new CheckBox
                {
                    Text = "Grassetto",
                    Location = new Point(306, 212),
                    AutoSize = true,
                    Checked = _cur.TitleBold,
                };
                Controls.Add(_titleBoldCheck);
            }
            else
            {
                _autoStartCheck = new CheckBox
                {
                    Text = "Esegui automaticamente all'avvio di Windows",
                    Location = new Point(14, 211 + shift),
                    AutoSize = true,
                    Checked = AutoStart.IsEnabled(),
                };
                Controls.Add(_autoStartCheck);
            }

            // ---- Font Group ----
            var gF = new GroupBox { Text = "Carattere del testo", Location = new Point(12, 240 + shift), Size = new Size(380, 148) };
            gF.Controls.Add(new Label { Text = "Nome:", Location = new Point(12, 26), AutoSize = true });
            _familyCombo = new ComboBox
            {
                Location = new Point(58, 23),
                Size = new Size(190, 23),
                DropDownStyle = ComboBoxStyle.DropDownList,
            };
            foreach (var fam in Settings.FontFamilies()) _familyCombo.Items.Add(fam);
            if (!_familyCombo.Items.Contains(_cur.FontFamily)) _familyCombo.Items.Add(_cur.FontFamily);
            _familyCombo.SelectedItem = _cur.FontFamily;
            _familyCombo.SelectedIndexChanged += (s, e) => UpdatePreview();
            gF.Controls.Add(_familyCombo);

            gF.Controls.Add(new Label { Text = "Dim.:", Location = new Point(260, 26), AutoSize = true });
            _sizeCombo = new ComboBox
            {
                Location = new Point(300, 23),
                Size = new Size(60, 23),
                DropDownStyle = ComboBoxStyle.DropDownList,
            };
            foreach (var sz in Settings.FontSizes) _sizeCombo.Items.Add(((int)sz).ToString());
            int sel = 0;
            for (int i = 0; i < Settings.FontSizes.Length; i++)
                if (Math.Abs(Settings.FontSizes[i] - _cur.FontSize) < 0.01f) sel = i;
            _sizeCombo.SelectedIndex = sel;
            _sizeCombo.SelectedIndexChanged += (s, e) => UpdatePreview();
            gF.Controls.Add(_sizeCombo);

            _boldCheck = new CheckBox { Text = "Grassetto", Location = new Point(16, 56), AutoSize = true, Checked = _cur.Bold };
            _italicCheck = new CheckBox { Text = "Corsivo", Location = new Point(120, 56), AutoSize = true, Checked = _cur.Italic };
            _boldCheck.CheckedChanged += (s, e) => UpdatePreview();
            _italicCheck.CheckedChanged += (s, e) => UpdatePreview();
            gF.Controls.Add(_boldCheck);
            gF.Controls.Add(_italicCheck);

            _preview = new Label
            {
                Text = "Anteprima: AaBbCc 123 il mio post-it",
                Location = new Point(16, 86),
                Size = new Size(348, 44),
                BorderStyle = BorderStyle.FixedSingle,
                TextAlign = ContentAlignment.MiddleLeft,
                BackColor = _cur.Color.Back,
                Padding = new Padding(6, 0, 6, 0),
            };
            gF.Controls.Add(_preview);
            Controls.Add(gF);

            // ---- Buttons ----
            var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(212, 394 + shift), Size = new Size(85, 26) };
            var cancel = new Button { Text = "Annulla", DialogResult = DialogResult.Cancel, Location = new Point(307, 394 + shift), Size = new Size(85, 26) };
            ok.Click += (s, e) => Accept();
            Controls.Add(ok);
            Controls.Add(cancel);
            AcceptButton = ok;
            CancelButton = cancel;

            UpdateTrackLabel();
            UpdatePreview();
        }

        private NoteColor SelectedColor()
        {
            foreach (var rb in _colorRadios)
                if (rb.Checked) return (NoteColor)rb.Tag;
            return Palette.Giallo;
        }

        private void UpdateTrackLabel()
        {
            int trasp = _track.Value;
            _trackLabel.Text = "Trasparenza: " + trasp + "%   (finestra " + (100 - trasp) + "% opaca)";
        }

        private void UpdatePreview()
        {
            try
            {
                var fam = _familyCombo.SelectedItem != null ? _familyCombo.SelectedItem.ToString() : "Segoe UI";
                float size = float.Parse((string)_sizeCombo.SelectedItem);
                var style = FontStyle.Regular;
                if (_boldCheck.Checked) style |= FontStyle.Bold;
                if (_italicCheck.Checked) style |= FontStyle.Italic;
                var nf = new Font(fam, size, style);
                _preview.Font = nf;
                if (_previewFont != null) _previewFont.Dispose();   // release the previous one
                _previewFont = nf;
                _preview.BackColor = SelectedColor().Back;
            }
            catch (Exception ex) { Store.Dbg("anteprima: " + ex.Message); }
        }

        private void Accept()
        {
            var res = new NoteSettings();
            res.Color = SelectedColor();
            res.Opacity = 1.0 - _track.Value / 100.0;
            if (_familyCombo.SelectedItem != null) res.FontFamily = _familyCombo.SelectedItem.ToString();
            res.FontSize = float.Parse((string)_sizeCombo.SelectedItem);
            res.Bold = _boldCheck.Checked;
            res.Italic = _italicCheck.Checked;
            if (_titleBox != null) res.Title = _titleBox.Text;
            if (_titleBoldCheck != null) res.TitleBold = _titleBoldCheck.Checked;
            if (_autoStartCheck != null && !AutoStart.Set(_autoStartCheck.Checked))
            {
                MessageBox.Show(this, "Non è stato possibile aggiornare l'avvio automatico di Windows.",
                    "Post-it - proprietà", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (_traspPersistCheck != null) Settings.TraspPersist = _traspPersistCheck.Checked;
            _onAccept(res);
            Close();
        }
    }

    /// <summary>
    /// The real post-it: borderless little window in the
    /// chosen color, draggable, with a TextBox for the notes and a
    /// context menu with the same options as the Properties window.
    /// </summary>
    sealed class StickyNote : Form
    {
        public const int NoteWidth = 260;
        public const int NoteHeight = 260;   // size of a new note

        private const int WM_NCHITTEST = 0x0084;
        private const int WM_NCLBUTTONDBLCLK = 0x00A3;
        private const int WM_CONTEXTMENU = 0x007B;
        private const int WM_MOVING = 0x0216;    // move in progress (dragging)
        private const int WM_GETMINMAXINFO = 0x0024;  // Windows asks the size limits
        private const int WM_ENTERSIZEMOVE = 0x0231;  // start of border/corner drag
        private const int WM_EXITSIZEMOVE = 0x0232;   // end of the drag
        private const int HTCLIENT = 1;
        private const int HTCAPTION = 2;
        private const int HTRIGHT = 11;
        private const int HTBOTTOM = 15;
        private const int HTBOTTOMRIGHT = 17;

        private const int GRIP = 8; // thickness of the "resize" borders
        private const int StripHeight = 18; // height of the strip at the top of the note
        private const int CloseSize = 16;   // side of the "x" that closes the note (on the strip)
        private const int CloseMargin = 2;  // distance of the "x" from the right edge of the strip
        // "magnetic" windows: within this distance the side being
        // brought near an edge snaps to it (in pixels)
        private const int SNAP = 14;

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect { public int Left, Top, Right, Bottom; }

        // MINMAXINFO: the limits Windows applies while the user resizes the
        // window by hand (the fields we care about are the last two).
        // The layout must match the Win32 structure EXACTLY: five points.
        [StructLayout(LayoutKind.Sequential)]
        private struct MinMaxInfo
        {
            public Point Reserved, MaxSize, MaxPosition, MinTrackSize, MaxTrackSize;
        }

        private readonly NoteSettings _s;   // settings of THIS post-it
        private readonly NoteTextBox _text;
        private readonly DragThroughPanel _strip;
        private readonly DragThroughPanel _pad;
        private ScrollIcon _scroll;          // scroll icon on the strip: rolls/unrolls
        private CloseIcon _close;            // "x" on the right of the strip: closes this note
        private ToolTip _closeTip;           // "Chiudi post-it" hint over the "x"
        private bool _rolled;                // true = rolled note (only the strip is visible)
        private bool _layoutReady;
        private bool _scrollUpdateQueued;
        private bool _updatingScrollBars;
        public bool RestoreCompleted { get; private set; }
        // a note created by the automatic tests closes without leaving traces
        // (it does not go into the history of deleted notes)
        private bool _testNoTrace;
        private int _unrollH;                // inner height to restore when unrolling
        private Font _titleFont;             // font of the drawn title
        private bool _titleFontBold = false; // bold currently applied
        private ContextMenuStrip _menu;
        private ToolStripMenuItem _topItem;   // "Sempre in primo piano" menu item

        // diagnostics: unique identifier of the note and last text
        // actually typed in the box (to compare it with the
        // snapshot taken at save time)
        private static int _nextNoteId = 0;
        public readonly int NoteId;
        private string _lastTyped = "";
        // in-memory copies of the "rich" content (RTF) and of the links, used by
        // the save: read while the box is alive, NEVER during closing
        private string _lastRtf = "";
        // links present in the text (own list: the Links property of
        // the RichTextBox is not available in the WinForms of this system)
        private readonly List<NoteLink> _noteLinks = new List<NoteLink>();
        // true when the mouse is over linked text ("hand" cursor)
        private bool _overLink;
        // last "edge snapping" correction applied (to avoid
        // flooding the log at every millimeter of dragging)
        private int _snapDX, _snapDY;
        // rich content to apply when the note is restored
        private string _restoreRtf = "";
        private List<NoteLink> _restoreLinks = new List<NoteLink>();
        // ---------- undo / redo (CTRL+Z / CTRL+Y) ----------
        // Application stack: every change stores the previous
        // state (the full RTF, so formatting and links are not lost).
        // The internal memory of the text box is not relied on, because
        // it empties by itself when the text is reassigned (restoring
        // a saved note, "bare" paste) and with it CTRL+Z disappears.
        private readonly List<string> _undoStack = new List<string>();
        private readonly List<string> _redoStack = new List<string>();
        private string _lastState = "";     // RTF of the last consolidated state
        private bool _undoing = false;      // true while an undo reassigns the text
        // true while a formatting change is applied in several steps: the
        // TextChanged handler stays quiet and everything is recorded once
        private bool _batching = false;
        private const int UndoLimit = 120;  // how many steps back to keep in memory
        private const int UndoCharsMax = 4000000;  // ...and at most ~8 MB of RTF text
        private int _undoChars;                    // total length of the undo stack
        public int LastTypedLength { get { return _lastTyped.Length; } }
        // true for a note that came back from the history and whose entry could
        // not be removed: closing it again must not register it a second time
        public bool SkipHistoryOnClose = false;

        // formatting menu for the selected text
        private ContextMenuStrip _fmtMenu;
        private ToolStripMenuItem _clipPaste;   // "Incolla" of the text menu
        private int _fmtStart, _fmtLen;
        private readonly List<ToolStripMenuItem> _fmtFamilyItems = new List<ToolStripMenuItem>();
        private readonly List<ToolStripMenuItem> _fmtSizeItems = new List<ToolStripMenuItem>();
        private readonly List<ToolStripMenuItem> _fmtStyleItems = new List<ToolStripMenuItem>();
        private static readonly float[] FmtSizes = { 8f, 9f, 10f, 11f, 12f, 14f, 16f, 20f, 24f, 28f, 36f, 48f };
        private Font _appliedFont;

        public StickyNote(Point location) : this(null, location) { }

        public StickyNote(NoteData d) : this(d, new Point(d.Left, d.Top)) { }

        private StickyNote(NoteData data, Point location)
        {
            _s = data != null ? data.Settings : Settings.Global.Clone();

            // if the saved position is no longer on screen, center it.
            // The check looks at ALL the screens: a note that was on a
            // second monitor stays there as long as the monitor is connected
            // (before, only the primary screen was considered, so the notes
            // on the other monitors were dragged back to the primary at
            // every start).
            var savedRect = new Rectangle(location, new Size(100, 100));
            bool onScreen = false;
            foreach (var sc in Screen.AllScreens)
                if (sc.WorkingArea.IntersectsWith(savedRect)) { onScreen = true; break; }
            if (!onScreen)
            {
                var wa = Screen.PrimaryScreen.WorkingArea;
                location = new Point(wa.Left + (wa.Width - NoteWidth) / 2,
                                     wa.Top + (wa.Height - NoteHeight) / 2);
            }

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Location = location;
            ClientSize = new Size(NoteWidth, NoteHeight);
            // the minimum takes into account only the title strip and one
            // line of writing: the window can be shrunk almost flush
            MinimumSize = new Size(140, 44);
            ShowInTaskbar = false;
            Text = "Post-it";

            _pad = new DragThroughPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10, 6, 10, 8),
            };
            _text = new NoteTextBox
            {
                BorderStyle = BorderStyle.None,
                ForeColor = Color.FromArgb(60, 50, 20),
                ScrollBars = RichTextBoxScrollBars.None,
                DetectUrls = false,
                HideSelection = false,   // the selection stays visible even when the focus is elsewhere
                Dock = DockStyle.Fill,
            };
            _text.FormatMenuRequested += ShowFormatMenu;
            // opening links: CTRL+click on linked text
            _text.MouseDown += (s, e) =>
            {
                if (e.Button != MouseButtons.Left || (ModifierKeys & Keys.Control) == 0) return;
                int idx = _text.GetCharIndexFromPosition(e.Location);
                foreach (var l in _noteLinks)
                    if (idx >= l.Start && idx < l.Start + l.Len) { OpenLink(l.Url); return; }
            };
            // over linked text the cursor becomes a "hand"
            _text.MouseMove += (s, e) =>
            {
                int idx = _text.GetCharIndexFromPosition(e.Location);
                bool over = false;
                foreach (var l in _noteLinks)
                    if (idx >= l.Start && idx < l.Start + l.Len) { over = true; break; }
                if (over != _overLink)
                {
                    _overLink = over;
                    _text.Cursor = over ? Cursors.Hand : Cursors.IBeam;
                    Store.Dbg("nota#" + NoteId + " cursore link=" + over);
                }
            };
            _pad.Controls.Add(_text);

            // top strip ("adhesive" part): the title is DRAWN
            // (no child control), so the whole strip stays
            // usable for dragging the window
            _strip = new DragThroughPanel { Dock = DockStyle.Top, Height = StripHeight };
            _strip.Paint += (s, e) =>
            {
                string t = _s.Title ?? "";
                if (t.Length == 0) return;
                // the title stays centered but leaves the icon space free on
                // BOTH sides: the scroll on the left, the "x" on the right
                Rectangle tr = new Rectangle(20, 0,
                                  Math.Max(0, _strip.Width - 20 - (CloseSize + CloseMargin)),
                                  _strip.Height);
                TextRenderer.DrawText(e.Graphics, t, TitleFont(), tr,
                                      Color.FromArgb(60, 50, 20),
                                      TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                                      TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            };
            // THE TITLE MUST BE REDRAWN EVERY TIME THE WIDTH CHANGES:
            // the title is drawn (it is not a control), so without
            // this invalidation the old pixels stayed in place
            // and the text seemed "frozen" instead of re-centering.
            _strip.SizeChanged += (s, e) => { _strip.Invalidate(); PlaceCloseIcon(); };

            // "scroll" icon at the top left on the strip: clicking it
            // the post-it rolls up (only the strip stays visible) or unrolls
            _scroll = new ScrollIcon();
            _scroll.Location = new Point(2, 1);
            _scroll.Click += (s, e) => ToggleRoll();
            _strip.Controls.Add(_scroll);

            // "x" at the top right of the strip: one click closes THIS
            // post-it, without opening the menu with the right button
            _close = new CloseIcon();
            _close.Click += (s, e) => CloseFromStrip();
            _strip.Controls.Add(_close);

            Controls.Add(_pad);
            Controls.Add(_strip);
            // the strip takes its real width only when it is docked:
            // the "x" is placed after, so it really sticks to the right edge
            PlaceCloseIcon();
            _closeTip = new ToolTip();
            _closeTip.SetToolTip(_close, "Chiudi post-it");
            // the ToolTip is a component, not a control: it is released
            // together with the window
            Disposed += (s, e) =>
            {
                if (_closeTip != null) _closeTip.Dispose();
                if (_titleFont != null) { _titleFont.Dispose(); _titleFont = null; }
                if (_appliedFont != null) { _appliedFont.Dispose(); _appliedFont = null; }
            };

            // restoring size and text of a saved note
            if (data != null)
            {
                // the saved size is limited to what the screen really holds
                // below/around the saved position: a note saved on a bigger
                // screen (or taller than the screen) does not come back with
                // its bottom edge, and its resize grip, off screen.
                // Normally the position is preserved. If the actual note would
                // not fit below/right of the saved point, recentre it so its
                // bottom and right resize grips remain reachable.
                var wa = Screen.FromPoint(location).WorkingArea;
                int w = Math.Max(MinimumSize.Width, Math.Min(data.Width, wa.Width));
                int h = Math.Max(MinimumSize.Height, Math.Min(data.Height, MaxClientHeight()));
                if (location.X < wa.Left || location.Y < wa.Top ||
                    wa.Right - location.X < w || wa.Bottom - location.Y < h)
                {
                    location = new Point(wa.Left + Math.Max(0, (wa.Width - w) / 2),
                                         wa.Top + Math.Max(0, (wa.Height - h) / 2));
                    Location = location;
                    wa = Screen.FromPoint(location).WorkingArea;
                    w = Math.Max(MinimumSize.Width, Math.Min(data.Width, wa.Width));
                    h = Math.Max(MinimumSize.Height, Math.Min(data.Height, MaxClientHeight()));
                }
                ClientSize = new Size(w, h);
                // the height the user chose by hand is restored as such: the
                // automatic fitting will not lengthen the note again
                _manualH = data.ManualHeight;
                if (w != data.Width || h != data.Height)
                    Store.Dbg("creata nota DA FILE: dimensione " + data.Width + "x" + data.Height +
                              " limitata a " + w + "x" + h + " (schermo " + wa.Width + "x" +
                              wa.Height + " dalla posizione " + location.X + "," + location.Y + ")");
                // Keeps the plain text even if the RTF restore fails.
                _text.Text = data.Text ?? "";
                _restoreRtf = data.Rtf ?? "";
                _restoreLinks = data.Links ?? new List<NoteLink>();
            }
            // the in-memory copy of the text starts from the restored one
            // (the TextChanged handler will be hooked up after)
            _lastTyped = _text.Text;

            // thin border around the note
            Paint += (s, e) =>
            {
                using (var pen = new Pen(_s.Color.Border))
                    e.Graphics.DrawRectangle(pen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
            };

            // the note takes part in the registry of open windows
            NoteId = ++_nextNoteId;
            // v1.16.7: keep the full dimensions until RichEdit is created.
            // The rolled state will be applied only at the end of Load.
            // the desktop attachment and the "tool" mark must be redone every
            // time the window is created (Windows recreates it also
            // by itself, for example at logoff)
            HandleCreated += (s, e) =>
            {
                if (!_layoutReady) return; // the first attachment happens in Shown
                try { BeginInvoke((Action)(() => {
                    if (IsDisposed || !IsHandleCreated) return;
                    Desktops.MakeToolWindow(Handle, true);
                    ShowOnEveryDesktop();
                })); }
                catch (Exception ex) { Store.LogException("aggancio desktop", ex); }
            };
            // when the note is shown Windows puts its own
            // hidden "owner" back behind the window: the desktop attachment
            // must be redone here, otherwise it is valid only for new notes
            Shown += (s, e) =>
            {
                _layoutReady = true;
                Desktops.MakeToolWindow(Handle, true);
                ShowOnEveryDesktop();
                AutoFitHeight();
            };
            Store.Dbg((data != null ? "creata nota#" + NoteId + " DA FILE textlen=" + data.Text.Length + " [" + Store.Snip(data.Text) + "]"
                                    : "creata nota#" + NoteId + " NUOVA"));

            // A user close is persisted while the note is still alive. If a
            // write fails, cancel the close instead of losing the note.
            FormClosing += (s, e) =>
            {
                if (Store.Exiting || _testNoTrace || e.CloseReason != CloseReason.UserClosing) return;
                if (!Store.CloseNote(this))
                {
                    e.Cancel = true;
                    MessageBox.Show(this,
                        "Non e' stato possibile salvare la chiusura della nota.\n" +
                        "La nota resta aperta: prova di nuovo o chiudi l'applicazione.",
                        "Post-it - salvataggio", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            FormClosed += (s, e) =>
            {
                // Application exit and automatic tests have different rules:
                // exiting keeps the notes in the file; tests leave no history.
                if (_testNoTrace)
                {
                    Store.Dbg("nota#" + NoteId + " chiusa dal test: nessun storico");
                    Store.OpenNotes.Remove(this);
                    Store.SaveAll();
                    return;
                }
                if (Store.Exiting) { Store.Dbg("nota#" + NoteId + " chiusa per uscita: resta nel file"); return; }
                // A close the user did not ask for (Task Manager, the owner window
                // going away): the window is really gone, so the note must leave
                // the list of the open notes and go to the history like with "x".
                // Snapshot reads the copies kept in memory, so it still works now.
                if (e.CloseReason != CloseReason.UserClosing)
                {
                    Store.Dbg("nota#" + NoteId + " chiusa dall'esterno (" + e.CloseReason + "): registro + storico");
                    if (!Store.CloseNote(this))
                        Store.Dbg("nota#" + NoteId + ": chiusura esterna non persistita, la nota resta nel file");
                }
            };

            // automatic save (with half a second of calm) on every
            // change of text, position or size: the notes are not
            // lost even with abrupt shutdowns
            _text.TextChanged += (s, e) =>
            {
                // The handle recreation is not a user change.
                if (_updatingScrollBars) return;
                // A formatting operation applied in several steps (a mixed
                // selection) does its own bookkeeping once, at the end.
                if (_batching) return;
                PushUndo();
                CaptureState();
                // a change of text gives the word back to the automatic fitting:
                // the height chosen by hand is no longer "the" height.
                // While restoring the note this does NOT happen (the layout is
                // not ready yet), so the height saved with the note survives.
                if (_layoutReady) _manualH = false;
                Store.Dbg("TextChanged nota#" + NoteId + " len=" + _lastTyped.Length);
                AutoFitHeight();
                Store.Schedule();
            };

            // the rich content (RTF + links) can be applied only when the
            // control has been created: we do it at the Load event.
            // Right after, the post-it "shrinks" to the restored text, if
            // the automatic fitting is on (like when typing).
            Load += (s, e) =>
            {
                RestoreRich();
                // the undo stack starts clean from the restored state:
                // the first CTRL+Z goes back to the text the note opened with
                _undoStack.Clear();
                _redoStack.Clear();
                try { _lastState = _text.Rtf; } catch { _lastState = ""; }
                if (data != null && data.Rolled) ToggleRoll();
                RestoreCompleted = _text.IsHandleCreated;
                if (!RestoreCompleted)
                    throw new InvalidOperationException("Handle RichEdit non creato per nota#" + NoteId);
            };
            Move += (s, e) => Store.Schedule();
            Resize += (s, e) => { Store.Schedule(); _strip.Invalidate(); };
            // if the WIDTH changes the text breaks into different lines:
            // the window readjusts to the height really needed
            // (grows if needed, shrinks if there are fewer lines).
            // Only the width is considered, so a manual
            // vertical resize is not "pushed" downward.
            _lastTextWidth = _text.ClientSize.Width;
            _text.ClientSizeChanged += (s, e) =>
            {
                int w = _text.ClientSize.Width;
                if (w == _lastTextWidth)
                {
            // only height variation: the vertical bar may be needed
            // (window shrunk by hand over the written text)
                    UpdateScrollBars();
                    return;
                }
                _lastTextWidth = w;
            // the height must be adjusted AFTER the resize in
            // progress has ended: doing it now would be undone
            // by the assignment of the new width in progress
                try
                {
                    if (IsHandleCreated) BeginInvoke((Action)(() => AutoFitHeight()));
                    else AutoFitHeight();
                }
                catch { }   // window closing: no adjustment
            };

            // typing must never depend on who has the focus:
            // when the post-it is activated, or when clicking anywhere
            // on the note (strip, border, background),
            // the right place is the text box
            Activated += (s, e) => { if (!_rolled && !ContainsFocus && _text.CanFocus) _text.Focus(); };
            // Clicks on the strip and on the panel reach the FORM: the
            // DragThroughPanel answers HTTRANSPARENT to the hit-test, so its
            // own MouseDown never fires and only the form's handler is needed.
            MouseDown += NoteClickFocus;
            FormClosing += (s, e) =>
            {
            // Windows logoff/shutdown notification: saves right away
                if (e.CloseReason == CloseReason.WindowsShutDown) Store.SaveAll();
            };

            BuildMenu();
            ApplyAll();
            Store.OpenNotes.Add(this);
        }

        private void NoteClickFocus(object sender, MouseEventArgs e)
        {
            if (_text.CanFocus) _text.Focus();
        }

        /// <summary>
        /// Keeps the "x" stuck to the right edge of the strip: the strip is
        /// drawn (its title is not a control) and changes width with the
        /// note, so the position of the button is worked out again every time
        /// the strip changes (resize, roll up, new title).
        /// </summary>
        private void PlaceCloseIcon()
        {
            if (_close == null || _strip == null) return;
            var p = new Point(Math.Max(20, _strip.Width - CloseSize - CloseMargin),
                              Math.Max(0, (_strip.Height - CloseSize) / 2));
            if (_close.Location != p || _close.Width != CloseSize || _close.Height != CloseSize)
            {
                _close.Size = new Size(CloseSize, CloseSize);
                _close.Location = p;
            }
        }

        /// <summary>
        /// Closes this post-it from the "x" on the strip: exactly what
        /// "Chiudi post-it" does in the menu. The content goes into the
        /// history of deleted notes, so it can be recovered from the tray bar.
        /// </summary>
        private void CloseFromStrip()
        {
            Store.Dbg("nota#" + NoteId + " chiusura dalla x della barra");
            Close();
        }

        /// <summary>Sets the note text (also used by the automatic test).</summary>
        public void SetText(string t) { _text.Text = t ?? ""; }

        /// <summary>
        /// Pastes into the box exactly like CTRL+V would (used by the tests):
        /// unlike SetText it leaves the cursor at the end, and this makes
        /// the text box scroll.
        /// </summary>
        public void TestPaste(string t)
        {
            try { _text.Focus(); } catch { }
            try { _text.Select(_text.TextLength, 0); } catch { }
            try { Clipboard.SetText(t ?? ""); } catch { }
            try { _text.Paste(); } catch { }
            Store.Dbg("nota#" + NoteId + " incolla: len=" + _text.TextLength +
                      " scrollY=" + ScrollY() + " servono=" + NeededTextHeight() +
                      " boxH=" + _text.ClientSize.Height + " finestra=" + ClientSize.Height);
        }

        /// <summary>Diagnostic line for the automatic tests.</summary>
        public void Diag(string tag)
        {
            int last = _text.GetLineFromCharIndex(Math.Max(0, _text.TextLength - 1));
            Store.Dbg("DIAG " + tag + ": finestra=" + ClientSize.Width + "x" + ClientSize.Height +
                      " boxH=" + _text.ClientSize.Height + " servono=" + NeededTextHeight() +
                      " scrollY=" + ScrollY() + " caratteri=" + _text.TextLength +
                      " righe=" + (last + 1) + " Yultima=" + YOfLine(last) +
                      " font=" + _text.Font.Name + " " + _text.Font.SizeInPoints + "pt");
        }

        /// <summary>Sets the post-it title and the title bold.</summary>
        public void SetTitle(string title, bool bold)
        {
            _s.Title = title ?? "";
            _s.TitleBold = bold;
            ApplyAll();
            Store.Schedule();
        }

        // ---------- window height and written text ----------

        private bool _fitting; // anti-recursion guard (growth <-> redraw)
        private int _lastTextWidth = -1; // box width seen last time
        // true while the user is dragging a border or a corner: during the
        // drag the height wanted by the user is not "sucked back"
        // by the automatic fitting, which after the release intervenes only
        // to make room for text that would not fit
        private bool _userSizing = false;
        // size of the window when the user started dragging a border/corner
        private int _sizeStartW, _sizeStartH;
        // true when the HEIGHT is the one the user chose by hand: the automatic
        // fitting keeps its hands off it (the vertical scrollbar takes over the
        // text that no longer fits). It is saved in notes.xml, so the height
        // chosen by hand survives a restart; it goes back to false when the
        // text changes, when the width changes or with "Adatta altezza al testo"
        private bool _manualH;

        // space below the last written line: very few pixels, so the
        // window ends flush with the writing without an empty line at the bottom
        private const int FitPad = 2;
        // below this difference the height is not touched (anti "bounce")
        private const int FitDead = 3;

        /// <summary>Y of the start of the N-th line ("visual" lines, already
        /// broken according to the window width). The value can be
        /// negative: with the box scrolled down, line 0 is above
        /// the window. int.MinValue = line the box cannot locate.</summary>
        private int YOfLine(int line)
        {
            int idx = _text.GetFirstCharIndexFromLine(line);
            if (idx < 0) return int.MinValue;
            return _text.GetPositionFromCharIndex(idx).Y;
        }

        /// <summary>Start of the line after: TextLength if it does not exist.</summary>
        private int NextLineStart(int line)
        {
            int idx = _text.GetFirstCharIndexFromLine(line + 1);
            return idx < 0 ? _text.TextLength : idx;
        }

        /// <summary>A line is "empty" if it has no letters: spaces, tabs and
        /// newlines do not count, so they do not lengthen the window.</summary>
        private static bool Blank(string t, int start, int end)
        {
            for (int i = start; i < end; i++)
            {
                char c = t[i];
                if (c != ' ' && c != '\t' && c != '\r' && c != '\n') return false;
            }
            return true;
        }

        /// <summary>
        /// Height in pixels of the text lines really written. The empty lines
        /// at the bottom do NOT count: the window must close flush
        /// with the last line that has letters.
        /// ATTENTION: the coordinates returned by GetPositionFromCharIndex
        /// are relative to the VIEW of the box, not to the document. After a paste
        /// the box is already scrolled to the bottom (the cursor is at the end), so
        /// line 0 results far above, at negative Y, and the last line is
        /// always at the bottom of the window: usually Y is brought to 0 and the measure
        /// comes out equal to the height the box already has, which is why the post-it
        /// never grew with a long pasted text. Here the DIFFERENCE between the last
        /// line and line 0 is measured, which does not depend on the
        /// scrolling.
        /// </summary>
        private int NeededTextHeight()
        {
            try
            {
                int len = _text.TextLength;
                if (len == 0) return _text.Font.Height + FitPad;
                string t = _text.Text;

                int lastAny = _text.GetLineFromCharIndex(len - 1);  // last line in absolute terms
                int last = lastAny;
                while (last > 0 &&
                       Blank(t, Math.Max(0, _text.GetFirstCharIndexFromLine(last)),
                                  Math.Min(len, NextLineStart(last))))
                    last--;                          // extra newline at the end

                int top = YOfLine(0);                // still: start of the document
                if (top == int.MinValue) top = 0;

                int bottom;
                if (last < lastAny)
                {
            // below the line we care about another one (empty) already follows:
            // its start is the exact bottom of ours
                    bottom = YOfLine(last + 1);
                    if (bottom == int.MinValue) bottom = YOfLine(last);
                }
                else
                {
                    bottom = YOfLine(last);
                    int lineH = _text.Font.Height;
                    if (last > 0)
                    {
                        int prev = YOfLine(last - 1);
                        int y = YOfLine(last);
                        if (prev != int.MinValue && y > prev) lineH = Math.Max(lineH, y - prev);
                    }
                // line with characters larger than usual: taller
                    int start = Math.Max(0, _text.GetFirstCharIndexFromLine(last));
                    int end = Math.Min(len, NextLineStart(last));
                    string s = t.Substring(start, Math.Max(1, end - start));
                    lineH = Math.Max(lineH, TextRenderer.MeasureText(s, _text.Font).Height);
                    lineH = Math.Max(lineH, RunHeightAt(start));   // enlarged character at the end of the text
                    bottom += lineH;
                }

                if (bottom == int.MinValue || bottom < top) bottom = top;
                int h = bottom - top + FitPad;
                return h < FitPad ? FitPad : h;
            }
            catch { return _text.ClientSize.Height; }
        }

        /// <summary>Height of the font "bench" at the given position: an
        /// enlarged piece of text ("Misura" menu) takes more space than
        /// the base font of the note.</summary>
        private int RunHeightAt(int idx)
        {
            if (idx < 0 || idx >= _text.TextLength || !_text.IsHandleCreated) return 0;
            int keepStart = _text.SelectionStart, keepLen = _text.SelectionLength;
            try
            {
                _text.Select(idx, 1);
                using (Font f = _text.SelectionFont)
                    return f == null ? 0 : f.Height;
            }
            catch { return 0; }
            finally { try { _text.Select(keepStart, keepLen); } catch { } }
        }


        /// <summary>
        /// Biggest inner height the note can have WITHOUT moving: the space
        /// really still available below its top edge, and in any case the
        /// height of the screen it is on. This way the bottom edge (and its
        /// resize grip) always stay inside the screen; what does not fit is
        /// taken over by the vertical scrollbar of the text.
        /// </summary>
        private int MaxClientHeight()
        {
            var wa = Screen.FromPoint(new Point(Left, Top)).WorkingArea;
            int available = wa.Bottom - Math.Max(Top, wa.Top);
            return Math.Max(MinimumSize.Height, Math.Min(wa.Height, available));
        }

        private int MaxClientWidth()
        {
            var wa = Screen.FromPoint(new Point(Left, Top)).WorkingArea;
            int available = wa.Right - Math.Max(Left, wa.Left);
            return Math.Max(MinimumSize.Width, Math.Min(wa.Width, available));
        }

        /// <summary>
        /// Changes the inner height. The window NEVER moves: the height stops
        /// at the space available below the top edge. Before, when the bottom
        /// edge would have gone off screen the note was lifted to the top of
        /// the screen, and that position was then saved: a note with a lot of
        /// text opened at the top and never went back where it was.
        /// </summary>
        private void SetClientHeight(int h)
        {
            int max = MaxClientHeight();
            h = Math.Max(MinimumSize.Height, Math.Min(h, max));
            if (ClientSize.Height == h) return;
            int old = ClientSize.Height;
            ClientSize = new Size(ClientSize.Width, h);
            Store.Dbg("nota#" + NoteId + " altezza " + old + " -> " + ClientSize.Height +
                      " (max " + max + ", posizione " + Left + "," + Top + " invariata)");
        }

        /// <summary>
        /// Rolls the post-it up: only the title strip stays visible,
        /// like a scroll rolling up on itself. Clicking the
        /// icon again the note unrolls and goes back to its original size.
        /// </summary>
        private void ToggleRoll()
        {
            if (!_rolled)
            {
                _unrollH = ClientSize.Height;               // memory of "how it was"
                _rolled = true;
                _pad.Visible = false;
                MinimumSize = new Size(MinimumSize.Width, _strip.Height);
                SetClientHeight(_strip.Height);             // rolls up to the strip
            }
            else
            {
            // Do not reactivate layout/scrollbar until the area is positive.
                MinimumSize = new Size(140, 44);
                SetClientHeight(_unrollH);                  // goes back as before
                _pad.Visible = true;
                _rolled = false;
                UpdateScrollBars();
            }
            _scroll.Rolled = _rolled;
            Store.Schedule();
            Store.Dbg("nota#" + NoteId + (_rolled ? " arrotolata" : " srotolata"));
        }

        /// <summary>
        /// Vertical auto-sizing: the post-it grows when the written text
        /// does not fit and shrinks when the text gets shorter, always
        /// flush with the last "full" line. It also applies when the
        /// width changes (the text breaks into different lines) and when a
        /// long text is pasted. It can be turned off from the single post-it menu.
        /// </summary>
        private void AutoFitHeight() { AutoFitHeight(true); }

        /// <summary>
        /// Like above; with mayShrink = false the window is only widened
        /// if the text does not fit (after a manual resize).
        /// </summary>
        private void AutoFitHeight(bool mayShrink)
        {
            if (_rolled || !_layoutReady || IsDisposed || Disposing) return;
            if (_fitting || _updatingScrollBars || !_text.IsHandleCreated) return;
            if (_userSizing) return;              // we do not fight the drag in progress
            if (!_s.AutoFit)                      // on this post-it the fitting is off:
            {                                     // the vertical bar, however, is still needed
                UpdateScrollBars();
                return;
            }
            if (_manualH)                         // the height is the one the user gave by hand:
            {                                     // the fitting does not touch it, only the bar
                UpdateScrollBars();
                return;
            }
            _fitting = true;
            bool grew = false;
            try
            {
                for (int i = 0; i < 6; i++)
                {
                    int need = NeededTextHeight();
                    int have = _text.ClientSize.Height;
                    if (need > have)
                    {
                        SetClientHeight(ClientSize.Height + (need - have));
                        grew = true;
                        continue;                     // then we check the result
                    }
                    if (!mayShrink) break;            // after a manual resize: growth only
                    int slack = have - need;
                    if (slack < FitDead) break;       // negligible difference
                    SetClientHeight(ClientSize.Height - slack);
                    // only one reduction at a time, then re-check
                }
            }
            finally { _fitting = false; }
            if (grew) ShowTextStart();
            UpdateScrollBars();   // if the text still does not fit: vertical bar
        }

        // ---------- vertical scrollbar ----------

        /// <summary>
        /// Makes the vertical bar of the text box appear ONLY when the
        /// text does not fit in the available height: it happens with the
        /// automatic fitting off (the note keeps its size) and when the
        /// text is taller than the screen, because the window cannot
        /// grow beyond the edge. Without the bar part of the writing
        /// would stay hidden at the bottom and the user would not see it again.
        /// </summary>
        private bool CanUpdateScrollBars()
        {
            return _layoutReady && !_rolled && !_fitting && !IsDisposed && !Disposing &&
                   _text != null && !_text.IsDisposed && _text.IsHandleCreated &&
                   _text.Visible && _text.ClientSize.Width > 0 && _text.ClientSize.Height > 0;
        }

        private void UpdateScrollBars()
        {
            // ScrollBars can recreate the RichEdit handle: never inside the layout
            // or the window creation, nor for a rolled note.
            if (!CanUpdateScrollBars() || _scrollUpdateQueued || _updatingScrollBars) return;
            _scrollUpdateQueued = true;
            try { BeginInvoke((Action)(() => {
                _scrollUpdateQueued = false;
                if (!CanUpdateScrollBars() || _updatingScrollBars) return;
                _updatingScrollBars = true;
                try { ApplyScrollBars(); }
                finally { _updatingScrollBars = false; }
            })); }
            catch (Exception ex)
            {
                _scrollUpdateQueued = false;
                Store.LogException("nota#" + NoteId + " coda barra", ex);
            }
        }

        private void ApplyScrollBars()
        {
            if (!CanUpdateScrollBars()) return;
            int need, have;
            try
            {
                need = NeededTextHeight();
                have = _text.ClientSize.Height;
            }
            catch { return; }
            bool needBar = need > have + FitDead;
            var want = needBar ? RichTextBoxScrollBars.Vertical : RichTextBoxScrollBars.None;
            if (_text.ScrollBars == want) return;
            try { _text.ScrollBars = want; }
            catch (Exception ex) { Store.LogException("nota#" + NoteId + " barra", ex); return; }
            Store.Dbg("nota#" + NoteId + " barra verticale " + (needBar ? "accesa" : "spenta") +
                      ": servono=" + need + " boxH=" + have + " finestra=" + ClientSize.Height);
        }

        // EM_GETSCROLLPOS / EM_SETSCROLLPOS of the RichEdit: they say (and command)
        // how much the text is scrolled inside the box
        private const int EM_GETSCROLLPOS = 0x04DE;
        private const int EM_SETSCROLLPOS = 0x04DF;
        private struct ScrollPos { public int x, y; }
        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int Msg, IntPtr wParam, ref ScrollPos lParam);
        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);

        /// <summary>How much the text box is scrolled (0 = at the top).</summary>
        private int ScrollY()
        {
            if (!_text.IsHandleCreated) return 0;
            try
            {
                ScrollPos p = new ScrollPos();
                SendMessage(_text.Handle, EM_GETSCROLLPOS, IntPtr.Zero, ref p);
                return p.y;
            }
            catch { return 0; }
        }

        /// <summary>
        /// After a paste the box is scrolled to the cursor, so only the end
        /// of the text would be seen even when the window has grown
        /// enough: if now all the text fits, the view goes back
        /// to the top by itself.
        /// </summary>
        private void ShowTextStart()
        {
            try
            {
                if (!_text.IsHandleCreated) return;
                if (ScrollY() == 0) return;
                if (NeededTextHeight() > _text.ClientSize.Height + FitDead) return;  // not everything fits
                ScrollPos p = new ScrollPos();        // (0,0) = text at the top
                SendMessage(_text.Handle, EM_SETSCROLLPOS, IntPtr.Zero, ref p);
                Store.Dbg("nota#" + NoteId + " vista riportata in cima");
            }
            catch { }
        }

        /// <summary>
        /// Immediately fits the post-it height to the last line of text
        /// (useful when the automatic fitting is off).
        /// </summary>
        public void FitHeightToText()
        {
            if (_rolled || !_text.IsHandleCreated || IsDisposed || Disposing) return;
            _manualH = false;     // explicit command: the height goes back to the text
            _fitting = true;
            try
            {
                for (int i = 0; i < 5; i++)
                {
                    int need = NeededTextHeight();
                    int have = _text.ClientSize.Height;
                    if (need > have) { SetClientHeight(ClientSize.Height + (need - have)); continue; }
                    if (have - need < FitDead) break;
                    SetClientHeight(ClientSize.Height - (have - need));
                }
            }
            finally { _fitting = false; }
            ShowTextStart();
            UpdateScrollBars();
            Store.Schedule();
        }

        /// <summary>true if on this post-it the height follows the text by itself.</summary>
        public bool FitsAutomatically { get { return _s.AutoFit; } }

        /// <summary>
        /// Puts the note exactly back at the center of the screen where it
        /// is (work area, so without the taskbar): needed right after
        /// creation, because the automatic fitting removes too much height
        /// and the window would stay shifted higher up.
        /// </summary>
        public void CenterOnScreen()
        {
            if (!IsHandleCreated || IsDisposed) return;
            var wa = Screen.FromControl(this).WorkingArea;
            int x = wa.Left + (wa.Width - Width) / 2;
            int y = wa.Top + (wa.Height - Height) / 2;
            if (x == Left && y == Top) return;
            Location = new Point(x, y);
            Store.Dbg("nota#" + NoteId + " centrata: " + Left + "," + Top + " " + Width + "x" + Height);
        }

        /// <summary>Font of the title strip: normal or bold.</summary>
        private Font TitleFont()
        {
            if (_titleFont == null || _titleFontBold != _s.TitleBold)
            {
                if (_titleFont != null) _titleFont.Dispose();
                _titleFontBold = _s.TitleBold;
                _titleFont = new Font("Segoe UI", 8.25f,
                                      _s.TitleBold ? FontStyle.Bold : FontStyle.Regular);
            }
            return _titleFont;
        }

        /// <summary>Automatic test: formats and links, like from the selected-text menu.</summary>
        public void TestFormat()
        {
            int len = Math.Min(5, _text.TextLength);
            _text.Select(0, len);
            var tf = new Font("Arial", 20f, FontStyle.Bold | FontStyle.Underline);
            try { _text.SelectionFont = tf; } finally { tf.Dispose(); }
            _text.SelectionColor = Color.FromArgb(200, 0, 0);
            _text.SelectionBackColor = Color.Yellow;
            _noteLinks.Add(new NoteLink { Start = 0, Len = len, Url = "https://www.google.com" });
            CaptureState();
        }

        private void BuildMenu()
        {
            _menu = new ContextMenuStrip();

            // --- Properties of this post-it (title, color, transparencies, font) ---
            var props = new ToolStripMenuItem("Proprieta...");
            props.Click += (s, e) =>
            {
                using (var dlg = new PropertiesForm(_s, "Proprieta di questo post-it",
                           res => { _s.CopyEditsFrom(res); ApplyAll(); Store.SaveAll(); }, true))
                {
                    dlg.ShowDialog(this);
                }
            };
            _menu.Items.Add(props);

            // --- Automatic fitting of the height to the written text ---
            var fitAuto = new ToolStripMenuItem("Adatta altezza automaticamente")
            {
                CheckOnClick = true,
                Checked = _s.AutoFit,
            };
            fitAuto.CheckedChanged += (s, e) =>
            {
                _s.AutoFit = fitAuto.Checked;
                Store.Dbg("nota#" + NoteId + " adattamento automatico = " + _s.AutoFit);
                if (_s.AutoFit) FitHeightToText();
                else { Store.Schedule(); UpdateScrollBars(); }   // the bar takes its place
            };
            _menu.Items.Add(fitAuto);

            // shrinks (or lengthens) the window to the last line of text
            _menu.Items.Add(new ToolStripMenuItem("Adatta altezza al testo", null,
                                                  (s, e) => FitHeightToText()));

            _menu.Items.Add(new ToolStripSeparator());

            // --- always on top: the post-it is not covered by
            //     any other window (menu with the right button) ---
            _topItem = new ToolStripMenuItem("Sempre in primo piano")
            {
                CheckOnClick = true,
                Checked = _s.OnTop,
            };
            _topItem.CheckedChanged += (s, e) => SetOnTop(_topItem.Checked);
            _menu.Items.Add(_topItem);

            // --- duplicate: a "daughter" copy of this note, identical to
            //     how it is right now, opened next to the parent ---
            _menu.Items.Add(new ToolStripMenuItem("Duplica nota", null,
                                                  (s, e) => DuplicateNote()));

            _menu.Items.Add("Chiudi post-it", null, (s, e) => Close());

            ContextMenuStrip = _menu;
        }

        /// <summary>
        /// "Duplica nota": creates a "daughter" copy of this note, exactly
        /// as it is at this moment (text with formats and links, color,
        /// transparency, font, size, rolled state). The copy opens next to
        /// the parent, offset by a few pixels so that both are visible on
        /// the same screen; from that moment on the two notes are
        /// completely independent of each other.
        /// </summary>
        private void DuplicateNote()
        {
            CaptureState();
            var d = Snapshot();

            // the copy is offset with respect to the parent; if it would go
            // outside the screen of the parent, the offset is mirrored to
            // the opposite side (and in any case the copy is kept inside)
            var wa = Screen.FromRectangle(Bounds).WorkingArea;
            int dx = 28, dy = 28;
            if (d.Left + dx + d.Width > wa.Right) dx = -28;
            if (d.Top + dy + d.Height > wa.Bottom) dy = -28;
            d.Left = Math.Max(wa.Left, Math.Min(d.Left + dx, wa.Right - d.Width));
            d.Top = Math.Max(wa.Top, Math.Min(d.Top + dy, wa.Bottom - d.Height));

            var n = new StickyNote(d);
            n.Show();
            n.ShowOnEveryDesktop();
            n.RaiseAboveEverything();
            Store.SaveNow();
            Store.BackupNow();
            Store.Dbg("nota#" + NoteId + " duplicata in nota#" + n.NoteId +
                      " (" + d.Left + "," + d.Top + ")");
        }

        private void ApplyAll()
        {
            BackColor = _s.Color.Back;
            _strip.BackColor = _s.Color.Strip;
            _pad.BackColor = _s.Color.Back;
            _text.BackColor = _s.Color.Back;
            _text.ForeColor = Color.FromArgb(60, 50, 20);
            // the "base" font is applied only if it has REALLY changed:
            // reassigning it would erase the formats of the single words
            // (font, size, colors chosen with the selected-text menu)
            var fnt = _s.BuildFont();
            if (_appliedFont == null || _appliedFont.Name != fnt.Name ||
                _appliedFont.Size != fnt.Size || _appliedFont.Style != fnt.Style)
            {
                _text.Font = fnt;
                if (_appliedFont != null) _appliedFont.Dispose();   // the old one is no longer used
                _appliedFont = fnt;
            }
            else fnt.Dispose();   // unchanged: release the copy just made
            if (_scroll != null) _scroll.NoteCol = _s.Color;
            if (_close != null) { _close.NoteCol = _s.Color; _close.Invalidate(); }
            PlaceCloseIcon();   // the strip may have changed width
            _strip.Invalidate();
            Text = string.IsNullOrEmpty(_s.Title) ? "Post-it" : _s.Title;
            Opacity = _s.Opacity;
            ApplyTopMost();
            UpdateScrollBars();   // a larger font may not fit
            Invalidate(); // redraws the border with the new color
        }

        /// <summary>
        /// Automatic test: writes in the log the items of the right-button menu and
        /// simulates the click on the "Sempre in primo piano" item.
        /// </summary>
        public void TestMenu()
        {
            var names = new List<string>();
            foreach (ToolStripItem it in _menu.Items) names.Add(it.Text);
            Store.Dbg("nota#" + NoteId + " menu tasto destro: " + string.Join(" | ", names));
            Store.Dbg("nota#" + NoteId + " voce primo piano presente=" + (_topItem != null) +
                      " spuntata=" + _topItem.Checked);
            _topItem.PerformClick();       // like the user's click on the item
            Store.Dbg("nota#" + NoteId + " dopo il clic: spuntata=" + _topItem.Checked +
                      " TopMost=" + TopMost);
            _topItem.PerformClick();       // second click: turns it off again
            Store.Dbg("nota#" + NoteId + " dopo il secondo clic: spuntata=" + _topItem.Checked +
                      " TopMost=" + TopMost);
        }

        /// <summary>
        /// Automatic test of the "x" on the strip: says where it is, checks
        /// that the pointer test treats it as a clickable zone (not as the
        /// bar to drag) and simulates the click: the note must close and
        /// leave the registry of the open notes.
        /// </summary>
        public void TestCloseButton()
        {
            Store.Dbg("nota#" + NoteId + " x barra: presente=" + (_close != null) +
                      " rect=" + (_close != null ? _close.Bounds.ToString() : "-") +
                      " barra=" + _strip.Width + "x" + _strip.Height +
                      " finestra=" + ClientSize.Width + "x" + ClientSize.Height);
            if (_close == null) return;
            Point c = new Point(_close.Left + _close.Width / 2, _close.Top + _close.Height / 2);
            Store.Dbg("nota#" + NoteId + " hit-test centro x = " + HitTest(c) + " (1=cliccabile, 2=barra)");
            if (!_rolled) ToggleRoll();
            Store.Dbg("nota#" + NoteId + " arrotolata: hit-test centro x = " + HitTest(c) + " (1=cliccabile)");
            if (_rolled) ToggleRoll();
            int prima = Store.OpenNotes.Count;
            CloseFromStrip();
            Store.Dbg("nota#" + NoteId + " clic sulla x: note prima=" + prima +
                      " dopo=" + Store.OpenNotes.Count + " finestra distrutta=" + IsDisposed);
        }

        /// <summary>
        /// Automatic test of the "the note never moves by itself" rule: the
        /// note is placed near the BOTTOM of the screen (so it has very little
        /// space below) and filled with a lot of text, much more than the space
        /// available. Position and size are written before and after: the
        /// top-left corner must NOT move, the bottom edge must stay inside the
        /// screen, and the text that does not fit must be reachable with the
        /// vertical scrollbar. At the end the note is closed without a trace.
        /// </summary>
        public void TestBigText()
        {
            var wa = Screen.FromPoint(new Point(Left, Top)).WorkingArea;
            Location = new Point(wa.Left + 40, wa.Bottom - 260);   // little room below
            int l0 = Left, t0 = Top;
            var sb = new StringBuilder();
            sb.Append(TestMarker);
            for (int i = 1; i <= 200; i++) sb.Append("riga di prova numero ").Append(i).Append('\n');
            _testNoTrace = true;
            SetText(sb.ToString());
            FitHeightToText();          // the extreme command: fit everything
            Store.Dbg("TESTBIG: servono " + NeededTextHeight() + " px di testo, barra=" +
                      _text.ScrollBars + ", scrollY=" + ScrollY());
            Store.Dbg("TESTBIG: posizione " + l0 + "," + t0 + " -> " + Left + "," + Top +
                      " mossa=" + (Left != l0 || Top != t0) +
                      " finestra=" + ClientSize.Width + "x" + ClientSize.Height +
                      " bordo sotto=" + (Top + Height) + " limite schermo=" + wa.Bottom +
                      " dentro=" + (Top + Height <= wa.Bottom) + ")");
            // the vertical bar is applied through BeginInvoke: it is checked
            // a moment later, when the message loop had its turn
            var check = new System.Windows.Forms.Timer();
            check.Interval = 1200;
            check.Tick += (s2, e2) =>
            {
                check.Stop();
                Store.Dbg("TESTBIG dopo 1,2 s: barra=" + _text.ScrollBars +
                          " boxH=" + _text.ClientSize.Height + " servono=" + NeededTextHeight() +
                          " scrollY=" + ScrollY() + " posizione=" + Left + "," + Top +
                          " mossa=" + (Left != l0 || Top != t0) +
                          " finestra=" + ClientSize.Width + "x" + ClientSize.Height + ")");
                CloseForTest();
            };
            check.Start();
        }

        /// <summary>
        /// Automatic test of the size limit: the note is put at a known
        /// position with a known size and stays open 20 seconds (then it is
        /// closed without leaving a trace). In the meantime the test script
        /// drags its bottom edge far below the screen: the bottom edge must
        /// stop at the edge of the work area, so the grip never gets lost.
        /// </summary>
        public void TestResizeHelper()
        {
            var wa = Screen.FromPoint(new Point(Left, Top)).WorkingArea;
            _s.AutoFit = false;                 // the size must stay as we set it
            Location = new Point(wa.Left + 60, wa.Bottom - 400);
            ClientSize = new Size(400, 300);
            Store.Dbg("TESTRESIZE: nota#" + NoteId + " rect=" + Left + "," + Top + " " +
                      Width + "x" + Height + " bordo sotto=" + (Top + Height) +
                      " limite=" + wa.Bottom);
            var killer = new System.Windows.Forms.Timer();
            killer.Interval = 20000;
            killer.Tick += (s, e) =>
            {
                killer.Stop();
                Store.Dbg("TESTRESIZE: nota#" + NoteId + " finale rect=" + Left + "," + Top + " " +
                          Width + "x" + Height + " bordo sotto=" + (Top + Height) +
                          " dentro=" + (Top + Height <= wa.Bottom) + ")");
                CloseForTest();
            };
            killer.Start();
        }

        /// <summary>
        /// Automatic test of the "the height the user gives by hand is HIS"
        /// rule: the note is filled with a lot of text (so the automatic
        /// fitting takes it up to the maximum height available) and stays open
        /// 20 seconds; in the meantime the test script drags its bottom edge
        /// UP. The height must stay where the user left it, the vertical
        /// scrollbar must take over the text, and the note must NOT grow back.
        /// </summary>
        public void TestShrinkHelper(bool keepOpen)
        {
            var wa = Screen.FromPoint(new Point(Left, Top)).WorkingArea;
            // far from the other notes: the script must grab ITS bottom edge
            Location = new Point(wa.Left + 2000, wa.Bottom - 400);
            var sb = new StringBuilder();
            sb.Append(TestMarker);
            for (int i = 1; i <= 200; i++) sb.Append("riga di prova numero ").Append(i).Append('\n');
            _testNoTrace = true;
            SetText(sb.ToString());
            Store.Dbg("TESTSHRINK: nota#" + NoteId + " rect=" + Left + "," + Top + " " + Width + "x" + Height +
                      " servono=" + NeededTextHeight() + " autoadatta=" + _s.AutoFit +
                      " altezza-manuale=" + _manualH);
            if (keepOpen) return;     // the script closes it by hand, after the checks
            var killer = new System.Windows.Forms.Timer();
            killer.Interval = 20000;
            killer.Tick += (s, e) =>
            {
                killer.Stop();
                Store.Dbg("TESTSHRINK: nota#" + NoteId + " finale rect=" + Left + "," + Top + " " +
                          Width + "x" + Height + " altezza-manuale=" + _manualH +
                          " barra=" + _text.ScrollBars + " sotto=" + (Top + Height) +
                          " (non deve tornare a " + (wa.Bottom - Top) + ")");
                CloseForTest();
            };
            killer.Start();
        }

        /// <summary>Marker the automatic tests put at the very beginning of the
        /// text they write.</summary>
        public const string TestMarker = "[[TEST]] ";

        /// <summary>true if the note contains the filler text the tests write
        /// (used by --droptest to clean up after themselves). The marker travels
        /// inside the text, so the leftovers of a test run interrupted halfway are
        /// recognised and removed at the next run: the flag of that run is gone,
        /// the text is not.</summary>
        public bool IsTestContent()
        {
            return _lastTyped.StartsWith(TestMarker) ||
                   _lastTyped.StartsWith("riga di prova numero");   // leftovers of older tests
        }

        /// <summary>Closes the note without leaving any trace (used by the
        /// automatic tests): it does not go into the history of deleted
        /// notes and the notes file is rewritten without it.</summary>
        public void CloseForTest() { _testNoTrace = true; Close(); }

        /// <summary>
        /// Turns "always on top" of this post-it on/off
        /// (the same thing the right-button menu item does).
        /// </summary>
        public void SetOnTop(bool on)
        {
            _s.OnTop = on;
            if (_topItem != null && _topItem.Checked != on) _topItem.Checked = on;
            ApplyTopMost();
            Store.Dbg("nota#" + NoteId + " sempre in primo piano = " + on);
            Store.Schedule();
        }

        /// <summary>
        /// Applies the "always on top" choice: with the option on the
        /// post-it stays above the other windows, with the option off it goes
        /// back to a normal window (it can be covered and clicked under).
        /// </summary>
        private void ApplyTopMost()
        {
            if (TopMost == _s.OnTop) return;   // nothing to change
            bool hadFocus = ContainsFocus;
            TopMost = _s.OnTop;
            // changing "topmost" makes Windows reorder the windows: if the
            // text box had the right place it takes it back
            if (hadFocus && _text.CanFocus) _text.Focus();
            Store.Dbg("nota#" + NoteId + " primo piano applicato (TopMost=" + TopMost + ")");
        }

        /// <summary>
        /// The notes are born already marked as "tool" windows: so
        /// Windows does not put them in the taskbar, does not list
        /// them among the open windows of ALT+TAB and does not show them in the
        /// virtual desktops screen (WIN+TAB), even when they are attached to
        /// the desktop to appear on all.
        /// </summary>
        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= (int)Desktops.WS_EX_TOOLWINDOW;
                cp.ExStyle &= ~(int)Desktops.WS_EX_APPWINDOW;
                return cp;
            }
        }

        /// <summary>
        /// Attaches/detaches this post-it to the shell desktop (Progman): with
        /// "Mostra i post-it su tutti i desktop" on, and with more than one
        /// virtual desktop, the note appears on each of them; off,
        /// it goes back to a normal window that stays on the desktop where it was opened.
        /// </summary>
        public void ShowOnEveryDesktop()
        {
            if (!IsHandleCreated) return;
            bool want = Settings.AllDesktops && Desktops.Count() > 1;
            bool ok = Desktops.AttachToShell(Handle, want);
            Store.Dbg("nota#" + NoteId + " su tutti i desktop: voluto=" + want + " verificato=" + ok +
                      " (desktop virtuali: " + Desktops.Count() + ")");
        }

        /// <summary>
        /// Brings the post-it in front of ALL the other windows of the
        /// desktop, without however leaving it "always on top": afterwards it
        /// can still be covered by another window, as always.
        /// </summary>
        public void RaiseAboveEverything()
        {
            if (!IsHandleCreated) return;
            int prima = Desktops.VisibleAbove(Handle);
            Desktops.RaiseToTopOfScreen(Handle);
            // The raise drops the window into the "not topmost" band: the choice
            // of the user is put back through the property, so WinForms keeps its
            // own idea of TopMost in sync with the real window style. A raw
            // SetWindowPos here would leave the two out of step, and the next
            // click on "Sempre in primo piano" would do nothing.
            try { TopMost = _s.OnTop; } catch (Exception ex) { Store.Dbg("nota#" + NoteId + " topmost dopo la alzata: " + ex.Message); }
            BringToFront();
            try { Activate(); } catch { }
            Store.Dbg("nota#" + NoteId + " aperta davanti a tutto: finestre visibili sopra di essa " +
                      prima + " -> " + Desktops.VisibleAbove(Handle));
        }

        // ---------- formatting menu for the selected text ----------

        /// <summary>Shows the Font/Size/Style/Colors/URL menu on the selected text.</summary>
        private void ShowFormatMenu()
        {
            _fmtStart = _text.SelectionStart;
            _fmtLen = _text.SelectionLength;
            if (_fmtLen <= 0) return;
            if (_fmtMenu == null) BuildFormatMenu();
            UpdateFormatChecks();
            // "Incolla" can be clicked only if there is text in the clipboard
            bool canPaste = false;
            try { canPaste = Clipboard.ContainsText(); } catch { }
            if (_clipPaste != null) _clipPaste.Enabled = canPaste;
            _fmtMenu.Show(Cursor.Position);
        }

        private void BuildFormatMenu()
        {
            _fmtMenu = new ContextMenuStrip();

            // --- first of all the commands to move the text: before whoever
            //     wanted to copy or delete part of a note had to
            //     use the keys CTRL+X, CTRL+C, CTRL+V, CTRL+A ---
            _fmtMenu.Items.Add(new ToolStripMenuItem("Taglia", null, (s, e) => DoCut()));
            _fmtMenu.Items.Add(new ToolStripMenuItem("Copia", null, (s, e) => DoCopy()));
            _clipPaste = new ToolStripMenuItem("Incolla");
            _clipPaste.Click += (s, e) => DoPaste();
            _fmtMenu.Items.Add(_clipPaste);
            _fmtMenu.Items.Add(new ToolStripMenuItem("Elimina", null, (s, e) => DoDeleteSelection()));
            _fmtMenu.Items.Add(new ToolStripMenuItem("Seleziona tutto", null, (s, e) => DoSelectAll()));
            _fmtMenu.Items.Add(new ToolStripSeparator());

            var miFont = new ToolStripMenuItem("Font");
            foreach (var fam in Settings.FontFamilies())
            {
                var it = new ToolStripMenuItem(fam);
                it.Click += (s, e) => ApplyFontFamily(((ToolStripMenuItem)s).Text);
                miFont.DropDownItems.Add(it);
                _fmtFamilyItems.Add(it);
            }
            _fmtMenu.Items.Add(miFont);

            var miSize = new ToolStripMenuItem("Misura");
            foreach (var sz in FmtSizes)
            {
                float capture = sz;
                var it = new ToolStripMenuItem(sz.ToString(sz % 1 == 0 ? "0" : "0.#", CultureInfo.InvariantCulture));
                it.Tag = capture;
                it.Click += (s, e) => ApplyFontSize((float)((ToolStripMenuItem)s).Tag);
                miSize.DropDownItems.Add(it);
                _fmtSizeItems.Add(it);
            }
            _fmtMenu.Items.Add(miSize);

            var miStyle = new ToolStripMenuItem("Stile");
            var bold = new ToolStripMenuItem("Grassetto"); bold.Tag = FontStyle.Bold; bold.Click += StyleToggle;
            var ital = new ToolStripMenuItem("Corsivo"); ital.Tag = FontStyle.Italic; ital.Click += StyleToggle;
            var undl = new ToolStripMenuItem("Sottolineato"); undl.Tag = FontStyle.Underline; undl.Click += StyleToggle;
            miStyle.DropDownItems.Add(bold);
            miStyle.DropDownItems.Add(ital);
            miStyle.DropDownItems.Add(undl);
            _fmtStyleItems.Add(bold); _fmtStyleItems.Add(ital); _fmtStyleItems.Add(undl);
            _fmtMenu.Items.Add(miStyle);

            var miTextColor = new ToolStripMenuItem("Colore testo");
            miTextColor.Click += (s, e) => ColorPicker.Show(
                "Colore del testo",
                c => { SelectSaved(); _text.SelectionColor = c; CaptureState(); Store.Schedule(); },
                Color.FromArgb(60, 50, 20), "Predefinito (colore nota)");
            _fmtMenu.Items.Add(miTextColor);

            var miBackColor = new ToolStripMenuItem("Colore sfondo");
            miBackColor.Click += (s, e) => ColorPicker.Show(
                "Colore di sfondo del testo",
                c => { SelectSaved(); _text.SelectionBackColor = c; CaptureState(); Store.Schedule(); },
                _s.Color.Back, "Nessuno (sfondo nota)");
            _fmtMenu.Items.Add(miBackColor);

            var miUrl = new ToolStripMenuItem("Inserisci URL...");
            miUrl.Click += (s, e) => InsertUrl();
            _fmtMenu.Items.Add(miUrl);
        }

        private void UpdateFormatChecks()
        {
            Font f = null;
            try
            {
                try { f = _text.SelectionFont; } catch { }
                foreach (var it in _fmtFamilyItems)
                    it.Checked = f != null && f.Name == it.Text;
                foreach (var it in _fmtSizeItems)
                {
                    float sz = (float)it.Tag;
                    it.Checked = f != null && Math.Abs(f.Size - sz) < 0.1f;
                }
                foreach (var it in _fmtStyleItems)
                {
                    var st = (FontStyle)it.Tag;
                    it.Checked = f != null && (f.Style & st) == st;
                }
            }
            finally { if (f != null) f.Dispose(); }
        }

        private void SelectSaved()
        {
            _text.Focus();
            _text.Select(_fmtStart, _fmtLen);
        }

        // ---------- "clipboard" commands of the text menu ----------

        /// <summary>After a cut, a paste or a delete the saved selection
        /// positions are no longer valid: they are taken back from the box.</summary>
        private void RefreshFmtSelection()
        {
            try
            {
                _fmtStart = _text.SelectionStart;
                _fmtLen = _text.SelectionLength;
            }
            catch { }
        }

        private void DoCut()
        {
            SelectSaved();
            try { _text.Cut(); }
            catch (Exception ex) { Store.Dbg("nota#" + NoteId + " taglia: " + ex.Message); }
            RefreshFmtSelection();
        }

        private void DoCopy()
        {
            SelectSaved();
            try { _text.Copy(); }
            catch (Exception ex) { Store.Dbg("nota#" + NoteId + " copia: " + ex.Message); }
        }

        private void DoPaste()
        {
            try { _text.Focus(); } catch { }
            try
            {
                if (!Clipboard.ContainsText())
                {
                    Store.Dbg("nota#" + NoteId + " incolla: niente testo negli appunti");
                    return;
                }
                _text.Paste();
            }
            catch (Exception ex) { Store.Dbg("nota#" + NoteId + " incolla: " + ex.Message); }
            RefreshFmtSelection();
        }

        private void DoDeleteSelection()
        {
            SelectSaved();
            try
            {
                if (_text.SelectionLength > 0) _text.SelectedText = "";
            }
            catch (Exception ex) { Store.Dbg("nota#" + NoteId + " elimina: " + ex.Message); }
            RefreshFmtSelection();
        }

        private void DoSelectAll()
        {
            try { _text.Focus(); _text.SelectAll(); }
            catch (Exception ex) { Store.Dbg("nota#" + NoteId + " seleziona tutto: " + ex.Message); }
            RefreshFmtSelection();
            Store.Dbg("nota#" + NoteId + " seleziona tutto: caratteri selezionati=" + _fmtLen);
        }

        private void ApplyFontFamily(string fam)
        {
            SelectSaved();
            var f = _text.SelectionFont;
            try
            {
                float size = f != null ? f.Size : _s.FontSize;
                var style = f != null ? f.Style : FontStyle.Regular;
                try
                {
                    var nf = new Font(fam, size, style);
                    try { _text.SelectionFont = nf; }   // the box copies the format,
                    finally { nf.Dispose(); }           // it does not keep the Font object
                }
                catch { }
            }
            finally { if (f != null) f.Dispose(); }
            CaptureState(); Store.Schedule();
        }

        private void ApplyFontSize(float size)
        {
            SelectSaved();
            var f = _text.SelectionFont;
            try
            {
                string fam = f != null ? f.Name : _s.FontFamily;
                var style = f != null ? f.Style : FontStyle.Regular;
                try
                {
                    var nf = new Font(fam, size, style);
                    try { _text.SelectionFont = nf; }
                    finally { nf.Dispose(); }
                }
                catch { }
            }
            finally { if (f != null) f.Dispose(); }
            CaptureState(); Store.Schedule();
        }

        private void StyleToggle(object sender, EventArgs e)
        {
            var st0 = (FontStyle)((ToolStripMenuItem)sender).Tag;
            SelectSaved();
            int start = _text.SelectionStart, len = _text.SelectionLength;
            if (len <= 0) return;
            _batching = true;
            try
            {
                // one single undo step for the whole operation, not one per step
                _undoStack.Add(_lastState);
                TrimUndo();
                _redoStack.Clear();
                using (Font whole = FontOfRange(start, len))
                {
                    if (whole != null)
                    {
                        var nf = new Font(whole.Name, whole.Size, whole.Style ^ st0);
                        try { _text.Select(start, len); _text.SelectionFont = nf; }
                        finally { nf.Dispose(); }
                    }
                    else
                    {
                        // A mixed selection has no single font: each run of equal
                        // font is changed in ONE step, so a long selection does not
                        // mean thousands of changes (and of undo states).
                        int i = 0;
                        while (i < len)
                        {
                            int run = RunLengthAt(start + i, len - i);
                            using (Font f = FontOfRange(start + i, run))
                            {
                                var nf = f == null
                                    ? new Font(_s.FontFamily, _s.FontSize, st0)
                                    : new Font(f.Name, f.Size, f.Style ^ st0);
                                try { _text.Select(start + i, run); _text.SelectionFont = nf; }
                                finally { nf.Dispose(); }
                            }
                            i += run;
                        }
                    }
                }
                try { _lastState = _text.Rtf; } catch { }
            }
            catch { }
            finally
            {
                _batching = false;
                try { _text.Select(start, len); } catch { }
            }
            AutoFitHeight();
            CaptureState(); Store.Schedule();
        }

        /// <summary>Font of a range, or null when the range mixes fonts
        /// (RichTextBox returns null in that case).</summary>
        private Font FontOfRange(int start, int len)
        {
            try { _text.Select(start, len); return _text.SelectionFont; }
            catch { return null; }
        }

        /// <summary>How many characters from "start" (at most "max") share one
        /// font. The range is grown by bisection: far fewer queries than testing
        /// every character, which on a long selection was the slow part.</summary>
        private int RunLengthAt(int start, int max)
        {
            if (max <= 1) return Math.Max(1, max);
            int lo = 1, hi = max;
            while (lo < hi)
            {
                int mid = lo + (hi - lo + 1) / 2;
                using (Font f = FontOfRange(start, mid))
                {
                    if (f != null) lo = mid;
                    else hi = mid - 1;
                }
            }
            return lo;
        }

        private void InsertUrl()
        {
            using (var dlg = new UrlForm("http://"))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                string url = dlg.Url;
                if (url.Length == 0) return;
                if (!url.Contains("://") && !url.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase))
                    url = "http://" + url;
                if (!IsSafeLinkUrl(url))
                {
                    MessageBox.Show(this, "Usare solo link HTTP, HTTPS o mailto.",
                        "Inserisci URL", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                SelectSaved();
            // replaces any links already present on the selection
                _noteLinks.RemoveAll(l => l.Start < _fmtStart + _fmtLen && l.Start + l.Len > _fmtStart);
                _noteLinks.Add(new NoteLink { Start = _fmtStart, Len = _fmtLen, Url = url });
                using (Font f = _text.SelectionFont)
                {
                    try
                    {
                        if (f != null)
                        {
                            var nf = new Font(f.Name, f.Size, f.Style | FontStyle.Underline);
                            try { _text.SelectionFont = nf; }
                            finally { nf.Dispose(); }
                        }
                    }
                    catch { }
                }
                _text.SelectionColor = Color.FromArgb(0, 0, 200);
                CaptureState(); Store.Schedule();
            }
        }

        private static bool IsSafeLinkUrl(string url)
        {
            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri)) return false;
            bool http = string.Equals(uri.Scheme, "http", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(uri.Scheme, "https", StringComparison.OrdinalIgnoreCase);
            if (http)
            {
                // "http://qualcuno@host/" is technically valid but is the classic
                // way of hiding where a link really leads: not accepted
                if (!string.IsNullOrEmpty(uri.UserInfo)) return false;
                return !string.IsNullOrEmpty(uri.Host);
            }
            return string.Equals(uri.Scheme, "mailto", StringComparison.OrdinalIgnoreCase);
        }

        private void OpenLink(string url)
        {
            if (!IsSafeLinkUrl(url)) { Store.Dbg("link: schema non consentito"); return; }
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception ex) { Store.Dbg("link: " + ex.Message); }
        }

        private void RestoreLinks()
        {
            _noteLinks.Clear();
            foreach (var l in _restoreLinks)
            {
                if (!IsSafeLinkUrl(l.Url)) { Store.Dbg("nota#" + NoteId + " link non consentito saltato"); continue; }
                if (l.Start >= 0 && l.Start < _text.TextLength && l.Len > 0)
                    _noteLinks.Add(new NoteLink
                    {
                        Start = l.Start,
                        Len = Math.Min(l.Len, _text.TextLength - l.Start),
                        Url = l.Url,
                    });
            }
        }

        private void RestoreRich()
        {
            if (string.IsNullOrEmpty(_restoreRtf))
            {
                RestoreLinks();
                CaptureState();
                return;
            }
            string plain = _lastTyped;
            try
            {
                _text.Rtf = _restoreRtf;
                RestoreLinks();
                Store.Dbg("nota#" + NoteId + " ripristinati RTF e " + _noteLinks.Count + " link");
            }
            catch (Exception ex)
            {
                Store.LogException("nota#" + NoteId + " RTF", ex);
                _text.Text = plain;
                if (Store.RestoreInProgress) Store.RestoreFault = true;
            }
            CaptureState();
        }

        /// <summary>Snapshot of the note for saving to file.</summary>
        public NoteData Snapshot()
        {
            return new NoteData
            {
                Settings = _s.Clone(),
            // The text is taken from the IN-MEMORY COPY updated at every
            // TextChanged, not from the TextBox: when the application is
            // closing the window of the text box is already being
            // destroyed and TextBox.Text would read "" - so the last
            // exit save overwrote the file erasing the
            // text of all the notes (reported bug).
                Text = _lastTyped,
                Rtf = _lastRtf,
                Links = new List<NoteLink>(_noteLinks),
            // from a rolled note the "full" height is saved: when reopened, the note
            // goes back to its original size
                Left = Left, Top = Top, Width = Width, Height = _rolled ? _unrollH : Height,
            // the rolled/unrolled state is kept like the position:
            // at restart the note goes back as it was (open or rolled)
                Rolled = _rolled,
            // the height chosen by hand is saved too: reopening, the note
            // stays as the user left it (the vertical bar takes over the text)
                ManualHeight = _manualH,
            };
        }

        /// <summary>
        /// Stores the state before the change just made, so
        /// CTRL+Z can bring it back. The state is the full RTF (fonts,
        /// colors and links included). Called from TextChanged: if the state has not
        /// really changed nothing is added to the stack.
        /// </summary>
        private void PushUndo()
        {
            if (_undoing) return;                 // during an undo nothing is "undone"
            string now;
            try { now = _text.Rtf; } catch { return; }
            if (now == _lastState) return;
            _undoStack.Add(_lastState);
            TrimUndo();
            _redoStack.Clear();                   // a new change empties the "redo"
            _lastState = now;
        }

        /// <summary>Keeps the undo stack within the limits: at most UndoLimit
        /// steps and UndoCharsMax characters of RTF in total (a big note with
        /// many images or formats could otherwise eat a lot of memory).</summary>
        private void TrimUndo()
        {
            _undoChars = 0;
            foreach (string s in _undoStack) _undoChars += s != null ? s.Length : 0;
            while (_undoStack.Count > 1 &&
                   (_undoStack.Count > UndoLimit || _undoChars > UndoCharsMax))
            {
                _undoChars -= _undoStack[0] != null ? _undoStack[0].Length : 0;
                _undoStack.RemoveAt(0);
            }
        }

        /// <summary>CTRL+Z: goes back to the state before the last change.</summary>
        private void DoUndo()
        {
            if (_undoStack.Count == 0) { Store.Dbg("nota#" + NoteId + " undo: stack vuoto, niente da annullare"); return; }
            string prev = _undoStack[_undoStack.Count - 1];
            _undoStack.RemoveAt(_undoStack.Count - 1);
            try { _redoStack.Add(_text.Rtf); } catch { }
            _undoing = true;
            try { _text.Rtf = prev; } catch { }
            _undoing = false;
            _lastState = prev;
            CaptureState();                       // updates the copies for saving
            Store.Schedule();
            Store.Dbg("nota#" + NoteId + " undo: CTRL+Z -> stato ripristinato, passi ancora indietro: " + _undoStack.Count);
        }

        /// <summary>CTRL+Y: redoes an undone change.</summary>
        private void DoRedo()
        {
            if (_redoStack.Count == 0) { Store.Dbg("nota#" + NoteId + " redo: stack vuoto"); return; }
            string next = _redoStack[_redoStack.Count - 1];
            _redoStack.RemoveAt(_redoStack.Count - 1);
            try { _undoStack.Add(_text.Rtf); } catch { }
            TrimUndo();
            _undoing = true;
            try { _text.Rtf = next; } catch { }
            _undoing = false;
            _lastState = next;
            CaptureState();
            Store.Schedule();
        }

        /// <summary>
        /// Updates the in-memory copies (plain text, RTF) used by
        /// the save: they are read while the box is alive, never during
        /// the app closing (see the comment in Snapshot). It also moves the
        /// link coordinates according to how much the text changed.
        /// </summary>
        private void CaptureState()
        {
            try
            {
                string now = _text.Text;
                ReindexLinks(_lastTyped, now);
                _lastTyped = now;
                _lastRtf = _text.Rtf;
            }
            catch (Exception ex) { Store.Dbg("nota#" + NoteId + " capture: " + ex.Message); }
        }

        private void ReindexLinks(string oldText, string newText)
        {
            if (oldText == newText || _noteLinks.Count == 0) return;
            int p = 0;
            int minlen = Math.Min(oldText.Length, newText.Length);
            while (p < minlen && oldText[p] == newText[p]) p++;
            int endOld = oldText.Length, endNew = newText.Length;
            while (endOld > p && endNew > p && oldText[endOld - 1] == newText[endNew - 1]) { endOld--; endNew--; }
            int delta = endNew - endOld;
            // Nothing was removed, only typed: a link is never destroyed by that.
            bool pureInsert = endOld == p;
            foreach (var l in _noteLinks)
            {
                if (pureInsert)
                {
                    if (l.Start >= p) l.Start += delta;             // typed before the link
                    else if (l.Start + l.Len > p) l.Len += delta;   // typed inside the link
                }
                else if (l.Start < endOld && l.Start + l.Len > p)
                {
                    // A partially replaced link cannot be mapped reliably:
                    // remove it instead of leaving coordinates on wrong text.
                    l.Len = 0;
                }
                else if (l.Start >= endOld)
                {
                    l.Start += delta;   // change before the link
                }
                if (l.Start < 0) l.Start = 0;
                if (l.Len < 0) l.Len = 0;
            }
            _noteLinks.RemoveAll(l => l.Len <= 0);
        }

        /// <summary>
        /// CTRL+Z (undo) and CTRL+Y (redo) are handled by the application
        /// with its own stack, not with the internal memory of the text box:
        /// ProcessCmdKey is called before the key reaches the control,
        /// so the shortcut works even when that memory has
        /// emptied (and there is no "double" undo of the box).
        /// </summary>
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.Z)) { DoUndo(); return true; }
            if (keyData == (Keys.Control | Keys.Y)) { DoRedo(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void WndProc(ref Message m)
        {
            try { ProcessWindowMessage(ref m); }
            catch (Exception ex)
            {
                if (Store.RestoreInProgress) Store.RestoreFault = true;
                Store.LogException("nota#" + NoteId + " WndProc msg=0x" + m.Msg.ToString("X"), ex);
                throw;
            }
        }

        private void ProcessWindowMessage(ref Message m)
        {
            // The right button shows the post-it menu everywhere: also on the
            // "border" and on the writing area (the TextBox forwards it).
            if (m.Msg == WM_CONTEXTMENU && _menu != null)
            {
                _menu.Show(Cursor.Position);
                m.Result = IntPtr.Zero;
                return;
            }
            if (m.Msg == WM_NCHITTEST)
            {
            // We decide the "zone" under the mouse: borders for
            // resizing, writing zone, and the rest as
            // title bar (to drag the post-it).
                Point p = PointToClient(ScreenPointOf(m));
                int hit = HitTest(p);
                if (hit != HTCLIENT)
                {
                    m.Result = (IntPtr)hit;
                    return;
                }
                base.WndProc(ref m);
                return;
            }
            // Disables the double click on the "title bar"
            // (which would otherwise maximize the post-it).
            if (m.Msg == WM_NCLBUTTONDBLCLK) return;
            // The limits Windows applies when the user resizes the note by
            // hand: the height never goes past the space really available
            // below the top edge. The bottom edge, and above all its resize
            // grip, always stay on screen: the window can always be resized
            // again, and the note never has to be "lifted" to make room.
            if (m.Msg == WM_GETMINMAXINFO)
            {
                base.WndProc(ref m);      // WinForms fills the structure first
                try
                {
                    var mi = (MinMaxInfo)Marshal.PtrToStructure(m.LParam, typeof(MinMaxInfo));
                    int maxH = MaxClientHeight();
                    int maxW = MaxClientWidth();
                    if (mi.MaxTrackSize.Y > maxH) mi.MaxTrackSize = new Point(mi.MaxTrackSize.X, maxH);
                    if (mi.MaxSize.Y > maxH) mi.MaxSize = new Point(mi.MaxSize.X, maxH);
                    if (mi.MaxTrackSize.X > maxW) mi.MaxTrackSize = new Point(maxW, mi.MaxTrackSize.Y);
                    if (mi.MaxSize.X > maxW) mi.MaxSize = new Point(maxW, mi.MaxSize.Y);
                    Marshal.StructureToPtr(mi, m.LParam, false);
                }
                catch (Exception ex) { Store.Dbg("nota#" + NoteId + " limiti dimensione: " + ex.Message); }
                return;
            }
            // "Magnetic" windows: while dragging the post-it Windows
            // passes the rectangle where it wants to go; if a side is near
            // an edge (screen or another post-it) we correct it and there it
            // snaps.
            if (m.Msg == WM_MOVING && Settings.Snap && m.LParam != IntPtr.Zero)
            {
                try
                {
                    var r = (NativeRect)Marshal.PtrToStructure(m.LParam, typeof(NativeRect));
                    if (SnapRect(ref r)) Marshal.StructureToPtr(r, m.LParam, false);
                }
                catch (Exception ex) { Store.Dbg("aggancio: " + ex.Message); }
                m.Result = (IntPtr)1;   // TRUE: the move is allowed
                return;
            }
            // While the user is dragging a border or a corner the automatic height
            // fitting stays still: otherwise it "bounces" against the
            // manual resize.
            if (m.Msg == WM_ENTERSIZEMOVE)
            {
                _userSizing = true;
                _sizeStartW = ClientSize.Width; _sizeStartH = ClientSize.Height;
            }
            else if (m.Msg == WM_EXITSIZEMOVE)
            {
                _userSizing = false;
                _lastTextWidth = _text.ClientSize.Width;
                bool wChanged = ClientSize.Width != _sizeStartW;
                bool hChanged = ClientSize.Height != _sizeStartH;
                // The height the user just gave with his own hand is HIS: the
                // automatic fitting must not lengthen the note again. Before, a
                // note with a lot of text went back to the bottom edge of the
                // screen as soon as the mouse was released, so reducing its
                // height was impossible. Only when the WIDTH changed does the
                // text break into different lines: in that case the fitting
                // takes over again.
                if (hChanged) _manualH = true;
                if (wChanged) _manualH = false;
                try
                {
                    if (IsHandleCreated)
                    {
                        if (wChanged) BeginInvoke((Action)(() => AutoFitHeight(false)));
                        else BeginInvoke((Action)(UpdateScrollBars));
                    }
                }
                catch (Exception ex) { Store.Dbg("fine ridimensionamento: " + ex.Message); }
                if (hChanged)
                {
                    Store.Dbg("nota#" + NoteId + " ridimensionamento manuale: altezza " + _sizeStartH +
                              " -> " + ClientSize.Height + " (l'altezza voluta resta sua)");
                    Store.Schedule();   // the wanted height and its flag are saved
                }
            }
            base.WndProc(ref m);
        }

        private static Point ScreenPointOf(Message m)
        {
            int lp = m.LParam.ToInt32();
            // (short) to handle negative coordinates of multi-monitor setups correctly
            return new Point((short)(lp & 0xFFFF), (short)((lp >> 16) & 0xFFFF));
        }

        private int HitTest(Point p)
        {
            // the scroll icon and the "x" are clickable: they must not be
            // treated as title bar nor as resize border
            if (IsOnControl(_scroll, p)) return HTCLIENT;
            if (IsOnControl(_close, p)) return HTCLIENT;

            // from a rolled note only the strip stays visible: no resize
            // borders, everything is dragged (except the two icons)
            if (_rolled) return HTCAPTION;

            int w = ClientSize.Width, h = ClientSize.Height;
            bool right = p.X >= w - GRIP;
            bool bottom = p.Y >= h - GRIP;
            if (right && bottom) return HTBOTTOMRIGHT;
            if (right) return HTRIGHT;
            if (bottom) return HTBOTTOM;

            // inside the writing area: we leave control to the TextBox
            Rectangle text = RectangleToClient(_text.RectangleToScreen(_text.ClientRectangle));
            if (text.Contains(p)) return HTCLIENT;

            // everything else is "title bar": it is dragged
            return HTCAPTION;
        }

        /// <summary>true when the point (in client coordinates of the post-it)
        /// falls on one of the small icons of the strip. The strip answers
        /// "transparent" to the pointer test, so the window has to know by
        /// itself where the icons are.</summary>
        private bool IsOnControl(Control c, Point p)
        {
            if (c == null || !c.Visible) return false;
            try
            {
                return RectangleToClient(c.RectangleToScreen(c.ClientRectangle)).Contains(p);
            }
            catch { return false; }   // window being destroyed: no icon
        }

        /// <summary>
        /// "Magnetic" correction of the rectangle (screen coordinates) of a
        /// dragged post-it: if the left/right side or the top/bottom one
        /// is near an edge, it moves it exactly above it.
        /// The edges considered are those of the screen (work area) and
        /// those of the other post-its.
        /// </summary>
        private bool SnapRect(ref NativeRect r)
        {
            int w = r.Right - r.Left, h = r.Bottom - r.Top;
            var wa = Screen.FromPoint(new Point(r.Left + w / 2, r.Top + h / 2)).WorkingArea;

            var xs = new List<int> { wa.Left, wa.Right };
            var ys = new List<int> { wa.Top, wa.Bottom };
            foreach (StickyNote o in Store.OpenNotes)
            {
                if (o == this || o.IsDisposed || !o.IsHandleCreated) continue;
                Rectangle b = o.Bounds;
                if (b.Width < 4 || b.Height < 4) continue;
                xs.Add(b.Left); xs.Add(b.Right);
                ys.Add(b.Top); ys.Add(b.Bottom);
            }

            int dx = BestDelta(xs, r.Left, r.Right);
            int dy = BestDelta(ys, r.Top, r.Bottom);
            if (dx == 0 && dy == 0)
            {
                _snapDX = 0; _snapDY = 0;
                return false;
            }
            r.Left += dx; r.Right = r.Left + w;
            r.Top += dy; r.Bottom = r.Top + h;
            if (dx != _snapDX || dy != _snapDY)
            {
                _snapDX = dx; _snapDY = dy;
                Store.Dbg("nota#" + NoteId + " aggancio " + dx + "," + dy);
            }
            return true;
        }

        /// <summary>How many pixels to move to snap the side closest
        /// to one of the given edges; 0 if none is within snapping range.</summary>
        private static int BestDelta(List<int> edges, int mineNear, int mineFar)
        {
            int best = 0, bestAbs = SNAP + 1;
            foreach (int e in edges)
            {
                int d1 = e - mineNear;   // snaps the near side
                int d2 = e - mineFar;    // snaps the far side
                if (Math.Abs(d1) < bestAbs) { bestAbs = Math.Abs(d1); best = d1; }
                if (Math.Abs(d2) < bestAbs) { bestAbs = Math.Abs(d2); best = d2; }
            }
            return bestAbs <= SNAP ? best : 0;
        }
    }

    /// <summary>
    /// "Rich" writing area (RichTextBox): it gives up the "Windows" menu
    /// and forwards the right click to the mother window (the post-it). But if
    /// the right click lands ON SELECTED TEXT, it asks the post-it for the text
    /// menu: Cut/Copy/Paste/Delete/Select all + the formatting
    /// (Font/Size/Style/Colors/URL).
    /// </summary>
    sealed class NoteTextBox : RichTextBox
    {
        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        public event Action FormatMenuRequested;

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x007B /* WM_CONTEXTMENU */)
            {
                bool fromKeyboard = m.LParam.ToInt32() == -1;
                if (SelectionLength > 0)
                {
                    bool onSelection = fromKeyboard;
                    if (!fromKeyboard)
                    {
                        int lp = m.LParam.ToInt32();
                        var screen = new Point((short)(lp & 0xFFFF), (short)((lp >> 16) & 0xFFFF));
                        int idx = GetCharIndexFromPosition(PointToClient(screen));
                        onSelection = idx >= SelectionStart && idx < SelectionStart + SelectionLength;
                    }
                    if (onSelection)
                    {
                        if (FormatMenuRequested != null) FormatMenuRequested();
                        m.Result = IntPtr.Zero;
                        return;
                    }
                }
                Form owner = FindForm();
                if (owner != null)
                {
                    SendMessage(owner.Handle, 0x007B, Handle, m.LParam);
                    return;
                }
            }
            base.WndProc(ref m);
        }
    }

    /// <summary>
    /// "Grid" of colors to choose: about twenty swatches, the default
    /// color and "Altri colori..." (the full Windows palette).
    /// </summary>
    static class ColorPicker
    {
        private static readonly Color[] Sw =
        {
            Color.Black, Color.FromArgb(64, 64, 64), Color.FromArgb(128, 128, 128), Color.Silver, Color.White,
            Color.Red, Color.FromArgb(150, 0, 0), Color.FromArgb(255, 128, 0), Color.FromArgb(139, 69, 19), Color.FromArgb(128, 128, 0),
            Color.FromArgb(255, 230, 0), Color.FromArgb(0, 130, 0), Color.FromArgb(0, 80, 0), Color.FromArgb(0, 192, 192), Color.FromArgb(64, 200, 240),
            Color.FromArgb(0, 0, 255), Color.FromArgb(0, 0, 150), Color.FromArgb(130, 0, 130), Color.FromArgb(230, 60, 150), Color.FromArgb(255, 170, 200),
        };

        public static void Show(string title, Action<Color> pick, Color defaultColor, string defaultLabel)
        {
            ToolStripDropDown ts = null;
            int w = 8 + 5 * 30;
            var panel = new Panel { Size = new Size(w, 26 + 5 * 26 + 56 + 8) };
            var titleFont = new Font("Segoe UI", 8.25f, FontStyle.Bold);
            panel.Controls.Add(new Label
            {
                Text = title,
                AutoSize = true,
                Location = new Point(8, 6),
                Font = titleFont,
            });
            for (int i = 0; i < Sw.Length; i++)
            {
                var c = Sw[i];
                var cell = new Button
                {
                    Size = new Size(26, 20),
                    Location = new Point(8 + (i % 5) * 30, 26 + (i / 5) * 26),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = c,
                };
                cell.FlatAppearance.BorderColor = Color.FromArgb(150, 150, 150);
                cell.Click += (s, e) => { pick(c); if (ts != null) ts.Close(); };
                panel.Controls.Add(cell);
            }
            var def = new Button
            {
                Text = defaultLabel,
                Size = new Size(w - 16, 22),
                Location = new Point(8, 26 + 5 * 26 + 2),
                FlatStyle = FlatStyle.Flat,
                TextAlign = ContentAlignment.MiddleLeft,
            };
            def.Click += (s, e) => { pick(defaultColor); if (ts != null) ts.Close(); };
            panel.Controls.Add(def);
            var more = new Button
            {
                Text = "Altri colori...",
                Size = new Size(w - 16, 22),
                Location = new Point(8, 26 + 5 * 26 + 26),
                FlatStyle = FlatStyle.Flat,
                TextAlign = ContentAlignment.MiddleLeft,
            };
            more.Click += (s, e) =>
            {
                if (ts != null) ts.Close();
                using (var cd = new ColorDialog { FullOpen = true, Color = defaultColor })
                    if (cd.ShowDialog() == DialogResult.OK) pick(cd.Color);
            };
            panel.Controls.Add(more);

            ts = new ToolStripDropDown { AutoSize = true };
            ts.Items.Add(new ToolStripControlHost(panel));
            ts.Closed += (s, e) => ts.Dispose();
            ts.Disposed += (s, e) => { panel.Dispose(); titleFont.Dispose(); };
            try { ts.Show(Cursor.Position); }
            catch
            {
                // nothing appeared on screen: the host, the panel and the title
                // font would otherwise stay in memory for the whole session
                // (the Disposed handler releases panel and font).
                try { ts.Dispose(); } catch { }
            }
        }
    }

    /// <summary>
    /// "Informazioni" window: release number, data folder and the numbers
    /// of what is there now (open notes, notes moved to the deleted
    /// history, backup copies, daily archives).
    /// </summary>
    sealed class AboutForm : Form
    {
        public AboutForm()
        {
            Text = "Informazioni - Post-it per desktop";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(472, 320);
            Font = new Font("Segoe UI", 9f);
            try { Icon = PostItIcon.Create(); } catch { }

            Controls.Add(new Label
            {
                Text = "Post-it per desktop",
                AutoSize = true,
                Font = new Font("Segoe UI", 15f, FontStyle.Bold),
                Location = new Point(14, 12),
            });
            Controls.Add(new Label
            {
                Text = "Versione " + Program.Versione + " del " + Program.VersioneData,
                AutoSize = true,
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = Color.FromArgb(150, 60, 20),
                Location = new Point(16, 48),
            });

            // the numbers are read at the moment the window is opened:
            // they are the same ones seen in the other windows of the app
            string numeri =
                "biglietti aperti adesso .......... " + Store.OpenNotes.Count + "\n" +
                "note cancellate (storico) ....... " + Store.TrashCount + "\n" +
                "copie di backup nella cartella .. " + Store.BackupCount + " (al piu' 3)" + "\n" +
                "archivi giornalieri ............. " + Store.DayArchiveCount + " (al piu' 14)" + "\n" +
                "registro di debug ............... " + (Settings.DebugLog ? "acceso" : "spento") + "\n" +
                "desktop virtuali ................ " + Desktops.Count();
            Controls.Add(new Label
            {
                Text = numeri,
                AutoSize = false,
                Location = new Point(16, 78),
                Size = new Size(444, 104),
            });

            Controls.Add(new Label { Text = "Cartella dei dati (note, backup, registro):", AutoSize = true, Location = new Point(16, 190) });
            var cart = new TextBox
            {
                Location = new Point(16, 210),
                Width = 440,
                ReadOnly = true,
                BackColor = SystemColors.Control,
                BorderStyle = BorderStyle.FixedSingle,
                Text = Store.DataFolder,
            };
            cart.DoubleClick += (s, e) => cart.SelectAll();
            Controls.Add(cart);

            Controls.Add(new Label { Text = "Programma in esecuzione:", AutoSize = true, Location = new Point(16, 238) });
            var exe = new TextBox
            {
                Location = new Point(16, 258),
                Width = 440,
                ReadOnly = true,
                BackColor = SystemColors.Control,
                BorderStyle = BorderStyle.FixedSingle,
                Text = Application.ExecutablePath,
            };
            exe.DoubleClick += (s, e) => exe.SelectAll();
            Controls.Add(exe);

            var apri = new Button { Text = "Apri la cartella", Location = new Point(16, 288), Width = 140 };
            apri.Click += (s, e) =>
            {
                try { Process.Start("explorer.exe", Store.DataFolder); }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "Non riesco ad aprire la cartella: " + ex.Message,
                                    "Informazioni", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };
            Controls.Add(apri);
            var chiudi = new Button { Text = "Chiudi", DialogResult = DialogResult.Cancel, Location = new Point(376, 288), Width = 80 };
            Controls.Add(chiudi);
            AcceptButton = chiudi;
            CancelButton = chiudi;
        }
    }

    /// <summary>Small box for the web address of the link.</summary>
    sealed class UrlForm : Form
    {
        private readonly TextBox _url;
        public string Url { get { return _url.Text.Trim(); } }

        public UrlForm(string initial)
        {
            Text = "Inserisci URL del link";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(392, 100);
            Font = new Font("Segoe UI", 9f);

            Controls.Add(new Label { Text = "Indirizzo web (URL):", AutoSize = true, Location = new Point(12, 12) });
            _url = new TextBox { Location = new Point(12, 34), Width = 368, Text = initial };
            _url.Select(_url.TextLength, 0);
            Controls.Add(_url);

            var ok = new Button { Text = "OK", DialogResult = DialogResult.None, Location = new Point(206, 66), Width = 80 };
            ok.Click += (s, e) =>
            {
                if (Url.Length == 0)
                {
                    MessageBox.Show(this, "Scrivi un indirizzo web.", "Inserisci URL",
                                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                DialogResult = DialogResult.OK;
            };
            Controls.Add(ok);
            var cancel = new Button { Text = "Annulla", DialogResult = DialogResult.Cancel, Location = new Point(296, 66), Width = 84 };
            Controls.Add(cancel);
            AcceptButton = ok;
            CancelButton = cancel;
        }
    }

    /// <summary>
    /// Little icon of the title strip: a scroll. OPEN when
    /// the post-it is open, ROLLED when the post-it is closed (only
    /// the strip is visible). Clicking it the post-it rolls or unrolls.
    /// </summary>
    sealed class ScrollIcon : Control
    {
        /// <summary>Color of the post-it: the icon background follows the strip.</summary>
        public NoteColor NoteCol;

        private bool _rolled;

        public ScrollIcon()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Size = new Size(16, 16);
        }

        /// <summary>true = rolled scroll (post-it closed).</summary>
        public bool Rolled
        {
            get { return _rolled; }
            set { if (_rolled != value) { _rolled = value; Invalidate(); } }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color bg = NoteCol != null ? NoteCol.Strip : Color.FromArgb(235, 230, 130);
            using (var b = new SolidBrush(bg)) g.FillRectangle(b, ClientRectangle);
            Color ink = Color.FromArgb(60, 50, 20);
            Color parch = Color.FromArgb(255, 250, 232);
            Color parch2 = Color.FromArgb(237, 227, 196);
            if (_rolled) DrawRolled(g, ink, parch, parch2);
            else DrawOpen(g, ink, parch, parch2);
        }

        // OPEN scroll: wavy sheet with two thin rods (variant C)
        private static void DrawOpen(Graphics g, Color ink, Color parch, Color parch2)
        {
            using (var pen = new Pen(ink, 1f))
            using (var b = new SolidBrush(parch))
            using (var sheet = OpenSheet())
            {
                g.FillPath(b, sheet);
                g.DrawPath(pen, sheet);
            }
            using (var pen = new Pen(ink, 1f))
            using (var b = new SolidBrush(parch2))
            using (var top = Capsule(2.5f, 1.4f, 11f, 1.5f))
            using (var bot = Capsule(2.5f, 13.1f, 11f, 1.5f))
            {
                g.FillPath(b, top);
                g.DrawPath(pen, top);
                g.FillPath(b, bot);
                g.DrawPath(pen, bot);
            }
        }

        // sheet with curved top and bottom edges (wavy)
        private static GraphicsPath OpenSheet()
        {
            var p = new GraphicsPath();
            p.AddBezier(4.5f, 3.2f, 6.2f, 2.2f, 9.8f, 2.2f, 11.5f, 3.2f);
            p.AddLine(11.5f, 3.2f, 11.5f, 12.8f);
            p.AddBezier(11.5f, 12.8f, 9.8f, 13.8f, 6.2f, 13.8f, 4.5f, 12.8f);
            p.CloseFigure();
            return p;
        }

        // capsule: rectangle with corners rounded to half the height
        private static GraphicsPath Capsule(float x, float y, float w, float h)
        {
            float d = h;
            var p = new GraphicsPath();
            p.AddArc(x, y, d, d, 180, 90);
            p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        // ROLLED scroll: the tube seen from the side, with the spiral at the end
        private static void DrawRolled(Graphics g, Color ink, Color parch, Color parch2)
        {
            using (var pen = new Pen(ink, 1f))
            using (var b = new SolidBrush(parch))
            using (var tube = RoundRect(1, 4, 14, 8, 4))
            {
                g.FillPath(b, tube);
                g.DrawPath(pen, tube);
            }
            using (var pen = new Pen(ink, 1f))
            using (var b = new SolidBrush(parch2))
                g.FillEllipse(b, 9, 5, 5, 6);
            using (var pen = new Pen(ink, 1f))
                g.DrawEllipse(pen, 9, 5, 5, 6);
            using (var pen = new Pen(ink, 1f))
                g.DrawEllipse(pen, 10, 6, 3, 4);
        }

        // rectangle with rounded corners (radius = half the height = capsule)
        private static GraphicsPath RoundRect(int x, int y, int w, int h, int r)
        {
            int d = r * 2;
            var p = new GraphicsPath();
            p.AddArc(x, y, d, d, 180, 90);
            p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
    }

    /// <summary>
    /// Small "x" at the right end of the title strip of a post-it: one click
    /// closes THAT note, without first clicking on the note and choosing
    /// "Chiudi post-it" in the menu. It is drawn (no images): a thin cross
    /// that gets a warm disc behind it when the pointer goes over it, so it
    /// is clear that it can be clicked.
    /// </summary>
    sealed class CloseIcon : Control
    {
        /// <summary>Colour of the post-it: the background follows the strip.</summary>
        public NoteColor NoteCol;

        private bool _hover;    // pointer over the "x"
        private bool _down;     // left button pressed on it

        public CloseIcon()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Size = new Size(16, 16);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e); _hover = true; Invalidate();
        }
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e); _hover = false; _down = false; Invalidate();
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left) { _down = true; Invalidate(); }
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_down) { _down = false; Invalidate(); }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Color bg = NoteCol != null ? NoteCol.Strip : Color.FromArgb(255, 235, 130);
            using (var b = new SolidBrush(bg)) g.FillRectangle(b, ClientRectangle);
            if (_hover)
            {
                // warm disc behind the cross: the button is ready to close
                Color hot = _down ? Color.FromArgb(206, 70, 58) : Color.FromArgb(226, 120, 100);
                using (var b = new SolidBrush(Color.FromArgb(95, hot))) g.FillEllipse(b, 1, 1, 14, 14);
            }
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color ink = _hover ? Color.FromArgb(140, 34, 26) : Color.FromArgb(60, 50, 20);
            using (var pen = new Pen(ink, 1.6f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawLine(pen, 5, 5, 11, 11);
                g.DrawLine(pen, 11, 5, 5, 11);
            }
        }
    }

    /// <summary>
    /// "Transparent" panel to the pointer test: clicks pass to the
    /// mother window, which decides whether to drag or resize.
    /// </summary>
    sealed class DragThroughPanel : Panel
    {
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0084 /* WM_NCHITTEST */)
            {
                m.Result = (IntPtr)(-1); // HTTRANSPARENT
                return;
            }
            base.WndProc(ref m);
        }
    }

    /// <summary>Data of a note to save/restore to file.</summary>
    sealed class NoteData
    {
        public NoteSettings Settings;
        public string Text = "";
        public string Rtf = "";                              // "rich" content (font/size/style/colors)
        public List<NoteLink> Links = new List<NoteLink>();  // links present in the text
        public int Left, Top, Width, Height;
        public bool Rolled;                                // true = rolled note (strip only)
        public bool ManualHeight;         // true = height the user gave by hand (fitting off)
    }

    /// <summary>A link inside the text of a note.</summary>
    sealed class NoteLink
    {
        public int Start, Len;
        public string Url = "";
    }

    /// <summary>
    /// History of the deleted notes (notes_cestino.xml): the list of what
    /// the user has closed, with the date. From here a note can be
    /// reopened, removed from the history, or the whole history emptied in one go.
    /// </summary>
    sealed class TrashForm : Form
    {
        private readonly ListView _list = new ListView();
        private readonly Label _hint = new Label();
        private readonly Button _riapri = new Button();
        private readonly Button _togli = new Button();
        private readonly Button _svuota = new Button();
        private readonly Button _chiudi = new Button();

        public TrashForm()
        {
            Text = "Note cancellate - storico";
            ClientSize = new Size(760, 430);
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = false;
            MinimizeBox = false;
            KeyPreview = true;
            Font = SystemFonts.MessageBoxFont;

            _list.Dock = DockStyle.Fill;
            _list.View = View.Details;
            _list.FullRowSelect = true;
            _list.HideSelection = false;
            _list.MultiSelect = false;
            _list.Columns.Add("Cancellata il", 130, HorizontalAlignment.Left);
            _list.Columns.Add("Titolo", 150, HorizontalAlignment.Left);
            _list.Columns.Add("Contenuto", 430, HorizontalAlignment.Left);
            _list.SelectedIndexChanged += (s, e) => UpdateButtons();
            _list.DoubleClick += (s, e) => RestoreSelected();

            var bottom = new Panel();
            bottom.Dock = DockStyle.Bottom;
            bottom.Height = 78;
            _riapri.Text = "Riapri la nota";
            _riapri.SetBounds(10, 10, 170, 30);
            _riapri.Click += (s, e) => RestoreSelected();
            _togli.Text = "Togli dallo storico";
            _togli.SetBounds(188, 10, 170, 30);
            _togli.Click += (s, e) => DropSelected();
            _svuota.Text = "Elimina TUTTO lo storico";
            _svuota.SetBounds(366, 10, 200, 30);
            _svuota.Click += (s, e) => PurgeAll();
            _chiudi.Text = "Chiudi";
            _chiudi.SetBounds(576, 10, 170, 30);
            _chiudi.Click += (s, e) => Close();
            _hint.SetBounds(10, 48, 736, 24);
            _hint.ForeColor = SystemColors.GrayText;
            bottom.Controls.Add(_riapri);
            bottom.Controls.Add(_togli);
            bottom.Controls.Add(_svuota);
            bottom.Controls.Add(_chiudi);
            bottom.Controls.Add(_hint);

            Controls.Add(_list);
            Controls.Add(bottom);
            _list.BringToFront();

            KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };
            Shown += (s, e) => RefreshList();
            // if in the meantime a note is deleted (or one is
            // reopened), the list and the window title update
            // immediately: it cannot happen to see a number different from the one
            // of the tray bar menu item
            Store.TrashChanged += OnTrashChanged;
            FormClosed += (s, e) => Store.TrashChanged -= OnTrashChanged;
            UpdateButtons();
        }

        /// <summary>The history changed while the window was open:
        /// we refill the list again (same thread as the interface).</summary>
        private void OnTrashChanged()
        {
            if (!IsHandleCreated || IsDisposed || Disposing) return;
            try
            {
                BeginInvoke(new Action(delegate
                {
                    if (IsDisposed || Disposing || !IsHandleCreated) return;
                    RefreshList();
                }));
            }
            catch (ObjectDisposedException) { }
            catch (InvalidOperationException) { }
        }

        /// <summary>Fills the list from the newest to the oldest; each row
        /// carries the stable id of the entry in the history (not its
        /// position: the history could change while the window is open).</summary>
        private void RefreshList()
        {
            List<Store.TrashItem> items = Store.LoadTrash();
            var order = new List<int>();
            for (int i = 0; i < items.Count; i++) order.Add(i);
            order.Sort(delegate(int a, int b) { return items[b].ClosedAt.CompareTo(items[a].ClosedAt); });

            _list.BeginUpdate();
            _list.Items.Clear();
            foreach (int i in order)
            {
                Store.TrashItem t = items[i];
                var li = new ListViewItem(t.ClosedAt.ToString("dd/MM/yyyy HH:mm"));
                li.SubItems.Add(Brief(t.Data.Settings.Title, 60));
                li.SubItems.Add(Brief(t.Data.Text, 120));
                li.Tag = t.Id;
                _list.Items.Add(li);
            }
            _list.EndUpdate();

            // the title carries the same count as the menu item: so it cannot
            // happen to see two different numbers
            Text = "Note cancellate - storico (" + items.Count + ")";
            _hint.Text = Store.TrashLoadFailed
                ? "Lo storico non e' stato letto e non e' stato possibile metterlo da parte:\n" +
                  "per non perdere nulla non viene toccato. I dettagli sono nel file debug.log."
                : items.Count + " note cancellate nello storico. Si conservano " + Store.TrashKeepDays +
                  " giorni (al massimo " + Store.TrashKeep + "), poi spariscono da sole. " +
                  "Doppio clic su una riga = riapri la nota." +
                  (Store.TrashPreservedCount > 0
                      ? "\n" + Store.TrashPreservedCount + " voce/i del storico non e' leggibile: e' stata conservata nel file senza essere mostrata."
                      : "");
            UpdateButtons();
        }

        private static string Brief(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.Replace('\r', ' ').Replace('\n', ' ').Trim();
            if (s.Length <= max) return s;
            return s.Substring(0, max) + "...";
        }

        private string SelectedId()
        {
            if (_list.SelectedItems.Count == 0) return null;
            object tag = _list.SelectedItems[0].Tag;
            return tag == null ? null : (string)tag;
        }

        private void UpdateButtons()
        {
            bool sel = SelectedId() != null;
            _riapri.Enabled = sel;
            _togli.Enabled = sel;
            _svuota.Enabled = _list.Items.Count > 0;
        }

        private void RestoreSelected()
        {
            string id = SelectedId();
            if (id == null) return;
            Store.TrashItem item = Store.FindTrash(id);
            if (item == null) { RefreshList(); return; }   // the history changed meanwhile
            NoteData d = item.Data;
            // the note is removed from the history ONLY after its window
            // really opened: if something fails the entry stays where it is
            var n = new StickyNote(d);
            n.Show();
            if (!Store.SaveNow())
            {
                MessageBox.Show(this,
                    "La nota e' aperta, ma non e' stato possibile salvarla in notes.xml.\n" +
                    "La voce e' rimasta nello storico: prova di nuovo.",
                    "Note cancellate", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (!Store.RemoveFromTrash(id))
            {
                // the entry is still in the history: the reopened note must not
                // be registered a second time when it is closed again
                n.SkipHistoryOnClose = true;
                MessageBox.Show(this,
                    "La nota e' aperta e salvata, ma lo storico non e' stato aggiornato.\n" +
                    "La voce e' stata conservata per evitare perdite.",
                    "Note cancellate", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                RefreshList();
                return;
            }
            RefreshList();
            MessageBox.Show(this,
                "La nota e' stata riaperta sullo schermo (dove stava prima)\n" +
                "e non fa piu' parte dello storico.",
                "Note cancellate", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void DropSelected()
        {
            string id = SelectedId();
            if (id == null) return;
            Store.TrashItem t = Store.FindTrash(id);
            if (t == null) { RefreshList(); return; }      // the history changed meanwhile
            if (MessageBox.Show(this,
                    "Eliminare definitivamente questa nota cancellata dallo storico?\n\n" +
                    t.ClosedAt.ToString("dd/MM/yyyy HH:mm") + "   " + Brief(t.Data.Text, 90) + "\n\n" +
                    "Dopo non sara' piu' possibile riaprire la nota.",
                    "Note cancellate", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
                != DialogResult.Yes) return;
            if (!Store.DropFromTrash(id))
            {
                MessageBox.Show(this, "Non e' stato possibile aggiornare lo storico.",
                    "Note cancellate", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            RefreshList();
        }

        private void PurgeAll()
        {
            int n = Store.TrashCount;
            if (n == 0)
            {
                MessageBox.Show(this, "Lo storico delle note cancellate e' gia' vuoto.", "Note cancellate",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (MessageBox.Show(this,
                    "Eliminare le " + n + " note cancellate conservate nello storico?\n\n" +
                    "Lo storico verra' svuotato del tutto e quelle note non si potranno\n" +
                    "piu' riaprire. Le note ancora aperte sullo schermo non vengono\n" +
                    "toccate.",
                    "Note cancellate", MessageBoxButtons.YesNo, MessageBoxIcon.Warning)
                != DialogResult.Yes) return;
            if (!Store.PurgeTrash())
            {
                MessageBox.Show(this, "Non e' stato possibile svuotare lo storico.",
                    "Note cancellate", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            RefreshList();
        }
    }

    /// <summary>
    /// Note persistence: XML file in %APPDATA%\PostItNote\notes.xml
    /// with the global settings and one entry per open note
    /// (position, size, settings, text). The text is in
    /// Base64 so it has no problems with newlines or special characters.
    /// </summary>
    static class Store
    {
        /// <summary>Where the diagnostics end up (app folder).</summary>
        public static string LogPath { get { return Path.Combine(Folder, "debug.log"); } }

        /// <summary>App folder: there live notes.xml, the backup copies,
        /// the daily archives and the debug log.</summary>
        public static string DataFolder { get { return Folder; } }

        /// <summary>How many backup copies (notes_1_bck.xml, notes_2_bck.xml...)
        /// really exist in the folder right now.</summary>
        public static int BackupCount
        {
            get
            {
                try { return Directory.GetFiles(Folder, "notes_*_bck.xml").Length; }
                catch { return 0; }
            }
        }

        /// <summary>How many daily archives (notes_giorno-AAAAMMGG.xml) have
        /// already been created.</summary>
        public static int DayArchiveCount
        {
            get
            {
                try { return Directory.GetFiles(Folder, DayArchivePattern).Length; }
                catch { return 0; }
            }
        }

        /// <summary>
        /// App diagnostics: writes to debug.log only when the
        /// "Registro di debug" item of the tray bar menu is on.
        /// </summary>
        public static void Dbg(string msg)
        {
            if (!Settings.DebugLog) return;
            DbgAlways(msg);
        }

        /// <summary>Debug log: kept for at most LogKeepDays days.
        /// When the file is older it is set aside with the creation
        /// date (debug-AAAAMMGG.log) and the older archives are
        /// deleted, so debug.log does not grow forever.</summary>
        private const int LogKeepDays = 20;
        private static DateTime _lastLogCheck = DateTime.MinValue;

        private static void EnsureLogRetention()
        {
            if ((DateTime.Now - _lastLogCheck).TotalMinutes < 10) return;
            _lastLogCheck = DateTime.Now;
            try
            {
                string log = LogPath;
                if (File.Exists(log))
                {
                    DateTime created;
                    try { created = File.GetCreationTimeUtc(log); }
                    catch { created = File.GetLastWriteTimeUtc(log); }
                    if ((DateTime.UtcNow - created).TotalDays > LogKeepDays)
                    {
                        string arch = Path.Combine(Folder,
                            "debug-" + created.ToLocalTime().ToString("yyyyMMdd") + ".log");
                        int n = 1;
                        while (File.Exists(arch))
                            arch = Path.Combine(Folder, "debug-" +
                                created.ToLocalTime().ToString("yyyyMMdd") + "-" + n++ + ".log");
                        File.Move(log, arch);
                    }
                }
                DateTime cutoff = DateTime.UtcNow.AddDays(-LogKeepDays);
                foreach (string f in Directory.GetFiles(Folder, "debug-*.log"))
                {
                    try { if (File.GetLastWriteTimeUtc(f) < cutoff) File.Delete(f); }
                    catch { }
                }
            }
            catch { }
        }

        /// <summary>Writes a diagnostics line regardless of the switch:
        /// it is used to note in the file that the log was turned off or on again.</summary>
        /// </summary>
        public static void DbgAlways(string msg)
        {
            try
            {
                Directory.CreateDirectory(Folder);
                EnsureLogRetention();
                File.AppendAllText(LogPath,
                    DateTime.Now.ToString("HH:mm:ss.fff") + "  " + msg + Environment.NewLine);
            }
            catch { }
        }

        public static readonly List<NoteData> Pending = new List<NoteData>();
        // Registry of the open note windows of their own: Application.OpenForms
        // is unreliable (it does not include the windows created before the app's
        // message loop starts, like the notes restored
        // at startup) and it lost all the notes at save time.
        public static readonly List<StickyNote> OpenNotes = new List<StickyNote>();
        // true when the app is exiting (Esci, logoff, shutdown): the notes
        // must not be removed from the file just because the windows close
        public static bool Exiting = false;
        public static bool RestoreInProgress = true;
        public static bool RestoreFault = false;

        public static void LogException(string context, Exception ex)
        {
            var native = ex as System.ComponentModel.Win32Exception;
            DbgAlways(context + (native == null ? "" : " NativeErrorCode=" + native.NativeErrorCode) + " " + ex);
        }
        // non-empty message when the notes file was damaged: it is used to
        // warn the user as soon as the app has started
        public static string LoadProblem = null;
        // how many notes could not be read at all: at the end of
        // loading, if there are any, the user is told about them
        public static int SkippedNotes = 0;
        // true when the notes file was NOT read: as long as it holds no
        // "empty" notes.xml is written, because deleting what could not be
        // read is the worst way to lose the notes
        private static bool _loadFailed = false;
        // A valid XML file can still contain notes that could not be parsed.
        // Those elements are kept verbatim here and written back by SaveAll,
        // so nothing unreadable is ever dropped and saving can continue.
        private static readonly List<XElement> _preservedNotes = new List<XElement>();
        private static readonly List<XElement> _preservedTrash = new List<XElement>();
        // true only when an unreadable original could NOT be preserved: then
        // writing anything would destroy the only recoverable copy.
        private static bool _saveBlocked = false;
        private static bool _blockedNotified = false;
        private static bool _recoveredCopy = false;
        // the document already parsed by PeekSettings, reused by LoadCore
        private static XDocument _peekedDoc;
        private static string _peekedPath;
        private static DateTime _peekedStamp;
        private static System.Windows.Forms.Timer _autoSaveTimer;
        private static System.Windows.Forms.Timer _periodicTimer;
        private static System.Windows.Forms.Timer _backupTimer;

        // ---------- backup ----------
        // Every TWO minutes the notes file is copied into three copies that
        // "slide" one place, like a stack (LIFO):
        //   notes_1_bck.xml  the last created, the newest
        //   notes_2_bck.xml  the copy from 2 minutes ago
        //   notes_3_bck.xml  the copy from 4 minutes ago, the oldest
        // At every turn the 3 is deleted, the 2 becomes 3, the 1 becomes 2 and
        // the new copy takes number 1: it goes back in time
        // by two minutes per step.
        private const int BackupEveryMs = 120000;
        private const int BackupSlots = 3;
        private const int PeriodicSaveMs = 8000; // safety rewrite every 8 seconds
        private const int AutoSaveDebounceMs = 600; // save postponed after the change
        private static DateTime _lastBackup = DateTime.MinValue;

        /// <summary>
        /// Safety net: every 8 seconds it rewrites the file with the
        /// current state of the notes, so nothing is lost even if a
        /// change event does not fire or the PC is switched off suddenly.
        /// </summary>
        public static void Init()
        {
            if (_periodicTimer != null) return;
            CleanStaleTempFiles();
            _periodicTimer = new System.Windows.Forms.Timer();
            _periodicTimer.Interval = PeriodicSaveMs;
            _periodicTimer.Tick += (s, e) => SaveAll();
            _periodicTimer.Start();

            // backup of the notes file: every two minutes exactly (three copies
            // that slide: notes_1_bck.xml, notes_2_bck.xml, notes_3_bck.xml)
            _backupTimer = new System.Windows.Forms.Timer();
            _backupTimer.Interval = BackupEveryMs;
            _backupTimer.Tick += (s, e) => Backup();
            _backupTimer.Start();
        }

        /// <summary>Removes the temporary files left behind by a write
        /// interrupted by a shutdown or a crash. Only the old ones are
        /// touched, so a write still in progress is never cancelled.</summary>
        private static void CleanStaleTempFiles()
        {
            try
            {
                if (!Directory.Exists(Folder)) return;
                DateTime cutoff = DateTime.Now.AddMinutes(-10);
                foreach (string f in Directory.GetFiles(Folder, "*.tmp"))
                {
                    try { if (File.GetLastWriteTime(f) < cutoff) { File.Delete(f); Dbg("pulizia: eliminato " + Path.GetFileName(f)); } }
                    catch (Exception ex) { Dbg("pulizia " + Path.GetFileName(f) + ": " + ex.Message); }
                }
                foreach (string f in Directory.GetFiles(Folder, "*.tmp-*"))
                {
                    try { if (File.GetLastWriteTime(f) < cutoff) { File.Delete(f); Dbg("pulizia: eliminato " + Path.GetFileName(f)); } }
                    catch (Exception ex) { Dbg("pulizia " + Path.GetFileName(f) + ": " + ex.Message); }
                }
            }
            catch (Exception ex) { Dbg("pulizia temporanei: " + ex.Message); }
        }

        /// <summary>
        /// Restarts the backup turn countdown: after every copy (new or
        /// updated) the next turn fires two minutes after THAT copy, so
        /// the three copies really stay two minutes apart even if in the
        /// meantime a note was born that already renewed the newest copy.
        /// </summary>
        private static void RestartBackupTimer()
        {
            if (_backupTimer == null) return;
            _backupTimer.Stop();
            _backupTimer.Start();
        }

        /// <summary>
        /// Postpones the save by half a second after the last change
        /// (so during a drag it does not write a thousand times).
        /// </summary>
        public static void Schedule()
        {
            if (RestoreInProgress || RestoreFault) return;
            if (_saveBlocked) { NotifySaveBlocked(); return; }
            if (_autoSaveTimer == null)
            {
                _autoSaveTimer = new System.Windows.Forms.Timer();
                _autoSaveTimer.Interval = AutoSaveDebounceMs;
                _autoSaveTimer.Tick += (s, e) => { _autoSaveTimer.Stop(); SaveAll(); };
            }
            _autoSaveTimer.Stop();
            _autoSaveTimer.Start();
        }

        /// <summary>Says ONCE (log + window) that the saves are suspended, so
        /// the user knows the changes are not being written and the log does
        /// not fill up with the same line every eight seconds.</summary>
        private static void NotifySaveBlocked()
        {
            if (_blockedNotified) return;
            _blockedNotified = true;
            DbgAlways("salvataggi sospesi: il file delle note non e' stato preservato, niente viene sovrascritto");
            ShowLoadProblem(
                "Il file delle note non e' leggibile e non e' stato possibile metterlo da parte.\n" +
                "\n\nPer non cancellare nulla di recuperabile i salvataggi sono sospesi: le modifiche\n" +
                "che fai in questa sessione non vengono scritte. Chiudi l'applicazione, guarda nella\n" +
                "cartella\n" + Folder + "\n" +
                "e, se serve, ripristina una copia di backup o un archivio notes_giorno-AAAAMMGG.xml.");
        }

        /// <summary>Prefixes a string for the log (max 24 characters, newlines removed).</summary>
        public static string Snip(string t)
        {
            if (string.IsNullOrEmpty(t)) return "";
            t = t.Replace("\r", " ").Replace("\n", " ");
            return t.Length <= 24 ? t : t.Substring(0, 24);
        }

        private static string Folder { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PostItNote"); } }
        private static string FilePath { get { return Path.Combine(Folder, "notes.xml"); } }
        // backup files: notes_1_bck.xml (the last created, the newest),
        // notes_2_bck.xml (2 minutes ago), notes_3_bck.xml (4 minutes ago)
        public static string BackupPath(int slot) { return Path.Combine(Folder, "notes_" + slot + "_bck.xml"); }
        // backup copy of the previous app versions (notes.xml.bak)
        private static string LegacyBackupPath { get { return FilePath + ".bak"; } }

        // ---------- notes file integration ----------
        /// <summary>
        /// True if a notes file can be used: no zero bytes and readable XML.
        /// A file interrupted halfway by a shutdown usually has the right
        /// length but the content full of zeros: it must not be used either as the
        /// source of the notes or as a backup copy (otherwise it poisons the stack).
        /// </summary>
        private static bool IsSaneXml(string path, string expectedRoot)
        {
            try
            {
                if (!File.Exists(path)) return false;
                byte[] raw = File.ReadAllBytes(path);
                if (raw.Length == 0) return false;
                for (int i = 0; i < raw.Length; i++) if (raw[i] == 0) return false;
                var root = XDocument.Load(path).Root;
                return root != null && root.Name.LocalName == expectedRoot;
            }
            catch (Exception ex) { Dbg("controllo " + Path.GetFileName(path) + ": " + ex.Message); return false; }
        }

        /// <summary>Sets aside an unreadable notes file without deleting it:
        /// it takes a name with the date, so it stays there to be read by hand.</summary>
        private static bool QuarantineBroken(string path)
        {
            try
            {
                if (!File.Exists(path)) return true;
                string dst = path + ".corrotto-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") +
                             "-" + Guid.NewGuid().ToString("N").Substring(0, 8);
                File.Move(path, dst);
                Dbg("Load: file danneggiato messo da parte in " + Path.GetFileName(dst));
                return true;
            }
            catch (Exception ex)
            {
                Dbg("Load: spostamento file danneggiato: " + ex.Message);
                return false;
            }
        }

        /// <summary>
        /// Writes an XML file ATOMICALLY: first it writes it to a separate file,
        /// pushes its content to the disk and only at the end swaps it with the
        /// definitive one. If the PC switches off halfway the old file stays, intact:
        /// so the "half-written" notes.xml full of zeros that make you
        /// lose the notes are no longer born.
        /// </summary>
        private static void WriteAtomic(XDocument doc, string path)
        {
            string tmp = path + ".tmp";
            try
            {
                using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
                using (var w = System.Xml.XmlWriter.Create(fs, new System.Xml.XmlWriterSettings { CloseOutput = false }))
                {
                    doc.Save(w);
                    w.Flush();
                    fs.Flush(true);       // bytes really on the disk, not only in the Windows cache
                }
                if (File.Exists(path)) File.Replace(tmp, path, null);
                else File.Move(tmp, path);
            }
            catch
            {
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
                throw;
            }
        }

        /// <summary>Copies a file through a temporary file and replaces the
        /// destination only after the copy has been flushed to disk.</summary>
        private static void CopyAtomic(string source, string destination)
        {
            string tmp = destination + ".tmp-" + Guid.NewGuid().ToString("N");
            try
            {
                File.Copy(source, tmp);
                using (var fs = new FileStream(tmp, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                    fs.Flush(true);
                if (File.Exists(destination)) File.Replace(tmp, destination, null);
                else File.Move(tmp, destination);
            }
            catch
            {
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
                throw;
            }
        }

        /// <summary>Shows a notice once the app's message loop has
        /// started (at startup the windows do not exist yet).</summary>
        public static void ShowLoadProblem(string msg)
        {
            var t = new System.Windows.Forms.Timer();
            t.Interval = 1500;
            t.Tick += (s, e) =>
            {
                t.Stop();
                MessageBox.Show(msg, "Post-it - file delle note", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            };
            t.Start();
        }

        /// <summary>
        /// "Slides" the backup copies and creates a new one, like a
        /// LIFO stack: the oldest (3) is deleted, the 2 becomes 3, the 1
        /// becomes 2 and notes.xml is copied into notes_1_bck.xml. The copies that
        /// slide keep their date, so from the folder listing
        /// you can see right away how old they are.
        /// </summary>
        private static void Backup()
        {
            if (RestoreInProgress || RestoreFault) return;
            try
            {
                if (!IsSaneXml(FilePath, "postitnotes")) { Dbg("backup: saltato, notes.xml non integra"); return; }

                // Copy from the oldest to the newest. Each destination is
                // replaced atomically; if a later copy fails, the previous
                // files are still present and no partial copy is exposed.
                if (File.Exists(BackupPath(2)))
                    CopyAtomic(BackupPath(2), BackupPath(3));
                else if (File.Exists(BackupPath(3)))
                    File.Delete(BackupPath(3));   // nothing slides: the oldest must not linger
                if (File.Exists(BackupPath(1)))
                    CopyAtomic(BackupPath(1), BackupPath(2));
                CopyAtomic(FilePath, BackupPath(1));
                // CopyAtomic keeps the date of the copied file: update it so
                // the folder shows when the backup was really made.
                File.SetLastWriteTime(BackupPath(1), DateTime.Now);
                _lastBackup = DateTime.Now;
                RestartBackupTimer();
                Dbg("backup: " + Path.GetFileName(BackupPath(1)) + " = copia nuova, " +
                    Path.GetFileName(BackupPath(2)) + " e " + Path.GetFileName(BackupPath(3)) +
                    " = le precedenti");
            }
            catch (Exception ex) { Dbg("backup: " + ex.Message); }
        }

        /// <summary>
        /// "Safety" backup before overwriting the file: it fires only if
        /// the last backup turn started more than two minutes ago, so the
        /// version about to be replaced is not lost and the distance between
        /// the copies stays two minutes.
        /// </summary>
        private static void MaybeBackup()
        {
            if ((DateTime.Now - _lastBackup).TotalMilliseconds < BackupEveryMs) return;
            Backup();
        }

        /// <summary>
        /// Saves the notes file INSTANTLY, without waiting for the half second
        /// of calm: it is used when a note is born, because notes.xml must
        /// contain it right away (and not only after the periodic save).
        /// </summary>
        public static bool SaveNow()
        {
            if (_autoSaveTimer != null) _autoSaveTimer.Stop();
            return SaveAll();
        }

        /// <summary>
        /// Renews INSTANTLY the newest backup copy (notes_1_bck.xml):
        /// as soon as a note is born copy number 1 must already contain it.
        /// If the newest copy is already two minutes old the full turn
        /// of the stack is made (it slides one place); if instead it is newer it
        /// is only updated, without sliding the others: creating three
        /// notes in a row does not throw away the old copies and the
        /// distance between the copies stays two minutes.
        /// </summary>
        public static void BackupNow()
        {
            if (RestoreInProgress || RestoreFault) return;
            if ((DateTime.Now - _lastBackup).TotalMilliseconds >= BackupEveryMs) { Backup(); return; }
            try
            {
                if (!IsSaneXml(FilePath, "postitnotes")) { Dbg("backup subito: saltato, notes.xml non integra"); return; }
                CopyAtomic(FilePath, BackupPath(1));
                File.SetLastWriteTime(BackupPath(1), DateTime.Now);
                _lastBackup = DateTime.Now;
                RestartBackupTimer();   // the next turn: two minutes from this copy
                Dbg("backup: " + Path.GetFileName(BackupPath(1)) + " rinnovata subito (nuovo biglietto)");
            }
            catch (Exception ex) { Dbg("backup subito: " + ex.Message); }
        }

        /// <summary>
        /// At startup: if the newest copy does not exist yet, it is created with
        /// the file just read (the other two will fill themselves at the
        /// following turns, every two minutes). The old notes.xml.bak of the
        /// previous versions is recovered as copy 1 and then deleted, because
        /// its content is already safe under the new name.
        /// </summary>
        private static void SeedBackup()
        {
            try
            {
                if (!File.Exists(FilePath)) return;
                if (!File.Exists(BackupPath(1)) && File.Exists(LegacyBackupPath))
                {
                    CopyAtomic(LegacyBackupPath, BackupPath(1));
                    File.SetLastWriteTime(BackupPath(1), File.GetLastWriteTime(LegacyBackupPath));
                    File.Delete(LegacyBackupPath);
                    Dbg("backup: " + Path.GetFileName(LegacyBackupPath) + " recuperata in " +
                        Path.GetFileName(BackupPath(1)));
                }
                if (File.Exists(BackupPath(1)))
                {
                    _lastBackup = DateTime.Now;   // it already exists: the next turn in two minutes
                    return;
                }
                Backup();   // first run with the three copies
            }
            catch (Exception ex) { Dbg("backup avvio: " + ex.Message); }
        }

        // ---------- daily archive ----------
        // Besides the three copies of the last four minutes, once a day
        // a copy of notes.xml is set aside with the date in the name:
        //   notes_giorno-20261130.xml
        // It is created at the first write of the day and the last
        // DayArchiveKeep are kept (the oldest delete themselves). It is used to
        // look back by days, not only by minutes.
        public const int DayArchiveKeep = 14;
        public const string DayArchivePattern = "notes_giorno-*.xml";

        public static string DayArchivePath(DateTime d)
        {
            return Path.Combine(Folder, "notes_giorno-" + d.ToString("yyyyMMdd") + ".xml");
        }

        /// <summary>Creates the copy of the day (only one copy per day) and
        /// deletes the older ones beyond the number you want to keep.</summary>
        private static void ArchiveDay()
        {
            try
            {
                string dst = DayArchivePath(DateTime.Today);
                if (File.Exists(dst))
                {
                    if (IsSaneXml(dst, "postitnotes")) return;
                    // Preserve an invalid archive instead of overwriting it.
                    if (!QuarantineBroken(dst)) return;
                }
                if (!IsSaneXml(FilePath, "postitnotes")) return;
                CopyAtomic(FilePath, dst);
                File.SetLastWriteTime(dst, DateTime.Now);
                Dbg("archivio: " + Path.GetFileName(dst) + " = la copia di oggi");
                PruneDayArchives();
            }
            catch (Exception ex) { Dbg("archivio: " + ex.Message); }
        }

        private static void PruneDayArchives()
        {
            try
            {
                string[] all = Directory.GetFiles(Folder, DayArchivePattern);
                if (all.Length <= DayArchiveKeep) return;
                // the names carry the date (AAAAMMGG): sorting them by name means
                // sorting them by date, from the oldest to the newest
                System.Array.Sort(all, delegate(string a, string b)
                {
                    return string.Compare(Path.GetFileName(a), Path.GetFileName(b), StringComparison.Ordinal);
                });
                for (int i = 0; i < all.Length - DayArchiveKeep; i++)
                {
                    File.Delete(all[i]);
                    Dbg("archivio: eliminata la piu' vecchia " + Path.GetFileName(all[i]));
                }
            }
            catch (Exception ex) { Dbg("archivio pulizia: " + ex.Message); }
        }

        // ---------- note in XML (used by notes.xml and by the history) ----------
        /// <summary>Builds the "note" element of a note: the same both
        /// for notes.xml and for the history of the deleted notes.</summary>
        private static XElement NoteElem(NoteData d)
        {
            var el = Elem("note", d.Settings);
            el.Add(new XAttribute("left", d.Left));
            el.Add(new XAttribute("top", d.Top));
            el.Add(new XAttribute("width", d.Width));
            el.Add(new XAttribute("height", d.Height));
            el.Add(new XAttribute("rolled", d.Rolled ? 1 : 0));
            // the height the user chose by hand: written only when it is the
            // case (missing attribute = the automatic fitting owns the height)
            if (d.ManualHeight) el.Add(new XAttribute("hman", 1));
            el.Add(new XAttribute("text", Convert.ToBase64String(Encoding.UTF8.GetBytes(d.Text ?? ""))));
            if (!string.IsNullOrEmpty(d.Rtf))
                el.Add(new XAttribute("rtf", Convert.ToBase64String(Encoding.UTF8.GetBytes(d.Rtf))));
            foreach (var l in d.Links)
                el.Add(new XElement("link",
                    new XAttribute("start", l.Start),
                    new XAttribute("len", l.Len),
                    new XAttribute("url", l.Url)));
            return el;
        }

        /// <summary>Reads a "note" element (of notes.xml, of a copy or of the
        /// history) and makes a NoteData of it; null only if the element is
        /// not recoverable in any way. Damaged settings are replaced with the
        /// defaults and logged: the note is still usable. Damaged text/RTF
        /// makes the note unrecoverable, and the caller keeps the element
        /// verbatim so that saving the file does not drop it.</summary>
        private static NoteData ReadNote(XElement el, bool notesFile)
        {
            try
            {
                var s = new NoteSettings();
                try { ReadInto(s, el); }
                catch (Exception ex)
                {
                    // A partially read settings object is never kept: the note
                    // is still perfectly usable with the default settings.
                    s = new NoteSettings();
                    Dbg("  impostazioni nota non leggibili, uso quelle predefinite: " + ex.Message);
                }
                XAttribute textAttr = el.Attribute("text");
                if (textAttr == null) throw new InvalidDataException("attributo text mancante");
                var d = new NoteData
                {
                    Settings = s,
                    Text = DecodeB64(textAttr, "text"),
                    Rtf = DecodeB64(el.Attribute("rtf"), "rtf"),
                    Left = IntAttr(el, "left", 0),
                    Top = IntAttr(el, "top", 0),
                    Width = IntAttr(el, "width", 260),
                    Height = IntAttr(el, "height", 260),
                    Rolled = IntAttr(el, "rolled", 0) == 1,   // missing = open
                    ManualHeight = IntAttr(el, "hman", 0) == 1,   // missing = fitting owns it
                };
                foreach (var le in el.Elements("link"))
                {
                    try
                    {
                        d.Links.Add(new NoteLink
                        {
                            Start = IntAttr(le, "start", 0),
                            Len = IntAttr(le, "len", 0),
                            Url = (string)le.Attribute("url") ?? "",
                        });
                    }
                    catch (Exception ex) { Dbg("  link non leggibile, saltato: " + ex.Message); }
                }
                Dbg("  letta nota title=[" + s.Title + "] textlen=" + d.Text.Length +
                    " rtflen=" + d.Rtf.Length + " links=" + d.Links.Count + " [" + Snip(d.Text) + "]");
                return d;
            }
            catch (Exception ex)
            {
                if (notesFile) SkippedNotes++;
                Dbg("lettura biglietto: elemento non recuperabile, saltato: " + ex.Message);
                return null;
            }
        }

        /// <summary>Decodes a Base64 attribute. A missing optional attribute
        /// means empty; a corrupted non-empty value is an error and makes the
        /// containing note unrecoverable instead of silently replacing it.</summary>
        private static string DecodeB64(XAttribute a, string what)
        {
            if (a == null) return "";
            string v = (string)a;
            if (string.IsNullOrEmpty(v)) return "";
            try { return new UTF8Encoding(false, true).GetString(Convert.FromBase64String(v)); }
            catch (Exception ex)
            {
                throw new InvalidDataException("attributo " + what + " corrotto: " + ex.Message);
            }
        }

        /// <summary>Reads a numeric attribute: if it is corrupted or missing
        /// it returns the default value instead of making the note fail.</summary>
        private static int IntAttr(XElement el, string name, int def)
        {
            try { return (int?)el.Attribute(name) ?? def; }
            catch { return def; }
        }

        // ---------- history of the deleted notes ----------
        // When the user closes a note (the X of the window or "Chiudi
        // post-it") its content does not just disappear: it passes into
        // notes_cestino.xml, where it stays for up to TrashKeepDays days (or up to
        // TrashKeep notes). From the tray bar menu ("Note cancellate") you
        // see the list, you can reopen a note, remove it from the history
        // or delete everything (purge).
        /// <summary>Tells the interface that the history of the deleted notes
        /// changed (new deletion, recovery, single removal or
        /// purge): so the counter in the tray bar menu does not fall behind
        /// compared to the one the window is about to show.</summary>
        public static event Action TrashChanged;
        private static void RaiseTrashChanged() { if (TrashChanged != null) TrashChanged(); }

        public static string TrashPath { get { return Path.Combine(Folder, "notes_cestino.xml"); } }
        public const int TrashKeep = 300;        // at most 300 deleted notes
        public const int TrashKeepDays = 60;     // ...and not older than two months

        /// <summary>One entry of the history: the note and when it was closed.
        /// Id is a stable identifier: the history window acts on the entry by
        /// Id, never by position, so a prune or a refresh happening in between
        /// cannot make "Riapri"/"Togli" hit the wrong note.</summary>
        public sealed class TrashItem
        {
            public NoteData Data;
            public DateTime ClosedAt;
            public string Id = Guid.NewGuid().ToString("N");
        }

        private static List<TrashItem> _trash;   // the history, once read
        private static bool _trashLoadFailed = false;

        /// <summary>Reads notes_cestino.xml the first time; then it stays in memory.
        /// An entry that cannot be parsed is kept verbatim and written back exactly
        /// as it was: a damaged entry never shortens the history and never blocks
        /// the closing of the other notes.</summary>
        public static List<TrashItem> LoadTrash()
        {
            if (_trash != null) return _trash;
            _trash = new List<TrashItem>();
            try
            {
                if (!File.Exists(TrashPath)) return _trash;
                if (!IsSaneXml(TrashPath, "postittrash"))
                {
                    Dbg("cestino: lo storico non era leggibile, messo da parte");
                    if (!QuarantineBroken(TrashPath))
                    {
                        _trashLoadFailed = true;
                        Dbg("cestino: impossibile preservare il file originale, storico congelato");
                    }
                    return _trash;
                }
                var root = XDocument.Load(TrashPath).Root;
                if (root == null || root.Name.LocalName != "postittrash")
                {
                    Dbg("cestino: radice non valida, messo da parte");
                    if (!QuarantineBroken(TrashPath)) _trashLoadFailed = true;
                    return _trash;
                }
                foreach (var el in root.Elements("note"))
                {
                    var d = ReadNote(el, false);
                    if (d == null) { _preservedTrash.Add(new XElement(el)); continue; }
                    DateTime when;
                    string stamp = (string)el.Attribute("closed");
                    if (!DateTime.TryParseExact(stamp, "yyyyMMdd-HHmmss", CultureInfo.InvariantCulture,
                                                DateTimeStyles.None, out when))
                        when = File.GetLastWriteTime(TrashPath);
                    _trash.Add(new TrashItem
                    {
                        Data = d,
                        ClosedAt = when,
                        // histories written by older versions have no id:
                        // one is given now and saved at the next write
                        Id = (string)el.Attribute("id") ?? Guid.NewGuid().ToString("N")
                    });
                }
                int prima = _trash.Count;
                PruneTrash(_trash);   // beyond TrashKeepDays days they also drop out here
                if (_trash.Count != prima)
                    Dbg("cestino: note chiuse da oltre " + TrashKeepDays +
                        " giorni, eliminate = " + (prima - _trash.Count));
                Dbg("cestino: note cancellate nello storico = " + _trash.Count);
            }
            catch (Exception ex)
            {
                // the history was not read and not preserved: it must not be
                // replaced by what we happen to have in memory
                _trashLoadFailed = true;
                Dbg("cestino lettura: " + ex.Message);
            }
            return _trash;
        }

        private static bool SaveTrash()
        {
            if (_trashLoadFailed)
            {
                Dbg("cestino scrittura: bloccato, lo storico non e' stato letto ne' preservato");
                return false;
            }
            try
            {
                var root = new XElement("postittrash");
                foreach (TrashItem t in LoadTrash())
                {
                    var el = NoteElem(t.Data);
                    el.Add(new XAttribute("id", t.Id));
                    el.Add(new XAttribute("closed", t.ClosedAt.ToString("yyyyMMdd-HHmmss")));
                    root.Add(el);
                }
                // the entries that could not be parsed go back exactly as they were
                foreach (XElement el in _preservedTrash) root.Add(new XElement(el));
                Directory.CreateDirectory(Folder);
                WriteAtomic(new XDocument(root), TrashPath);
                return true;
            }
            catch (Exception ex) { Dbg("cestino scrittura: " + ex.Message); return false; }
        }

        /// <summary>Persists a user close as one operation: the note is put in
        /// the history first, then removed from notes.xml. If either write
        /// fails, the close is cancelled and the note remains open.</summary>
        public static bool CloseNote(StickyNote n)
        {
            if (n == null) return false;
            NoteData d;
            try { d = n.Snapshot(); }
            catch { return false; }
            bool blank = string.IsNullOrEmpty((d.Text ?? "").Trim()) &&
                         string.IsNullOrEmpty((d.Settings.Title ?? "").Trim());
            // A note reopened from the history is already recorded there: when
            // the entry could not be removed, registering it again would
            // duplicate it at the next closing.
            bool alreadyInHistory = n != null && n.SkipHistoryOnClose;
            List<TrashItem> items = null;
            List<TrashItem> original = null;
            TrashItem item = null;
            if (!blank && !alreadyInHistory)
            {
                items = LoadTrash();
                if (_trashLoadFailed) return false;
                original = new List<TrashItem>(items);
                item = new TrashItem { Data = d, ClosedAt = DateTime.Now };
                items.Add(item);
                PruneTrash(items);
                if (!SaveTrash())
                {
                    items.Clear(); items.AddRange(original);
                    return false;
                }
            }
            OpenNotes.Remove(n);
            if (!SaveAll())
            {
                OpenNotes.Add(n);
                if (item != null)
                {
                    items.Clear(); items.AddRange(original);
                    SaveTrash(); // best-effort rollback; the original notes.xml is still intact
                }
                return false;
            }
            if (item != null) RaiseTrashChanged();
            return true;
        }

        private static void PruneTrash(List<TrashItem> items)
        {
            DateTime limit = DateTime.Now.AddDays(-TrashKeepDays);
            items.RemoveAll(delegate(TrashItem t) { return t.ClosedAt < limit; });
            while (items.Count > TrashKeep) items.RemoveAt(0);   // the oldest are at the front
        }

        /// <summary>Finds an entry of the history by its stable id
        /// (null if the entry is no longer there).</summary>
        public static TrashItem FindTrash(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (TrashItem t in LoadTrash())
                if (t.Id == id) return t;
            return null;
        }

        /// <summary>Removes an entry only after the reopened note has been
        /// saved in notes.xml. If the history write fails, the entry is put
        /// back in memory and the original file is left untouched.</summary>
        public static bool RemoveFromTrash(string id)
        {
            List<TrashItem> items = LoadTrash();
            int i = items.FindIndex(delegate(TrashItem t) { return t.Id == id; });
            if (i < 0) return false;
            TrashItem removed = items[i];
            items.RemoveAt(i);
            if (!SaveTrash()) { items.Insert(i, removed); return false; }
            RaiseTrashChanged();
            return true;
        }

        /// <summary>Removes an entry from the history without reopening anything.</summary>
        public static bool DropFromTrash(string id)
        {
            List<TrashItem> items = LoadTrash();
            int i = items.FindIndex(delegate(TrashItem t) { return t.Id == id; });
            if (i < 0) return false;
            TrashItem removed = items[i];
            items.RemoveAt(i);
            if (!SaveTrash()) { items.Insert(i, removed); return false; }
            RaiseTrashChanged();
            Dbg("cestino: eliminata dallo storico - restano " + items.Count);
            return true;
        }

        /// <summary>Deletes the whole history of the deleted notes (purge).</summary>
        public static bool PurgeTrash()
        {
            List<TrashItem> items = LoadTrash();
            if (_trashLoadFailed) return false;
            int n = items.Count;
            var original = new List<TrashItem>(items);
            items.Clear();
            try
            {
                if (File.Exists(TrashPath)) File.Delete(TrashPath);
                _preservedTrash.Clear();   // "Svuota" drops the unreadable entries too
                RaiseTrashChanged();
                Dbg("cestino: storico svuotato (" + n + " note cancellate eliminate)");
                return true;
            }
            catch (Exception ex)
            {
                items.AddRange(original);
                Dbg("cestino svuotamento: " + ex.Message);
                return false;
            }
        }

        public static int TrashCount { get { return LoadTrash().Count; } }
        /// <summary>True when the history could neither be read nor preserved.
        /// Pure getter: the caller reads the history first (LoadTrash).</summary>
        public static bool TrashLoadFailed { get { return _trashLoadFailed; } }
        /// <summary>How many history entries were unreadable and are being
        /// carried in the file verbatim (pure getter, see LoadTrash).</summary>
        public static int TrashPreservedCount { get { return _preservedTrash.Count; } }

        /// <summary>Loads the notes and, if some note was not
        /// recoverable, tells the user about it instead of letting it go
        /// silently.</summary>
        public static void Load()
        {
            LoadCore();
            if (SkippedNotes > 0)
            {
                string skip = "Durante il caricamento " + SkippedNotes +
                    " biglietto/i non si sono potuti leggere.\n" +
                    "Sono stati conservati cosi' come erano e riscritti nel file, pero' non\n" +
                    "compaiono sullo schermo: i dettagli sono nel file debug.log.";
                LoadProblem = string.IsNullOrEmpty(LoadProblem) ? skip : LoadProblem + "\n\n" + skip;
            }
        }

        private static void LoadCore()
        {
            _recoveredCopy = false;
            _saveBlocked = false;
            _preservedNotes.Clear();
            bool mainExists = File.Exists(FilePath);
            if (mainExists && IsSaneXml(FilePath, "postitnotes"))
            {
                if (TryLoadFrom(FilePath, false))
                {
                    SeedBackup();
                    return;
                }
            }

            Dbg(mainExists
                ? "Load: notes.xml illeggibile o non valido, provo le copie di backup"
                : "Load: notes.xml assente, provo le copie di backup e gli archivi");

            // A missing main file is not a reason to skip recovery: an empty
            // new file must never hide valid backups.
            for (int slot = 1; slot <= BackupSlots; slot++)
            {
                string b = BackupPath(slot);
                if (!IsSaneXml(b, "postitnotes")) continue;
                if (!TryLoadFrom(b, true))
                {
                    Pending.Clear();
                    continue;
                }
                if (mainExists && !QuarantineBroken(FilePath))
                {
                    Pending.Clear();
                    _loadFailed = true;
                    _saveBlocked = true;
                    LoadProblem = "notes.xml non e' leggibile e non e' stato possibile preservarlo.\n" +
                        "I salvataggi sono bloccati per non cancellare i dati ancora recuperabili.";
                    return;
                }
                _loadFailed = mainExists;
                _recoveredCopy = true;
                Dbg("Load: note recuperate da " + Path.GetFileName(b) + " = " + Pending.Count);
                LoadProblem = "notes.xml era assente o danneggiato. Ho caricato " + Pending.Count +
                    " biglietto/i dalla copia " + Path.GetFileName(b) + ".";
                return;
            }

            string[] arch = Directory.Exists(Folder)
                ? Directory.GetFiles(Folder, DayArchivePattern) : new string[0];
            System.Array.Sort(arch, delegate(string a, string b)
            {
                return string.Compare(Path.GetFileName(b), Path.GetFileName(a), StringComparison.Ordinal);
            });
            // An archive can hold notes closed months ago: bringing them back when
            // notes.xml is simply missing must be a choice of the user, not an
            // automatic reaction.
            if (arch.Length > 0 && !mainExists && !AskArchiveRestore(arch[0]))
            {
                arch = new string[0];
                Dbg("Load: ripristino dall'archivio giornaliero rifiutato dall'utente");
            }
            foreach (string a in arch)
            {
                if (!IsSaneXml(a, "postitnotes")) continue;
                if (!TryLoadFrom(a, true))
                {
                    Pending.Clear();
                    continue;
                }
                if (mainExists && !QuarantineBroken(FilePath))
                {
                    Pending.Clear();
                    _loadFailed = true;
                    _saveBlocked = true;
                    LoadProblem = "notes.xml non e' leggibile e non e' stato possibile preservarlo.\n" +
                        "I salvataggi sono bloccati per non cancellare i dati ancora recuperabili.";
                    return;
                }
                _loadFailed = mainExists;
                _recoveredCopy = true;
                Dbg("Load: note recuperate dall'archivio " + Path.GetFileName(a) + " = " + Pending.Count);
                LoadProblem = "notes.xml era assente o danneggiato. Ho caricato " + Pending.Count +
                    " biglietto/i dall'archivio " + Path.GetFileName(a) + ".";
                return;
            }

            _loadFailed = true;
            if (mainExists)
            {
                bool quarantined = QuarantineBroken(FilePath);
                // the original is safe in notes.xml.corrotto-...: writing a new
                // file is fine again. Only when that copy failed nothing is written.
                _saveBlocked = !quarantined;
                LoadProblem = quarantined
                    ? "notes.xml era danneggiato e nessuna copia di backup o archivio era utilizzabile.\n" +
                      "Il file originale e' stato preservato con nome notes.xml.corrotto-... .\n" +
                      "Puoi ripartire da zero: i salvataggi normali funzionano, e il file rovinato resta li'" +
                      " da recuperare."
                    : "notes.xml era danneggiato e non e' stato possibile preservarlo.\n" +
                      "I salvataggi sono bloccati per non cancellare i dati ancora recuperabili.";
            }
            else
            {
                LoadProblem = "notes.xml non esiste e non sono state trovate copie di backup o archivi utilizzabili.";
            }
            Dbg("Load: nessuna copia di backup o archivio giornaliero utilizzabile");
        }

        /// <summary>Asks the user whether the notes of the most recent daily
        /// archive must be brought back. In the automated test runs the question
        /// is not asked (nothing would answer it) and the archive is left alone.</summary>
        private static bool AskArchiveRestore(string archivePath)
        {
#if DEBUG
            foreach (string a in Environment.GetCommandLineArgs())
                if (a.StartsWith("--") && a != "--esci") return false;
#endif
            string name = Path.GetFileName(archivePath);
            string when = name;
            try
            {
                string digits = name.Substring(name.IndexOf('-') + 1);
                if (digits.Length >= 8)
                    when = digits.Substring(6, 2) + "/" + digits.Substring(4, 2) + "/" + digits.Substring(0, 4);
            }
            catch { }
            Dbg("Load: chiedo all'utente se ripristinare l'archivio " + name);
            try
            {
                return MessageBox.Show(
                    "Il file notes.xml non esiste piu'.\n\n" +
                    "Ho pero' trovato l'archivio giornaliero " + name + " (data " + when + "), che\n" +
                    "contiene i biglietti di quel giorno. Puo' trattarsi di note chiuse da tempo.\n\n" +
                    "Vuoi ripristinare i biglietti di quell'archivio?",
                    "Post-it - file delle note",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                    MessageBoxDefaultButton.Button2) == DialogResult.Yes;
            }
            catch (Exception ex) { Dbg("Load: domanda sull'archivio non possibile: " + ex.Message); return false; }
        }

        /// <summary>If the "Mantieni la trasparenza al riavvio" checkbox is
        /// off, at loading the transparency of the new windows goes back to the
        /// default value (100% opaque): the choice is valid only for the current
        /// session. If the checkbox is on the saved value is kept.</summary>
        private static void ApplyTraspPersist()
        {
            if (!Settings.TraspPersist) Settings.Global.Opacity = 1.0;
        }

        /// <summary>Reads from the notes file ONLY the global settings, to
        /// use before creating the tray bar menu so the checks are
        /// the ones chosen last time. It does not touch the notes and writes nothing.</summary>
        /// </summary>
        public static void PeekSettings()
        {
            try
            {
                if (!File.Exists(FilePath)) return;
                var doc = XDocument.Load(FilePath);
                var root = doc.Root;
                if (root == null || root.Name.LocalName != "postitnotes") return;
                // LoadCore is about to read the very same file: the document
                // already parsed here is handed over instead of reading twice.
                _peekedDoc = doc;
                _peekedPath = FilePath;
                _peekedStamp = File.GetLastWriteTime(FilePath);
                var global = Settings.Global.Clone();
                var gs = root.Element("settings");
                if (gs != null) ReadInto(global, gs);
                bool snap = (int?)root.Attribute("snap") != 0;
                bool allDesktops = (int?)root.Attribute("alldesktops") != 0;
                bool debugLog = (int?)root.Attribute("debuglog") != 0;
                bool traspPersist = (int?)root.Attribute("trasppersist") != 0;
                Settings.Global.CopyFrom(global);
                Settings.Snap = snap;
                Settings.AllDesktops = allDesktops;
                Settings.DebugLog = debugLog;
                Settings.TraspPersist = traspPersist;
                ApplyTraspPersist();
            }
            catch (Exception ex) { DbgAlways("PeekSettings: " + ex.Message); }
        }

        /// <summary>Reads a notes file (the definitive one or a backup copy)
        /// and puts the notes in Pending. False only if the file cannot be read
        /// at all. With strict=true even a single unreadable note makes the
        /// whole load fail (used for backups and archives: there we prefer to
        /// try another copy); with strict=false a bad note is kept verbatim in
        /// _preservedNotes and the healthy ones are loaded anyway: one damaged
        /// note must neither keep the user without notes nor be dropped by the
        /// next save.</summary>
        private static bool TryLoadFrom(string path, bool strict)
        {
            _preservedNotes.Clear();
            try
            {
                Pending.Clear();
                XDocument doc;
                if (_peekedDoc != null && _peekedPath == path &&
                    File.GetLastWriteTime(path) == _peekedStamp)
                {
                    doc = _peekedDoc;
                    _peekedDoc = null;
                    Dbg("Load: " + Path.GetFileName(path) + " riusa il documento gia' letto per le impostazioni");
                }
                else doc = XDocument.Load(path);
                var root = doc.Root;
                if (root == null || root.Name.LocalName != "postitnotes")
                {
                    Dbg("Load: radice non valida in " + Path.GetFileName(path));
                    return false;
                }
                Dbg("Load: elementi note = " + System.Linq.Enumerable.Count(root.Elements("note")));

                var global = Settings.Global.Clone();
                var gs = root.Element("settings");
                if (gs != null) ReadInto(global, gs);
                bool snap = (int?)root.Attribute("snap") != 0;   // missing = on
                bool allDesktops = (int?)root.Attribute("alldesktops") != 0;   // missing = on
                bool debugLog = (int?)root.Attribute("debuglog") != 0;         // missing = on
                bool traspPersist = (int?)root.Attribute("trasppersist") != 0;   // missing = on
                Settings.Global.CopyFrom(global);
                Settings.Snap = snap;
                Settings.AllDesktops = allDesktops;
                Settings.DebugLog = debugLog;
                Settings.TraspPersist = traspPersist;
                ApplyTraspPersist();

                foreach (var el in root.Elements("note"))
                {
                    var d = ReadNote(el, true);
                    if (d == null)
                    {
                        if (strict) throw new InvalidDataException("Biglietto illeggibile in " + path);
                        // kept as it was: the next save writes it back unchanged
                        _preservedNotes.Add(new XElement(el));
                        Dbg("Load: biglietto illeggibile conservato da " + Path.GetFileName(path));
                        continue;
                    }
                    Pending.Add(d);
                }
                Dbg("Load: Pending = " + Pending.Count);
                return true;
            }
            catch (Exception ex) { Dbg("Load: " + ex); return false; }
        }

        public static bool SaveAll()
        {
            if (RestoreInProgress || RestoreFault) return false;
            if (_saveBlocked) { NotifySaveBlocked(); return false; }
            try
            {
                // If the notes file was not readable and in memory there is
                // no note, saving would mean deleting text
                // that could not be read: the file is not touched.
                if (_loadFailed && !_recoveredCopy && OpenNotes.Count == 0 && Pending.Count == 0)
                {
                    Dbg("SaveAll: bloccato (file non letto e nessun biglietto aperto): notes.xml non viene toccato");
                    return false;
                }
                var root = new XElement("postitnotes",
                    new XAttribute("snap", Settings.Snap ? 1 : 0),
                    new XAttribute("alldesktops", Settings.AllDesktops ? 1 : 0),
                    new XAttribute("debuglog", Settings.DebugLog ? 1 : 0),
                    new XAttribute("trasppersist", Settings.TraspPersist ? 1 : 0),
                    Elem("settings", Settings.Global));
                foreach (StickyNote n in new List<StickyNote>(OpenNotes))
                    root.Add(NoteElem(n.Snapshot()));
                // the notes that could not be parsed go back into the file
                // exactly as they were: a save never drops unreadable data
                foreach (XElement el in _preservedNotes) root.Add(new XElement(el));
                Directory.CreateDirectory(Folder);
                MaybeBackup();          // before overwriting: the previous copy in .bak
                WriteAtomic(new XDocument(root), FilePath);
                _loadFailed = false;    // from now on the file reflects the notes in memory
                ArchiveDay();           // the copy of the day, taken from the file just written
                return true;
            }
            catch (Exception ex) { Dbg("SaveAll: " + ex.Message); return false; }
        }

        private static XElement Elem(string name, NoteSettings s)
        {
            return new XElement(name,
                new XAttribute("color", s.Color.Name),
                new XAttribute("opacity", s.Opacity.ToString("R", CultureInfo.InvariantCulture)),
                new XAttribute("family", s.FontFamily),
                new XAttribute("size", s.FontSize.ToString("R", CultureInfo.InvariantCulture)),
                new XAttribute("bold", s.Bold ? 1 : 0),
                new XAttribute("italic", s.Italic ? 1 : 0),
                new XAttribute("title", s.Title ?? ""),
                new XAttribute("titlebold", s.TitleBold ? 1 : 0),
                new XAttribute("autofit", s.AutoFit ? 1 : 0),
                new XAttribute("topmost", s.OnTop ? 1 : 0));
        }

        private static void ReadInto(NoteSettings s, XElement el)
        {
            // Parse into a temporary object: a malformed attribute must not
            // leave the caller with a partially updated settings instance.
            var tmp = new NoteSettings();
            tmp.CopyFrom(s);
            var pc = Palette.All.FirstOrDefault(c => c.Name == (string)el.Attribute("color"));
            if (pc != null) tmp.Color = pc;
            double op;
            if (double.TryParse((string)el.Attribute("opacity"), NumberStyles.Float, CultureInfo.InvariantCulture, out op))
                tmp.Opacity = Math.Max(0.1, Math.Min(1.0, op));
            string fam = (string)el.Attribute("family");
            if (!string.IsNullOrEmpty(fam)) tmp.FontFamily = fam;
            float sz;
            if (float.TryParse((string)el.Attribute("size"), NumberStyles.Float, CultureInfo.InvariantCulture, out sz) && sz >= 6 && sz <= 72)
                tmp.FontSize = sz;
            tmp.Bold = (int?)el.Attribute("bold") == 1;
            tmp.Italic = (int?)el.Attribute("italic") == 1;
            tmp.Title = (string)el.Attribute("title") ?? "";
            tmp.TitleBold = (int?)el.Attribute("titlebold") == 1;
            tmp.AutoFit = (int?)el.Attribute("autofit") != 0;   // missing = on
            tmp.OnTop = (int?)el.Attribute("topmost") == 1;     // missing = normal window
            s.CopyFrom(tmp);
        }
    }

    /// <summary>
    /// Automatic start of the app with Windows: "PostItNote" key in
    /// the Run of HKCU (per-user, no administrator rights needed).
    /// </summary>
    static class AutoStart
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        public static bool IsEnabled()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(RunKey, false))
                {
                    if (k == null) return false;
                    string v = k.GetValue("PostItNote") as string;
                    if (string.IsNullOrEmpty(v)) return false;
                    // The checkbox is "on" only if the Run key really points to
                    // this exe: if the program was moved or renamed, the old key
                    // is stale and the checkbox must show "off".
                    string expected = "\"" + Application.ExecutablePath + "\"";
                    return string.Equals(v, expected, StringComparison.OrdinalIgnoreCase);
                }
            }
            catch (Exception ex) { Store.Dbg("autostart: lettura registro non riuscita: " + ex.Message); return false; }
        }

        public static bool Set(bool on)
        {
            try
            {
                using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (k == null) return false;
                    if (on) k.SetValue("PostItNote", "\"" + Application.ExecutablePath + "\"");
                    else if (k.GetValue("PostItNote") != null) k.DeleteValue("PostItNote");
                }
                return true;
            }
            catch (Exception ex)
            {
                Store.Dbg("autostart: scrittura registro non riuscita: " + ex.Message);
                return false;
            }
        }
    }
}