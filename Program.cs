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
[assembly: System.Reflection.AssemblyVersion("1.16.8.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.16.8.0")]

namespace PostItNote
{
    // ---------------------------------------------------------------------
    // Post-it per desktop: icona nella tray bar + doppio click = nuovo
    // post-it giallo sul desktop.
    // v0.2: trascinamento corretto, proprieta' (colore pastello,
    //       trasparenze, carattere) dal menu tray e dal menu del singolo
    //       post-it.
    // v0.6: la finestra cresce quando il testo (o la larghezza) lo chiede,
    //       voce "Adatta altezza al testo", titolo sempre centrato e
    //       titlebold salvato nelle proprieta' del biglietto.
    // v0.9: un biglietto nuovo nasce al centro dello schermo; il backup del
    //       file delle note diventa una pila di tre copie ogni due minuti
    //       (notes_1_bck.xml = l'ultima, notes_3_bck.xml = la piu' vecchia);
    //       appena nasce un biglietto notes.xml e notes_1_bck.xml vengono
    //       riscritti all'istante, senza aspettare i salvataggi periodici.
    // v1.0: notes.xml si scrive in modo ATOMICO (prima in un file a parte, poi
    //       scambiato con quello definitivo): uno spegnimento improvviso a meta'
    //       della scrittura non puo' piu' lasciare un notes.xml "a meta'" o pieno
    //       di zeri, che e' il modo in cui le note si sono perse il 29/11. Se
    //       all'avvio notes.xml e' illeggibile l'app riparte dalla copia di backup
    //       piu' recente ancora integra e mette da parte il file marcio; un file
    //       non integro non entra mai nella pila delle tre copie; e finche' il
    //       file non e' stato letto e non c'e' nessun biglietto aperto, notes.xml
    //       non viene riscritto (niente salvataggi "vuoti").
    // v1.1: in piu' due protezioni dei contenuti. (1) archivio giornaliero: una
    //       copia al giorno di notes.xml col nome notes_giorno-AAAAMMGG.xml (se ne
    //       tengono le ultime 14), usata anche come ultima spiaggia se notes.xml
    //       e le tre copie di backup non si leggono; (2) storico dei biglietti
    //       chiusi in notes_cestino.xml: un biglietto chiuso non e' perso per
    //       sempre, dal menu della tray bar "Note cancellate (storico: n)" si
    //       riapre, si toglie dallo storico o si svuota tutto lo storico.
    // v1.2: la voce del menu della tray bar si chiama "Note cancellate" (prima
    //       "Biglietti chiusi") e il numero fra parentesi si aggiorna nell'
    //       immediato: prima restava fermo al valore letto all'avvio dell'app,
    //       quindi poteva non coincidere con l'elenco della finestra.
    // v1.5: col tasto destro SUL TESTO SELEZIONATO il menu ha anche "Taglia",
    //       "Copia", "Incolla", "Elimina" e "Seleziona tutto" (prima si potevano
    //       usare solo i tasti CTRL+X / CTRL+C / CTRL+V / CTRL+A). In piu':
    //       quando il testo scritto non entra nel biglietto - adattamento
    //       automatico spento, oppure finestra gia' alta quanto lo schermo -
    //       compare la barra di scorrimento verticale: nessuna scrittura resta
    //       cosi' nascosta in fondo.
    // v1.6: nel menu della tray bar la voce "Informazioni (versione 1.6)" apre
    //       una finestra con il numero di release, la cartella in cui stanno le
    //       note e i numeri di adesso: biglietti aperti, note finite nello
    //       storico delle cancellate, copie di backup e archivi giornalieri.
    //       Il numero di release sta nella costante Program.Versione.
    // v1.16.1: l'annullamento (CTRL+Z) e il ripristino (CTRL+Y) non dipendono
    //       piu' dalla memoria interna del box di scrittura, che si svuota da
    //       sola quando il testo viene reassegnato (per esempio al ripristino
    //       di una nota salvata) e con essa sparisce la possibilita' di tornare
    //       indietro. Lo stack dell'annullamento e' dell'applicazione: ogni
    //       modifica mette da parte lo stato di prima (RTF completo, cosi' font,
    //       colori e link non si perdono) e CTRL+Z/CTRL+Y lo usano.

    // v1.16.7: RichEdit inizializzato prima di arrotolare la nota;
    // aggiornamento scrollbar differito e protetto da rientri; salvataggi
    // e rotazione backup sospesi fino al ripristino completo delle note;
    // diagnostica Win32 con NativeErrorCode e versione assembly esplicita.
    // ---------------------------------------------------------------------

    static class Program
    {
        /// <summary>Numero di release: compare nel menu della tray bar
        /// ("Informazioni"), nella punta dell'icona e nella finestra
        /// delle informazioni.</summary>
        public const string Versione = "1.16.8";

        /// <summary>Data della release, formato giorno/mese/anno.</summary>
        public const string VersioneData = "16/12/2026";

        [STAThread]
        static void Main()
        {
            // Impedisce di avviare piu' copie dell'applicazione
            bool createdNew;
            using (var mutex = new Mutex(true, "PostItNote_SingleInstance", out createdNew))
            {
                if (!createdNew)
                {
                    // "--esci": un secondo avvio chiede all'istanza gia' in
                    // esecuzione di chiudersi bene (salvando le note), come il
                    // comando "Esci" del menu della tray bar.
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
                    // Durante il ripristino WinForms puo' intercettare internamente
                    // una Win32Exception: intercettiamola senza proseguire alla cieca.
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

    /// <summary>Una delle tonalita' pastello disponibili per i post-it.</summary>
    sealed class NoteColor
    {
        public readonly string Name;
        public readonly Color Back;   // sfondo del biglietto
        public readonly Color Strip;  // striscia superiore ("adesivo")
        public readonly Color Border; // bordo sottile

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

    /// <summary>Insieme di opzioni condivise: colore, trasparenza, carattere.</summary>
    sealed class NoteSettings
    {
        public NoteColor Color = Palette.Giallo;
        public double Opacity = 1.0;               // 1 = opaco
        public string FontFamily = "Segoe UI";
        public float FontSize = 10f;       // misura di default: 10 punti
        public bool Bold = false;
        public bool Italic = false;
        public string Title = "";          // titolo del singolo post-it
        public bool TitleBold = false;     // titolo scritto in grassetto
        public bool AutoFit = true;        // l'altezza segue il testo, da solo
        public bool OnTop = false;         // il post-it resta sempre in primo piano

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
        /// Copia usata dalla finestra "Proprieta'": tutto quello che la
        /// finestra permette di cambiare, MAI "sempre in primo piano", che e'
        /// una scelta presa col tasto destro sul post-it e non deve essere
        /// annullata aprendo le impostazioni.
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

    /// <summary>Le impostazioni predefinite usate per le NUOVE finestre.</summary>
    static class Settings
    {
        public static readonly NoteSettings Global = new NoteSettings();

        // finestre "magnetiche": trascinando un post-it, il lato vicino si
        // aggancia al bordo dello schermo o al bordo di un altro post-it
        public static bool Snap = true;

        // se attivo, i post-it vengono "attaccati" alla finestra del desktop
        // (Progman) e cosi' compaiono su TUTTI i desktop virtuali. Serve pero'
        // che i desktop virtuali ci siano davvero: con uno solo la voce del
        // menu della tray bar resta grigia e non succede niente.
        public static bool AllDesktops = true;

        // la diagnostica che l'app scrive in debug.log: si accende e si spegne
        // dalla voce "Registro di debug" del menu della tray bar
        public static bool DebugLog = true;

        // se la casella "Mantieni la trasparenza al riavvio" nelle proprieta'
        // dell'app e' spenta, la trasparenza scelta vale solo per la sessione
        // in corso: al riavvio le nuove finestre tornano al valore predefinito.
        public static bool TraspPersist = true;

        public static readonly float[] FontSizes = { 8f, 9f, 10f, 11f, 12f, 14f, 16f, 20f };
        public static readonly double[] Opacities = { 0.25, 0.5, 0.75, 1.0 };

        public static List<string> FontFamilies()
        {
            var wanted = new[] { "Segoe UI", "Arial", "Verdana", "Tahoma", "Times New Roman",
                                 "Georgia", "Comic Sans MS", "Consolas", "Courier New",
                                 "Microsoft Sans Serif" };
            var installed = new HashSet<string>(FontFamily.Families.Select(f => f.Name));
            var list = wanted.Where(w => installed.Contains(w)).ToList();
            if (list.Count == 0) list.Add("Microsoft Sans Serif");
            return list;
        }
    }

    /// <summary>
    /// Desktop virtuali. Windows non offre una funzione pubblica per elencarli,
    /// ma il loro numero si legge senza rischi nel registro (la lista dei GUID
    /// dei desktop attivi) e una finestra si puo' far comparire su tutti
    /// "attaccandola" alla finestra del desktop, Progman: e' il trucco usato da
    /// anni, non servono librerie esterne ne' interfacce interne di Windows.
    /// </summary>
    static class Desktops
    {
        private delegate bool EnumProc(IntPtr hwnd, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern IntPtr FindWindow(string cls, string title);
        [DllImport("user32.dll", SetLastError = true, EntryPoint = "GetWindowLongPtrW")]
        private static extern IntPtr GetWindowLongPtr(IntPtr hwnd, int idx);
        [DllImport("user32.dll", SetLastError = true, EntryPoint = "SetWindowLongPtrW")]
        private static extern IntPtr SetWindowLongPtr(IntPtr hwnd, int idx, IntPtr val);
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

        private static IntPtr _progman = IntPtr.Zero;   // la finestra "Program Manager"
        private static int _cachedCount = -1;           // numero di desktop letto adesso
        private static long _cacheUntil = 0;

        /// <summary>La finestra del desktop (Progman), cercata una volta sola.</summary>
        private static IntPtr Progman()
        {
            if (_progman == IntPtr.Zero) _progman = FindWindow("Progman", "Program Manager");
            return _progman;
        }

        /// <summary>
        /// Quanti desktop virtuali ci sono adesso (1 = uno solo, quindi la
        /// scelta non serve). Il numero viene dal registro di Windows e viene
        /// riletto al massimo ogni due secondi, cosi' l'app non rallenta.
        /// </summary>
        public static int Count()
        {
            long now = Environment.TickCount;
            if (_cachedCount >= 0 && now - _cacheUntil < 0) return _cachedCount;
            _cacheUntil = now + 2000;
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

        /// <summary>Il "proprietario" attuale della finestra (0 = nessuno).</summary>
        public static IntPtr OwnerOf(IntPtr hwnd)
        {
            return hwnd == IntPtr.Zero ? IntPtr.Zero : GetWindowLongPtr(hwnd, GWL_HWNDPARENT);
        }

        /// <summary>
        /// Dice se una finestra e' marcata come "strumento" (WS_EX_TOOLWINDOW):
        /// Windows in questo modo non la mostra ne' nella barra delle
        /// applicazioni, ne' nell'elenco di ALT+TAB e ne' nella schermata dei
        /// desktop virtuali (WIN+TAB).
        /// </summary>
        public static bool IsToolWindow(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return false;
            return (GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64() & WS_EX_TOOLWINDOW) != 0;
        }

        /// <summary>
        /// Marca (o smarca) la finestra come "strumento" e avvisa Windows che
        /// la finestra e' cambiata, cosi' sparisce da barra e ALT+TAB.
        /// </summary>
        public static bool MakeToolWindow(IntPtr hwnd, bool on)
        {
            if (hwnd == IntPtr.Zero) return false;
            long ex = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
            long now = on ? ((ex | WS_EX_TOOLWINDOW) & ~WS_EX_APPWINDOW) : (ex & ~WS_EX_TOOLWINDOW);
            if (now == ex) return IsToolWindow(hwnd) == on;   // gia' a posto
            SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(now));
            SetWindowPos(hwnd, HWND_TOP, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_FRAMECHANGED);
            bool ok = IsToolWindow(hwnd) == on;
            Store.Dbg("desktop: finestra " + hwnd + (on ? " marcata" : " smarcata") +
                      " come strumento (fuori da barra e ALT+TAB) verificato=" + ok);
            return ok;
        }

        /// <summary>
        /// Attacca la finestra al desktop (on = true) cosi' compare su tutti i
        /// desktop virtuali, oppure la stacca (on = false) e la finestra torna
        /// a appartenere al solo desktop in cui si trova.
        /// </summary>
        public static bool AttachToShell(IntPtr hwnd, bool on)
        {
            if (hwnd == IntPtr.Zero) return false;
            IntPtr shell = on ? Progman() : IntPtr.Zero;
            if (on && shell == IntPtr.Zero) { Store.Dbg("desktop: la finestra Progman non e' stata trovata"); return false; }
            if (GetWindowLongPtr(hwnd, GWL_HWNDPARENT) == shell) return true;   // gia' a posto
            SetWindowLongPtr(hwnd, GWL_HWNDPARENT, shell);
            SetWindowPos(hwnd, HWND_TOP, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_FRAMECHANGED);
            bool ok = GetWindowLongPtr(hwnd, GWL_HWNDPARENT) == shell;
            Store.Dbg("desktop: finestra " + hwnd + (on ? " attaccata" : " staccata") +
                      " a Progman (" + shell + ") verificato=" + ok);
            return ok;
        }

        /// <summary>
        /// Alza la finestra sopra tutte le altre e subito dopo la rimette nella
        /// fascia "normale": resta sopra a tutto quello che era aperto, ma si
        /// puo' ancora coprire come una finestra comune.
        /// </summary>
        public static void RaiseToTopOfScreen(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return;
            SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
            SetWindowPos(hwnd, HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        }

        /// <summary>
        /// Quante finestre visibili stanno sopra una finestra (0 = e' la piu' in
        /// alto di tutte). Serve per scrivere nei log la prova del risultato.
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
    /// Disegna a runtime l'icona "post-it": quadrato giallo con angoli
    /// arrotondati, angolo piegato e qualche riga di "scrittura".
    /// </summary>
    static class PostItIcon
    {
        // Le icone sono identiche per dimensione: le tengo in cache cosi' ogni
        // richiesta non crea un nuovo handle GDI. Senza cache ogni Create()
        // allocava un HICON che non veniva mai distrutto (perdita di risorse).
        private static readonly object _gate = new object();
        private static readonly System.Collections.Generic.Dictionary<int, Icon> _cache =
            new System.Collections.Generic.Dictionary<int, Icon>();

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

        private static Icon CreateNew(int size)
        {
            using (var bmp = new Bitmap(size, size))
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                float s = size;
                float m = s * 0.08f;      // margine
                float fold = s * 0.30f;   // dimensione dell'angolo piegato
                float r = s * 0.10f;      // raggio angoli arrotondati

                var body = new GraphicsPath();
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

                return Icon.FromHandle(bmp.GetHicon());
            }
        }
    }

    /// <summary>
    /// Contesto dell'applicazione: nessuna finestra principale,
    /// l'app vive nella tray bar.
    /// </summary>
    sealed class TrayContext : ApplicationContext
    {
        private readonly NotifyIcon _tray;
        private EventWaitHandle _exitEvent;
        private System.Windows.Forms.Timer _exitTimer;

        public TrayContext()
        {
            Store.Init(); // autosave periodico di sicurezza
            Store.DbgAlways("avvio Post-it versione " + Program.Versione +
                            "  exe: " + Application.ExecutablePath);
            // Le voci spuntate del menu si creano qui, prima che vengano lette
            // le note: senza questa anteprima la spunta sarebbe quella di
            // default anche se l'utente l'aveva cambiata (e il primo clic
            // riattiverebbe l'opzione invece di disattivarla).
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
            // finestre "magnetiche": accende/spegne l'aggancio ai bordi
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

            // post-it su tutti i desktop virtuali: la voce si puo' usare solo
            // se i desktop virtuali esistono davvero, altrimenti resta grigia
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

            // registro di debug: accende/spegne la diagnostica scritta in debug.log
            var logItem = new ToolStripMenuItem("Registro di debug")
            {
                CheckOnClick = true,
                Checked = Settings.DebugLog,
                ToolTipText = "la diagnostica viene scritta in " + Store.LogPath,
            };
            logItem.CheckedChanged += (s, e) =>
            {
                Settings.DebugLog = logItem.Checked;
                // questa riga si scrive sempre: cosi' nel file si capisce perche'
                // dal certo punto in poi non compare piu' niente
                Store.DbgAlways("registro di debug = " + Settings.DebugLog + " (" + Store.LogPath + ")");
                Store.SaveAll();
            };
            menu.Items.Add(logItem);

            menu.Items.Add(new ToolStripSeparator());
            var trashItem = new ToolStripMenuItem();
            trashItem.Click += (s, e) => { using (var dlg = new TrashForm()) dlg.ShowDialog(); };
            // il numero fra parentesi deve essere quello che si vede aprendo la
            // finestra: si aggiorna a ogni cancellazione/recupero/purge (evento
            // TrashChanged) e di nuovo appena il menu viene aperto
            Store.TrashChanged += delegate { trashItem.Text = TrashLabel(); };
            menu.Opening += delegate { trashItem.Text = TrashLabel(); };
            trashItem.Text = TrashLabel();
            menu.Items.Add(trashItem);

            // le informazioni sull'app: il numero di release compare gia'
            // nell'etichetta della voce, cosi' si legge a colpo d'occhio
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

            // uscita "garbata" anche da riga di comando (PostItNote.exe --esci):
            // un secondo avvio segnala tramite un evento nominale di sistema;
            // lo controlliamo da un timer sull'interfaccia stessa (niente
            // marshalling tra thread: l'uscita avviene gia' sul thread giusto)
            _exitEvent = new EventWaitHandle(false, EventResetMode.ManualReset, "PostItNote_ExitSignal");
            _exitTimer = new System.Windows.Forms.Timer();
            _exitTimer.Interval = 250;
            _exitTimer.Tick += (s, e) => { if (_exitEvent.WaitOne(0)) ExitFromTray(); };
            _exitTimer.Start();

            // Salva sempre: all'uscita normale, all'avviso di chiusura della
            // sessione (logoff/spegnimento) e a sessione gia' conclusa.
            // In questi casi le note NON si cancellano dal file: la chiusura
            // delle finestre e' causata dall'uscita dell'app, non dall'utente.
            Application.ApplicationExit += (s, e) => { Store.Exiting = true; Store.SaveAll(); };
            SystemEvents.SessionEnding += (s, e) => { Store.Exiting = true; Store.SaveAll(); };
            SystemEvents.SessionEnded += (s, e) => { Store.Exiting = true; Store.SaveAll(); };

            // Ripristina le note che erano aperte alla precedente esecuzione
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
            Store.Pending.Clear();   // ripristino riuscito: le note sono ora in OpenNotes, Pending non serve piu'
            Store.Dbg("ripristino completato: " + Store.OpenNotes.Count + " note");

            // Se il file delle note era illeggibile l'utente deve saperlo subito:
            // l'avviso parte appena il ciclo di messaggi dell'app e' avviato.
            if (Store.LoadProblem != null) Store.ShowLoadProblem(Store.LoadProblem);

            // interruttore di prova: "PostItNote.exe --new" apre subito un
            // biglietto (permette di collaudare salvataggio e ripristino)
            string[] cmd = Environment.GetCommandLineArgs();
            if (cmd.Length > 1 && cmd[1] == "--new") NewNote();

            // interruttore di prova: "--desktest" scrive nel log cosa si puo'
            // fare davvero coi desktop virtuali su questo PC: quanti sono, se
            // Progman c'e', se il biglietto si attacca/stacca e in che ordine
            // di sovrapposizione finisce quando lo si apre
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

            // interruttore di prova: "--dumpmenu" apre un biglietto e scrive
            // nel log le voci del suo menu col tasto destro, poi simula il clic
            // sulla voce "Sempre in primo piano"
            if (cmd.Length > 1 && cmd[1] == "--dumpmenu")
            {
                var n = NewNote();
                n.TestMenu();
            }

            // interruttore di prova: "--top 1|0" apre un biglietto e
            // accende/spegne il "sempre in primo piano" (collauda la voce del
            // menu col tasto destro, la finestra e il salvataggio nel file)
            if (cmd.Length > 2 && cmd[1] == "--top")
            {
                var n = NewNote();
                n.SetText("prova primo piano");
                n.SetOnTop(cmd[2] == "1");
            }

            // prova automatica di salvataggio/ripristino: scrive il testo in
            // una nota nuova (con gli stessi meccanismi della digitazione) e
            // dopo un secondo chiude l'app come farebbe "Esci" dal menu tray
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

            // prova automatica di "adatta altezza" e ricentraggio del titolo:
            // --testfit <testo> [larghezza1] [larghezza2] ... [--then <testo2>] [--fit]
            // nel testo: "|" = a-capo, "_" = spazio (la riga di comando non
            // accetta argomenti con spazi). Crea un biglietto con titolo in
            // grassetto, scrive il testo, poi cambia la larghezza in sequenza
            // (900 ms, 1300 ms, ...): il titolo deve ricentrarsi e l'altezza
            // deve cambiare DA SOLA secondo le righe che servono. Con --then
            // sostituisce il testo con uno piu' corto (la finestra deve
            // stringersi senza comandi manuali); con --fit invoca la voce di
            // menu "Adatta altezza al testo".
            if (cmd.Length > 2 && cmd[1] == "--testfit")
            {
                var n = NewNote();
                n.Location = new Point(1400, 700);
                n.ClientSize = new Size(320, 140);
                n.SetTitle("TITOLO CENTRO", !cmd.Any(a => a == "--nobold"));
                n.Opacity = 1.0;   // senza trasparenza la prova sui pixel e' pulita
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

                // "--then <testo2>": texto piu' corto, per vedere la finestra
                // che si stringe da sola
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

                // "--fit": stringe la finestra a filo dell'ultima riga di testo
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

            // prova automatica dell'INCOLLO (Ctrl+V), il caso reale in cui il
            // testo arriva tutto insieme e il cursore resta in fondo:
            // --testpaste <testo>  ("|" = a-capo, "_" = spazio)
            // apre un biglietto 320x120, incolla, e la finestra deve crescere
            // DA SOLA fino a mostrare tutto il testo (view di nuovo in cima)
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

                // si accorcia il testo: la finestra deve stringersi a pelo della
                // riga rimasta, anche se il box era scrollato in fondo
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

                // testo due volte piu' lungo dello schermo: la finestra si
                // ferma al bordo dello schermo e il box resta scrollato; le
                // misure successive devono comunque essere giuste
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
        }

        /// <summary>
        /// Nuovo post-it: nasce AL CENTRO dello schermo (e non in alto). Su PC
        /// con piu' monitor si usa lo schermo dove c'e' il puntatore, cosi' il
        /// biglietto compare dove si sta lavorando. Un biglietto che segue il
        /// testo (adattamento automatico) si "stringe" subito alla prima riga:
        /// per questo lo si adatta e POI si ricentra, cosi' il centro reale del
        /// biglietto e' davvero il centro dello schermo.
        /// </summary>
        /// <summary>Etichetta della voce "Note cancellate" nel menu della tray
        /// bar: il numero fra parentesi e' sempre quello che si vedra' aprendo
        /// la finestra dello storico.</summary>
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
            // oltre al centro, il biglietto nuovo deve anche VEDESI subito: va
            // messo davanti a tutte le finestre aperte sul desktop
            note.ShowOnEveryDesktop();
            note.RaiseAboveEverything();

            // il biglietto nuovo deve comparire subito nel file delle note e
            // nella copia piu' recente del backup, senza aspettare i 600 ms di
            // calma o il salvataggio periodico di 8 secondi
            Store.SaveNow();
            Store.BackupNow();
            return note;
        }

        /// <summary>Chiusura normale dell'applicazione (come "Esci" dal menu).</summary>
        private void ExitFromTray()
        {
            Store.Exiting = true;   // le finestre si chiudono, le note restano
            Store.SaveAll();      // salva le note attive prima di uscire
            _tray.Visible = false;
            ExitThread();
        }
    }

    /// <summary>
    /// Finestra delle proprieta': colore pastello, trasparenza,
    /// famiglia/dimensione/stile del carattere.
    /// Le modifiche vengono passate al chiamante tramite onAccept.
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
        private TextBox _titleBox;          // solo nelle proprieta' del post-it
        private CheckBox _titleBoldCheck;   // titolo in grassetto (solo nota)
        private CheckBox _autoStartCheck;   // solo nelle proprieta' dell'app
        private CheckBox _traspPersistCheck;   // solo nelle proprieta' dell'app

        public PropertiesForm(NoteSettings current, string title, Action<NoteSettings> onAccept, bool noteScoped)
        {
            _cur = current.Clone();
            _onAccept = onAccept;
            // nelle proprieta' dell'app il gruppo trasparenza e' piu' alto per
            // ospitare la casella "Mantieni la trasparenza al riavvio": tutto
            // quello che viene dopo scende di 24 pixel. Nelle proprieta' del
            // post-it (noteScoped) shift resta 0 e il layout non cambia.
            int shift = noteScoped ? 0 : 24;

            Text = title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(404, 434 + shift);
            Font = new Font("Segoe UI", 9f);

            // ---- Gruppo Colore ----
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
                // il riquadro colorato si puo' cliccare: fa lo stesso lavoro del
                // pallino, cosi' si sceglie il colore anche senza mirare il radio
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

            // ---- Gruppo Trasparenza ----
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
            // nelle proprieta' dell'app (non del singolo post-it) la casella
            // decide se la trasparenza scelta resta valida anche al riavvio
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

            // ---- Riga extra: titolo (per la nota) o avvio automatico (per l'app) ----
            if (noteScoped)
            {
                Controls.Add(new Label { Text = "Titolo:", Location = new Point(12, 213), AutoSize = true });
                _titleBox = new TextBox { Location = new Point(60, 210), Size = new Size(238, 23), Text = _cur.Title ?? "" };
                Controls.Add(_titleBox);
                // checkbox del grassetto per il titolo:
                // spenta = titolo normale, accesa = titolo in grassetto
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

            // ---- Gruppo Carattere ----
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

            // ---- Bottoni ----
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
                _preview.Font = new Font(fam, size, style);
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
            if (_autoStartCheck != null) AutoStart.Set(_autoStartCheck.Checked);
            if (_traspPersistCheck != null) Settings.TraspPersist = _traspPersistCheck.Checked;
            _onAccept(res);
            Close();
        }
    }

    /// <summary>
    /// Il vero e proprio post-it: finestrella senza bordi del colore
    /// scelto, trascinabile, con un TextBox per gli appunti e un menu
    /// contestuale con le stesse opzioni della finestra Proprieta.
    /// </summary>
    sealed class StickyNote : Form
    {
        public const int NoteWidth = 260;
        public const int NoteHeight = 260;   // misura di un biglietto nuovo

        private const int WM_NCHITTEST = 0x0084;
        private const int WM_NCLBUTTONDBLCLK = 0x00A3;
        private const int WM_CONTEXTMENU = 0x007B;
        private const int WM_MOVING = 0x0216;    // spostamento in corso (trascinamento)
        private const int WM_ENTERSIZEMOVE = 0x0231;  // inizio trascinamento bordo/angolo
        private const int WM_EXITSIZEMOVE = 0x0232;   // fine del trascinamento
        private const int HTCLIENT = 1;
        private const int HTCAPTION = 2;
        private const int HTRIGHT = 11;
        private const int HTBOTTOM = 15;
        private const int HTBOTTOMRIGHT = 17;

        private const int GRIP = 8; // spessore dei bordi "di ridimensionamento"
        private const int StripHeight = 18; // altezza della striscia in cima alla nota
        // finestre "magnetiche": entro questa distanza il lato che si sta
        // portando vicino a un bordo ci si aggancia (in pixel)
        private const int SNAP = 14;

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect { public int Left, Top, Right, Bottom; }

        private readonly NoteSettings _s;   // impostazioni di QUESTO post-it
        private readonly NoteTextBox _text;
        private readonly DragThroughPanel _strip;
        private readonly DragThroughPanel _pad;
        private ScrollIcon _scroll;          // icona pergamena sulla striscia: arrotola/srotola
        private bool _rolled;                // true = nota arrotolata (si vede solo la striscia)
        private bool _layoutReady;
        private bool _scrollUpdateQueued;
        private bool _updatingScrollBars;
        public bool RestoreCompleted { get; private set; }
        private int _unrollH;                // altezza interna da ripristinare srotolando
        private Font _titleFont;             // font del titolo disegnato
        private bool _titleFontBold = false; // grassetto attualmente applicato
        private ContextMenuStrip _menu;
        private ToolStripMenuItem _topItem;   // voce "Sempre in primo piano"

        // diagnostica: identificativo univoco della nota e ultimo testo
        // effettivamente digitato nel box (per confrontarlo con la
        // fotografia presa al momento del salvataggio)
        private static int _nextNoteId = 0;
        public readonly int NoteId;
        private string _lastTyped = "";
        // copie in memoria del contenuto "ricco" (RTF) e dei link, usate dal
        // salvataggio: lette mentre il box e' vivo, MAI durante la chiusura
        private string _lastRtf = "";
        // link presenti nel testo (lista propria: la proprieta Links della
        // RichTextBox non e' disponibile nelle WinForms di questo sistema)
        private readonly List<NoteLink> _noteLinks = new List<NoteLink>();
        // true quando il mouse e' sopra un testo linkato (cursore "manina")
        private bool _overLink;
        // ultima correzione di "aggancio ai bordi" applicata (per non
        // ingolfare il log ad ogni millimetro di trascinamento)
        private int _snapDX, _snapDY;
        // contenuto ricco da applicare quando la nota viene ripristinata
        private string _restoreRtf = "";
        private List<NoteLink> _restoreLinks = new List<NoteLink>();
        // ---------- annullamento / ripristino (CTRL+Z / CTRL+Y) ----------
        // Stack dell'applicazione: ogni modifica mette da parte lo stato di
        // prima (il RTF completo, cosi' formattazione e link non si perdono).
        // Non ci si affida alla memoria interna del box di scrittura, perche'
        // si svuota da sola quando il testo viene reassegnato (ripristino di
        // una nota salvata, incolla "secco") e con essa sparisce il CTRL+Z.
        private readonly List<string> _undoStack = new List<string>();
        private readonly List<string> _redoStack = new List<string>();
        private string _lastState = "";     // RTF dell'ultimo stato consolidato
        private bool _undoing = false;      // vero mentre un annullamento riassegna il testo
        private const int UndoLimit = 120;  // quanti passi indietro tenere in memoria
        public int LastTypedLength { get { return _lastTyped.Length; } }

        // menu di formattazione del testo selezionato
        private ContextMenuStrip _fmtMenu;
        private ToolStripMenuItem _clipPaste;   // "Incolla" del menu del testo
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

            // se la posizione salvata non e' piu' sullo schermo, centralizza
            var wa = Screen.PrimaryScreen.WorkingArea;
            if (!wa.IntersectsWith(new Rectangle(location, new Size(100, 100))))
                location = new Point(wa.Left + (wa.Width - NoteWidth) / 2,
                                     wa.Top + (wa.Height - NoteHeight) / 2);

            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Location = location;
            ClientSize = new Size(NoteWidth, NoteHeight);
            // il minimo tiene conto solo della striscia del titolo e di una
            // riga di scrittura: si pu' stringere la finestra quasi a filo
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
                HideSelection = false,   // la selezione resta visibile anche col focus altrove
                Dock = DockStyle.Fill,
            };
            _text.FormatMenuRequested += ShowFormatMenu;
            // apertura dei link: CTRL+clic sul testo linkato
            _text.MouseDown += (s, e) =>
            {
                if (e.Button != MouseButtons.Left || (ModifierKeys & Keys.Control) == 0) return;
                int idx = _text.GetCharIndexFromPosition(e.Location);
                foreach (var l in _noteLinks)
                    if (idx >= l.Start && idx < l.Start + l.Len) { OpenLink(l.Url); return; }
            };
            // sul testo linkato il cursore diventa una "manina"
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

            // striscia superiore (parte "adesiva"): il titolo viene DISEGNATO
            // (nessun controllo figlio), cosi' tutta la striscia resta
            // utilizzabile per trascinare la finestra
            _strip = new DragThroughPanel { Dock = DockStyle.Top, Height = StripHeight };
            _strip.Paint += (s, e) =>
            {
                string t = _s.Title ?? "";
                if (t.Length == 0) return;
                // il titolo resta centrato ma lascia libero lo spazio dell'icona
                Rectangle tr = new Rectangle(20, 0, Math.Max(0, _strip.Width - 20), _strip.Height);
                TextRenderer.DrawText(e.Graphics, t, TitleFont(), tr,
                                      Color.FromArgb(60, 50, 20),
                                      TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                                      TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            };
            // IL TITOLO VA RIDISEGNATO OGNI VOLTA CHE CAMBIA LA LARGHEZZA:
            // il titolo e' disegnato (non e' un controllo), quindi senza
            // questa invalidazione i pixel vecchi restavano al posto di
            // prima e il testo sembrava "fermo" invece di ricentrarsi.
            _strip.SizeChanged += (s, e) => _strip.Invalidate();

            // icona "pergamena" in alto a sinistra sulla striscia: cliccandola
            // il post-it si arrotola (resta visibile solo la striscia) o si srotola
            _scroll = new ScrollIcon();
            _scroll.Location = new Point(2, 1);
            _scroll.Click += (s, e) => ToggleRoll();
            _strip.Controls.Add(_scroll);

            Controls.Add(_pad);
            Controls.Add(_strip);

            // ripristino di dimensione e testo di una nota salvata
            if (data != null)
            {
                ClientSize = new Size(Math.Max(data.Width, MinimumSize.Width),
                                      Math.Max(data.Height, MinimumSize.Height));
                // Conserva il testo semplice anche se il ripristino RTF fallisce.
                _text.Text = data.Text ?? "";
                _restoreRtf = data.Rtf ?? "";
                _restoreLinks = data.Links ?? new List<NoteLink>();
            }
            // la copia in memoria del testo parte da quello ripristinato
            // (l'handler di TextChanged verra' agganciato dopo)
            _lastTyped = _text.Text;

            // bordo sottile attorno al biglietto
            Paint += (s, e) =>
            {
                using (var pen = new Pen(_s.Color.Border))
                    e.Graphics.DrawRectangle(pen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
            };

            // la nota partecipa al registro delle finestre aperte
            NoteId = ++_nextNoteId;
            // v1.16.7: conservare le dimensioni piene finche' RichEdit e' creato.
            // Lo stato arrotolato verra' applicato solo al termine di Load.
            // l'aggancio al desktop e il marchio "strumento" vanno rifatti ogni
            // volta che la finestra viene creata (Windows la ricrea anche da
            // sola, ad esempio al logoff)
            HandleCreated += (s, e) =>
            {
                if (!_layoutReady) return; // il primo aggancio avviene in Shown
                try { BeginInvoke((Action)(() => {
                    if (IsDisposed || !IsHandleCreated) return;
                    Desktops.MakeToolWindow(Handle, true);
                    ShowOnEveryDesktop();
                })); }
                catch (Exception ex) { Store.LogException("aggancio desktop", ex); }
            };
            // quando il biglietto viene mostrato Windows rimette il proprio
            // "proprietario" nascosto dietro la finestra: l'aggancio al desktop
            // va rifatto qui, altrimenti vale solo per i biglietti nuovi
            Shown += (s, e) =>
            {
                _layoutReady = true;
                Desktops.MakeToolWindow(Handle, true);
                ShowOnEveryDesktop();
                AutoFitHeight();
            };
            Store.Dbg((data != null ? "creata nota#" + NoteId + " DA FILE textlen=" + data.Text.Length + " [" + Store.Snip(data.Text) + "]"
                                    : "creata nota#" + NoteId + " NUOVA"));

            // quando il post-it si chiude, esce dal registro e il file
            // delle note viene aggiornato (una nota chiusa non viene
            // ripristinata al prossimo avvio)
            FormClosed += (s, e) =>
            {
                // se e' l'app che sta chiudendo (Esci, logoff, spegnimento) la
                // nota RESTE nel file: la chiusura della finestra non e' una
                // volonta' dell'utente e il biglietto deve ritrovarsi
                // al prossimo avvio
                if (Store.Exiting) { Store.Dbg("nota#" + NoteId + " chiusa per uscita: resta nel file"); return; }
                Store.Dbg("nota#" + NoteId + " chiusa: rimossa dal registro");
                // il contenuto della nota che l'utente ha chiuso passa nello
                // storico (notes_cestino.xml): si potra' ancora riaprire dalla
                // voce "Note cancellate" del menu della tray bar
                Store.NoteClosed(Snapshot());

                Store.OpenNotes.Remove(this);
                Store.SaveAll();
            };

            // salvataggio automatico (con mezzo secondo di calma) a ogni
            // modifica del testo, posizione o dimensione: le note non si
            // perdono nemmeno con spegnimenti bruschi
            _text.TextChanged += (s, e) =>
            {
                // La ricreazione dell'handle non e' una modifica dell'utente.
                if (_updatingScrollBars) return;
                PushUndo();
                CaptureState();
                Store.Dbg("TextChanged nota#" + NoteId + " len=" + _lastTyped.Length);
                AutoFitHeight();
                Store.Schedule();
            };

            // il contenuto ricco (RTF + link) si puo' applicare solo quando il
            // controllo e' stato creato: lo facciamo all'evento Load.
            // Subito dopo il post-it "si stringe" al testo ripristinato, se
            // l'adattamento automatico e' attivo (come quando si scrive).
            Load += (s, e) =>
            {
                RestoreRich();
                // lo stack dell'annullamento parte pulito dallo stato ripristinato:
                // il primo CTRL+Z torna al testo con cui la nota si e' aperta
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
            // se cambia la LARGHEZZA il testo si spezza in righe diverse:
            // la finestra si riadatta all'altezza che serve davvero
            // (cresce se serve, si stringe se le righe sono meno).
            // Si considera solo la larghezza, cosi' un ridimensionamento
            // verticale fatto a mano non viene "rispinto" verso il basso.
            _lastTextWidth = _text.ClientSize.Width;
            _text.ClientSizeChanged += (s, e) =>
            {
                int w = _text.ClientSize.Width;
                if (w == _lastTextWidth)
                {
                    // sola variazione di altezza: la barra verticale puo' servire
                    // (finestra rimpicciolita a mano sopra il testo scritto)
                    UpdateScrollBars();
                    return;
                }
                _lastTextWidth = w;
                // l'altezza va adeguata DOPO che il ridimensionamento in
                // corso e' terminato: farla adesso verrebbe annullata
                // dall'assegnazione della nuova larghezza in corso
                try
                {
                    if (IsHandleCreated) BeginInvoke((Action)(() => AutoFitHeight()));
                    else AutoFitHeight();
                }
                catch { }   // finestra in chiusura: niente adeguamento
            };

            // la scrittura non deve mai dipendere da chi ha il focus:
            // quando il post-it viene attivato, o quando si clicca in un
            // punto qualunque del biglietto (striscia, bordo, sfondo),
            // il posto delle giuste e' il box di testo
            Activated += (s, e) => { if (!_rolled && !ContainsFocus && _text.CanFocus) _text.Focus(); };
            MouseDown += NoteClickFocus;
            _pad.MouseDown += NoteClickFocus;
            _strip.MouseDown += NoteClickFocus;
            FormClosing += (s, e) =>
            {
                // avviso di logoff/spegnimento di Windows: salva subito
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

        /// <summary>Imposta il testo della nota (usato anche dalla prova automatica).</summary>
        public void SetText(string t) { _text.Text = t ?? ""; }

        /// <summary>
        /// Incolla nel box esattamente come farebbe CTRL+V (usato dalle prove):
        /// a differenza di SetText lascia il cursore in fondo, e questo fa
        /// scorrere il box di scrittura.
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

        /// <summary>Riga di diagnostica per le prove automatiche.</summary>
        public void Diag(string tag)
        {
            int last = _text.GetLineFromCharIndex(Math.Max(0, _text.TextLength - 1));
            Store.Dbg("DIAG " + tag + ": finestra=" + ClientSize.Width + "x" + ClientSize.Height +
                      " boxH=" + _text.ClientSize.Height + " servono=" + NeededTextHeight() +
                      " scrollY=" + ScrollY() + " caratteri=" + _text.TextLength +
                      " righe=" + (last + 1) + " Yultima=" + YOfLine(last) +
                      " font=" + _text.Font.Name + " " + _text.Font.SizeInPoints + "pt");
        }

        /// <summary>Imposta il titolo del post-it e il grassetto del titolo.</summary>
        public void SetTitle(string title, bool bold)
        {
            _s.Title = title ?? "";
            _s.TitleBold = bold;
            ApplyAll();
            Store.Schedule();
        }

        // ---------- altezza della finestra e testo scritto ----------

        private bool _fitting; // guardia anti-ricorsione (crescita <-> ridisegno)
        private int _lastTextWidth = -1; // larghezza del box vista l'ultima volta
        // vero mentre l'utente sta trascinando un bordo o un angolo: durante il
        // trascinamento l'altezza voluta dall'utente non viene "risucchiata"
        // dall'adattamento automatico, che dopo il rilascio interviene solo
        // per far posto al testo che non entrerebbe
        private bool _userSizing = false;

        // spazio sotto l'ultima riga scritta: pochissimi pixel, cosi' la
        // finestra finisce a filo della scrittura senza riga vuota in fondo
        private const int FitPad = 2;
        // sotto questa differenza l'altezza non viene toccata (anti "rimbalzo")
        private const int FitDead = 3;

        /// <summary>Y dell'inizio della riga N-esima (righe "visuali", gia'
        /// spezzate in base alla larghezza della finestra). Il valore puo'
        /// essere negativo: con il box scrollato in basso la riga 0 sta sopra
        /// la finestra. int.MinValue = riga che il box non sa localizzare.</summary>
        private int YOfLine(int line)
        {
            int idx = _text.GetFirstCharIndexFromLine(line);
            if (idx < 0) return int.MinValue;
            return _text.GetPositionFromCharIndex(idx).Y;
        }

        /// <summary>Inizio della riga dopo: TextLength se non esiste.</summary>
        private int NextLineStart(int line)
        {
            int idx = _text.GetFirstCharIndexFromLine(line + 1);
            return idx < 0 ? _text.TextLength : idx;
        }

        /// <summary>Una riga e' "vuota" se non ha lettere: spazi, tabulazioni e
        /// a-capo non contano, quindi non allungano la finestra.</summary>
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
        /// Altezza in pixel delle righe di testo davvero scritte. Le righe
        /// vuote in fondo NON contano: la finestra deve chiudersi a filo
        /// dell'ultima riga che ha lettere.
        /// ATTENZIONE: le coordinate restituite da GetPositionFromCharIndex
        /// sono relative alla VISTA del box, non al documento. Dopo un incolla
        /// il box e' gia' scrollato in fondo (il cursore e' alla fine), quindi
        /// la riga 0 risulta molto sopra, a Y negativa, e l'ultima riga e'
        /// sempre in fondo alla finestra: di solito si porta Y a 0 e la misura
        /// viene uguale all'altezza che il box ha gia', per questo il post-it
        /// non cresceva mai con un testo lungo incollato. Qui si misura la
        /// DIFFERENZA tra l'ultima riga e la riga 0, che non dipende dallo
        /// scorrimento.
        /// </summary>
        private int NeededTextHeight()
        {
            try
            {
                int len = _text.TextLength;
                if (len == 0) return _text.Font.Height + FitPad;
                string t = _text.Text;

                int lastAny = _text.GetLineFromCharIndex(len - 1);  // ultima riga in assoluto
                int last = lastAny;
                while (last > 0 &&
                       Blank(t, Math.Max(0, _text.GetFirstCharIndexFromLine(last)),
                                  Math.Min(len, NextLineStart(last))))
                    last--;                          // a-capo di troppo in fondo

                int top = YOfLine(0);                // ancora: inizio del documento
                if (top == int.MinValue) top = 0;

                int bottom;
                if (last < lastAny)
                {
                    // sotto la riga che ci interessa ne segue gia' una (vuota):
                    // il suo inizio e' il fondo esatto della nostra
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
                    // riga con caratteri piu' grandi del solito: piu' alta
                    int start = Math.Max(0, _text.GetFirstCharIndexFromLine(last));
                    int end = Math.Min(len, NextLineStart(last));
                    string s = t.Substring(start, Math.Max(1, end - start));
                    lineH = Math.Max(lineH, TextRenderer.MeasureText(s, _text.Font).Height);
                    lineH = Math.Max(lineH, RunHeightAt(start));   // carattere ingrandito a fine testo
                    bottom += lineH;
                }

                if (bottom == int.MinValue || bottom < top) bottom = top;
                int h = bottom - top + FitPad;
                return h < FitPad ? FitPad : h;
            }
            catch { return _text.ClientSize.Height; }
        }

        /// <summary>Altezza del "banco" del carattere alla posizione data: un
        /// pezzo di testo ingrandito (menu "Misura") occupa piu' spazio del
        /// carattere di base della nota.</summary>
        private int RunHeightAt(int idx)
        {
            if (idx < 0 || idx >= _text.TextLength || !_text.IsHandleCreated) return 0;
            int keepStart = _text.SelectionStart, keepLen = _text.SelectionLength;
            try
            {
                _text.Select(idx, 1);
                Font f = _text.SelectionFont;
                return f == null ? 0 : f.Height;
            }
            catch { return 0; }
            finally { try { _text.Select(keepStart, keepLen); } catch { } }
        }


        /// <summary>Cambia l'altezza interna, restando entro lo schermo.</summary>
        private void SetClientHeight(int h)
        {
            var wa = Screen.FromControl(this).WorkingArea;
            h = Math.Max(MinimumSize.Height, Math.Min(h, wa.Height));
            if (ClientSize.Height == h) return;
            int old = ClientSize.Height;
            ClientSize = new Size(ClientSize.Width, h);
            // se il bordo inferiore finirebbe fuori dallo schermo, solleva la finestra
            if (Top + Height > wa.Bottom) Top = Math.Max(wa.Top, wa.Bottom - Height);
            Store.Dbg("nota#" + NoteId + " altezza " + old + " -> " + ClientSize.Height);
        }

        /// <summary>
        /// Arrotola il post-it: resta visibile solo la striscia del titolo,
        /// come una pergamena che si arrotola su se stessa. Cliccando di nuovo
        /// l'icona la nota si srotola e torna alle sue dimensioni originali.
        /// </summary>
        private void ToggleRoll()
        {
            if (!_rolled)
            {
                _unrollH = ClientSize.Height;               // memoria di "com'era"
                _rolled = true;
                _pad.Visible = false;
                MinimumSize = new Size(MinimumSize.Width, _strip.Height);
                SetClientHeight(_strip.Height);             // si arrotola alla striscia
            }
            else
            {
                // Non riattivare layout/scrollbar finche' l'area non e' positiva.
                MinimumSize = new Size(140, 44);
                SetClientHeight(_unrollH);                  // torna come prima
                _pad.Visible = true;
                _rolled = false;
                UpdateScrollBars();
            }
            _scroll.Rolled = _rolled;
            Store.Schedule();
            Store.Dbg("nota#" + NoteId + (_rolled ? " arrotolata" : " srotolata"));
        }

        /// <summary>
        /// Auto-dimensionamento verticale: il post-it cresce quando il testo
        /// scritto non ci sta e si stringe quando il testo si accorcia, sempre
        /// a filo dell'ultima riga "piena". Vale anche quando cambia la
        /// larghezza (il testo si spezza in righe diverse) e quando si incolla
        /// un testo lungo. Si puo' disattivare dal menu del singolo post-it.
        /// </summary>
        private void AutoFitHeight() { AutoFitHeight(true); }

        /// <summary>
        /// Come sopra; con mayShrink = false la finestra viene solo allargata
        /// se il testo non c'entra (dopo un ridimensionamento fatto a mano).
        /// </summary>
        private void AutoFitHeight(bool mayShrink)
        {
            if (_rolled || !_layoutReady || IsDisposed || Disposing) return;
            if (_fitting || _updatingScrollBars || !_text.IsHandleCreated) return;
            if (_userSizing) return;              // non contrastiamo il trascinamento in corso
            if (!_s.AutoFit)                      // su questo post-it l'adattamento e' spento:
            {                                     // la barra verticale, pero', serve comunque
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
                        continue;                     // poi verifichiamo il risultato
                    }
                    if (!mayShrink) break;            // dopo un resize manuale: solo crescita
                    int slack = have - need;
                    if (slack < FitDead) break;       // differenza irrilevante
                    SetClientHeight(ClientSize.Height - slack);
                    // una sola riduzione per volta, poi si ricontrolla
                }
            }
            finally { _fitting = false; }
            if (grew) ShowTextStart();
            UpdateScrollBars();   // se il testo non entra lo stesso: barra verticale
        }

        // ---------- barra di scorrimento verticale ----------

        /// <summary>
        /// Fa comparire la barra verticale del box di scrittura SOLO quando il
        /// testo non c'entra nell'altezza disponibile: succede con l'adattamento
        /// automatico spento (il biglietto resta della sua taglia) e quando il
        /// testo e' piu' alto dello schermo, perche' la finestra non puo'
        /// crescere oltre il bordo. Senza barra una parte della scrittura
        /// resterebbe nascosta in fondo e l'utente non la rivedrebbe.
        /// </summary>
        private bool CanUpdateScrollBars()
        {
            return _layoutReady && !_rolled && !_fitting && !IsDisposed && !Disposing &&
                   _text != null && !_text.IsDisposed && _text.IsHandleCreated &&
                   _text.Visible && _text.ClientSize.Width > 0 && _text.ClientSize.Height > 0;
        }

        private void UpdateScrollBars()
        {
            // ScrollBars puo' ricreare l'handle RichEdit: mai dentro il layout
            // o la creazione della finestra, ne' per una nota arrotolata.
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

        // EM_GETSCROLLPOS / EM_SETSCROLLPOS della RichEdit: dicono (e comandano)
        // quanto il testo e' fatto scorrere dentro il box
        private const int EM_GETSCROLLPOS = 0x04DE;
        private const int EM_SETSCROLLPOS = 0x04DF;
        private struct ScrollPos { public int x, y; }
        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int Msg, IntPtr wParam, ref ScrollPos lParam);
        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);

        /// <summary>Quanto e' scorrso il box di scrittura (0 = in cima).</summary>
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
        /// Dopo un incolla il box e' fatto scorrere fino al cursore, quindi si
        /// vedrebbe solo la fine del testo anche quando la finestra e' cresciuta
        /// a sufficienza: se adesso tutto il testo c'entra, la vista torna in
        /// cima da sola.
        /// </summary>
        private void ShowTextStart()
        {
            try
            {
                if (!_text.IsHandleCreated) return;
                if (ScrollY() == 0) return;
                if (NeededTextHeight() > _text.ClientSize.Height + FitDead) return;  // non c'entra tutto
                ScrollPos p = new ScrollPos();        // (0,0) = testo in cima
                SendMessage(_text.Handle, EM_SETSCROLLPOS, IntPtr.Zero, ref p);
                Store.Dbg("nota#" + NoteId + " vista riportata in cima");
            }
            catch { }
        }

        /// <summary>
        /// Adatta subito l'altezza del post-it all'ultima riga di testo
        /// (utile quando l'adattamento automatico e' disattivato).
        /// </summary>
        public void FitHeightToText()
        {
            if (_rolled || !_text.IsHandleCreated || IsDisposed || Disposing) return;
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

        /// <summary>true se su questo post-it l'altezza segue il testo da sola.</summary>
        public bool FitsAutomatically { get { return _s.AutoFit; } }

        /// <summary>
        /// Rimette il biglietto esattamente al centro dello schermo in cui si
        /// trova (area di lavoro, quindi senza taskbar): serve subito dopo la
        /// creazione, perche' l'adattamento automatico toglie l'altezza di
        /// troppo e la finestra resterebbe spostata piu' in alto.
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

        /// <summary>Font della striscia del titolo: normale o grassetto.</summary>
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

        /// <summary>Prova automatica: formatta e linka, come dal menu del testo selezionato.</summary>
        public void TestFormat()
        {
            int len = Math.Min(5, _text.TextLength);
            _text.Select(0, len);
            _text.SelectionFont = new Font("Arial", 20f, FontStyle.Bold | FontStyle.Underline);
            _text.SelectionColor = Color.FromArgb(200, 0, 0);
            _text.SelectionBackColor = Color.Yellow;
            _noteLinks.Add(new NoteLink { Start = 0, Len = len, Url = "https://www.google.com" });
            CaptureState();
        }

        private void BuildMenu()
        {
            _menu = new ContextMenuStrip();

            // --- Proprieta di questo post-it (titolo, colore, trasparenze, carattere) ---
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

            // --- Adattamento automatico dell'altezza al testo scritto ---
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
                else { Store.Schedule(); UpdateScrollBars(); }   // la barra prende il suo posto
            };
            _menu.Items.Add(fitAuto);

            // stringe (o allunga) la finestra fino all'ultima riga di testo
            _menu.Items.Add(new ToolStripMenuItem("Adatta altezza al testo", null,
                                                  (s, e) => FitHeightToText()));

            _menu.Items.Add(new ToolStripSeparator());

            // --- sempre in primo piano: il post-it non viene coperto da
            //     nessuna altra finestra (menu col tasto destro) ---
            _topItem = new ToolStripMenuItem("Sempre in primo piano")
            {
                CheckOnClick = true,
                Checked = _s.OnTop,
            };
            _topItem.CheckedChanged += (s, e) => SetOnTop(_topItem.Checked);
            _menu.Items.Add(_topItem);

            _menu.Items.Add("Chiudi post-it", null, (s, e) => Close());

            ContextMenuStrip = _menu;
        }

        private void ApplyAll()
        {
            BackColor = _s.Color.Back;
            _strip.BackColor = _s.Color.Strip;
            _pad.BackColor = _s.Color.Back;
            _text.BackColor = _s.Color.Back;
            _text.ForeColor = Color.FromArgb(60, 50, 20);
            // il font "di base" si applica solo se e' cambiato DAVVERO:
            // riassegnarlo cancellerebbe i formati delle singole parole
            // (font, misura, colori scelti col menu del testo selezionato)
            var fnt = _s.BuildFont();
            if (_appliedFont == null || _appliedFont.Name != fnt.Name ||
                _appliedFont.Size != fnt.Size || _appliedFont.Style != fnt.Style)
            {
                _text.Font = fnt;
                _appliedFont = fnt;
            }
            if (_scroll != null) _scroll.NoteCol = _s.Color;
            _strip.Invalidate();
            Text = string.IsNullOrEmpty(_s.Title) ? "Post-it" : _s.Title;
            Opacity = _s.Opacity;
            ApplyTopMost();
            UpdateScrollBars();   // un carattere piu' grande puo' non entrare
            Invalidate(); // ridisegna il bordo col nuovo colore
        }

        /// <summary>
        /// Prova automatica: scrive nel log le voci del menu col tasto destro e
        /// simula il clic sulla voce "Sempre in primo piano".
        /// </summary>
        public void TestMenu()
        {
            var names = new List<string>();
            foreach (ToolStripItem it in _menu.Items) names.Add(it.Text);
            Store.Dbg("nota#" + NoteId + " menu tasto destro: " + string.Join(" | ", names));
            Store.Dbg("nota#" + NoteId + " voce primo piano presente=" + (_topItem != null) +
                      " spuntata=" + _topItem.Checked);
            _topItem.PerformClick();       // come il clic dell'utente sulla voce
            Store.Dbg("nota#" + NoteId + " dopo il clic: spuntata=" + _topItem.Checked +
                      " TopMost=" + TopMost);
            _topItem.PerformClick();       // secondo clic: si spegne di nuovo
            Store.Dbg("nota#" + NoteId + " dopo il secondo clic: spuntata=" + _topItem.Checked +
                      " TopMost=" + TopMost);
        }

        /// <summary>
        /// Accende/spegne il "sempre in primo piano" di questo post-it
        /// (la stessa cosa che fa la voce del menu col tasto destro).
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
        /// Applica la scelta "sempre in primo piano": con l'opzione attiva il
        /// post-it sta sopra le altre finestre, con l'opzione spenta torna una
        /// finestra normale (si pu' coprire e ci si pu' cliccare sotto).
        /// </summary>
        private void ApplyTopMost()
        {
            if (TopMost == _s.OnTop) return;   // niente da cambiare
            bool hadFocus = ContainsFocus;
            TopMost = _s.OnTop;
            // cambiando "primo piano" Windows riordina le finestre: se il
            // box di scrittura aveva il posto delle giuste se lo riprende
            if (hadFocus && _text.CanFocus) _text.Focus();
            Store.Dbg("nota#" + NoteId + " primo piano applicato (TopMost=" + TopMost + ")");
        }

        /// <summary>
        /// I biglietti nascono gia' marcati come finestre "strumento": cosi'
        /// Windows non li mette nella barra delle applicazioni, non li elenca
        /// tra le finestre aperte di ALT+TAB e non li mostra nella schermata
        /// dei desktop virtuali (WIN+TAB), neanche quando sono attaccati al
        /// desktop per comparire su tutti.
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
        /// Attacca/stacca questo post-it al desktop del guscio (Progman): con
        /// "Mostra i post-it su tutti i desktop" attivo, e con piu' di un
        /// desktop virtuale, il biglietto compare su ognuno di essi; spento,
        /// torna una finestra normale che sta sul desktop dove e' stata aperta.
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
        /// Fa comparire il post-it davanti a TUTTE le altre finestre del
        /// desktop, senza pero' lasciarlo "sempre in primo piano": dopo si
        /// puo' ancora coprire con un'altra finestra, come sempre.
        /// </summary>
        public void RaiseAboveEverything()
        {
            if (!IsHandleCreated) return;
            int prima = Desktops.VisibleAbove(Handle);
            Desktops.RaiseToTopOfScreen(Handle);
            BringToFront();
            try { Activate(); } catch { }
            Store.Dbg("nota#" + NoteId + " aperta davanti a tutto: finestre visibili sopra di essa " +
                      prima + " -> " + Desktops.VisibleAbove(Handle));
        }

        // ---------- menu di formattazione del testo selezionato ----------

        /// <summary>Mostra il menu Font/Misura/Stile/Colori/URL sul testo selezionato.</summary>
        private void ShowFormatMenu()
        {
            _fmtStart = _text.SelectionStart;
            _fmtLen = _text.SelectionLength;
            if (_fmtLen <= 0) return;
            if (_fmtMenu == null) BuildFormatMenu();
            UpdateFormatChecks();
            // "Incolla" si puo' cliccare solo se negli appunti c'e' del testo
            bool canPaste = false;
            try { canPaste = Clipboard.ContainsText(); } catch { }
            if (_clipPaste != null) _clipPaste.Enabled = canPaste;
            _fmtMenu.Show(Cursor.Position);
        }

        private void BuildFormatMenu()
        {
            _fmtMenu = new ContextMenuStrip();

            // --- prima di tutto i comandi per spostare il testo: prima chi
            //     voleva copiare o cancellare una parte di nota doveva per
            //     forza usare i tasti CTRL+X, CTRL+C, CTRL+V, CTRL+A ---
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

        private void SelectSaved()
        {
            _text.Focus();
            _text.Select(_fmtStart, _fmtLen);
        }

        // ---------- comandi "appunti" del menu del testo ----------

        /// <summary>Dopo un taglio, un incolla o un'eliminazione le posizioni
        /// della selezione salvata non valgono piu': si riprendono dal box.</summary>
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
            float size = f != null ? f.Size : _s.FontSize;
            var style = f != null ? f.Style : FontStyle.Regular;
            try { _text.SelectionFont = new Font(fam, size, style); } catch { }
            CaptureState(); Store.Schedule();
        }

        private void ApplyFontSize(float size)
        {
            SelectSaved();
            var f = _text.SelectionFont;
            string fam = f != null ? f.Name : _s.FontFamily;
            var style = f != null ? f.Style : FontStyle.Regular;
            try { _text.SelectionFont = new Font(fam, size, style); } catch { }
            CaptureState(); Store.Schedule();
        }

        private void StyleToggle(object sender, EventArgs e)
        {
            var st0 = (FontStyle)((ToolStripMenuItem)sender).Tag;
            SelectSaved();
            var f = _text.SelectionFont;
            try
            {
                if (f == null)
                    _text.SelectionFont = new Font(_s.FontFamily, _s.FontSize, st0);
                else
                    _text.SelectionFont = new Font(f.Name, f.Size, f.Style ^ st0);
            }
            catch { }
            CaptureState(); Store.Schedule();
        }

        private void InsertUrl()
        {
            using (var dlg = new UrlForm("http://"))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                string url = dlg.Url;
                if (url.Length == 0) return;
                if (!url.Contains("://") && !url.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase)
                                       && !url.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
                    url = "http://" + url;
                SelectSaved();
                // sostituisce eventuali link gia' presenti sulla selezione
                _noteLinks.RemoveAll(l => l.Start < _fmtStart + _fmtLen && l.Start + l.Len > _fmtStart);
                _noteLinks.Add(new NoteLink { Start = _fmtStart, Len = _fmtLen, Url = url });
                var f = _text.SelectionFont;
                try
                {
                    if (f != null)
                        _text.SelectionFont = new Font(f.Name, f.Size, f.Style | FontStyle.Underline);
                }
                catch { }
                _text.SelectionColor = Color.FromArgb(0, 0, 200);
                CaptureState(); Store.Schedule();
            }
        }

        private void OpenLink(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch (Exception ex) { Store.Dbg("link: " + ex.Message); }
        }

        private void RestoreRich()
        {
            if (string.IsNullOrEmpty(_restoreRtf)) { CaptureState(); return; }
            string plain = _lastTyped;
            try
            {
                _text.Rtf = _restoreRtf;
                _noteLinks.Clear();
                foreach (var l in _restoreLinks)
                {
                    if (l.Start >= 0 && l.Start < _text.TextLength && l.Len > 0)
                        _noteLinks.Add(new NoteLink
                        {
                            Start = l.Start,
                            Len = Math.Min(l.Len, _text.TextLength - l.Start),
                            Url = l.Url,
                        });
                }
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

        /// <summary>Fotografia della nota per il salvataggio su file.</summary>
        public NoteData Snapshot()
        {
            return new NoteData
            {
                Settings = _s.Clone(),
                // Il testo viene preso dalla COPIA IN MEMORIA aggiornata a ogni
                // TextChanged, non dal TextBox: quando l'applicazione si sta
                // chiudendo la finestra del box di scrittura e' gia' in
                // demolizione e TextBox.Text leggerebbe "" - cosi' l'ultimo
                // salvataggio d'uscita sovrascriveva il file cancellando il
                // testo di tutte le note (bug segnalato).
                Text = _lastTyped,
                Rtf = _lastRtf,
                Links = new List<NoteLink>(_noteLinks),
                // da arrotolata si salva l'altezza "piena": riaprendo, la nota
                // torna alle sue dimensioni originali
                Left = Left, Top = Top, Width = Width, Height = _rolled ? _unrollH : Height,
                // lo stato arrotolata/srotolata si conserva come la posizione:
                // al riavvio la nota torna com'era (aperta o arrotolata)
                Rolled = _rolled,
            };
        }

        /// <summary>
        /// Mette da parte lo stato di prima della modifica appena fatta, cosi'
        /// CTRL+Z puo' riportarla indietro. Lo stato e' il RTF completo (font,
        /// colori e link compresi). Chiamata da TextChanged: se lo stato non e'
        /// cambiato davvero non si aggiunge nulla allo stack.
        /// </summary>
        private void PushUndo()
        {
            if (_undoing) return;                 // durante un annullamento non si "annulla"
            string now;
            try { now = _text.Rtf; } catch { return; }
            if (now == _lastState) return;
            _undoStack.Add(_lastState);
            if (_undoStack.Count > UndoLimit) _undoStack.RemoveAt(0);
            _redoStack.Clear();                   // una modifica nuova svuota il "ripristina"
            _lastState = now;
        }

        /// <summary>CTRL+Z: torna allo stato di prima dell'ultima modifica.</summary>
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
            CaptureState();                       // aggiorna le copie per il salvataggio
            Store.Schedule();
            Store.Dbg("nota#" + NoteId + " undo: CTRL+Z -> stato ripristinato, passi ancora indietro: " + _undoStack.Count);
        }

        /// <summary>CTRL+Y: riesegue una modifica annullata.</summary>
        private void DoRedo()
        {
            if (_redoStack.Count == 0) { Store.Dbg("nota#" + NoteId + " redo: stack vuoto"); return; }
            string next = _redoStack[_redoStack.Count - 1];
            _redoStack.RemoveAt(_redoStack.Count - 1);
            try { _undoStack.Add(_text.Rtf); } catch { }
            _undoing = true;
            try { _text.Rtf = next; } catch { }
            _undoing = false;
            _lastState = next;
            CaptureState();
            Store.Schedule();
        }

        /// <summary>
        /// Aggiorna le copie in memoria (testo semplice, RTF) usate dal
        /// salvataggio: vengono lette mentre il box e' vivo, mai durante la
        /// chiusura dell'app (vedi commento in Snapshot). Sposta anche le
        /// coordinate dei link in base a quanto testo e' cambiato.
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
            if (delta == 0) return;
            foreach (var l in _noteLinks)
            {
                if (l.Start >= endOld) l.Start += delta;      // modifica prima del link
                else if (l.Start + l.Len <= p) { }            // modifica dopo il link
                else l.Len += delta;                          // modifica dentro il link
                if (l.Start < 0) l.Start = 0;
            }
            _noteLinks.RemoveAll(l => l.Len <= 0);
        }

        /// <summary>
        /// CTRL+Z (annulla) e CTRL+Y (ripristina) sono gestiti dall'applicazione
        /// con lo stack proprio, non con la memoria interna del box di scrittura:
        /// ProcessCmdKey viene chiamato prima che il tasto arrivi al controllo,
        /// cosi' la scorciatoia funziona anche quando quella memoria si e'
        /// svuotata (e non si ha l'annullamento "doppio" del box).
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
            // Il tasto destro mostra il menu del post-it ovunque: anche sul
            // "bordo" e sull'area di scrittura (il TextBox glie lo rimanda).
            if (m.Msg == WM_CONTEXTMENU && _menu != null)
            {
                _menu.Show(Cursor.Position);
                m.Result = IntPtr.Zero;
                return;
            }
            if (m.Msg == WM_NCHITTEST)
            {
                // Decidiamo noi la "zona" sotto il mouse: bordi per
                // ridimensionare, zona di scrittura, e il resto come
                // barra del titolo (per trascinare il post-it).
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
            // Disattiva il doppio clic sulla "barra del titolo"
            // (che altrimenti massimizzerebbe il post-it).
            if (m.Msg == WM_NCLBUTTONDBLCLK) return;
            // Finestre "magnetiche": mentre trasciniamo il post-it Windows
            // ci passa il rettangolo dove vuole andare; se un lato e' vicino
            // a un bordo (schermo o altro post-it) lo correggiamo e li' si
            // aggancia.
            if (m.Msg == WM_MOVING && Settings.Snap && m.LParam != IntPtr.Zero)
            {
                try
                {
                    var r = (NativeRect)Marshal.PtrToStructure(m.LParam, typeof(NativeRect));
                    if (SnapRect(ref r)) Marshal.StructureToPtr(r, m.LParam, false);
                }
                catch (Exception ex) { Store.Dbg("aggancio: " + ex.Message); }
                m.Result = (IntPtr)1;   // TRUE: lo spostamento e' consentito
                return;
            }
            // Mentre l'utente sta trascinando un bordo o un angolo l'adattamento
            // automatico dell'altezza resta fermo: altrimenti "rimbalza" contro
            // il ridimensionamento manuale. Al rilascio del mouse si interviene
            // solo se il testo non avrebbe lo spazio che gli serve.
            if (m.Msg == WM_ENTERSIZEMOVE) _userSizing = true;
            else if (m.Msg == WM_EXITSIZEMOVE)
            {
                _userSizing = false;
                _lastTextWidth = _text.ClientSize.Width;
                try { if (IsHandleCreated) BeginInvoke((Action)(() => AutoFitHeight(false))); }
                catch (Exception ex) { Store.Dbg("fine ridimensionamento: " + ex.Message); }
            }
            base.WndProc(ref m);
        }

        private static Point ScreenPointOf(Message m)
        {
            int lp = m.LParam.ToInt32();
            // (short) per gestire correttamente le coordinate negative dei multi-monitor
            return new Point((short)(lp & 0xFFFF), (short)((lp >> 16) & 0xFFFF));
        }

        private int HitTest(Point p)
        {
            // l'icona della pergamena e' cliccabile (arrotola/srotola): non va
            // trattata da barra del titolo ne' da bordo di ridimensionamento
            Rectangle icon = RectangleToClient(_scroll.RectangleToScreen(_scroll.ClientRectangle));
            if (icon.Contains(p)) return HTCLIENT;

            // da arrotolata resta visibile solo la striscia: niente bordi di
            // ridimensionamento, si trascina tutto (tranne l'icona)
            if (_rolled) return HTCAPTION;

            int w = ClientSize.Width, h = ClientSize.Height;
            bool right = p.X >= w - GRIP;
            bool bottom = p.Y >= h - GRIP;
            if (right && bottom) return HTBOTTOMRIGHT;
            if (right) return HTRIGHT;
            if (bottom) return HTBOTTOM;

            // dentro l'area di scrittura: lasciamo il controllo al TextBox
            Rectangle text = RectangleToClient(_text.RectangleToScreen(_text.ClientRectangle));
            if (text.Contains(p)) return HTCLIENT;

            // tutto il resto e' "barra del titolo": si trascina
            return HTCAPTION;
        }

        /// <summary>
        /// Correzione "magnetica" del rettangolo (coordinate schermo) di un
        /// post-it trascinato: se il lato sinistro/destro o quello in
        /// alto/basso e' vicino a un bordo, lo sposta esattamente sopra.
        /// I bordi considerati sono quelli dello schermo (area di lavoro) e
        /// quelli degli altri post-it.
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

        /// <summary>Di quanti pixel spostare per agganciare il lato piu' vicino
        /// a uno dei bordi dati; 0 se nessuno e' a portata di aggancio.</summary>
        private static int BestDelta(List<int> edges, int mineNear, int mineFar)
        {
            int best = 0, bestAbs = SNAP + 1;
            foreach (int e in edges)
            {
                int d1 = e - mineNear;   // aggancia il lato vicino
                int d2 = e - mineFar;    // aggancia il lato lontano
                if (Math.Abs(d1) < bestAbs) { bestAbs = Math.Abs(d1); best = d1; }
                if (Math.Abs(d2) < bestAbs) { bestAbs = Math.Abs(d2); best = d2; }
            }
            return bestAbs <= SNAP ? best : 0;
        }
    }

    /// <summary>
    /// Area di scrittura "ricca" (RichTextBox): rinuncia al menu "di Windows"
    /// e rimanda il clic destro alla finestra madre (il post-it). Se pero' il
    /// clic destro capita SU TESTO SELEZIONATO, chiede al post-it il menu del
    /// testo: Taglia/Copia/Incolla/Elimina/Seleziona tutto + la formattazione
    /// (Font/Misura/Stile/Colori/URL).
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
                int lp = m.LParam.ToInt32();
                var screen = new Point((short)(lp & 0xFFFF), (short)((lp >> 16) & 0xFFFF));
                if (SelectionLength > 0 && screen.X >= 0 && screen.Y >= 0)
                {
                    int idx = GetCharIndexFromPosition(PointToClient(screen));
                    if (idx >= SelectionStart && idx < SelectionStart + SelectionLength)
                    {
                        if (FormatMenuRequested != null) FormatMenuRequested();
                        m.Result = IntPtr.Zero;
                        return;
                    }
                }
                if (Parent != null)
                {
                    SendMessage(Parent.Handle, 0x007B, Handle, m.LParam);
                    return;
                }
            }
            base.WndProc(ref m);
        }
    }

    /// <summary>
    /// "Griglia" di colori da scegliere: una ventina di campiture, il colore
    /// predefinito e "Altri colori..." (la tavolozza completa di Windows).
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
            panel.Controls.Add(new Label
            {
                Text = title,
                AutoSize = true,
                Location = new Point(8, 6),
                Font = new Font("Segoe UI", 8.25f, FontStyle.Bold),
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
            ts.Show(Cursor.Position);
        }
    }

    /// <summary>
    /// Finestra "Informazioni": numero di release, cartella dei dati e i numeri
    /// di quello che c'e' adesso (biglietti aperti, note finite nello storico
    /// delle cancellate, copie di backup, archivi giornalieri).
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

            // i numeri si leggono nel momento in cui la finestra viene aperta:
            // sono gli stessi che si vedono nelle altre finestre dell'app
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

    /// <summary>Scatolina per l'indirizzo web del link.</summary>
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
    /// Iconetta della striscia del titolo: una pergamena. Da APERTA quando
    /// il post-it e' aperto, ARROTOLATA quando il post-it e' chiuso (si vede
    /// solo la striscia). Cliccandola il post-it si arrotola o si srotola.
    /// </summary>
    sealed class ScrollIcon : Control
    {
        /// <summary>Colore del post-it: lo sfondo dell'icona segue la striscia.</summary>
        public NoteColor NoteCol;

        private bool _rolled;

        public ScrollIcon()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand;
            Size = new Size(16, 16);
        }

        /// <summary>true = pergamena arrotolata (post-it chiuso).</summary>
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

        // pergamena APERTA: foglio ondulato con due aste sottili (variante C)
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

        // foglio con i bordi superiore e inferiore curvi (ondulato)
        private static GraphicsPath OpenSheet()
        {
            var p = new GraphicsPath();
            p.AddBezier(4.5f, 3.2f, 6.2f, 2.2f, 9.8f, 2.2f, 11.5f, 3.2f);
            p.AddLine(11.5f, 3.2f, 11.5f, 12.8f);
            p.AddBezier(11.5f, 12.8f, 9.8f, 13.8f, 6.2f, 13.8f, 4.5f, 12.8f);
            p.CloseFigure();
            return p;
        }

        // capsula: rettangolo agli angoli arrotondati a meta' dell'altezza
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

        // pergamena ARROTOLATA: il tubo visto di lato, con la spirale all'estremita'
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

        // rettangolo agli angoli arrotondati (raggio = meta' dell'altezza = capsula)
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
    /// Pannello "trasparente" al test del puntatore: i clic passano alla
    /// finestra madre, che decide se trascinare o ridimensionare.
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

    /// <summary>Dati di una nota da salvare/ripristinare su file.</summary>
    sealed class NoteData
    {
        public NoteSettings Settings;
        public string Text = "";
        public string Rtf = "";                              // contenuto "ricco" (font/misura/stile/colori)
        public List<NoteLink> Links = new List<NoteLink>();  // link presenti nel testo
        public int Left, Top, Width, Height;
        public bool Rolled;                                // true = nota arrotolata (solo striscia)
    }

    /// <summary>Un link all'interno del testo di una nota.</summary>
    sealed class NoteLink
    {
        public int Start, Len;
        public string Url = "";
    }

    /// <summary>
    /// Storico delle note cancellate (notes_cestino.xml): l'elenco di quello che
    /// l'utente ha chiuso, con la data. Da qui si puo' riaprire una nota,
    /// toglierla dallo storico, oppure svuotare tutto lo storico in un colpo.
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
            // se nel frattempo viene cancellato un biglietto (o ne viene
            // riaperto uno), l'elenco e il titolo della finestra si aggiornano
            // subito: non puo' capitare di vedere un numero diverso da quello
            // della voce del menu della tray bar
            Store.TrashChanged += OnTrashChanged;
            FormClosed += (s, e) => Store.TrashChanged -= OnTrashChanged;
            UpdateButtons();
        }

        /// <summary>Lo storico e' cambiato mentre la finestra era aperta:
        /// riempiamo di nuovo l'elenco (stesso thread dell'interfaccia).</summary>
        private void OnTrashChanged()
        {
            if (!IsHandleCreated || IsDisposed) return;
            BeginInvoke(new Action(delegate { RefreshList(); }));
        }

        /// <summary>Riempie l'elenco dal piu' recente al piu' vecchio; ogni riga
        /// porta con se' l'indice vero della voce nello storico.</summary>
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
                li.Tag = i;
                _list.Items.Add(li);
            }
            _list.EndUpdate();

            // il titolo porta lo stesso conteggio della voce del menu: cosi' non
            // puo' capitare di vedere due numeri diversi
            Text = "Note cancellate - storico (" + items.Count + ")";
            _hint.Text = items.Count + " note cancellate nello storico. Si conservano " + Store.TrashKeepDays +
                         " giorni (al massimo " + Store.TrashKeep + "), poi spariscono da sole. " +
                         "Doppio clic su una riga = riapri la nota.";
            UpdateButtons();
        }

        private static string Brief(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.Replace('\r', ' ').Replace('\n', ' ').Trim();
            if (s.Length <= max) return s;
            return s.Substring(0, max) + "...";
        }

        private int SelectedIndex()
        {
            if (_list.SelectedItems.Count == 0) return -1;
            object tag = _list.SelectedItems[0].Tag;
            if (tag == null) return -1;
            return (int)tag;
        }

        private void UpdateButtons()
        {
            bool sel = SelectedIndex() >= 0;
            _riapri.Enabled = sel;
            _togli.Enabled = sel;
            _svuota.Enabled = _list.Items.Count > 0;
        }

        private void RestoreSelected()
        {
            int i = SelectedIndex();
            if (i < 0) return;
            NoteData d = Store.TakeFromTrash(i);
            if (d == null) return;
            var n = new StickyNote(d);
            n.Show();
            Store.SaveNow();
            RefreshList();
            MessageBox.Show(this,
                "La nota e' stata riaperta sullo schermo (dove stava prima)\n" +
                "e non fa piu' parte dello storico.",
                "Note cancellate", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void DropSelected()
        {
            int i = SelectedIndex();
            if (i < 0) return;
            List<Store.TrashItem> items = Store.LoadTrash();
            Store.TrashItem t = items[i];
            if (MessageBox.Show(this,
                    "Eliminare definitivamente questa nota cancellata dallo storico?\n\n" +
                    t.ClosedAt.ToString("dd/MM/yyyy HH:mm") + "   " + Brief(t.Data.Text, 90) + "\n\n" +
                    "Dopo non sara' piu' possibile riaprire la nota.",
                    "Note cancellate", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
                != DialogResult.Yes) return;
            Store.DropFromTrash(i);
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
            Store.PurgeTrash();
            RefreshList();
        }
    }

    /// <summary>
    /// Persistenza delle note: file XML in %APPDATA%\PostItNote\notes.xml
    /// con le impostazioni globali e una voce per ogni nota aperta
    /// (posizione, dimensione, impostazioni, testo). Il testo e' in
    /// Base64 cosi' non ha problemi di a-capo o caratteri speciali.
    /// </summary>
    static class Store
    {
        /// <summary>Dove finisce la diagnostica (cartella dell'app).</summary>
        public static string LogPath { get { return Path.Combine(Folder, "debug.log"); } }

        /// <summary>Cartella dell'app: li' stanno notes.xml, le copie di backup,
        /// gli archivi giornalieri e il registro di debug.</summary>
        public static string DataFolder { get { return Folder; } }

        /// <summary>Quante copie di backup (notes_1_bck.xml, notes_2_bck.xml...)
        /// esistono davvero nella cartella in questo momento.</summary>
        public static int BackupCount
        {
            get
            {
                try { return Directory.GetFiles(Folder, "notes_*_bck.xml").Length; }
                catch { return 0; }
            }
        }

        /// <summary>Quanti archivi giornalieri (notes_giorno-AAAAMMGG.xml) sono
        /// gia' stati creati.</summary>
        public static int DayArchiveCount
        {
            get
            {
                try { return Directory.GetFiles(Folder, DayArchivePattern).Length; }
                catch { return 0; }
            }
        }

        /// <summary>
        /// Diagnostica dell'app: scrive in debug.log soltanto quando la voce
        /// "Registro di debug" del menu della tray bar e' accesa.
        /// </summary>
        public static void Dbg(string msg)
        {
            if (!Settings.DebugLog) return;
            DbgAlways(msg);
        }

        /// <summary>Registro di debug: si tiene al massimo LogKeepDays giorni.
        /// Quando il file e' piu' vecchio viene messo da parte con la data di
        /// creazione (debug-AAAAMMGG.log) e gli archivi piu' vecchi vengono
        /// eliminati, cosi' debug.log non cresce all'infinito.</summary>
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

        /// <summary>Scrive una riga di diagnostica a prescindere dall'interruttore:
        /// serve ad annotare nel file che il registro e' stato spento o riacceso.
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
        // Registro proprio delle finestre di nota aperte: Application.OpenForms
        // e' inaffidabile (non include le finestre create prima che il ciclo di
        // messaggi dell'applicazione abbia inizio, come le note ripristinate
        // all'avvio) e perdeva tutte le note al momento del salvataggio.
        public static readonly List<StickyNote> OpenNotes = new List<StickyNote>();
        // true quando l'app sta uscendo (Esci, logoff, spegnimento): le note
        // non vanno tolte dal file solo perche' le finestre si chiudono
        public static bool Exiting = false;
        public static bool RestoreInProgress = true;
        public static bool RestoreFault = false;

        public static void LogException(string context, Exception ex)
        {
            var native = ex as System.ComponentModel.Win32Exception;
            DbgAlways(context + (native == null ? "" : " NativeErrorCode=" + native.NativeErrorCode) + " " + ex);
        }
        // messaggio non vuoto quando il file delle note era danneggiato: serve ad
        // avvisare l'utente appena l'app e' partita
        public static string LoadProblem = null;
        // quanti biglietti non si sono potuti leggere del tutto: al termine del
        // caricamento, se ce ne sono, l'utente ne viene avvisato
        public static int SkippedNotes = 0;
        // true quando il file delle note NON e' stato letto: finche' regge non si
        // scrive nessun notes.xml "vuoto", perche' cancellare quello che non si e'
        // potuto leggere e' il modo peggiore di perdere le note
        private static bool _loadFailed = false;
        private static System.Windows.Forms.Timer _autoSaveTimer;
        private static System.Windows.Forms.Timer _periodicTimer;
        private static System.Windows.Forms.Timer _backupTimer;

        // ---------- backup ----------
        // Ogni DUE minuti il file delle note viene copiato in tre copie che
        // "scivolano" di un posto, come una pila (LIFO):
        //   notes_1_bck.xml  l'ultima creata, la piu' recente
        //   notes_2_bck.xml  la copia di 2 minuti fa
        //   notes_3_bck.xml  la copia di 4 minuti fa, la piu' vecchia
        // Ad ogni giro la 3 viene eliminata, la 2 diventa 3, la 1 diventa 2 e
        // la nuova copia prende il numero 1: si risale cosi' indietro nel
        // tempo di due minuti per passo.
        private const int BackupEveryMs = 120000;
        private const int BackupSlots = 3;
        private const int PeriodicSaveMs = 8000; // riscrittura di sicurezza ogni 8 secondi
        private const int AutoSaveDebounceMs = 600; // rinvio del salvataggio dopo la modifica
        private static DateTime _lastBackup = DateTime.MinValue;

        /// <summary>
        /// Rete di sicurezza: ogni 8 secondi riscrive il file con lo stato
        /// attuale delle note, cosi' niente va perduto nemmeno se un evento
        /// di modifica non scatta o se il PC viene spento di colpo.
        /// </summary>
        public static void Init()
        {
            if (_periodicTimer != null) return;
            _periodicTimer = new System.Windows.Forms.Timer();
            _periodicTimer.Interval = PeriodicSaveMs;
            _periodicTimer.Tick += (s, e) => SaveAll();
            _periodicTimer.Start();

            // backup del file delle note: ogni due minuti esatti (tre copie
            // che scivolano: notes_1_bck.xml, notes_2_bck.xml, notes_3_bck.xml)
            _backupTimer = new System.Windows.Forms.Timer();
            _backupTimer.Interval = BackupEveryMs;
            _backupTimer.Tick += (s, e) => Backup();
            _backupTimer.Start();
        }

        /// <summary>
        /// Riavvia il conto del giro di backup: dopo ogni copia (nuova o
        /// aggiornata) il giro dopo scatta due minuti dopo QUELLA copia, cosi'
        /// le tre copie restano davvero a due minuti di distanza anche se nel
        /// mezzo e' nata una nota che ha gia' rinnovato la copia piu' recente.
        /// </summary>
        private static void RestartBackupTimer()
        {
            if (_backupTimer == null) return;
            _backupTimer.Stop();
            _backupTimer.Start();
        }

        /// <summary>
        /// Rinvia il salvataggio di mezzo secondo dopo l'ultima modifica
        /// (cosi' durante un trascinamento non si scrive mille volte).
        /// </summary>
        public static void Schedule()
        {
            if (RestoreInProgress || RestoreFault) return;
            if (_autoSaveTimer == null)
            {
                _autoSaveTimer = new System.Windows.Forms.Timer();
                _autoSaveTimer.Interval = AutoSaveDebounceMs;
                _autoSaveTimer.Tick += (s, e) => { _autoSaveTimer.Stop(); SaveAll(); };
            }
            _autoSaveTimer.Stop();
            _autoSaveTimer.Start();
        }

        /// <summary>Prefissa una stringa per il log (max 24 caratteri, a capo eliminati).</summary>
        public static string Snip(string t)
        {
            if (string.IsNullOrEmpty(t)) return "";
            t = t.Replace("\r", " ").Replace("\n", " ");
            return t.Length <= 24 ? t : t.Substring(0, 24);
        }

        private static string Folder { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PostItNote"); } }
        private static string FilePath { get { return Path.Combine(Folder, "notes.xml"); } }
        // file di backup: notes_1_bck.xml (l'ultimo creato, il piu' recente),
        // notes_2_bck.xml (2 minuti fa), notes_3_bck.xml (4 minuti fa)
        public static string BackupPath(int slot) { return Path.Combine(Folder, "notes_" + slot + "_bck.xml"); }
        // copia di backup delle versioni precedenti dell'app (notes.xml.bak)
        private static string LegacyBackupPath { get { return FilePath + ".bak"; } }

        // ---------- integrazione del file delle note ----------
        /// <summary>
        /// Vero se un file di note si puo' usare: niente byte zero e XML leggibile.
        /// Un file interrotto a meta' da uno spegnimento ha di solito la lunghezza
        /// giusta ma il contenuto pieno di zeri: non va usato ne' come sorgente dei
        /// biglietti ne' come copia di backup (altrimenti avvelena la pila).
        /// </summary>
        private static bool IsSaneXml(string path)
        {
            try
            {
                if (!File.Exists(path)) return false;
                byte[] raw = File.ReadAllBytes(path);
                if (raw.Length == 0) return false;
                for (int i = 0; i < raw.Length; i++) if (raw[i] == 0) return false;
                XDocument.Load(path);
                return true;
            }
            catch (Exception ex) { Dbg("controllo " + Path.GetFileName(path) + ": " + ex.Message); return false; }
        }

        /// <summary>Mette da parte un file delle note illeggibile senza cancellarlo:
        /// prende un nome con la data, cosi' resta li' da leggere a mano.</summary>
        private static void QuarantineBroken(string path)
        {
            try
            {
                if (!File.Exists(path)) return;
                string dst = path + ".corrotto-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
                File.Move(path, dst);
                Dbg("Load: file danneggiato messo da parte in " + Path.GetFileName(dst));
            }
            catch (Exception ex) { Dbg("Load: spostamento file danneggiato: " + ex.Message); }
        }

        /// <summary>
        /// Scrive un file XML in modo ATOMICO: prima lo scrive in un file a parte,
        /// ne spinge il contenuto sul disco e solo alla fine lo scambia con quello
        /// definitivo. Se il PC si spegne a meta' resta il file vecchio, integro:
        /// cosi' non nascono piu' i notes.xml "a meta'" pieni di zeri che fanno
        /// perdere le note.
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
                    fs.Flush(true);       // byte davvero sul disco, non solo nella cache di Windows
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

        /// <summary>Mostra un avviso una volta che il ciclo di messaggi dell'app e'
        /// partito (all'avvio le finestre non esistono ancora).</summary>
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
        /// Fa "scivolare" le copie di backup e ne crea una nuova, come una pila
        /// LIFO: la piu' vecchia (3) viene eliminata, la 2 diventa 3, la 1
        /// diventa 2 e notes.xml viene copiato in notes_1_bck.xml. Le copie che
        /// scivolano conservano la loro data, cosi' dall'elenco della cartella
        /// si vede subito di quanto in quanto sono vecchie.
        /// </summary>
        private static void Backup()
        {
            if (RestoreInProgress || RestoreFault) return;
            try
            {
                if (!IsSaneXml(FilePath)) { Dbg("backup: saltato, notes.xml non integra"); return; }

                // si parte dal fondo: si libera il posto 3 e si fanno avanzare
                // le altre di un numero (dal piu' vecchio al piu' recente,
                // cosi' ogni destinazione e' libera)
                for (int slot = BackupSlots; slot >= 1; slot--)
                {
                    string old = BackupPath(slot);
                    if (!File.Exists(old)) continue;
                    if (slot == BackupSlots) File.Delete(old);
                    else File.Move(old, BackupPath(slot + 1));
                }

                File.Copy(FilePath, BackupPath(1), true);
                // File.Copy conserva la data del file copiato: qui la
                // aggiorniamo, cosi' guardando la cartella si vede quando e'
                // stato fatto davvero il backup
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
        /// Backup "di sicurezza" prima di sovrascrivere il file: scatta solo se
        /// l'ultimo giro di backup e' cominciato da piu' di due minuti, cosi' la
        /// versione che sta per essere sostituita non va persa e la distanza fra
        /// le copie resta di due minuti.
        /// </summary>
        private static void MaybeBackup()
        {
            if ((DateTime.Now - _lastBackup).TotalMilliseconds < BackupEveryMs) return;
            Backup();
        }

        /// <summary>
        /// Salva il file delle note ALL'ISTANTE, senza aspettare il mezzo secondo
        /// di calma: serve quando nasce un biglietto, perche' notes.xml deve
        /// contenerlo subito (e non solo dopo il salvataggio periodico).
        /// </summary>
        public static void SaveNow()
        {
            if (_autoSaveTimer != null) _autoSaveTimer.Stop();
            SaveAll();
        }

        /// <summary>
        /// Rinnova ALL'ISTANTE la copia piu' recente del backup (notes_1_bck.xml):
        /// appena nasce un biglietto la copia numero 1 deve gia' contenerlo.
        /// Se la copia piu' recente ha gia' due minuti si fa il giro completo
        /// della pila (scorre di un posto); se invece e' piu' recente si
        /// aggiorna soltanto lei, senza far scorrere le altre: creando tre
        /// biglietti di seguito non si buttano via le copie vecchie e la
        /// distanza fra le copie resta di due minuti.
        /// </summary>
        public static void BackupNow()
        {
            if (RestoreInProgress || RestoreFault) return;
            if ((DateTime.Now - _lastBackup).TotalMilliseconds >= BackupEveryMs) { Backup(); return; }
            try
            {
                if (!IsSaneXml(FilePath)) { Dbg("backup subito: saltato, notes.xml non integra"); return; }
                File.Copy(FilePath, BackupPath(1), true);
                File.SetLastWriteTime(BackupPath(1), DateTime.Now);
                _lastBackup = DateTime.Now;
                RestartBackupTimer();   // il giro dopo: due minuti da questa copia
                Dbg("backup: " + Path.GetFileName(BackupPath(1)) + " rinnovata subito (nuovo biglietto)");
            }
            catch (Exception ex) { Dbg("backup subito: " + ex.Message); }
        }

        /// <summary>
        /// All'avvio: se la copia piu' recente non esiste ancora, la si crea con
        /// il file appena letto (le altre due si riempiranno da sole ai giri
        /// successivi, ogni due minuti). La vecchia notes.xml.bak delle versioni
        /// precedenti viene recuperata come copia 1 e poi eliminata, perche' il
        /// suo contenuto e' gia' al sicuro col nuovo nome.
        /// </summary>
        private static void SeedBackup()
        {
            try
            {
                if (!File.Exists(FilePath)) return;
                if (!File.Exists(BackupPath(1)) && File.Exists(LegacyBackupPath))
                {
                    File.Copy(LegacyBackupPath, BackupPath(1), true);
                    File.SetLastWriteTime(BackupPath(1), File.GetLastWriteTime(LegacyBackupPath));
                    File.Delete(LegacyBackupPath);
                    Dbg("backup: " + Path.GetFileName(LegacyBackupPath) + " recuperata in " +
                        Path.GetFileName(BackupPath(1)));
                }
                if (File.Exists(BackupPath(1)))
                {
                    _lastBackup = DateTime.Now;   // c'e' gia': il prossimo giro tra due minuti
                    return;
                }
                Backup();   // prima esecuzione con le tre copie
            }
            catch (Exception ex) { Dbg("backup avvio: " + ex.Message); }
        }

        // ---------- archivio giornaliero ----------
        // Oltre alle tre copie degli ultimi quattro minuti, una volta al giorno
        // si mette da parte una copia di notes.xml con la data nel nome:
        //   notes_giorno-20261130.xml
        // Si crea alla prima scrittura del giorno e se ne conservano le ultime
        // DayArchiveKeep (le piu' vecchie si eliminano da sole). Serve per
        // guardare indietro di giorni, non solo di minuti.
        public const int DayArchiveKeep = 14;
        public const string DayArchivePattern = "notes_giorno-*.xml";

        public static string DayArchivePath(DateTime d)
        {
            return Path.Combine(Folder, "notes_giorno-" + d.ToString("yyyyMMdd") + ".xml");
        }

        /// <summary>Crea la copia del giorno (una sola copia per giorno) e
        /// elimina quelle piu' vecchie del numero che si vuole tenere.</summary>
        private static void ArchiveDay()
        {
            try
            {
                string dst = DayArchivePath(DateTime.Today);
                if (File.Exists(dst)) return;
                if (!IsSaneXml(FilePath)) return;
                File.Copy(FilePath, dst);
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
                // i nomi portano la data (AAAAMMGG): ordinarli per nome vuol dire
                // ordinarli per data, dal piu' vecchio al piu' recente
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

        // ---------- biglietto in XML (usato da notes.xml e dallo storico) ----------
        /// <summary>Costruisce l'elemento "note" di un biglietto: lo stesso sia
        /// per notes.xml sia per lo storico delle note cancellate.</summary>
        private static XElement NoteElem(NoteData d)
        {
            var el = Elem("note", d.Settings);
            el.Add(new XAttribute("left", d.Left));
            el.Add(new XAttribute("top", d.Top));
            el.Add(new XAttribute("width", d.Width));
            el.Add(new XAttribute("height", d.Height));
            el.Add(new XAttribute("rolled", d.Rolled ? 1 : 0));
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

        /// <summary>Legge un elemento "note" (di notes.xml, di una copia o dello
        /// storico) e ne fa un NoteData; null solo se l'elemento non e'
        /// recuperabile in alcun modo. I singoli campi corrotti non fanno
        /// perdere la nota: vengono sostituiti con valori predefiniti e
        /// annotati nel log.</summary>
        private static NoteData ReadNote(XElement el)
        {
            try
            {
                var s = new NoteSettings();
                try { ReadInto(s, el); }
                catch (Exception ex) { Dbg("  impostazioni nota non leggibili, uso quelle predefinite: " + ex.Message); }
                var d = new NoteData
                {
                    Settings = s,
                    Text = DecodeB64(el.Attribute("text"), "text"),
                    Rtf = DecodeB64(el.Attribute("rtf"), "rtf"),
                    Left = IntAttr(el, "left", 0),
                    Top = IntAttr(el, "top", 0),
                    Width = IntAttr(el, "width", 260),
                    Height = IntAttr(el, "height", 260),
                    Rolled = IntAttr(el, "rolled", 0) == 1,   // mancante = aperta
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
                SkippedNotes++;
                Dbg("lettura biglietto: elemento non recuperabile, saltato: " + ex.Message);
                return null;
            }
        }

        /// <summary>Decodifica un attributo Base64: se e' corrotto non fa
        /// perdere la nota, restituisce il testo vuoto e lo annota nel log.</summary>
        private static string DecodeB64(XAttribute a, string what)
        {
            string v = (string)a;
            if (string.IsNullOrEmpty(v)) return "";
            try { return Encoding.UTF8.GetString(Convert.FromBase64String(v)); }
            catch (Exception ex)
            {
                Dbg("  attributo " + what + " corrotto, testo vuoto al suo posto: " + ex.Message);
                return "";
            }
        }

        /// <summary>Legge un attributo numerico: se e' corrotto o mancante
        /// restituisce il valore predefinito invece di far fallire la nota.</summary>
        private static int IntAttr(XElement el, string name, int def)
        {
            try { return (int?)el.Attribute(name) ?? def; }
            catch { return def; }
        }

        // ---------- storico delle note cancellate ----------
        // Quando l'utente chiude un biglietto (la X della finestra o "Chiudi
        // post-it") il suo contenuto non sparisce e basta: passa in
        // notes_cestino.xml, dove resta fino a TrashKeepDays giorni (o fino a
        // TrashKeep biglietti). Dal menu della tray bar ("Note cancellate") si
        // vede l'elenco, si puo' riaprire un biglietto, toglierlo dallo storico
        // o cancellare tutto (purge).
        /// <summary>Avvisa l'interfaccia che lo storico delle note cancellate e'
        /// cambiato (nuova cancellazione, recupero, eliminazione singola o
        /// purge): cosi' il contatore nel menu della tray bar non resta indietro
        /// rispetto a quello che la finestra sta per mostrare.</summary>
        public static event Action TrashChanged;
        private static void RaiseTrashChanged() { if (TrashChanged != null) TrashChanged(); }

        public static string TrashPath { get { return Path.Combine(Folder, "notes_cestino.xml"); } }
        public const int TrashKeep = 300;        // al massimo 300 note cancellate
        public const int TrashKeepDays = 60;     // ...e non piu' vecchi di due mesi

        /// <summary>Una voce dello storico: il biglietto e quando e' stato chiuso.</summary>
        public sealed class TrashItem
        {
            public NoteData Data;
            public DateTime ClosedAt;
        }

        private static List<TrashItem> _trash;   // lo storico, una volta letto

        /// <summary>Legge notes_cestino.xml la prima volta; poi resta in memoria.</summary>
        public static List<TrashItem> LoadTrash()
        {
            if (_trash != null) return _trash;
            _trash = new List<TrashItem>();
            try
            {
                if (!File.Exists(TrashPath)) return _trash;
                if (!IsSaneXml(TrashPath))
                {
                    Dbg("cestino: lo storico non era leggibile, messo da parte");
                    QuarantineBroken(TrashPath);
                    return _trash;
                }
                var root = XDocument.Load(TrashPath).Root;
                if (root == null) return _trash;
                foreach (var el in root.Elements("note"))
                {
                    var d = ReadNote(el);
                    if (d == null) continue;
                    DateTime when;
                    string stamp = (string)el.Attribute("closed");
                    if (!DateTime.TryParseExact(stamp, "yyyyMMdd-HHmmss", CultureInfo.InvariantCulture,
                                                DateTimeStyles.None, out when))
                        when = File.GetLastWriteTime(TrashPath);
                    _trash.Add(new TrashItem { Data = d, ClosedAt = when });
                }
                int prima = _trash.Count;
                PruneTrash(_trash);   // oltre TrashKeepDays giorno escono anche qui
                if (_trash.Count != prima)
                    Dbg("cestino: note chiuse da oltre " + TrashKeepDays +
                        " giorni, eliminate = " + (prima - _trash.Count));
                Dbg("cestino: note cancellate nello storico = " + _trash.Count);
            }
            catch (Exception ex) { Dbg("cestino lettura: " + ex.Message); }
            return _trash;
        }

        private static void SaveTrash()
        {
            try
            {
                var root = new XElement("postittrash");
                foreach (TrashItem t in LoadTrash())
                {
                    var el = NoteElem(t.Data);
                    el.Add(new XAttribute("closed", t.ClosedAt.ToString("yyyyMMdd-HHmmss")));
                    root.Add(el);
                }
                Directory.CreateDirectory(Folder);
                WriteAtomic(new XDocument(root), TrashPath);
            }
            catch (Exception ex) { Dbg("cestino scrittura: " + ex.Message); }
        }

        /// <summary>Registra nello storico il biglietto che l'utente ha appena
        /// chiuso. Un biglietto vuoto non si registra: si sarebbe chiuso per
        /// errore e non c'e' niente da recuperare.</summary>
        public static void NoteClosed(NoteData d)
        {
            try
            {
                if (d == null) return;
                bool blank = string.IsNullOrEmpty((d.Text ?? "").Trim()) &&
                             string.IsNullOrEmpty((d.Settings.Title ?? "").Trim());
                if (blank) { Dbg("cestino: nota vuota chiusa, non registrata"); return; }
                List<TrashItem> items = LoadTrash();
                items.Add(new TrashItem { Data = d, ClosedAt = DateTime.Now });
                PruneTrash(items);
                SaveTrash();
                RaiseTrashChanged();
                Dbg("cestino: nota cancellata registrata [" + Snip(d.Text) + "] - note cancellate nello storico = " + items.Count);
            }
            catch (Exception ex) { Dbg("cestino registrazione: " + ex.Message); }
        }

        private static void PruneTrash(List<TrashItem> items)
        {
            DateTime limit = DateTime.Now.AddDays(-TrashKeepDays);
            items.RemoveAll(delegate(TrashItem t) { return t.ClosedAt < limit; });
            while (items.Count > TrashKeep) items.RemoveAt(0);   // i piu' vecchi stanno davanti
        }

        /// <summary>Toglie una voce dallo storico e RESTITUISCE il biglietto,
        /// cosi' lo si puo' riaprire.</summary>
        public static NoteData TakeFromTrash(int index)
        {
            List<TrashItem> items = LoadTrash();
            if (index < 0 || index >= items.Count) return null;
            NoteData d = items[index].Data;
            items.RemoveAt(index);
            SaveTrash();
            RaiseTrashChanged();
            Dbg("cestino: nota ripristinata [" + Snip(d.Text) + "] - restano " + items.Count);
            return d;
        }

        /// <summary>Toglie una voce dallo storico senza riaprire nulla.</summary>
        public static void DropFromTrash(int index)
        {
            List<TrashItem> items = LoadTrash();
            if (index < 0 || index >= items.Count) return;
            items.RemoveAt(index);
            SaveTrash();
            RaiseTrashChanged();
            Dbg("cestino: eliminata dallo storico - restano " + items.Count);
        }

        /// <summary>Elimina tutto lo storico delle note cancellate (purge).</summary>
        public static void PurgeTrash()
        {
            int n = LoadTrash().Count;
            LoadTrash().Clear();
            try
            {
                if (File.Exists(TrashPath)) File.Delete(TrashPath);
                RaiseTrashChanged();
                Dbg("cestino: storico svuotato (" + n + " note cancellate eliminate)");
            }
            catch (Exception ex) { Dbg("cestino svuotamento: " + ex.Message); }
        }

        public static int TrashCount { get { return LoadTrash().Count; } }

        /// <summary>Carica le note e, se qualche biglietto non e' stato
        /// recuperabile, lo fa sapere all'utente invece di lasciarlo perdere
        /// in silenzio.</summary>
        public static void Load()
        {
            LoadCore();
            if (SkippedNotes > 0)
            {
                string skip = "Durante il caricamento " + SkippedNotes +
                    " biglietto/i non si sono potuti leggere del tutto e sono stati saltati.\n" +
                    "Se il testo di qualche biglietto risulta vuoto, e' perche' il dato\n" +
                    "corrotto e' stato sostituito con testo vuoto (posizione e impostazioni\n" +
                    "conservate). I dettagli sono nel file debug.log.";
                LoadProblem = string.IsNullOrEmpty(LoadProblem) ? skip : LoadProblem + "\n\n" + skip;
            }
        }

        private static void LoadCore()
        {
            if (!File.Exists(FilePath)) { Dbg("Load: file assente"); return; }

            if (IsSaneXml(FilePath))
            {
                if (!TryLoadFrom(FilePath))
                    throw new InvalidDataException("notes.xml leggibile ma ripristino dei dati incompleto: file preservato.");
                SeedBackup();
                return;
            }

            // notes.xml e' illeggibile (spegnimento violento, crash, modifiche a
            // mano): prima di perderlo si cerca la copia di backup piu' recente
            // ancora integra e si riparte da quella, mettendo da parte il file
            // marcio con un nome che porta la data.
            Dbg("Load: " + Path.GetFileName(FilePath) + " illeggibile, provo le copie di backup");
            for (int slot = 1; slot <= BackupSlots; slot++)
            {
                string b = BackupPath(slot);
                if (!IsSaneXml(b)) { Dbg("  copia " + slot + ": assente o illeggibile"); continue; }
                if (!TryLoadFrom(b)) { Pending.Clear(); continue; }
                QuarantineBroken(FilePath);
                _loadFailed = true;
                Dbg("Load: note recuperate da " + Path.GetFileName(b) + " = " + Pending.Count);
                LoadProblem =
                    "Il file delle note (" + Path.GetFileName(FilePath) + ") era danneggiato e non era leggibile.\n" +
                    "\n\nHo caricato " + Pending.Count + " biglietto/i dalla copia " + Path.GetFileName(b) + ", e ho messo da parte\n" +
                    "il file danneggiato nella cartella\n" + Folder + "\n" +
                    "(nome notes.xml.corrotto-...): guardalo tu prima di cancellarlo.\n" +
                    "\n\nFinche' non c'e' nessun biglietto aperto, notes.xml non viene riscritto.";
                return;
            }

            // ne' notes.xml ne' le tre copie di backup si leggono: ultimo
            // tentativo con l'archivio giornaliero, dal piu' recente al piu' vecchio
            string[] arch = Directory.GetFiles(Folder, DayArchivePattern);
            System.Array.Sort(arch, delegate(string a, string b)
            {
                return string.Compare(Path.GetFileName(b), Path.GetFileName(a), StringComparison.Ordinal);
            });
            foreach (string a in arch)
            {
                if (!IsSaneXml(a)) { Dbg("  archivio " + Path.GetFileName(a) + ": illeggibile"); continue; }
                if (!TryLoadFrom(a)) { Pending.Clear(); continue; }
                QuarantineBroken(FilePath);
                _loadFailed = true;
                Dbg("Load: note recuperate dall'archivio " + Path.GetFileName(a) + " = " + Pending.Count);
                LoadProblem =
                    "Il file delle note (" + Path.GetFileName(FilePath) + ") era danneggiato e le tre copie\n" +
                    "di backup non erano utilizzabili: ho ricaricato i biglietti dalla copia\n" +
                    "dell'archivio giornaliero " + Path.GetFileName(a) + ".\n" +
                    "\n\nIl file danneggiato e' stato messo da parte nella cartella\n" + Folder + "\n" +
                    "(nome notes.xml.corrotto-...): guardalo tu prima di cancellarlo.\n" +
                    "\n\nFinche' non c'e' nessun biglietto aperto, notes.xml non viene riscritto.";
                return;
            }

            QuarantineBroken(FilePath);
            _loadFailed = true;
            Dbg("Load: nessuna copia di backup ne' archivio giornaliero utilizzabile");
            LoadProblem =
                "Il file delle note (" + Path.GetFileName(FilePath) + ") era danneggiato e nessuna delle tre\n" +
                "copie di backup, tanto meno l'archivio giornaliero, era utilizzabile: i biglietti\n" +
                "non sono stati caricati.\n" +
                "\n\nIl file danneggiato e' stato messo da parte nella cartella\n" + Folder + "\n" +
                "(nome notes.xml.corrotto-...), cosi' si puo' ancora provare a recuperarlo.\n" +
                "Nella stessa cartella ci sono anche i notes_giorno-AAAAMMGG.xml: se uno contiene\n" +
                "i biglietti perduti lo si puo' aprire con un editor di testo.\n" +
                "\n\nFinche' non c'e' nessun biglietto aperto notes.xml non viene riscritto, per non\n" +
                "cancellare nulla di quello che potrebbe ancora essere recuperabile.";
        }

        /// <summary>Se la casella "Mantieni la trasparenza al riavvio" e'
        /// spenta, al caricamento la trasparenza delle nuove finestre torna al
        /// valore predefinito (100% opaca): la scelta vale solo per la sessione
        /// in corso. Se la casella e' accesa il valore salvato viene tenuto.</summary>
        private static void ApplyTraspPersist()
        {
            if (!Settings.TraspPersist) Settings.Global.Opacity = 1.0;
        }

        /// <summary>Legge dal file delle note SOLO le impostazioni globali, da
        /// usare prima di creare il menu della tray bar cosi' le spunte sono
        /// quelle scelte l'ultima volta. Non tocca le note e non scrive nulla.
        /// </summary>
        public static void PeekSettings()
        {
            try
            {
                if (!File.Exists(FilePath)) return;
                var root = XDocument.Load(FilePath).Root;
                if (root == null) return;
                var gs = root.Element("settings");
                if (gs != null) ReadInto(Settings.Global, gs);
                Settings.Snap = (int?)root.Attribute("snap") != 0;
                Settings.AllDesktops = (int?)root.Attribute("alldesktops") != 0;
                Settings.DebugLog = (int?)root.Attribute("debuglog") != 0;
                Settings.TraspPersist = (int?)root.Attribute("trasppersist") != 0;
                ApplyTraspPersist();
            }
            catch (Exception ex) { DbgAlways("PeekSettings: " + ex.Message); }
        }

        /// <summary>Legge un file di note (quello definitivo o una copia di backup)
        /// e mette i biglietti in Pending. False solo se il file non si legge
        /// proprio o se un singolo biglietto e' illeggibile.</summary>
        private static bool TryLoadFrom(string path)
        {
            try
            {
                var root = XDocument.Load(path).Root;
                if (root == null) { Dbg("Load: radice nulla"); return false; }
                Dbg("Load: elementi note = " + System.Linq.Enumerable.Count(root.Elements("note")));

                var gs = root.Element("settings");
                if (gs != null) ReadInto(Settings.Global, gs);
                Settings.Snap = (int?)root.Attribute("snap") != 0;   // mancante = attivo
                Settings.AllDesktops = (int?)root.Attribute("alldesktops") != 0;   // mancante = attivo
                Settings.DebugLog = (int?)root.Attribute("debuglog") != 0;         // mancante = attivo
                Settings.TraspPersist = (int?)root.Attribute("trasppersist") != 0;   // mancante = attivo
                ApplyTraspPersist();

                foreach (var el in root.Elements("note"))
                {
                    var d = ReadNote(el);
                    if (d == null) throw new InvalidDataException("Biglietto illeggibile in " + path);
                    Pending.Add(d);
                }
                Dbg("Load: Pending = " + Pending.Count);
                return true;
            }
            catch (Exception ex) { Dbg("Load: " + ex); return false; }
        }

        public static void SaveAll()
        {
            if (RestoreInProgress || RestoreFault) return;
            try
            {
                // Se il file delle note non era leggibile e in memoria non c'e'
                // nessun biglietto, salvare significherebbe cancellare del testo
                // che non si e' potuto leggere: il file non viene toccato.
                if (_loadFailed && OpenNotes.Count == 0 && Pending.Count == 0)
                {
                    Dbg("SaveAll: bloccato (file non letto e nessun biglietto aperto): notes.xml non viene toccato");
                    return;
                }
                var root = new XElement("postitnotes",
                    new XAttribute("snap", Settings.Snap ? 1 : 0),
                    new XAttribute("alldesktops", Settings.AllDesktops ? 1 : 0),
                    new XAttribute("debuglog", Settings.DebugLog ? 1 : 0),
                    new XAttribute("trasppersist", Settings.TraspPersist ? 1 : 0),
                    Elem("settings", Settings.Global));
                foreach (StickyNote n in new List<StickyNote>(OpenNotes))
                    root.Add(NoteElem(n.Snapshot()));
                Directory.CreateDirectory(Folder);
                MaybeBackup();          // prima di sovrascrivere: la copia precedente in .bak
                WriteAtomic(new XDocument(root), FilePath);
                _loadFailed = false;    // d'ora in poi il file rispecchia le note in memoria
                ArchiveDay();           // la copia del giorno, presa dal file appena scritto
            }
            catch (Exception ex) { Dbg("SaveAll: " + ex.Message); }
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
            var pc = Palette.All.FirstOrDefault(c => c.Name == (string)el.Attribute("color"));
            if (pc != null) s.Color = pc;
            double op;
            if (double.TryParse((string)el.Attribute("opacity"), NumberStyles.Float, CultureInfo.InvariantCulture, out op))
                s.Opacity = Math.Max(0.1, Math.Min(1.0, op));
            string fam = (string)el.Attribute("family");
            if (!string.IsNullOrEmpty(fam)) s.FontFamily = fam;
            float sz;
            if (float.TryParse((string)el.Attribute("size"), NumberStyles.Float, CultureInfo.InvariantCulture, out sz) && sz >= 6 && sz <= 72)
                s.FontSize = sz;
            s.Bold = (int?)el.Attribute("bold") == 1;
            s.Italic = (int?)el.Attribute("italic") == 1;
            s.Title = (string)el.Attribute("title") ?? "";
            s.TitleBold = (int?)el.Attribute("titlebold") == 1;
            s.AutoFit = (int?)el.Attribute("autofit") != 0;   // mancante = attivo
            s.OnTop = (int?)el.Attribute("topmost") == 1;     // mancante = finestra normale
        }
    }

    /// <summary>
    /// Avvio automatico dell'app con Windows: chiave "PostItNote" nella
    /// Run di HKCU (per-utente, non servono diritti di amministratore).
    /// </summary>
    static class AutoStart
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        public static bool IsEnabled()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(RunKey, false))
                    return k != null && k.GetValue("PostItNote") != null;
            }
            catch (Exception ex) { Store.Dbg("autostart: lettura registro non riuscita: " + ex.Message); return false; }
        }

        public static void Set(bool on)
        {
            try
            {
                using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (k == null) return;
                    if (on) k.SetValue("PostItNote", "\"" + Application.ExecutablePath + "\"");
                    else if (k.GetValue("PostItNote") != null) k.DeleteValue("PostItNote");
                }
            }
            catch (Exception ex) { Store.Dbg("autostart: scrittura registro non riuscita: " + ex.Message); }
        }
    }
}
