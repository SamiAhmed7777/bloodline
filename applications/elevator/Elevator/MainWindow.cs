using System.Diagnostics;
using System.Drawing;
using System.Text;

namespace Elevator;
internal sealed class MainWindow : Form
{
    private readonly string dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ElevatorPreview");
    private string ProfilePath => Path.Combine(dataDir, "locations.json");
    private readonly string rustDeskDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RustDesk", "config");
    private List<Profile> profiles = [];
    private Profile? selected;
    private bool blockedStore, changing;
    private readonly ListView locations = new() { View = View.Details, FullRowSelect = true, MultiSelect = false, Dock = DockStyle.Fill, AccessibleName = "Saved locations", HideSelection = false };
    private readonly TextBox name = Field("Location name"), address = Field("RDP hostname or IP address"), user = Field("Windows username"), gateway = Field("RD Gateway");
    private readonly Label source = new() { AutoSize = true, MaximumSize = new(580, 0), AccessibleName = "RustDesk source" };
    private readonly Label status = new() { AutoSize = true, AccessibleName = "Status", Padding = new(4, 4, 4, 4) };
    private readonly CheckBox full = Choice("Full screen"), multi = Choice("Multiple monitors"), clipboard = Choice("Share clipboard"), drives = Choice("Share local drives"), printers = Choice("Share printers"), audio = Choice("Play remote audio"), microphone = Choice("Share microphone");
    private readonly NumericUpDown width = new() { Minimum = 640, Maximum = 7680, Increment = 80, Value = 1280, Width = 90, AccessibleName = "Desktop width" };
    private readonly NumericUpDown height = new() { Minimum = 480, Maximum = 4320, Increment = 80, Value = 800, Width = 90, AccessibleName = "Desktop height" };
    private readonly Button save = ButtonOf("Save location"), connect = ButtonOf("Connect with RDP"), native = ButtonOf("Native RDP options"), import = ButtonOf("Refresh RustDesk"), newLocation = ButtonOf("New location");

    public MainWindow()
    {
        Text = "Elevator — Remote Desktop Preview";
        Font = new("Segoe UI", 10F);
        Size = new(1200, 780);
        MinimumSize = new(850, 600);
        StartPosition = FormStartPosition.CenterScreen;
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new(12) };
        root.RowStyles.Add(new(SizeType.Absolute, 48)); root.RowStyles.Add(new(SizeType.Percent, 100)); root.RowStyles.Add(new(SizeType.AutoSize));
        var top = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        top.Controls.Add(new Label { Text = "Elevator", Font = new("Segoe UI", 19F, FontStyle.Bold), AutoSize = true, ForeColor = SystemColors.ControlText, Margin = new(2, 2, 20, 2) });
        top.Controls.Add(newLocation); top.Controls.Add(import);
        var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical, Size = new(1120, 600), SplitterDistance = 410, Panel1MinSize = 260, Panel2MinSize = 390 };
        locations.Columns.Add("Location", 170); locations.Columns.Add("RustDesk ID", 115); locations.Columns.Add("RDP address", 150); locations.Columns.Add("Favorite", 70);
        split.Panel1.Controls.Add(locations);
        var editor = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Top, ColumnCount = 2, Padding = new(12), RowCount = 0 };
        editor.ColumnStyles.Add(new(SizeType.Absolute, 140)); editor.ColumnStyles.Add(new(SizeType.Percent, 100));
        split.Panel2.AutoScroll = true;
        split.Panel2.Controls.Add(editor);
        AddRow(editor, "RustDesk", source); AddRow(editor, "Name", name); AddRow(editor, "RDP address", address); AddRow(editor, "Username (optional)", user); AddRow(editor, "Gateway (optional)", gateway);
        var desktop = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        desktop.Controls.Add(width); desktop.Controls.Add(new Label { Text = "×", AutoSize = true, Margin = new(3, 5, 3, 0) }); desktop.Controls.Add(height);
        AddRow(editor, "Desktop size", desktop);
        var display = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        display.Controls.Add(full); display.Controls.Add(multi); AddRow(editor, "Display", display);
        var redirection = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        redirection.Controls.Add(clipboard); redirection.Controls.Add(drives); redirection.Controls.Add(printers); redirection.Controls.Add(audio); redirection.Controls.Add(microphone);
        AddRow(editor, "Session sharing", redirection);
        var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
        buttons.Controls.Add(save); buttons.Controls.Add(connect); buttons.Controls.Add(native);
        AddRow(editor, "", buttons);
        AddRow(editor, "", new Label { AutoSize = true, MaximumSize = new(490, 0), Text = "RustDesk IDs are not RDP hosts. Confirm a reachable hostname or IP address before connecting. Windows handles authentication and certificate validation." });
        root.Controls.Add(top, 0, 0); root.Controls.Add(split, 0, 1); root.Controls.Add(status, 0, 2); Controls.Add(root);
        locations.SelectedIndexChanged += (_, _) => { if (!changing && locations.SelectedItems.Count == 1 && locations.SelectedItems[0].Tag is Profile p) LoadEditor(p); };
        locations.DoubleClick += (_, _) => { if (locations.SelectedItems.Count == 1 && selected?.Address.Length > 0) Launch(false); };
        newLocation.Click += (_, _) => LoadEditor(new Profile());
        import.Click += (_, _) => Import();
        save.Click += (_, _) => SaveEditor(false);
        connect.Click += (_, _) => Launch(false);
        native.Click += (_, _) => Launch(true);
        Shown += (_, _) => Initialize();
    }
    private static TextBox Field(string accessibleName) => new() { Dock = DockStyle.Fill, AccessibleName = accessibleName, MaxLength = 300 };
    private static CheckBox Choice(string text) => new() { Text = text, AccessibleName = text, AutoSize = true };
    private static Button ButtonOf(string text) => new() { Text = text, AccessibleName = text, AutoSize = true, Padding = new(8, 3, 8, 3), Height = 34 };
    private static void AddRow(TableLayoutPanel panel, string label, Control control)
    {
        int row = panel.RowCount++;
        panel.RowStyles.Add(new(SizeType.AutoSize));
        panel.Controls.Add(new Label { Text = label, AutoSize = true, Margin = new(2, 8, 6, 4) }, 0, row);
        control.Margin = new(2, 5, 2, 5);
        panel.Controls.Add(control, 1, row);
    }
    private void Initialize()
    {
        try { profiles = ProfileStore.Load(ProfilePath); }
        catch (Exception) { blockedStore = true; status.Text = "Existing Elevator profile could not be read. It was not changed."; import.Enabled = save.Enabled = connect.Enabled = native.Enabled = false; return; }
        LoadEditor(new Profile());
        Import();
    }
    private void Import()
    {
        if (blockedStore) return;
        try
        {
            var result = RustDeskImport.Read(rustDeskDir);
            var candidate = profiles.ToList();
            int count = RustDeskImport.Merge(candidate, result.Profiles);
            if (result.Found && !candidate.SequenceEqual(profiles))
            {
                ProfileStore.Save(ProfilePath, candidate);
                profiles = candidate;
            }
            RefreshList(selected?.Id);
            if (selected is null || !profiles.Any(p => p.Id == selected.Id))
            {
                if (profiles.Count > 0) SelectFirst();
                else LoadEditor(new Profile());
            }
            status.Text = result.Found
                ? $"RustDesk: {result.Profiles.Count} saved locations found, {count} added, {result.Skipped} skipped. No credentials imported."
                : "No RustDesk configuration found in the current Windows profile. You can add an RDP location manually.";
        }
        catch (Exception) { status.Text = "RustDesk import could not finish. Existing saved locations were not overwritten."; RefreshList(selected?.Id); }
    }
    private void SelectFirst()
    {
        if (locations.Items.Count > 0)
        {
            locations.Items[0].Selected = true;
            LoadEditor((Profile)locations.Items[0].Tag!);
        }
    }
    private void RefreshList(Guid? id)
    {
        changing = true;
        locations.BeginUpdate();
        try
        {
            locations.Items.Clear();
            foreach (var p in profiles.OrderByDescending(x => x.Favorite).ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase))
            {
                var item = new ListViewItem(new[] { p.Name, p.RustDeskId, p.Address.Length > 0 ? p.Address : "Not mapped", p.Favorite ? "Yes" : "" }) { Tag = p };
                locations.Items.Add(item);
                if (p.Id == id) item.Selected = true;
            }
        }
        finally { locations.EndUpdate(); changing = false; }
    }
    private void LoadEditor(Profile p)
    {
        selected = p;
        name.Text = p.Name; address.Text = p.Address; user.Text = p.UserName; gateway.Text = p.Gateway;
        source.Text = p.RustDeskId.Length == 0 ? "Manual RDP location" : $"Imported ID: {p.RustDeskId}" + (p.SuggestedHost.Length > 0 ? $" — reported hostname: {p.SuggestedHost}" : "");
        full.Checked = p.FullScreen; multi.Checked = p.MultiMonitor; clipboard.Checked = p.Clipboard; drives.Checked = p.Drives; printers.Checked = p.Printers; audio.Checked = p.Audio; microphone.Checked = p.Mic;
        width.Value = Math.Clamp(p.Width, (int)width.Minimum, (int)width.Maximum); height.Value = Math.Clamp(p.Height, (int)height.Minimum, (int)height.Maximum);
        if (!profiles.Any(x => x.Id == p.Id)) { changing = true; locations.SelectedItems.Clear(); changing = false; name.Focus(); }
    }
    private Profile? SaveEditor(bool requireAddress)
    {
        if (blockedStore || selected is null) return null;
        var p = selected with {
            Name = name.Text.Trim(), Address = address.Text.Trim(), UserName = user.Text.Trim(), Gateway = gateway.Text.Trim(),
            FullScreen = full.Checked, MultiMonitor = multi.Checked, Clipboard = clipboard.Checked, Drives = drives.Checked,
            Printers = printers.Checked, Audio = audio.Checked, Mic = microphone.Checked, Width = (int)width.Value, Height = (int)height.Value
        };
        if (p.Name.Length == 0 || !Rdp.SafeField(p.Name)) { status.Text = "Enter a location name."; name.Focus(); return null; }
        if (p.Address.Length == 0 ? requireAddress || p.RustDeskId.Length == 0 : !Rdp.ValidAddress(p.Address))
        { status.Text = "Enter a valid, confirmed RDP hostname or IP address. RustDesk IDs alone cannot connect."; address.Focus(); return null; }
        if ((p.Gateway.Length > 0 && !Rdp.ValidAddress(p.Gateway)) || !Rdp.SafeField(p.UserName))
        { status.Text = "Invalid gateway or username."; return null; }
        try
        {
            var copy = profiles.ToList();
            var index = copy.FindIndex(x => x.Id == p.Id);
            if (index < 0) copy.Add(p); else copy[index] = p;
            ProfileStore.Save(ProfilePath, copy);
            profiles = copy; selected = p; RefreshList(p.Id); status.Text = "Location saved.";
            return p;
        }
        catch (Exception) { status.Text = "Could not save the location. Existing file was preserved."; return null; }
    }
    private void Launch(bool edit)
    {
        var p = SaveEditor(true);
        if (p is null) return;
        if (!edit && MessageBox.Show(this, $"Connect to {p.Name} at {p.Address}? Only connect to a computer you are authorized to use.", "Confirm RDP connection", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
        try
        {
            var folder = Path.Combine(dataDir, "Connections");
            Directory.CreateDirectory(folder);
            var file = Path.Combine(folder, p.Id.ToString("N") + ".rdp");
            File.WriteAllText(file, Rdp.Build(p), Encoding.Unicode);
            var mstsc = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "mstsc.exe");
            if (!File.Exists(mstsc)) { status.Text = "Windows Remote Desktop Connection (mstsc.exe) was not found."; return; }
            var start = new ProcessStartInfo(mstsc) { UseShellExecute = false };
            if (edit) start.ArgumentList.Add("/edit");
            start.ArgumentList.Add(file);
            Process.Start(start)?.Dispose();
            status.Text = edit ? "Native options opened. Changes to this RDP file are not imported back into Elevator." : "Windows Remote Desktop opened. Authenticate in its own dialog.";
        }
        catch (Exception) { status.Text = "Windows Remote Desktop could not be opened. Check the saved address and Windows client."; }
    }
}
