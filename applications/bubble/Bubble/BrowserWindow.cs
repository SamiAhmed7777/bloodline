using System.Drawing;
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
    private CoreWebView2Environment? environment;
    private bool starting, shuttingDown;
    private WebView2? ActiveView => tabs.SelectedTab is { } page && views.TryGetValue(page, out var view) && !view.IsDisposed ? view : null;
    private CoreWebView2? ActiveCore => ActiveView?.CoreWebView2;

    public BrowserWindow()
    {
        Text = "Bubble — Windows preview";
        Font = new("Segoe UI", 10);
        Size = new(1180, 800);
        MinimumSize = new(760, 420);
        StartPosition = FormStartPosition.CenterScreen;
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new(5), BackColor = SystemColors.Control };
        layout.ColumnStyles.Add(new(SizeType.Percent, 100));
        layout.RowStyles.Add(new(SizeType.Absolute, 52));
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
        layout.Controls.Add(bar, 0, 0);
        layout.Controls.Add(tabs, 0, 1);
        layout.Controls.Add(status, 0, 2);
        Controls.Add(layout);
        back.Click += (_, _) => { if (ActiveCore is { CanGoBack: true } c) c.GoBack(); };
        forward.Click += (_, _) => { if (ActiveCore is { CanGoForward: true } c) c.GoForward(); };
        reload.Click += (_, _) => ActiveCore?.Reload();
        home.Click += (_, _) => ShowHome();
        go.Click += (_, _) => NavigateAddress();
        add.Click += async (_, _) => await AddTab();
        close.Click += (_, _) => CloseTab();
        tabs.SelectedIndexChanged += (_, _) => RefreshChrome(true);
        address.KeyDown += (_, e) => {
            if (e.KeyCode == Keys.Enter) { e.Handled = true; e.SuppressKeyPress = true; NavigateAddress(); }
            else if (e.KeyCode == Keys.Escape) { e.SuppressKeyPress = true; RefreshChrome(true); }
        };
        updates.Click += async (_, _) => await CheckUpdates(true);
        updateTimer.Tick += async (_, _) => await CheckUpdates(false);
        Shown += async (_, _) => { updateTimer.Start(); _ = CheckUpdates(false); await Initialize(); };
        FormClosing += (_, _) => { shuttingDown = true; updateTimer.Stop(); updater.Dispose(); };\n        FormClosed += (_, _) => updateTimer.Dispose();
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

    private async Task AddTab(string? destination = null)
    {
        if (environment is null || shuttingDown || tabs.TabCount >= MaxTabs)
        {
            if (!shuttingDown && tabs.TabCount >= MaxTabs) status.Text = "Preview limit: 12 tabs.";
            return;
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
            if (shuttingDown || view.IsDisposed) return;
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
            core.SourceChanged += (_, _) => { if (ActiveView == view) RefreshChrome(true); };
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
            core.NewWindowRequested += (_, e) => {
                e.Handled = true;
                if (NavigationPolicy.IsWebUrl(e.Uri))
                {
                    var target = e.Uri;
                    BeginInvoke(new Action(async () => await AddTab(target)));
                }
                else if (ActiveView == view) status.Text = "Blocked unsupported popup.";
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
            if (destination is not null && NavigationPolicy.IsWebUrl(destination)) core.Navigate(destination);
            else core.NavigateToString(StartPage);
            if (ActiveView == view) { RefreshChrome(true); if (destination is null) address.Focus(); }
        }
        catch (Exception ex)
        {
            if (shuttingDown || view.IsDisposed) return;
            views.Remove(page);
            tabs.TabPages.Remove(page);
            page.Dispose();
            RefreshChrome(true);
            status.Text = "Tab initialization failed.";
            MessageBox.Show(this, ex.Message, "Bubble tab error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void NavigateAddress()
    {
        var target = NavigationPolicy.Resolve(address.Text);
        if (target is null) { status.Text = "Enter a web address or search words. Other schemes are disabled."; return; }
        if (ActiveCore is not { } core) { status.Text = "The tab is not ready."; return; }
        core.Navigate(target);
        ActiveView?.Focus();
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
        if (views.Remove(page, out _))
        {
            tabs.TabPages.Remove(page);
            page.Dispose();
        }
        RefreshChrome(true);
        if (tabs.TabCount == 0 && !shuttingDown) _ = AddTab();
    }

    private void RefreshChrome(bool updateAddress)
    {
        if (shuttingDown) return;
        var core = ActiveCore;
        back.Enabled = core?.CanGoBack == true;
        forward.Enabled = core?.CanGoForward == true;
        reload.Enabled = home.Enabled = address.Enabled = go.Enabled = core != null;
        close.Enabled = tabs.TabCount > 0;
        add.Enabled = environment != null && tabs.TabCount < MaxTabs;
        if (updateAddress) address.Text = core is { Source: var source } && NavigationPolicy.IsWebUrl(source) ? source : "";
        Text = core is { DocumentTitle: var title } && !string.IsNullOrWhiteSpace(title)
            ? title + " — Bubble" : "Bubble — Windows preview";
        if (core == null && !starting) status.Text = "No ready tab.";
    }

    private static bool IsShortcut(Keys key) =>
        key == (Keys.Control | Keys.L) || key == (Keys.Control | Keys.T) || key == (Keys.Control | Keys.W) ||
        key == (Keys.Control | Keys.R) || key == (Keys.Control | Keys.Tab) ||
        key == (Keys.Control | Keys.Shift | Keys.Tab) || key == (Keys.Alt | Keys.Left) ||
        key == (Keys.Alt | Keys.Right) || key == Keys.F5;

    private void HandleShortcut(Keys key)
    {
        switch (key)
        {
            case Keys.Control | Keys.L: address.Focus(); address.SelectAll(); break;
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
@media(prefers-color-scheme:dark){body{background:#14272d;color:#e6f6f6}.mark{background:#75c7cc}}
</style></head><body><main><div class="mark" aria-hidden="true"></div><h1>Bubble</h1><p>Explore the web. Type a website or search in the address bar above.</p><small>Ctrl+L: address bar · Ctrl+T: new tab</small></main></body></html>
""";
}
