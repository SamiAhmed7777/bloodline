using System.Drawing;
using System.Runtime.InteropServices;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Bubble;

internal sealed class BrowserWindow : Form
{
    private const int MaxTabs = 12;
    private readonly TabControl tabs = new() { Dock = DockStyle.Fill, AccessibleName = "Browser tabs" };
    private readonly TextBox address = new() { Dock = DockStyle.Fill, AccessibleName = "Website address or search", Font = new("Segoe UI", 12), Margin = new(4, 8, 4, 4), MaxLength = 4096 };
    private readonly Label status = new() { Dock = DockStyle.Fill, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft, Padding = new(10, 0, 0, 0), AccessibleName = "Browser status" };
    private readonly Button back = MakeButton("Back"), forward = MakeButton("Forward"), reload = MakeButton("Reload"),
        home = MakeButton("Home"), go = MakeButton("Go"), add = MakeButton("New tab"), close = MakeButton("Close tab"), updates = MakeButton("Updates");
    private readonly UpdateService updater = new();
    private readonly System.Windows.Forms.Timer updateTimer = new() { Interval = 6 * 60 * 60 * 1000 };
    private readonly Dictionary<TabPage, WebView2> views = new();
    private readonly BookmarkStore bookmarks = new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "BubblePreview", "Shell", "bookmarks.json"));
    private readonly ToolStripMenuItem bookmarkMenu = new("Bookmarks");
    private readonly Label site = new() { Dock = DockStyle.Fill, AutoEllipsis = true, AccessibleName = "Current site and connection scheme",
        TextAlign = ContentAlignment.MiddleLeft, Padding = new(10, 0, 0, 0) };
    private readonly TableLayoutPanel findBar = new() { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 1, Margin = new(0), Visible = false, AccessibleName = "Find bar" };
    private readonly RowStyle findRow = new(SizeType.Absolute, 0);
    private readonly TextBox findBox = new() { Dock = DockStyle.Fill, AccessibleName = "Find in page", MaxLength = BrowserFeatures.MaxFindLength, Margin = new(4, 6, 4, 4) };
    private readonly Label findStatus = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, AccessibleName = "Find results" };
    private readonly Button findPrevious = MakeButton("Previous"), findNext = MakeButton("Next"), findClose = MakeButton("Close");
    private readonly ClosedTabStack closedTabs = new();
    private CoreWebView2Environment? environment;
    private bool starting, shuttingDown, findActive;
    private int findRequest;
    private WebView2? ActiveView => tabs.SelectedTab is { } page && views.TryGetValue(page, out var view) && !view.IsDisposed ? view : null;
    private CoreWebView2? ActiveCore => ActiveView?.CoreWebView2;

    public BrowserWindow()
    {
        Text = "Bubble — Windows preview";
        Font = new("Segoe UI", 10);
        Size = new(1180, 800);
        MinimumSize = new(760, 420);
        StartPosition = FormStartPosition.CenterScreen;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6, Padding = new(5), BackColor = SystemColors.Control };
        layout.ColumnStyles.Add(new(SizeType.Percent, 100));
        layout.RowStyles.Add(new(SizeType.Absolute, 30));
        layout.RowStyles.Add(new(SizeType.Absolute, 52));
        layout.RowStyles.Add(new(SizeType.Absolute, 26));
        layout.RowStyles.Add(findRow);
        layout.RowStyles.Add(new(SizeType.Percent, 100));
        layout.RowStyles.Add(new(SizeType.Absolute, 31));
        var bar = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 9, RowCount = 1, Margin = new(0) };
        foreach (var width in new[] { 68, 76, 76, 68 }) bar.ColumnStyles.Add(new(SizeType.Absolute, width));
        bar.ColumnStyles.Add(new(SizeType.Percent, 100));
        foreach (var width in new[] { 53, 86, 88, 86 }) bar.ColumnStyles.Add(new(SizeType.Absolute, width));
        bar.RowStyles.Add(new(SizeType.Percent, 100));
        Control[] items = [back, forward, reload, home, address, go, add, close, updates];
        for (var i = 0; i < items.Length; i++)
        {
            items[i].TabIndex = i;
            bar.Controls.Add(items[i], i, 0);
        }
        var menu = new MenuStrip { Dock = DockStyle.Fill, AccessibleName = "Browser menu" };
        var file = new ToolStripMenuItem("Browse");
        file.DropDownItems.Add("Open ChatGPT", null, (_, _) => { _ = AddTab(BrowserFeatures.ChatGptUrl); });
        file.DropDownItems.Add("New tab", null, (_, _) => { _ = AddTab(); });
        file.DropDownItems.Add("Close tab", null, (_, _) => CloseTab());
        file.DropDownItems.Add("Reopen closed tab (Ctrl + Shift + T)", null, (_, _) => ReopenClosedTab());
        var viewMenu = new ToolStripMenuItem("View");
        viewMenu.DropDownItems.Add("Find in page (Ctrl + F)", null, (_, _) => OpenFindBar());
        viewMenu.DropDownItems.Add("Zoom in (Ctrl + plus)", null, (_, _) => Zoom(1));
        viewMenu.DropDownItems.Add("Zoom out (Ctrl + minus)", null, (_, _) => Zoom(-1));
        viewMenu.DropDownItems.Add("Reset zoom (Ctrl + 0)", null, (_, _) => Zoom(0));
        menu.Items.AddRange(new ToolStripItem[] { file, bookmarkMenu, viewMenu });
        bookmarkMenu.DropDownOpening += (_, _) => BuildBookmarksMenu();
        BuildBookmarksMenu();
        findBar.ColumnStyles.Add(new(SizeType.Percent, 100));
        findBar.ColumnStyles.Add(new(SizeType.Absolute, 96));
        foreach (var width in new[] { 76, 68, 62 }) findBar.ColumnStyles.Add(new(SizeType.Absolute, width));
        findBar.RowStyles.Add(new(SizeType.Percent, 100));
        Control[] findItems = [findBox, findStatus, findPrevious, findNext, findClose];
        for (var i = 0; i < findItems.Length; i++)
        {
            findItems[i].TabIndex = i;
            findBar.Controls.Add(findItems[i], i, 0);
        }
        layout.Controls.Add(menu, 0, 0);
        layout.Controls.Add(bar, 0, 1);
        layout.Controls.Add(site, 0, 2);
        layout.Controls.Add(findBar, 0, 3);
        layout.Controls.Add(tabs, 0, 4);
        layout.Controls.Add(status, 0, 5);
        MainMenuStrip = menu;
        Controls.Add(layout);
        back.Click += (_, _) => { if (ActiveCore is { CanGoBack: true } c) c.GoBack(); };
        forward.Click += (_, _) => { if (ActiveCore is { CanGoForward: true } c) c.GoForward(); };
        reload.Click += (_, _) => ActiveCore?.Reload();
        home.Click += (_, _) => ShowHome();
        go.Click += (_, _) => NavigateAddress();
        add.Click += async (_, _) => { await AddTab(); };
        close.Click += (_, _) => CloseTab();
        findBox.TextChanged += (_, _) => ApplyFind();
        findBox.KeyDown += (_, e) => {
            if (e.KeyCode == Keys.Enter) { e.Handled = true; e.SuppressKeyPress = true; StepFind(e.Shift ? -1 : 1); }
            else if (e.KeyCode == Keys.Escape) { e.Handled = true; e.SuppressKeyPress = true; CloseFindBar(true); }
        };
        findPrevious.Click += (_, _) => StepFind(-1);
        findNext.Click += (_, _) => StepFind(1);
        findClose.Click += (_, _) => CloseFindBar(true);
        tabs.SelectedIndexChanged += (_, _) => { if (findBar.Visible) CloseFindBar(false); RefreshChrome(true, true); };
        address.KeyDown += (_, e) => {
            if (e.KeyCode == Keys.Enter) { e.Handled = true; e.SuppressKeyPress = true; NavigateAddress(); }
            else if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; RefreshChrome(true, true); }
        };
        updates.Click += async (_, _) => await CheckUpdates(true);
        updateTimer.Tick += async (_, _) => await CheckUpdates(false);
        Shown += async (_, _) => { updateTimer.Start(); _ = CheckUpdates(false); await Initialize(); };
        FormClosing += (_, _) => { shuttingDown = true; updateTimer.Stop(); updater.Dispose(); closedTabs.Clear(); };
        FormClosed += (_, _) => updateTimer.Dispose();
        RefreshChrome(true);
    }

    private async Task CheckUpdates(bool interactive)
    {
        if (shuttingDown || (!interactive && !updater.Configured)) return;
        if (!updates.Enabled) return;
        updates.Enabled = false;
        try
        {
            var result = await updater.CheckAndStageAsync();
            if (shuttingDown || IsDisposed) return;
            updates.Text = result.Staged ? "Update ready" : "Updates";
            if (interactive)
                MessageBox.Show(this, result.Message, "Bubble updates", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        finally { if (!shuttingDown && !IsDisposed) updates.Enabled = true; }
    }

    private static Button MakeButton(string label) => new()
    {
        Text = label, AccessibleName = label, Dock = DockStyle.Fill,
        Margin = new(2, 5, 2, 5), UseVisualStyleBackColor = true
    };

    private async Task Initialize()
    {
        starting = true;
        status.Text = "Starting Chromium engine…";
        RefreshChrome(false);
        try
        {
            var profile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BubblePreview", "WebView2");
            environment = await CoreWebView2Environment.CreateAsync(null, profile);
            if (!shuttingDown) await AddTab();
        }
        catch (Exception ex)
        {
            if (!shuttingDown)
            {
                status.Text = "Could not start the browser engine.";
                MessageBox.Show(this, "Bubble needs the Microsoft Edge WebView2 Runtime. If it is already installed, report this error: " + ex.Message,
                    "Bubble startup", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        finally { starting = false; if (!shuttingDown) RefreshChrome(false); }
    }

    private async Task<WebView2?> AddTab(string? destination = null, bool forPopup = false)
    {
        if (environment is null || shuttingDown || tabs.TabCount >= MaxTabs)
        {
            if (!shuttingDown && tabs.TabCount >= MaxTabs) status.Text = "Preview limit: 12 tabs.";
            return null;
        }
        var page = new TabPage("New tab");
        var view = new WebView2 { Dock = DockStyle.Fill, AccessibleName = "Web page" };
        views.Add(page, view);
        page.Controls.Add(view);
        tabs.TabPages.Add(page);
        tabs.SelectedTab = page;
        RefreshChrome(true);
        status.Text = "Opening tab…";
        try
        {
            await view.EnsureCoreWebView2Async(environment);
            if (shuttingDown || view.IsDisposed) return null;
            var core = view.CoreWebView2;
            core.Settings.AreHostObjectsAllowed = false;
            core.Settings.IsWebMessageEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.IsPasswordAutosaveEnabled = false;
            core.Settings.IsGeneralAutofillEnabled = false;
            core.NavigationStarting += (_, e) => {
                if (!NavigationPolicy.IsWebUrl(e.Uri) && e.Uri != "about:blank")
                {
                    e.Cancel = true;
                    if (ActiveView == view) status.Text = "Blocked navigation outside HTTP/HTTPS.";
                }
                else if (ActiveView == view) status.Text = "Loading…";
            };
            core.SourceChanged += (_, _) => {
                if (ActiveView != view) return;
                if (findBar.Visible) CloseFindBar(false);
                RefreshChrome(true);
            };
            core.Find.MatchCountChanged += (_, _) => { if (ActiveCore == core) UpdateFindStatus(); };
            core.Find.ActiveMatchIndexChanged += (_, _) => { if (ActiveCore == core) UpdateFindStatus(); };
            core.HistoryChanged += (_, _) => { if (ActiveView == view) RefreshChrome(false); };
            core.DocumentTitleChanged += (_, _) => {
                var label = core.Source == "about:blank" ? "New tab" : core.DocumentTitle;
                page.Text = string.IsNullOrWhiteSpace(label) ? "Web page" : label.Length > 28 ? label[..28] + "…" : label;
                if (ActiveView == view) RefreshChrome(false);
            };
            core.NavigationCompleted += (_, e) => {
                if (ActiveView != view) return;
                RefreshChrome(true);
                status.Text = e.IsSuccess ? "Ready" : "Navigation failed: " + e.WebErrorStatus;
            };
            core.NewWindowRequested += async (_, e) => {
                e.Handled = true;
                if (!BrowserFeatures.AllowPopup(e.IsUserInitiated, e.Uri) || shuttingDown)
                {
                    if (ActiveView == view) status.Text = "Blocked an unsolicited or unsupported popup.";
                    return;
                }
                var deferral = e.GetDeferral();
                WebView2? popup = null;
                try
                {
                    popup = await AddTab(forPopup: true);
                    if (popup is null || shuttingDown || view.IsDisposed || popup.IsDisposed)
                    {
                        if (popup?.Parent is TabPage orphan && !shuttingDown) ClosePage(orphan);
                        return;
                    }
                    // Assign the untouched WebView in the same profile/environment,
                    // preserving Chromium's opener and normal same-origin policy.
                    e.NewWindow = popup.CoreWebView2;
                }
                catch (Exception)
                {
                    if (popup?.Parent is TabPage failed && !shuttingDown) ClosePage(failed);
                    if (!shuttingDown) status.Text = "Could not open the requested popup.";
                }
                finally { deferral.Complete(); }
            };
            if (forPopup)
                core.WindowCloseRequested += (_, _) => {
                    if (!shuttingDown && !page.IsDisposed) BeginInvoke(new Action(() => ClosePage(page)));
                };
            core.PermissionRequested += (_, e) => {
                e.State = CoreWebView2PermissionState.Deny;
                if (ActiveView == view) status.Text = "Site permission denied in this preview.";
            };
            core.DownloadStarting += (_, e) => {
                e.Cancel = true;
                e.Handled = true;
                if (ActiveView == view) status.Text = "Downloads are disabled in this preview.";
            };
            core.ProcessFailed += (_, e) => { if (ActiveView == view) status.Text = "Engine process failed. Close this tab and try again."; };
            view.KeyDown += (_, e) => {
                var key = e.KeyData;
                if (!IsShortcut(key)) return;
                e.Handled = true;
                e.SuppressKeyPress = true;
                BeginInvoke(new Action(() => HandleShortcut(key)));
            };
            if (!forPopup)
            {
                if (destination is not null && NavigationPolicy.IsWebUrl(destination)) core.Navigate(destination);
                else core.NavigateToString(StartPage);
            }
            if (ActiveView == view) { RefreshChrome(true, true); if (!forPopup && destination is null) address.Focus(); }
            return view;
        }
        catch (Exception ex)
        {
            if (shuttingDown || view.IsDisposed) return null;
            views.Remove(page);
            tabs.TabPages.Remove(page);
            page.Dispose();
            RefreshChrome(true);
            status.Text = "Tab initialization failed.";
            if (!forPopup) MessageBox.Show(this, ex.Message, "Bubble tab error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return null;
        }
    }

    private void NavigateAddress()
    {
        var target = NavigationPolicy.Resolve(address.Text);
        if (target is null) { status.Text = "Enter a web address or search words. Other schemes are disabled."; return; }
        if (ActiveCore is not { } core) { status.Text = "The tab is not ready."; return; }
        address.Text = target;
        ActiveView?.Focus();
        core.Navigate(target);
    }

    private void ShowHome()
    {
        ActiveCore?.NavigateToString(StartPage);
        address.Focus();
        address.SelectAll();
    }

    private void CloseTab()
    {
        if (tabs.SelectedTab is not { } page) return;
        if (!shuttingDown && ActiveCore is { Source: var source }) closedTabs.Push(source);
        ClosePage(page);
    }

    private void ReopenClosedTab()
    {
        if (closedTabs.Peek() is not { } url)
        {
            status.Text = "No recently closed tabs to reopen.";
            return;
        }
        if (tabs.TabCount >= MaxTabs)
        {
            status.Text = "Preview limit: 12 tabs. Close a tab to reopen another.";
            return;
        }
        closedTabs.Pop();
        _ = AddTab(url);
    }

    private void OpenFindBar()
    {
        if (ActiveCore is null) return;
        findRow.Height = 34;
        findBar.Visible = true;
        findBox.Focus();
        findBox.SelectAll();
        ApplyFind();
    }

    private void CloseFindBar(bool focusPage)
    {
        if (!findBar.Visible) return;
        findBar.Visible = false;
        findRow.Height = 0;
        StopFind();
        findStatus.Text = "";
        if (focusPage) ActiveView?.Focus();
    }

    private void StopFind()
    {
        findRequest++;
        findActive = false;
        try { ActiveCore?.Find.Stop(); }
        catch (Exception ex) when (ex is COMException or ObjectDisposedException or InvalidOperationException) { }
    }

    private void ApplyFind()
    {
        if (!findBar.Visible || ActiveCore is not { } core) return;
        if (BrowserFeatures.NormalizeFindQuery(findBox.Text) is not { } term)
        {
            StopFind();
            findStatus.Text = "";
            return;
        }
        _ = StartFindAsync(core, term);
    }

    private async Task StartFindAsync(CoreWebView2 core, string term)
    {
        var request = ++findRequest;
        findActive = false;
        try
        {
            if (environment is null) return;
            var options = environment.CreateFindOptions();
            options.FindTerm = term;
            options.IsCaseSensitive = false;
            options.ShouldHighlightAllMatches = true;
            options.ShouldMatchWord = false;
            options.SuppressDefaultFindDialog = true;
            await core.Find.StartAsync(options);
            if (request != findRequest || ActiveCore != core || !findBar.Visible) return;
            findActive = true;
            UpdateFindStatus();
        }
        catch (Exception ex) when (ex is COMException or ObjectDisposedException or InvalidOperationException)
        {
            if (request != findRequest || shuttingDown || IsDisposed) return;
            findActive = false;
            findStatus.Text = "Find is unavailable on this page.";
        }
    }

    private void StepFind(int direction)
    {
        if (!findBar.Visible) return;
        if (ActiveCore is not { } core || !findActive) { ApplyFind(); return; }
        try
        {
            if (direction > 0) core.Find.FindNext();
            else core.Find.FindPrevious();
        }
        catch (Exception ex) when (ex is COMException or ObjectDisposedException or InvalidOperationException)
        {
            findActive = false;
            findStatus.Text = "Find session ended. Type to search again.";
        }
    }

    private void UpdateFindStatus()
    {
        if (!findBar.Visible || ActiveCore is not { } core) return;
        if (!findActive) { findStatus.Text = ""; return; }
        findStatus.Text = BrowserFeatures.FindStatus(core.Find.MatchCount, core.Find.ActiveMatchIndex);
    }

    private void ClosePage(TabPage page)
    {
        if (shuttingDown || page.IsDisposed) return;
        if (views.Remove(page, out _))
        {
            tabs.TabPages.Remove(page);
            page.Dispose();
        }
        RefreshChrome(true);
        if (tabs.TabCount == 0 && !shuttingDown) _ = AddTab();
    }

    private void RefreshChrome(bool updateAddress, bool forceAddress = false)
    {
        if (shuttingDown) return;
        var core = ActiveCore;
        back.Enabled = core?.CanGoBack == true;
        forward.Enabled = core?.CanGoForward == true;
        reload.Enabled = home.Enabled = address.Enabled = go.Enabled = core != null;
        close.Enabled = tabs.TabCount > 0;
        add.Enabled = environment != null && tabs.TabCount < MaxTabs;
        site.Text = core is null ? "No active site" : BrowserFeatures.ConnectionLabel(core.Source);
        if (updateAddress && (forceAddress || !address.Focused)) address.Text = core is { Source: var source } && NavigationPolicy.IsWebUrl(source) ? source : "";
        Text = core is { DocumentTitle: var title } && !string.IsNullOrWhiteSpace(title)
            ? title + " — Bubble" : "Bubble — Windows preview";
        if (core == null && !starting) status.Text = "No ready tab.";
    }

    private void Zoom(int direction)
    {
        if (ActiveView is not { } view || ActiveCore is null) return;
        var percent = direction == 0 ? 100 : BrowserFeatures.AdjustZoom((int)Math.Round(view.ZoomFactor * 100), direction);
        view.ZoomFactor = percent / 100.0;
        status.Text = $"Zoom: {percent}%";
    }

    private void BuildBookmarksMenu()
    {
        foreach (ToolStripItem item in bookmarkMenu.DropDownItems.Cast<ToolStripItem>().ToArray()) item.Dispose();
        bookmarkMenu.DropDownItems.Clear();
        bookmarkMenu.DropDownItems.Add("Bookmark current page (Ctrl+D)", null, (_, _) => AddBookmark());
        bookmarkMenu.DropDownItems.Add("Remove bookmark for current page", null, (_, _) => RemoveBookmark());
        if (bookmarks.LoadError is not null)
            bookmarkMenu.DropDownItems.Add(new ToolStripMenuItem(bookmarks.LoadError) { Enabled = false });
        if (bookmarks.Entries.Count != 0) bookmarkMenu.DropDownItems.Add(new ToolStripSeparator());
        foreach (var entry in bookmarks.Entries)
        {
            var item = new ToolStripMenuItem((entry.Title + " — " + new Uri(entry.Url).IdnHost).Replace("&", "&&")) { ToolTipText = entry.Url };
            item.Click += (_, _) => { _ = AddTab(entry.Url); };
            bookmarkMenu.DropDownItems.Add(item);
        }
    }

    private void AddBookmark()
    {
        if (ActiveCore is not { } core || BrowserFeatures.MakeBookmark(core.DocumentTitle, core.Source) is not { } bookmark)
        {
            status.Text = "Bookmark the final web page, not a sign-in callback or local page.";
            return;
        }
        try { status.Text = bookmarks.Add(bookmark) ? "Bookmark saved." : "Already bookmarked."; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        { status.Text = "Bookmark could not be saved. Existing bookmarks were preserved."; }
    }

    private void RemoveBookmark()
    {
        if (ActiveCore is not { } core || !NavigationPolicy.IsWebUrl(core.Source)) return;
        try { status.Text = bookmarks.Remove(new Uri(core.Source).AbsoluteUri) ? "Bookmark removed." : "Current page is not bookmarked."; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        { status.Text = "Bookmark could not be removed. Existing bookmarks were preserved."; }
    }

    private static bool IsShortcut(Keys key) =>
        key == (Keys.Control | Keys.L) || key == (Keys.Control | Keys.T) || key == (Keys.Control | Keys.W) ||
        key == (Keys.Control | Keys.R) || key == (Keys.Control | Keys.Tab) ||
        key == (Keys.Control | Keys.Shift | Keys.Tab) || key == (Keys.Alt | Keys.Left) ||
        key == (Keys.Alt | Keys.Right) || key == Keys.F5 || key == Keys.F6 ||
        key == (Keys.Control | Keys.D) || key == (Keys.Control | Keys.Oemplus) || key == (Keys.Control | Keys.Add) ||
        key == (Keys.Control | Keys.OemMinus) || key == (Keys.Control | Keys.Subtract) || key == (Keys.Control | Keys.D0) ||
        key == (Keys.Control | Keys.F) || key == Keys.F3 || key == (Keys.Control | Keys.Shift | Keys.T);

    private void HandleShortcut(Keys key)
    {
        switch (key)
        {
            case Keys.F6:
            case Keys.Control | Keys.L: address.Focus(); address.SelectAll(); break;
            case Keys.Control | Keys.D: AddBookmark(); break;
            case Keys.Control | Keys.F: OpenFindBar(); break;
            case Keys.F3: StepFind(1); break;
            case Keys.Control | Keys.Shift | Keys.T: ReopenClosedTab(); break;
            case Keys.Control | Keys.Oemplus:
            case Keys.Control | Keys.Add: Zoom(1); break;
            case Keys.Control | Keys.OemMinus:
            case Keys.Control | Keys.Subtract: Zoom(-1); break;
            case Keys.Control | Keys.D0: Zoom(0); break;
            case Keys.Control | Keys.T: _ = AddTab(); break;
            case Keys.Control | Keys.W: CloseTab(); break;
            case Keys.Control | Keys.R:
            case Keys.F5: ActiveCore?.Reload(); break;
            case Keys.Alt | Keys.Left: if (ActiveCore is { CanGoBack: true } b) b.GoBack(); break;
            case Keys.Alt | Keys.Right: if (ActiveCore is { CanGoForward: true } f) f.GoForward(); break;
            case Keys.Control | Keys.Tab: if (tabs.TabCount > 0) tabs.SelectedIndex = (tabs.SelectedIndex + 1) % tabs.TabCount; break;
            case Keys.Control | Keys.Shift | Keys.Tab: if (tabs.TabCount > 0) tabs.SelectedIndex = (tabs.SelectedIndex + tabs.TabCount - 1) % tabs.TabCount; break;
        }
    }
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (IsShortcut(keyData)) { HandleShortcut(keyData); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private const string StartPage = """
<!doctype html>
<html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>New tab</title>
<style>
:root{color-scheme:light dark;font-family:'Segoe UI',sans-serif}
body{margin:0;background:#edf5f5;color:#13343a;min-height:100vh;display:grid;place-items:center}
main{max-width:38rem;padding:3rem;text-align:center}
.mark{width:66px;height:66px;border-radius:50%;background:#146e78;margin:0 auto 1.2rem;position:relative;box-shadow:18px -20px 0 -10px #68b8bf}
h1{font-weight:600;font-size:3.2rem;letter-spacing:-.07em;margin:0}
p{font-size:1.12rem;line-height:1.55;margin:1rem 0}
small{font-size:.9rem}
a{display:inline-block;padding:.8rem 1.6rem;background:#146e78;color:white;border-radius:8px;font-weight:600;text-decoration:none;margin:.3rem 0 1.1rem}
a:focus-visible{outline:3px solid currentColor;outline-offset:4px}
@media(prefers-color-scheme:dark){body{background:#14272d;color:#e6f6f6}.mark{background:#75c7cc}}
</style></head><body><main><div class="mark" aria-hidden="true"></div><h1>Bubble</h1><p>Explore the web. Type a website or search in the address bar above.</p><a href="https://chatgpt.com/">Open ChatGPT</a><br><small>Ctrl+L: address bar · Ctrl+T: new tab · Ctrl+D: bookmark · Ctrl+F: find</small></main></body></html>
""";
}
