// Multisim 14.2 for Mac: corrects what goes wrong with Multisim in Wine
//
// Copyright (C) 2026  the Multisim 14.2 for Mac contributors
// GNU General Public License, version 3 or later. See the LICENSE file.
//
// setup.sh compiles this into Multisim's folder. Multisim uses .NET, and .NET
// loads a class like this one at the start if two environment variables name it.
// The app sets them. NI's own files are not changed.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Policy;
using System.Text;
using System.Windows.Forms;

public sealed class MultisimFixes : AppDomainManager
{
    const int WH_CBT = 5, HCBT_CREATEWND = 3, HCBT_DESTROYWND = 4, HCBT_ACTIVATE = 5;
    const int GWL_WNDPROC = -4, GWL_ID = -12, GWL_STYLE = -16, WS_CHILD = 0x40000000;
    const uint WM_PAINT = 0x0F, WM_ERASEBKGND = 0x14, WM_NCDESTROY = 0x82, WM_NCCALCSIZE = 0x83;
    const uint WM_CTLCOLORDLG = 0x136, WM_MDIGETACTIVE = 0x229, WM_PRINT = 0x317, WM_IDLEUPDATECMDUI = 0x363;
    const int PRF_NONCLIENT = 2, PRF_CLIENT = 4;
    const uint RDW_INVALIDATE = 0x01, RDW_VALIDATE = 0x08, RDW_NOCHILDREN = 0x40;
    const uint GW_HWNDNEXT = 2, GW_CHILD = 5;
    const int COLOR_BTNFACE = 15, RGN_OR = 2, NULLREGION = 1;
    const uint OBJ_MEMDC = 10, PAGE_READWRITE = 4, ETO_GLYPH_INDEX = 0x10;
    const int CREATE_PARENT = 12; // in Windows' CREATESTRUCT
    const int WINDOW = 0x20, MENU_COUNT = 0x648, LOAD_STATE = 0x1F8; // where NI's menu bar keeps these

    // These are called from outside .NET, which does not count as using them.
    static readonly HookProc hookProc = OnHook;
    static readonly WindowProc dialogProc = OnDialogMessage;
    static readonly UpdateProc updateProc = OnUpdate;
    static readonly IdleProc idleProc = OnIdle;
    static readonly TimerProc wakeProc = OnWake;
    static readonly CommandProc commandProc = OnCommand, controllerProc = OnController;
    static readonly BarProc barProc = OnRestoreButtons;
    static readonly TextProc textProc = OnText;
    static readonly TimerProc menuProc = OnMenuTimer;
    static readonly LoadProc loadProc = OnLoadMenus;
    static readonly FreeProc freeProc = OnFree;
    static readonly TimerProc releaseProc = OnRelease;

    static readonly Dictionary<IntPtr, IntPtr> dialogs = new Dictionary<IntPtr, IntPtr>(); // window, its own procedure
    static IntPtr hook, menuShadows, menuAnimation;
    static IntPtr mainWindow, menuBar;

    static TextProc drawText; // these are Wine's, MFC's and NI's own
    static UpdateProc updateAll;
    static IdleProc idle;
    static CommandProc send, addController;
    static BarProc restoreButtons;
    static LoadProc loadMenus;
    static FreeProc free;
    static IntPtr freePlace;
    static readonly List<IntPtr> kept = new List<IntPtr>(); // memory
    static bool keeping;
    static readonly Dictionary<IntPtr, IntPtr> replaced = new Dictionary<IntPtr, IntPtr>(); // place, what was there
    static readonly Dictionary<IntPtr, int> nextUpdate = new Dictionary<IntPtr, int>(); // window, not before
    static bool circuitRan, mathReplaced, toleranceSet, hasController, nextHasController;
    static int circuitTime;
    static IntPtr wake;

    public override void InitializeNewDomain(AppDomainSetup setup)
    {
        try { Start(); KeepSettingsDate(setup.ApplicationBase); }
        catch (Exception error) { Console.Error.WriteLine("multisim-fixes: " + error); }
    }

    // A new domain would look for this file in a folder of its own. .NET's class
    // does nothing and is always there.
    public override AppDomain CreateDomain(string name, Evidence evidence, AppDomainSetup setup)
    {
        setup = setup ?? new AppDomainSetup();
        setup.AppDomainManagerAssembly = typeof(AppDomainManager).Assembly.FullName;
        setup.AppDomainManagerType = typeof(AppDomainManager).FullName;
        return base.CreateDomain(name, evidence, setup);
    }

    static void Start()
    {
        // Programs that Multisim starts get its environment, but do not have this file.
        Environment.SetEnvironmentVariable("APPDOMAIN_MANAGER_ASM", null);
        Environment.SetEnvironmentVariable("APPDOMAIN_MANAGER_TYPE", null);
        hook = SetWindowsHookEx(WH_CBT, hookProc, IntPtr.Zero, GetCurrentThreadId());
        AppDomain.CurrentDomain.ProcessExit += delegate { Stop(); };
    }

    // No window may call this class any more when .NET has shut down.
    static void Stop()
    {
        UnhookWindowsHookEx(hook);
        foreach (KeyValuePair<IntPtr, IntPtr> place in replaced) Write(place.Key, place.Value);
        if (wake != IntPtr.Zero) KillTimer(IntPtr.Zero, wake);
        foreach (KeyValuePair<IntPtr, IntPtr> dialog in new Dictionary<IntPtr, IntPtr>(dialogs))
            SetWindowLong(dialog.Key, GWL_WNDPROC, dialog.Value);
    }

    static IntPtr OnHook(int code, IntPtr window, IntPtr data)
    {
        if (code == HCBT_CREATEWND)
        {
            KeepMenusPlain();
            LimitUpdates();
            UseFastMath();
            ImproveSettings();
            KeepMenuBarWhole();
            HideLineEnds();
            string kind = ClassOf(window);
            if (kind == "#32770") // a dialog
                dialogs[window] = SetWindowLong(window, GWL_WNDPROC, Marshal.GetFunctionPointerForDelegate(dialogProc));
            else if (kind == "WindowsForms10.") // and so on, a part of a window made with .NET
                FitPicture(Marshal.ReadIntPtr(Marshal.ReadIntPtr(data), CREATE_PARENT));
        }
        else if (code == HCBT_DESTROYWND && ClassOf(GetParent(window)) == "MDIClient") // a circuit
            KeepMemory();
        else if (code == HCBT_ACTIVATE && mainWindow == IntPtr.Zero && ClassOf(window) == "Multisim14.2")
        {
            mainWindow = window;
            SayReady();
        }
        return CallNextHookEx(hook, code, window, data);
    }

    static string ClassOf(IntPtr window)
    {
        StringBuilder name = new StringBuilder(16);
        GetClassName(window, name, name.Capacity);
        return name.ToString();
    }

    // NI's licence window took up to 15 seconds longer to appear. Two pictures are behind all of it,
    // both a little larger or smaller than their place. So they are scaled again for each of its
    // forty texts, buttons and borders, and in Wine that is slow. Scale them once, in the same way,
    // before the first of these is made. After that they are only copied.
    static void FitPicture(IntPtr window)
    {
        try
        {
            Control place = Control.FromHandle(window);
            if (place == null || place.BackgroundImage == null || place.BackgroundImageLayout != ImageLayout.Stretch) return;
            Image picture = place.BackgroundImage;
            Rectangle area = place.ClientRectangle;
            if (area.IsEmpty || (picture.Size == area.Size && picture.PixelFormat == PixelFormat.Format32bppPArgb)) return;
            Bitmap scaled = new Bitmap(area.Width, area.Height, PixelFormat.Format32bppPArgb);
            using (Graphics canvas = Graphics.FromImage(scaled))
            using (ImageAttributes edges = new ImageAttributes())
            {
                edges.SetWrapMode(System.Drawing.Drawing2D.WrapMode.TileFlipXY);
                canvas.DrawImage(picture, area, 0, 0, picture.Width, picture.Height, GraphicsUnit.Pixel, edges);
            }
            place.BackgroundImage = scaled;
        }
        catch (Exception error) { Console.Error.WriteLine("multisim-fixes: " + error); }
    }

    // Multisim only takes further circuits once its main window is there, which is
    // after the licence window. The app waits for this file before it sends any.
    static void SayReady()
    {
        try { File.WriteAllText(@"C:\windows\temp\multisim-ready", ""); }
        catch (Exception error) { Console.Error.WriteLine("multisim-fixes: " + error); }
    }

    static IntPtr OnDialogMessage(IntPtr window, uint message, IntPtr w, IntPtr l)
    {
        IntPtr own;
        if (!dialogs.TryGetValue(window, out own)) return DefWindowProc(window, message, w, l);
        switch (message)
        {
            case WM_NCCALCSIZE:
                RemoveFalseMenu(window);
                break;
            case WM_PAINT:
                KeepFrames(window);
                break;
            case WM_ERASEBKGND:
                FillBackground(window, w);
                break;
            case WM_PRINT:
                if (((int)l & (PRF_NONCLIENT | PRF_CLIENT)) != (PRF_NONCLIENT | PRF_CLIENT)) break;
                POINT origin = MoveInsideFrame(window, w);
                IntPtr result = CallWindowProc(own, window, message, w, l);
                SetViewportOrgEx(w, origin.X, origin.Y, IntPtr.Zero);
                return result;
            case WM_NCDESTROY:
                dialogs.Remove(window);
                SetWindowLong(window, GWL_WNDPROC, own);
                break;
        }
        return CallWindowProc(own, window, message, w, l);
    }

    // A circuit that slows down or stands still. While it runs, Multisim updates all of its
    // buttons and windows as soon as 20 ms have passed since the last update began, and once
    // more for every new time in the status bar. In Wine an update means hundreds of questions
    // to another process. If that takes longer than 20 ms, the next one is due at once and
    // nothing is left for the circuit. A few updates a second are enough.
    static void LimitUpdates()
    {
        IntPtr tools = GetModuleHandle("SHARUTIL.dll");
        if (updateAll != null || tools == IntPtr.Zero) return;
        IntPtr update = PlaceOf(tools, "mfc140u.dll", "13106"); // CWnd::SendMessageToDescendants
        IntPtr atIdle = PlaceOf(GetModuleHandle(null), "mfc140u.dll", "10433"); // CWinApp::OnIdle
        if (update == IntPtr.Zero || atIdle == IntPtr.Zero) return;
        updateAll = (UpdateProc)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(update), typeof(UpdateProc));
        idle = (IdleProc)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(atIdle), typeof(IdleProc));
        Replace(update, Marshal.GetFunctionPointerForDelegate(updateProc));
        Replace(atIdle, Marshal.GetFunctionPointerForDelegate(idleProc));
    }

    // Analog circuits that crawl, above all with Rosetta. The equations of diodes and
    // transistors are full of pow, exp and log. Wine's versions of these use old processor
    // instructions that Rosetta has to imitate, which takes about ten times as long as
    // Microsoft's versions. .NET brought those along, so the circuit engine gets them.
    static void UseFastMath()
    {
        IntPtr engine = GetModuleHandle("SPICEIFS.dll"), fast = GetModuleHandle("ucrtbase_clr0400.dll");
        if (mathReplaced || engine == IntPtr.Zero || fast == IntPtr.Zero) return;
        mathReplaced = true;
        foreach (KeyValuePair<string, IntPtr> place in PlacesOf(engine, "api-ms-win-crt-math-l1-1-0.dll"))
        {
            IntPtr address = GetProcAddress(fast, place.Key);
            if (address != IntPtr.Zero) Replace(place.Value, address);
        }
    }

    // Multisim talks to the engine in text. For every run it sends the circuit's settings one by
    // one, and then the analysis. An interactive one follows the clock ("throttle") or has no end,
    // which is 1e30 seconds. Two of these settings make circuits stand still or crawl.
    static void ImproveSettings()
    {
        IntPtr sender = GetModuleHandle("SpiceifsSch.dll");
        if (send != null || sender == IntPtr.Zero) return;
        IntPtr command = PlaceOf(sender, "SPICEIFS.dll", "?ExecuteShellCmd@CXSpiceSimInterface@xspiceif@@QAEHPB_W@Z");
        IntPtr controller = PlaceOf(sender, "SPICEIFS.dll", "?MCUInit@CXSpiceSimInterface@xspiceif@@QAEHAAVCXSpiceSimMCUInit@2@@Z");
        if (command == IntPtr.Zero || controller == IntPtr.Zero) return;
        send = (CommandProc)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(command), typeof(CommandProc));
        addController = (CommandProc)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(controller), typeof(CommandProc));
        Replace(command, Marshal.GetFunctionPointerForDelegate(commandProc));
        Replace(controller, Marshal.GetFunctionPointerForDelegate(controllerProc));
    }

    // Before a circuit is sent, this is called for every 8051 or PIC in it.
    static int OnController(IntPtr engine, IntPtr controller)
    {
        nextHasController = true;
        return addController(engine, controller);
    }

    static int OnCommand(IntPtr engine, IntPtr command)
    {
        string text = Marshal.PtrToStringUni(command) ?? "";
        if (text == "set reset-options") toleranceSet = false;
        else if (text.StartsWith("set abstol ")) toleranceSet = true;
        else if (text.StartsWith("source "))
        {
            hasController = nextHasController;
            nextHasController = false;
        }
        else if (text.StartsWith("tran ") && (text.EndsWith(" throttle") || text.Contains(" 1000000000000000019884624838656 ")))
        {
            // LEDs that freeze a circuit for a minute or two when a switch is flipped while all of
            // them are off. Rounding errors make the currents of eight equal LEDs jump by two
            // trillionths of an ampere together. The engine wants to be exact to one, tries in vain
            // and takes ever smaller steps. Multisim has a setting for this, ABSTOL, and NI's manual
            // says that many circuits do not need the default of 1e-12.
            if (!toleranceSet) Send(engine, "set abstol = 1e-10");
            // 8051 and PIC circuits that take minutes for a second. The engine must not take larger
            // steps than TMAX. If the user leaves it at "Determine automatically", the engine goes by
            // the signal sources in the circuit, and without any it uses what is written here: 10
            // microseconds. A microcontroller does not need that, NI's own samples have 0.2 seconds.
            if (hasController && text.Contains(" auto_tmax")) return Send(engine, text.Replace(" 1e-05 ", " 0.01 "));
        }
        return send(engine, command);
    }

    static int Send(IntPtr engine, string text)
    {
        IntPtr command = Marshal.StringToHGlobalUni(text);
        int result = send(engine, command);
        Marshal.FreeHGlobal(command);
        return result;
    }

    // A program file has a table with a place for every function that it uses from another file.
    // The functions have names, only those of MFC have numbers.
    static IEnumerable<KeyValuePair<string, IntPtr>> PlacesOf(IntPtr file, string library)
    {
        int entry = Marshal.ReadInt32(file, Marshal.ReadInt32(file, 0x3C) + 0x80);
        for (int name; (name = Marshal.ReadInt32(file, entry + 12)) != 0; entry += 20)
        {
            if (!library.Equals(Marshal.PtrToStringAnsi(file + name), StringComparison.OrdinalIgnoreCase)) continue;
            int functions = Marshal.ReadInt32(file, entry), places = Marshal.ReadInt32(file, entry + 16);
            for (int at = 0, function; (function = Marshal.ReadInt32(file, functions + at)) != 0; at += 4)
                yield return new KeyValuePair<string, IntPtr>(
                    function < 0 ? (function & 0xFFFF).ToString() : Marshal.PtrToStringAnsi(file + function + 2), file + places + at);
        }
    }

    static IntPtr PlaceOf(IntPtr file, string library, string function)
    {
        foreach (KeyValuePair<string, IntPtr> place in PlacesOf(file, library))
            if (place.Key == function) return place.Value;
        return IntPtr.Zero;
    }

    static void Replace(IntPtr place, IntPtr address)
    {
        replaced[place] = Marshal.ReadIntPtr(place);
        Write(place, address);
    }

    static void Write(IntPtr place, IntPtr address)
    {
        uint before;
        if (!VirtualProtect(place, (IntPtr)IntPtr.Size, PAGE_READWRITE, out before)) return;
        Marshal.WriteIntPtr(place, address);
        VirtualProtect(place, (IntPtr)IntPtr.Size, before, out before);
    }

    static void OnUpdate(IntPtr window, uint message, IntPtr w, IntPtr l, int deep, int known)
    {
        int next;
        if (message == WM_IDLEUPDATECMDUI) // SHARUTIL.dll only sends this one while a circuit runs
        {
            circuitRan = true;
            circuitTime = Environment.TickCount;
            if (nextUpdate.TryGetValue(window, out next) && next - circuitTime > 0) return;
        }
        updateAll(window, message, w, l, deep, known);
        if (message != WM_IDLEUPDATECMDUI) return;
        int end = Environment.TickCount;
        nextUpdate[window] = end + Math.Max(200, 5 * (end - circuitTime));
        circuitTime = end;
    }

    // Multisim calls this itself for every new time in the status bar. The update above shows
    // it as well. The timer is for the end of the circuit: with it, the next idle time comes
    // even if nobody touches the mouse.
    static int OnIdle(IntPtr app, int count)
    {
        if (!circuitRan || Environment.TickCount - circuitTime > 300) return idle(app, count);
        if (wake == IntPtr.Zero) wake = SetTimer(IntPtr.Zero, IntPtr.Zero, 300, wakeProc);
        return 0;
    }

    static void OnWake(IntPtr window, uint message, IntPtr id, uint time)
    {
        KillTimer(IntPtr.Zero, id);
        wake = IntPtr.Zero;
    }

    // Small boxes in texts, above all in NI's samples and in the messages about a simulation. These
    // texts have line ends in odd places. The fonts of Windows show a gap for them, the ones that
    // Wine takes from the Mac have nothing for them and show a box. So draw a space instead.
    static void HideLineEnds()
    {
        if (drawText != null) return;
        IntPtr place = PlaceOf(GetModuleHandle("gdi32.dll"), "win32u.dll", "NtGdiExtTextOutW");
        if (place == IntPtr.Zero) return;
        drawText = (TextProc)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(place), typeof(TextProc));
        Replace(place, Marshal.GetFunctionPointerForDelegate(textProc));
    }

    static int OnText(IntPtr dc, int x, int y, uint options, IntPtr edges, IntPtr text, int length, IntPtr widths, uint codePage)
    {
        int at = 0;
        if ((options & ETO_GLYPH_INDEX) == 0) while (at < length && (ushort)Marshal.ReadInt16(text, 2 * at) >= ' ') at++;
        else at = length;
        if (at == length) return drawText(dc, x, y, options, edges, text, length, widths, codePage);
        IntPtr copy = Marshal.AllocHGlobal(2 * length);
        for (int i = 0; i < length; i++)
        {
            short letter = Marshal.ReadInt16(text, 2 * i);
            Marshal.WriteInt16(copy, 2 * i, (ushort)letter < ' ' ? (short)' ' : letter);
        }
        int result = drawText(dc, x, y, options, edges, copy, length, widths, codePage);
        Marshal.FreeHGlobal(copy);
        return result;
    }

    // Black edges, and a black flash when a menu opens: a menu's shadow and its
    // fading in are mixed with what is behind the menu, and Wine sees only black
    // there. Multisim turns both on again when it loads its settings, so this is
    // done before every new window.
    static void KeepMenusPlain()
    {
        if (menuShadows == IntPtr.Zero || menuAnimation == IntPtr.Zero)
        {
            IntPtr library = GetModuleHandle("BCGControlBar.dll");
            if (library == IntPtr.Zero) return;
            menuShadows = GetProcAddress(library, "?m_bMenuShadows@CBCGMenuBar@@1HA");
            menuAnimation = GetProcAddress(library, "?m_AnimationType@CBCGPopupMenu@@1W4ANIMATION_TYPE@1@A");
            if (menuShadows == IntPtr.Zero || menuAnimation == IntPtr.Zero) return;
        }
        Marshal.WriteInt32(menuShadows, 0);
        Marshal.WriteInt32(menuAnimation, 0);
    }

    // An error message, and then a window without menus, when the last open circuit is closed.
    // Multisim loads the menu bar for "nothing open" and puts the three window buttons of the
    // maximized circuit back into it. In Wine that circuit is already gone by then: no buttons
    // are added, but the menu bar counts them all the same. Without a circuit, leave them out.
    static void KeepMenuBarWhole()
    {
        IntPtr bars = GetModuleHandle("UTControlBar.dll");
        if (restoreButtons != null || bars == IntPtr.Zero) return;
        IntPtr place = PlaceOf(bars, "BCGControlBar.dll", "?RestoreMaximizeMode@CBCGMenuBar@@IAEXXZ");
        if (place == IntPtr.Zero) return;
        restoreButtons = (BarProc)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(place), typeof(BarProc));
        Replace(place, Marshal.GetFunctionPointerForDelegate(barProc));
    }

    static void OnRestoreButtons(IntPtr bar)
    {
        if (HasOpenCircuit()) { restoreButtons(bar); return; }
        menuBar = bar;
        SetTimer(IntPtr.Zero, IntPtr.Zero, 1, menuProc); // when Multisim is done with the menu bar
    }

    static bool HasOpenCircuit()
    {
        IntPtr circuits = FindWindowEx(mainWindow, IntPtr.Zero, "MDIClient", null);
        return circuits == IntPtr.Zero || SendMessage(circuits, WM_MDIGETACTIVE, IntPtr.Zero, IntPtr.Zero) != IntPtr.Zero;
    }

    // Multisim ends with an error, now and then, when a circuit is closed. Two parts of NI's code
    // go on using the circuit and its window after these were deleted. In Windows their memory
    // usually still has the same contents then, Wine writes its own notes into it. So while a
    // circuit is closed, only collect what MFC gives back, and do that when Multisim is done.
    static void KeepMemory()
    {
        if (keeping) return;
        if (free == null)
        {
            freePlace = PlaceOf(GetModuleHandle("mfc140u.dll"), "api-ms-win-crt-heap-l1-1-0.dll", "free");
            if (freePlace == IntPtr.Zero) return;
            free = (FreeProc)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(freePlace), typeof(FreeProc));
        }
        keeping = SetTimer(IntPtr.Zero, IntPtr.Zero, 1, releaseProc) != IntPtr.Zero;
        if (keeping) Replace(freePlace, Marshal.GetFunctionPointerForDelegate(freeProc));
    }

    static void OnFree(IntPtr memory)
    {
        if (memory != IntPtr.Zero) lock (kept) kept.Add(memory);
    }

    static void OnRelease(IntPtr window, uint message, IntPtr id, uint time)
    {
        KillTimer(IntPtr.Zero, id);
        Write(freePlace, replaced[freePlace]);
        keeping = false;
        IntPtr[] all;
        lock (kept)
        {
            all = kept.ToArray();
            kept.Clear();
        }
        foreach (IntPtr memory in all) free(memory);
    }

    // Where the menu bar went wrong before, Multisim has saved it without its menus. Its own
    // reset, the one in Options > Customize, reads the original ones from NI's settings file, but
    // looks for them under the wrong number.
    static void OnMenuTimer(IntPtr window, uint message, IntPtr id, uint time)
    {
        KillTimer(IntPtr.Zero, id);
        IntPtr reset = GetProcAddress(GetModuleHandle("UTControlBar.dll"), "?RestoreOriginalstate@CUTMenuBar@@UAEHXZ");
        if (reset == IntPtr.Zero || HasOpenCircuit() || Marshal.ReadInt32(menuBar, MENU_COUNT) != 0) return;
        IntPtr load = Marshal.ReadIntPtr(menuBar) + LOAD_STATE, own = Marshal.ReadIntPtr(load);
        loadMenus = (LoadProc)Marshal.GetDelegateForFunctionPointer(own, typeof(LoadProc));
        Write(load, Marshal.GetFunctionPointerForDelegate(loadProc));
        ((BarProc)Marshal.GetDelegateForFunctionPointer(reset, typeof(BarProc)))(menuBar);
        Write(load, own);
        RedrawWindow(Marshal.ReadIntPtr(menuBar, WINDOW), IntPtr.Zero, IntPtr.Zero, RDW_INVALIDATE);
    }

    static int OnLoadMenus(IntPtr bar, IntPtr profile, int number, uint id)
    {
        return loadMenus(bar, profile, 192, id);
    }

    // That reset also writes NI's settings file again, unchanged but with a new date. At the next
    // start Multisim would ask whether to replace the user's settings with this "newer" file. So
    // give it back the date that NI's other settings files have.
    static void KeepSettingsDate(string folder)
    {
        string[] files = Directory.GetFiles(Path.Combine(folder, "config"), "default_ms_*.ewcfg");
        DateTime oldest = DateTime.MaxValue;
        foreach (string file in files) if (File.GetLastWriteTimeUtc(file) < oldest) oldest = File.GetLastWriteTimeUtc(file);
        foreach (string file in files) if (File.GetLastWriteTimeUtc(file) > oldest) File.SetLastWriteTimeUtc(file, oldest);
    }

    // The choice of a gate (A, B, C, D) was missing for chips that have several:
    // Multisim gives that dialog a number. Windows ignores it, but Wine takes it
    // for a menu and makes room for a menu bar. Real menus have larger numbers.
    static void RemoveFalseMenu(IntPtr window)
    {
        if (((int)GetWindowLong(window, GWL_STYLE) & WS_CHILD) != 0) return;
        uint menu = (uint)GetWindowLong(window, GWL_ID);
        if (menu != 0 && menu <= 0xFFFF) SetWindowLong(window, GWL_ID, IntPtr.Zero);
    }

    // Multisim's dialogs draw themselves into a picture first, as large as the
    // window with its frame, and then copy that to the screen. Three things go
    // wrong in Wine.

    // Black strips on the right and at the bottom: Wine only fills a part that is
    // as large as the inside of the window.
    static void FillBackground(IntPtr window, IntPtr dc)
    {
        RECT all;
        if (GetObjectType(dc) != OBJ_MEMDC || GetClipBox(dc, out all) <= NULLREGION) return;
        IntPtr brush = SendMessage(window, WM_CTLCOLORDLG, dc, window);
        FillRect(dc, ref all, brush != IntPtr.Zero ? brush : GetSysColorBrush(COLOR_BTNFACE));
    }

    // Buttons shown twice and text out of place: Wine draws the contents into the
    // corner of the picture, as if there were no frame.
    static POINT MoveInsideFrame(IntPtr window, IntPtr dc)
    {
        RECT frame;
        POINT inside = new POINT(), old;
        GetWindowRect(window, out frame);
        ClientToScreen(window, ref inside);
        OffsetViewportOrgEx(dc, inside.X - frame.Left, inside.Y - frame.Top, out old);
        return old;
    }

    // Lists without a frame or scroll bar: the picture covers them. Windows draws
    // them again afterwards, Wine does not, so leave these places out.
    static void KeepFrames(IntPtr window)
    {
        POINT origin = new POINT();
        IntPtr places = IntPtr.Zero;
        ClientToScreen(window, ref origin);
        for (IntPtr child = GetWindow(window, GW_CHILD); child != IntPtr.Zero; child = GetWindow(child, GW_HWNDNEXT))
        {
            RECT outside, inside;
            if (!IsWindowVisible(child) || !GetWindowRect(child, out outside) || !GetClientRect(child, out inside)) continue;
            if (outside.Right - outside.Left == inside.Right && outside.Bottom - outside.Top == inside.Bottom) continue;
            IntPtr place = CreateRectRgn(outside.Left - origin.X, outside.Top - origin.Y, outside.Right - origin.X, outside.Bottom - origin.Y);
            if (places == IntPtr.Zero)
            {
                places = place;
                continue;
            }
            CombineRgn(places, places, place, RGN_OR);
            DeleteObject(place);
        }
        if (places == IntPtr.Zero) return;
        RedrawWindow(window, IntPtr.Zero, places, RDW_VALIDATE | RDW_NOCHILDREN);
        DeleteObject(places);
    }

    [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
    delegate IntPtr HookProc(int code, IntPtr w, IntPtr l);
    delegate IntPtr WindowProc(IntPtr window, uint message, IntPtr w, IntPtr l);
    delegate int TextProc(IntPtr dc, int x, int y, uint options, IntPtr edges, IntPtr text, int length, IntPtr widths, uint codePage);
    delegate void UpdateProc(IntPtr window, uint message, IntPtr w, IntPtr l, int deep, int known);
    [UnmanagedFunctionPointer(CallingConvention.ThisCall)] delegate int IdleProc(IntPtr app, int count);
    [UnmanagedFunctionPointer(CallingConvention.ThisCall)] delegate int CommandProc(IntPtr engine, IntPtr command);
    [UnmanagedFunctionPointer(CallingConvention.ThisCall)] delegate void BarProc(IntPtr bar);
    [UnmanagedFunctionPointer(CallingConvention.ThisCall)] delegate int LoadProc(IntPtr bar, IntPtr profile, int number, uint id);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] delegate void FreeProc(IntPtr memory);
    delegate void TimerProc(IntPtr window, uint message, IntPtr id, uint time);

    [DllImport("kernel32")] static extern uint GetCurrentThreadId();
    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);
    [DllImport("kernel32", CharSet = CharSet.Ansi)] static extern IntPtr GetProcAddress(IntPtr library, string name);
    [DllImport("kernel32")] static extern bool VirtualProtect(IntPtr place, IntPtr size, uint protection, out uint before);
    [DllImport("user32")] static extern IntPtr SetWindowsHookEx(int kind, HookProc hook, IntPtr library, uint thread);
    [DllImport("user32")] static extern bool UnhookWindowsHookEx(IntPtr hook);
    [DllImport("user32")] static extern IntPtr SetTimer(IntPtr window, IntPtr id, uint after, TimerProc call);
    [DllImport("user32")] static extern bool KillTimer(IntPtr window, IntPtr id);
    [DllImport("user32")] static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr w, IntPtr l);
    [DllImport("user32", EntryPoint = "GetWindowLongW")] static extern IntPtr GetWindowLong(IntPtr window, int index);
    [DllImport("user32", EntryPoint = "SetWindowLongW")] static extern IntPtr SetWindowLong(IntPtr window, int index, IntPtr value);
    [DllImport("user32", EntryPoint = "CallWindowProcW")] static extern IntPtr CallWindowProc(IntPtr proc, IntPtr window, uint message, IntPtr w, IntPtr l);
    [DllImport("user32", EntryPoint = "DefWindowProcW")] static extern IntPtr DefWindowProc(IntPtr window, uint message, IntPtr w, IntPtr l);
    [DllImport("user32", EntryPoint = "SendMessageW")] static extern IntPtr SendMessage(IntPtr window, uint message, IntPtr w, IntPtr l);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr window, StringBuilder name, int size);
    [DllImport("user32")] static extern IntPtr GetParent(IntPtr window);
    [DllImport("user32")] static extern IntPtr GetWindow(IntPtr window, uint which);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string kind, string title);
    [DllImport("user32")] static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32")] static extern bool GetWindowRect(IntPtr window, out RECT rect);
    [DllImport("user32")] static extern bool GetClientRect(IntPtr window, out RECT rect);
    [DllImport("user32")] static extern bool ClientToScreen(IntPtr window, ref POINT point);
    [DllImport("user32")] static extern bool RedrawWindow(IntPtr window, IntPtr rect, IntPtr region, uint flags);
    [DllImport("user32")] static extern int FillRect(IntPtr dc, ref RECT rect, IntPtr brush);
    [DllImport("user32")] static extern IntPtr GetSysColorBrush(int color);
    [DllImport("gdi32")] static extern uint GetObjectType(IntPtr thing);
    [DllImport("gdi32")] static extern int GetClipBox(IntPtr dc, out RECT rect);
    [DllImport("gdi32")] static extern bool OffsetViewportOrgEx(IntPtr dc, int x, int y, out POINT old);
    [DllImport("gdi32")] static extern bool SetViewportOrgEx(IntPtr dc, int x, int y, IntPtr old);
    [DllImport("gdi32")] static extern IntPtr CreateRectRgn(int left, int top, int right, int bottom);
    [DllImport("gdi32")] static extern int CombineRgn(IntPtr to, IntPtr a, IntPtr b, int how);
    [DllImport("gdi32")] static extern bool DeleteObject(IntPtr thing);
}
