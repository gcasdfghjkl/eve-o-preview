using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;

namespace EveOPreview.UI;

public sealed partial class WorkspaceView
{
    private Border? _deckStatusDot;
    private TextBlock? _deckStatusBadgeText;

    private void ClearDeckResources()
    {
        Resources.Remove("ToggleSwitchFillOn");
        Resources.Remove("ToggleSwitchFillOnPointerOver");
        Resources.Remove("ToggleSwitchFillOnPressed");
        Resources.Remove("ToggleSwitchStrokeOn");
        Resources.Remove("ToggleSwitchStrokeOnPointerOver");
        Resources.Remove("ToggleSwitchKnobFillOn");
    }

    private void BuildCommandDeckShell()
    {
        FontFamily = new FontFamily("Inter, Segoe UI, sans-serif");
        FontSize = 13;
        if (Application.Current is { } app)
            app.RequestedThemeVariant = ThemeVariant.Dark;
        Foreground = B(_theme.Text);
        Background = _theme.ShellBackground;
        Resources["ToggleSwitchFillOn"] = B(_theme.Accent);
        Resources["ToggleSwitchFillOnPointerOver"] = B("#7DD3FC");
        Resources["ToggleSwitchFillOnPressed"] = B("#0284C7");
        Resources["ToggleSwitchStrokeOn"] = B(_theme.Accent);
        Resources["ToggleSwitchStrokeOnPointerOver"] = B("#7DD3FC");
        Resources["ToggleSwitchKnobFillOn"] = B("#04111F");
        _navigation.Clear();

        var shell = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto") };
        _root = shell;
        Content = _root;

        // Top Command Rail (horizontal navigation — replaces traditional left sidebar)
        shell.Children.Add(BuildCommandDeckTopRail());

        // Spacious full-width main canvas
        _page = new StackPanel
        {
            Spacing = 14,
            Margin = new Thickness(24, 18, 24, 20),
            MaxWidth = 1360,
            HorizontalAlignment = HorizontalAlignment.Stretch
        };
        _scroll = new ScrollViewer
        {
            Content = _page,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        Grid.SetRow(_scroll, 1);
        shell.Children.Add(_scroll);

        // Floating Bottom Status Dock
        var dockGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto,Auto") };
        var liveDot = new Border
        {
            Width = 7,
            Height = 7,
            CornerRadius = new CornerRadius(3.5),
            Background = B(_theme.Positive),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 8, 0)
        };
        dockGrid.Children.Add(liveDot);
        _status = Text(_message, 11.5, _messageError ? _theme.Danger : _theme.Muted);
        AutomationProperties.SetLiveSetting(_status, AutomationLiveSetting.Polite);
        Grid.SetColumn(_status, 1);
        dockGrid.Children.Add(_status);
        _retryButton = ActionButton("Retry update", async () => { if (_retryCommand is { } command) await Run(command); }, "retry-update", true);
        _retryButton.Padding = new Thickness(10, 4);
        _retryButton.FontSize = 11;
        _retryButton.Margin = new Thickness(10, 0, 10, 0);
        Grid.SetColumn(_retryButton, 2);
        dockGrid.Children.Add(_retryButton);
        _draftStatus = Text("", 11, _theme.Accent, margin: new Thickness(0, 0, 14, 0));
        Grid.SetColumn(_draftStatus, 3);
        dockGrid.Children.Add(_draftStatus);
        _versionLabel = Text("", 10.5, _theme.Muted);
        _versionLabel.Name = "application-version";
        Grid.SetColumn(_versionLabel, 4);
        dockGrid.Children.Add(_versionLabel);

        var dock = new Border
        {
            Background = B("#0C1320"),
            BorderBrush = B("#1E2F49"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(14, 9),
            Margin = new Thickness(20, 0, 20, 12),
            Child = dockGrid
        };
        Grid.SetRow(dock, 2);
        shell.Children.Add(dock);

        KeyDown -= HandleShellKey;
        KeyDown += HandleShellKey;
        UpdateHeader();
        RenderPage(false);
    }

    private Control BuildCommandDeckTopRail()
    {
        var rail = new StackPanel { Spacing = 8, Margin = new Thickness(20, 12, 20, 10) };

        // Row 1: Brand + Segmented Pill Navigation + Compact Utilities
        var topRow = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };

        // Brand mark + compact live pill
        var brand = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 9, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) };
        var logo = BrandLogo();
        logo.Width = 28;
        logo.Height = 28;
        brand.Children.Add(logo);
        var brandText = new StackPanel { Spacing = 0, VerticalAlignment = VerticalAlignment.Center };
        brandText.Children.Add(Text("EVE-O", 14.5, _theme.Text, true));
        brandText.Children.Add(Text("DECK", 8.5, _theme.Accent, true));
        brand.Children.Add(brandText);
        topRow.Children.Add(brand);

        // Centered segmented navigation capsule
        var navPills = new WrapPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        AddDeckNav(navPills, "Overview", "Overview", "overview");
        AddDeckNav(navPills, "Clients", "Clients", "clients");
        AddDeckNav(navPills, "Previews", "Previews & layout", "preview");
        if (_modules.FirstOrDefault(module => module.Id == "Dps") is { } augments)
            AddDeckNav(navPills, augments.Id, augments.Title, "chart");
        AddDeckNav(navPills, "Switching", "Switching & hotkeys", "cycle");
        AddDeckNav(navPills, "FpsAudio", "Performance & audio", "performance");
        AddDeckNav(navPills, "Appearance", "Appearance", "theme");
        foreach (var module in _modules.Where(m => !_navigation.ContainsKey(m.Id)))
            AddDeckNav(navPills, module.Id, module.Title, "overview");
        var navCapsule = new Border
        {
            Background = B("#090F1A"),
            BorderBrush = B("#1A2940"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(4, 3),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Child = navPills
        };
        Grid.SetColumn(navCapsule, 1);
        topRow.Children.Add(navCapsule);

        // Right utility buttons (About + Exit)
        var utils = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
        var about = ActionButton("Help & about", () => Navigate("About"), "about-link");
        about.Padding = new Thickness(10, 6);
        about.FontSize = 11.5;
        about.CornerRadius = new CornerRadius(8);
        utils.Children.Add(about);
        var exit = CommandButton("Exit", new("exit"), "exit-application");
        exit.Padding = new Thickness(10, 6);
        exit.FontSize = 11.5;
        exit.CornerRadius = new CornerRadius(8);
        exit.BorderBrush = B("#40212D");
        exit.Foreground = B(_theme.Danger);
        ToolTip.SetTip(exit, L("Quit EVE-O Preview and stop all previews"));
        utils.Children.Add(exit);
        Grid.SetColumn(utils, 2);
        topRow.Children.Add(utils);
        rail.Children.Add(topRow);

        // Row 2: Slim Action Strip (Profile Pill + Status Indicator + Search + Quick Actions)
        var subRow = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,Auto,*,Auto") };

        var profile = new Grid { FlowDirection = FlowDirection.LeftToRight, ColumnDefinitions = new ColumnDefinitions("Auto,*"), VerticalAlignment = VerticalAlignment.Center };
        profile.Children.Add(Text("Profile", 11, _theme.Muted));
        _profilePicker = new ComboBox
        {
            Name = "profile-picker",
            MinWidth = 148,
            MinHeight = 30,
            MaxDropDownHeight = 360,
            FontSize = 12,
            Foreground = B(_theme.Text),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Margin = new Thickness(8, 0, 0, 0),
            SelectionBoxItemTemplate = new Avalonia.Controls.Templates.FuncDataTemplate<string>((name, _) => new TextBlock
            {
                Text = name,
                Foreground = B(_theme.Text),
                FontSize = 12,
                TextTrimming = TextTrimming.CharacterEllipsis,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Center
            })
        };
        AutomationProperties.SetName(_profilePicker, L("Active profile"));
        _profilePicker.SelectionChanged += async (_, _) =>
        {
            if (_settingProfile || _profilePicker.SelectedItem is not ComboBoxItem item) return;
            if (item.Name == "manage-profiles")
            {
                _profilePicker.IsDropDownOpen = false;
                UpdateHeader();
                Navigate("Profiles");
                return;
            }
            if (item.Tag is not ProfileItem selected || selected.Name == _snapshot.ProfileName) return;
            if (HasUnappliedEdits)
            {
                UpdateHeader();
                Confirm("Switch profile?", F($"Your unapplied edits will be discarded. Applied settings are already saved in {_snapshot.ProfileName}."), "Discard edits & switch", async () => { _drafts.Clear(); _formDrafts.Clear(); DiscardModuleDrafts(); await Run(new("profile-switch", selected.Id)); });
            }
            else await Run(new("profile-switch", selected.Id));
        };
        Grid.SetColumn(_profilePicker, 1);
        profile.Children.Add(_profilePicker);
        _profileCard = new Border
        {
            Name = "active-profile-card",
            Background = B("#0F1827"),
            CornerRadius = new CornerRadius(9),
            BorderThickness = new Thickness(3, 1, 1, 1),
            Padding = new Thickness(10, 3, 5, 3),
            Margin = new Thickness(0, 0, 12, 0),
            MaxWidth = 340,
            HorizontalAlignment = HorizontalAlignment.Left,
            Child = profile
        };
        subRow.Children.Add(_profileCard);

        // Live client status chip
        _deckStatusDot = new Border { Width = 7, Height = 7, CornerRadius = new CornerRadius(3.5), Background = B(_theme.Muted), VerticalAlignment = VerticalAlignment.Center };
        _deckStatusBadgeText = Text("", 11, _theme.Muted);
        _clientStatus = _deckStatusBadgeText;
        var statusPill = new Border
        {
            Background = B("#0E1726"),
            BorderBrush = B("#1E2F49"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(999),
            Padding = new Thickness(10, 5),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 7, Children = { _deckStatusDot, _deckStatusBadgeText } }
        };
        Grid.SetColumn(statusPill, 1);
        subRow.Children.Add(statusPill);

        // Right group: Search pill + Quick Preview Buttons
        var rightTools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
        _search = new TextBox
        {
            FlowDirection = FlowDirection.LeftToRight,
            Name = "search-settings",
            Watermark = L("Search settings…  Ctrl+K"),
            Width = 228,
            MinHeight = 31,
            Text = _query,
            FontSize = 11.5,
            CornerRadius = new CornerRadius(999),
            Padding = new Thickness(12, 6)
        };
        AutomationProperties.SetName(_search, L("Search all settings and features"));
        _search.TextChanged += (_, _) => { _query = _search.Text?.Trim() ?? ""; RenderPage(false); };
        rightTools.Children.Add(_search);
        _hideAll = CommandButton("Hide all previews", new("toggle-all"), "toggle-all-previews");
        _hideAll.Padding = new Thickness(11, 6);
        _hideAll.FontSize = 11.5;
        _hideAll.CornerRadius = new CornerRadius(8);
        rightTools.Children.Add(_hideAll);
        var minAll = CommandButton("Minimize all clients", new("minimize-all"), "minimize-all-clients");
        minAll.Padding = new Thickness(11, 6);
        minAll.FontSize = 11.5;
        minAll.CornerRadius = new CornerRadius(8);
        rightTools.Children.Add(minAll);
        Grid.SetColumn(rightTools, 3);
        subRow.Children.Add(rightTools);
        rail.Children.Add(subRow);

        return new Border
        {
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(Color.Parse("#0B1220"), 0.0),
                    new GradientStop(Color.Parse("#0E1729"), 0.5),
                    new GradientStop(Color.Parse("#0B1220"), 1.0)
                }
            },
            BorderBrush = B("#1E2F49"),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Child = rail
        };
    }

    private void AddDeckNav(Panel parent, string id, string title, string icon)
    {
        var line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
        var ico = Icon(icon);
        ico.Width = 14;
        ico.Height = 14;
        line.Children.Add(ico);
        line.Children.Add(Text(title, 11.5, _theme.Text));
        var button = ActionButton(line, () => Navigate(id), "nav-" + id);
        button.Padding = new Thickness(10, 6);
        button.Margin = new Thickness(2, 1);
        button.CornerRadius = new CornerRadius(8);
        button.BorderThickness = new Thickness(1);
        AutomationProperties.SetName(button, L(title));
        _navigation[id] = button;
        parent.Children.Add(button);
    }

    private void RenderCommandDeckOverview()
    {
        var clientCount = _snapshot.Clients.Count;
        var fpsOn = _snapshot.Settings.GetValueOrDefault("FpsEnabled", "False").Equals("True", StringComparison.OrdinalIgnoreCase);
        var visibleCount = _snapshot.AllPreviewsHidden ? 0 : _snapshot.Clients.Count(c => c.PreviewVisible);

        // Asymmetric 2-column Bento grid
        var bento = new Grid { ColumnDefinitions = new ColumnDefinitions("*,330"), ColumnSpacing = 16 };
        var leftCol = new StackPanel { Spacing = 14 };
        var rightCol = new StackPanel { Spacing = 14 };

        // --- LEFT 1: Tactical Command Hero ---
        var heroBadge = new Border
        {
            Background = B(clientCount > 0 ? "#0D2B24" : "#111A2B"),
            BorderBrush = B(clientCount > 0 ? _theme.Positive : "#283B5B"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(999),
            Padding = new Thickness(10, 4),
            HorizontalAlignment = HorizontalAlignment.Left,
            Child = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 6,
                Children =
                {
                    new Border { Width = 7, Height = 7, CornerRadius = new CornerRadius(3.5), Background = B(clientCount > 0 ? _theme.Positive : _theme.Muted), VerticalAlignment = VerticalAlignment.Center },
                    Text(clientCount > 0 ? F($"LIVE  ·  {clientCount} CLIENT(S)") : L("STANDBY"), 10, clientCount > 0 ? _theme.Positive : _theme.Muted, true)
                }
            }
        };
        var profileChip = new Border
        {
            Background = B("#0B1321"),
            BorderBrush = ProfileAccent(),
            BorderThickness = new Thickness(2, 1, 1, 1),
            CornerRadius = new CornerRadius(999),
            Padding = new Thickness(10, 4),
            VerticalAlignment = VerticalAlignment.Top,
            HorizontalAlignment = HorizontalAlignment.Right,
            Child = RawText(_snapshot.ProfileName, 10.5, _theme.Text, true)
        };
        var heroTop = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        heroTop.Children.Add(heroBadge);
        Grid.SetColumn(profileChip, 1);
        heroTop.Children.Add(profileChip);

        var heroActions = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
        var cta1 = ActionButton("Configure previews →", () => Navigate("Previews"), "hero-open-previews", primary: true);
        cta1.CornerRadius = new CornerRadius(8); cta1.Margin = new Thickness(0, 0, 8, 4);
        var cta2 = ActionButton("Hotkeys & cycle", () => Navigate("Switching"), "hero-open-switching");
        cta2.CornerRadius = new CornerRadius(8); cta2.Margin = new Thickness(0, 0, 8, 4);
        var cta3 = ActionButton("Appearance", () => Navigate("Appearance"), "hero-open-appearance");
        cta3.CornerRadius = new CornerRadius(8); cta3.Margin = new Thickness(0, 0, 0, 4);
        heroActions.Children.Add(cta1); heroActions.Children.Add(cta2); heroActions.Children.Add(cta3);

        var heroCard = new Border
        {
            Background = _theme.HeroBackground,
            BorderBrush = B("#234267"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(22, 18),
            Child = new StackPanel
            {
                Spacing = 9,
                Children =
                {
                    heroTop,
                    Text("EVE-O Command Workspace", 25, _theme.Text, true),
                    Text(clientCount == 0
                        ? "Launch EVE to begin. Configure previews, regions and hotkeys anytime."
                        : F($"Profile '{_snapshot.ProfileName}' active · {visibleCount} visible preview(s) ready."), 12.5, _theme.Muted),
                    heroActions
                }
            }
        };
        leftCol.Children.Add(heroCard);

        // --- LEFT 2: Live Fleet Strip ---
        var fleetHeader = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 0, 0, 8) };
        fleetHeader.Children.Add(Text("LIVE FLEET", 10, _theme.Accent, true));
        var fleetCount = Text(clientCount == 0 ? L("STANDBY") : F($"{visibleCount} / {clientCount}"), 10.5, clientCount > 0 ? _theme.Positive : _theme.Muted, true);
        Grid.SetColumn(fleetCount, 1); fleetHeader.Children.Add(fleetCount);
        var fleetBody = new StackPanel { Spacing = 8 };
        fleetBody.Children.Add(fleetHeader);
        if (clientCount == 0)
        {
            fleetBody.Children.Add(new Border
            {
                Background = B("#0B1220"),
                BorderBrush = B("#1E2E47"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(16, 14),
                Child = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"),
                    Children =
                    {
                        new Border
                        {
                            Width = 36, Height = 36, CornerRadius = new CornerRadius(10),
                            Background = B(_theme.AccentSurface), BorderBrush = B("#244468"), BorderThickness = new Thickness(1),
                            Child = CenterIcon("clients"), Margin = new Thickness(0, 0, 12, 0)
                        },
                        PlaceColumn(new StackPanel
                        {
                            Spacing = 2, VerticalAlignment = VerticalAlignment.Center,
                            Children =
                            {
                                Text("Your characters will appear here", 13, _theme.Text, true),
                                Text("Open an EVE client and sign in to a character. EVE-O detects running clients automatically; no manual connection is needed.", 11, _theme.Muted)
                            }
                        }, 1),
                        PlaceColumn(ActionButton("→", () => Navigate("Clients")), 2)
                    }
                }
            });
        }
        else
        {
            var strip = new WrapPanel { Orientation = Orientation.Horizontal };
            foreach (var client in _snapshot.Clients)
            {
                var pilotCard = new Border
                {
                    Background = B("#0D1524"),
                    BorderBrush = B(client.PreviewVisible && !_snapshot.AllPreviewsHidden ? "#23496B" : "#1C293D"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(10, 8),
                    Margin = new Thickness(0, 0, 8, 8),
                    Width = 228,
                    Child = new Grid
                    {
                        ColumnDefinitions = new ColumnDefinitions("34,*,Auto"),
                        Children =
                        {
                            CharacterPortrait(client.Title, 28),
                            PlaceColumn(new StackPanel
                            {
                                Spacing = 1, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 6, 0),
                                Children =
                                {
                                    RawText(client.Title.StartsWith("EVE - ", StringComparison.Ordinal) ? client.Title[6..] : client.Title, 11.5, _theme.Text, true),
                                    Text(client.PreviewVisible && !_snapshot.AllPreviewsHidden ? "Visible" : "Hidden", 9.5, client.PreviewVisible && !_snapshot.AllPreviewsHidden ? _theme.Positive : _theme.Muted)
                                }
                            }, 1),
                            PlaceColumn(BuildMiniVisibilityToggle(client), 2)
                        }
                    }
                };
                strip.Children.Add(pilotCard);
            }
            fleetBody.Children.Add(strip);
        }
        leftCol.Children.Add(Card(fleetBody, new Thickness(14)));

        // --- LEFT 3: 3x2 Architectural Module Grid ---
        var modulesHeader = Text("MODULES", 10, _theme.Accent, true, margin: new Thickness(2, 2, 0, -4));
        leftCol.Children.Add(modulesHeader);
        var moduleGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,*"), RowDefinitions = new RowDefinitions("Auto,Auto"), ColumnSpacing = 10, RowSpacing = 10 };
        AddDeckTile(moduleGrid, 0, 0, "clients", "Clients", F($"{clientCount}"), "Show, hide and color-tag each character's preview.", "Clients", _theme.Accent);
        AddDeckTile(moduleGrid, 1, 0, "preview", "Previews & layout", _snapshot.AllPreviewsHidden ? L("Hidden") : F($"{visibleCount}"), "Tune geometry, fonts, borders and dock regions.", "Previews", "#818CF8");
        AddDeckTile(moduleGrid, 2, 0, "cycle", "Cycle groups & shortcuts", F($"{_snapshot.CycleGroups.Count}"), "Reorder fleet sequences and bind fast hotkeys.", "Switching", _theme.Positive);
        AddDeckTile(moduleGrid, 0, 1, "performance", "Performance & audio", L(fpsOn ? "On" : "Off"), "CPU Sets, frame-rate limits and selective muting.", "FpsAudio", fpsOn ? _theme.Danger : _theme.Positive);
        AddDeckTile(moduleGrid, 1, 1, "chart", _modules.FirstOrDefault(m => m.Id == "Dps")?.Title ?? "Augments", L("Live"), "Combat DPS, repairs, damage flashes & solar system.", "Dps", "#F59E0B");
        AddDeckTile(moduleGrid, 2, 1, "overview", "Regions", L("Dock"), "Define snap areas and drag-dock previews cleanly.", "Regions", "#2DD4BF");
        leftCol.Children.Add(moduleGrid);

        // --- RIGHT 1: Telemetry Stack ---
        var telemetry = new StackPanel { Spacing = 8 };
        telemetry.Children.Add(Text("TELEMETRY", 10, _theme.Accent, true, margin: new Thickness(0, 0, 0, 2)));
        telemetry.Children.Add(TelemetryRow("ACTIVE PREVIEWS", _snapshot.AllPreviewsHidden ? L("Hidden") : visibleCount.ToString(), _snapshot.AllPreviewsHidden ? "Globally hidden from header" : "Visible for current profile", _theme.Accent));
        telemetry.Children.Add(TelemetryRow("CYCLE GROUPS", _snapshot.CycleGroups.Count.ToString(), "Configured switching sequences", _theme.Positive));
        telemetry.Children.Add(TelemetryRow("FRAME LIMITER", L(fpsOn ? "On" : "Off"), fpsOn ? "Robin hook active on launch" : "Zero injection overhead", fpsOn ? _theme.Danger : _theme.Positive));
        telemetry.Children.Add(TelemetryRow("PROFILES", _snapshot.Profiles.Count.ToString(), _snapshot.ProfileName, "#818CF8", rawDetail: true));
        rightCol.Children.Add(Card(telemetry, new Thickness(14)));

        // --- RIGHT 2: Quick Controls Dock ---
        var quick = new StackPanel { Spacing = 8 };
        quick.Children.Add(Text("QUICK CONTROLS", 10, _theme.Accent, true, margin: new Thickness(0, 0, 0, 2)));
        quick.Children.Add(QuickToggleRow("ShowThumbnailsAlwaysOnTop", "Keep previews on top"));
        quick.Children.Add(QuickToggleRow("HideActiveClientThumbnail", "Hide the active character's preview"));
        quick.Children.Add(QuickToggleRow("HideThumbnailsOnLostFocus", "Hide previews outside EVE"));
        quick.Children.Add(QuickToggleRow("ShowThumbnailFrames", "Show preview window frames"));
        rightCol.Children.Add(Card(quick, new Thickness(14)));

        // --- RIGHT 3: Refined Compact Support Strip ---
        var supportRow = new Grid { ColumnDefinitions = new ColumnDefinitions("38,*,Auto") };
        supportRow.Children.Add(SupportPortrait(34));
        var supportText = new StackPanel { Spacing = 1, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 8, 0) };
        supportText.Children.Add(Text("Say thanks", 12, SupportInk, true));
        supportText.Children.Add(Text("Send an ISK gift", 10, SupportInk));
        Grid.SetColumn(supportText, 1); supportRow.Children.Add(supportText);
        var learn = ActionButton("→", ShowSupport, "support-about");
        learn.Padding = new Thickness(9, 5);
        learn.Background = B("#40341E");
        learn.BorderBrush = B(SupportInk);
        learn.Foreground = B(SupportInk);
        Grid.SetColumn(learn, 2); supportRow.Children.Add(learn);
        rightCol.Children.Add(new Border
        {
            Background = B(SupportSurface),
            BorderBrush = B("#5A4726"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(12, 10),
            Child = supportRow
        });

        bento.Children.Add(leftCol);
        Grid.SetColumn(rightCol, 1);
        bento.Children.Add(rightCol);
        _page.Children.Add(bento);
    }

    private ToggleSwitch BuildMiniVisibilityToggle(ClientItem client)
    {
        var toggle = new ToggleSwitch { IsChecked = client.PreviewVisible, OnContent = "", OffContent = "", MinWidth = 42, Name = "deck-client-" + client.Title };
        AutomationProperties.SetName(toggle, F($"Preview visible for {client.Title}"));
        toggle.IsCheckedChanged += async (_, _) => await Run(new("client-visible", client.Title, (toggle.IsChecked == true).ToString()));
        return toggle;
    }

    private static Control PlaceColumn(Control control, int col)
    {
        Grid.SetColumn(control, col);
        return control;
    }

    private Control CenterIcon(string icon)
    {
        var g = Icon(icon);
        g.HorizontalAlignment = HorizontalAlignment.Center;
        g.VerticalAlignment = VerticalAlignment.Center;
        return g;
    }

    private Border TelemetryRow(string title, string value, string detail, string accent, bool rawDetail = false)
    {
        var bar = new Border { Width = 3, CornerRadius = new CornerRadius(1.5), Background = B(accent), Margin = new Thickness(0, 2, 10, 2) };
        var labels = new StackPanel { Spacing = 1, VerticalAlignment = VerticalAlignment.Center };
        labels.Children.Add(Text(title, 9.5, _theme.Muted, true));
        labels.Children.Add(rawDetail ? RawText(detail, 10.5, _theme.Muted) : Text(detail, 10.5, _theme.Muted));
        var val = Text(value, 17, _theme.Text, true, HorizontalAlignment.Right);
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        grid.Children.Add(bar);
        Grid.SetColumn(labels, 1); grid.Children.Add(labels);
        Grid.SetColumn(val, 2); grid.Children.Add(val);
        return new Border
        {
            Background = B("#0B1220"),
            BorderBrush = B("#1A2940"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(9),
            Padding = new Thickness(10, 8),
            Child = grid
        };
    }

    private Control QuickToggleRow(string key, string label)
    {
        var enabled = _snapshot.Settings.GetValueOrDefault(key, "False").Equals("True", StringComparison.OrdinalIgnoreCase);
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var text = Text(label, 11.5, _theme.Text);
        text.Margin = new Thickness(0, 0, 8, 0);
        row.Children.Add(text);
        var toggle = new ToggleSwitch { IsChecked = enabled, OnContent = "", OffContent = "", MinWidth = 42, Name = "quick-" + key };
        AutomationProperties.SetName(toggle, L(label));
        toggle.IsCheckedChanged += async (_, _) => await Run(new("setting", key, (toggle.IsChecked == true).ToString()));
        Grid.SetColumn(toggle, 1); row.Children.Add(toggle);
        return new Border
        {
            Background = B("#0B1220"),
            BorderBrush = B("#1A2940"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(10, 5),
            Child = row
        };
    }

    private void AddDeckTile(Grid grid, int col, int row, string icon, string title, string badgeText, string detail, string destination, string accent)
    {
        var top = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        top.Children.Add(new Border
        {
            Width = 30, Height = 30, CornerRadius = new CornerRadius(8),
            Background = B(_theme.Inset), BorderBrush = B(accent), BorderThickness = new Thickness(1),
            Child = CenterIcon(icon)
        });
        var pill = new Border
        {
            Background = B("#0B1321"), BorderBrush = B("#213451"), BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(999), Padding = new Thickness(8, 2), VerticalAlignment = VerticalAlignment.Center,
            Child = RawText(badgeText, 10, accent, true)
        };
        Grid.SetColumn(pill, 2); top.Children.Add(pill);

        var body = new StackPanel { Spacing = 8 };
        body.Children.Add(top);
        body.Children.Add(Text(title, 12.5, _theme.Text, true));
        body.Children.Add(Text(detail, 10.5, _theme.Muted));

        var btn = ActionButton(body, () => Navigate(destination), "deck-tile-" + destination);
        btn.HorizontalAlignment = HorizontalAlignment.Stretch;
        btn.VerticalAlignment = VerticalAlignment.Stretch;
        btn.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        btn.VerticalContentAlignment = VerticalAlignment.Top;
        btn.Padding = new Thickness(12);
        btn.Background = B(_theme.Surface);
        btn.BorderBrush = B("#1F304A");
        btn.BorderThickness = new Thickness(1);
        btn.CornerRadius = new CornerRadius(12);
        Grid.SetColumn(btn, col);
        Grid.SetRow(btn, row);
        grid.Children.Add(btn);
    }

    private void RenderCommandDeckClients()
    {
        Heading("Clients", "Choose which characters have a preview. Visibility is saved in this profile.", "LIVE FLEET");
        _page.Children.Add(ActionButton("Character colors & minimization", () => Navigate("ClientSettings"), "open-client-settings"));
        if (_backend is IWorkspaceApplications) AddApplicationPreviews();
        if (_snapshot.AllPreviewsHidden)
            _page.Children.Add(Card(new StackPanel { Spacing = 8, Children = { Text("All previews are temporarily hidden", 15, _theme.Text, true), Text("Individual switches below remain saved. Use Show all previews in the header to reveal enabled previews.", 12, _theme.Muted) } }));
        if (_snapshot.Clients.Count == 0)
        {
            _page.Children.Add(Card(new StackPanel { Spacing = 12, Margin = new Thickness(12, 28), Children = { Icon("clients"), Text("Your characters will appear here", 22, _theme.Text, true), Text("Open an EVE client and sign in to a character. EVE-O detects running clients automatically; no manual connection is needed.", 13, _theme.Muted), ActionButton("Configure previews while you wait", () => Navigate("Previews"), primary: true) } }));
            return;
        }
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 12, RowSpacing = 12 };
        int rowsNeeded = (_snapshot.Clients.Count + 1) / 2;
        for (int r = 0; r < rowsNeeded; r++) grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        for (int i = 0; i < _snapshot.Clients.Count; i++)
        {
            var client = _snapshot.Clients[i];
            var line = new Grid { ColumnDefinitions = new ColumnDefinitions("44,*,Auto") };
            line.Children.Add(CharacterPortrait(client.Title, 32));
            var details = new StackPanel { Spacing = 4, Margin = new Thickness(4, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center, Children = { RawText(client.Title, 13.5, _theme.Text, true), Text(_snapshot.AllPreviewsHidden ? "Detected · globally hidden" : client.PreviewVisible ? "Detected · preview enabled" : "Detected · preview hidden", 11, _theme.Muted) } };
            Grid.SetColumn(details, 1); line.Children.Add(details);
            var toggle = new ToggleSwitch { IsChecked = client.PreviewVisible, OnContent = L("Visible"), OffContent = L("Hidden"), Name = "client-" + client.Title };
            AutomationProperties.SetName(toggle, F($"Preview visible for {client.Title}"));
            toggle.IsCheckedChanged += async (_, _) => await Run(new("client-visible", client.Title, (toggle.IsChecked == true).ToString()));
            Grid.SetColumn(toggle, 2); line.Children.Add(toggle);
            var card = Card(line, new Thickness(14));
            Grid.SetColumn(card, i % 2);
            Grid.SetRow(card, i / 2);
            grid.Children.Add(card);
        }
        _page.Children.Add(grid);
    }

    private void RenderCommandDeckAppearance()
    {
        Heading("Make yourself at home.", "Choose the look that works for you. Your theme applies to every profile.", "APPEARANCE");
        AddLanguageSettings();
        _page.Children.Add(ActionButton("Thumbnail right-click menu…", () => Navigate("ThumbnailMenu"), "thumbnail-menu-settings"));
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), RowDefinitions = new RowDefinitions("Auto,Auto"), ColumnSpacing = 12, RowSpacing = 12 };
        int i = 0;
        foreach (var name in WorkspaceTheme.AllNames)
        {
            var palette = WorkspaceTheme.Get(name);
            var selected = _theme.Name == name;
            var mini = BuildThemeMiniature(palette, isDeck: name == "Obsidian");
            var explanation = name switch { "Obsidian" => "Deep space obsidian surfaces with electric cyan tactical accents.", "Light" => "Bright surfaces and crisp contrast for daylight sessions.", "Dark" => "Quiet, deep surfaces that are comfortable alongside EVE.", _ => L("Classic layout.") + " " + L(LegacyThemeDescription) };
            var select = CommandButton(selected ? L("Selected") : F($"Use {L(name)}"), new("theme", Value: name), "theme-" + name, true);
            select.IsEnabled = !selected;
            select.HorizontalAlignment = HorizontalAlignment.Left;
            var topLine = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
            topLine.Children.Add(Text(name, 16, _theme.Text, true));
            if (name == "Obsidian")
            {
                var badge = new Border { Background = B(_theme.AccentSurface), BorderBrush = B(_theme.Accent), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(999), Padding = new Thickness(8, 2), VerticalAlignment = VerticalAlignment.Center, Child = Text("COMMAND DECK", 8.5, _theme.Accent, true) };
                Grid.SetColumn(badge, 1); topLine.Children.Add(badge);
            }
            var content = new Grid { ColumnDefinitions = new ColumnDefinitions("118,*"), ColumnSpacing = 12 };
            content.Children.Add(mini);
            var info = new StackPanel { Spacing = 6, VerticalAlignment = VerticalAlignment.Center, Children = { topLine, Text(explanation, 11.5, _theme.Muted), select } };
            Grid.SetColumn(info, 1); content.Children.Add(info);
            var card = Card(content, new Thickness(14));
            if (selected) card.BorderBrush = B(_theme.Accent);
            Grid.SetColumn(card, i % 2);
            Grid.SetRow(card, i / 2);
            grid.Children.Add(card);
            i++;
        }
        _page.Children.Add(grid);
        _page.Children.Add(Card(new StackPanel { Spacing = 8, Children = { Text("Recognize your active profile", 15, _theme.Text, true), Text("Give each profile its own accent color so you can tell at a glance which one is loaded. Your chosen Obsidian, Light, Dark or Legacy theme still applies to every profile.", 12, _theme.Muted), ActionButton("Customize this profile’s color →", () => Navigate("Profiles"), "appearance-profile-accent") } }));
    }

    private static Control BuildThemeMiniature(WorkspaceTheme palette, bool isDeck)
    {
        if (isDeck)
        {
            // Miniature shows horizontal top command rail + asymmetric Bento grid!
            var root = new Grid { RowDefinitions = new RowDefinitions("16,*"), Width = 112, Height = 76, Background = B(palette.Background) };
            root.Children.Add(new Border { Background = B(palette.Sidebar), BorderBrush = B(palette.Border), BorderThickness = new Thickness(0, 0, 0, 1), Child = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3, Margin = new Thickness(5, 5), Children = { new Border { Width = 12, Height = 5, Background = B(palette.Accent), CornerRadius = new CornerRadius(2) }, new Border { Width = 16, Height = 5, Background = B(palette.Border), CornerRadius = new CornerRadius(2) }, new Border { Width = 14, Height = 5, Background = B(palette.Border), CornerRadius = new CornerRadius(2) } } } });
            var body = new Grid { ColumnDefinitions = new ColumnDefinitions("*,28"), Margin = new Thickness(5), ColumnSpacing = 4 };
            var left = new StackPanel { Spacing = 4, Children = { new Border { Height = 24, Background = B(palette.Surface), BorderBrush = B("#234267"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4) }, new Border { Height = 18, Background = B(palette.Surface), BorderBrush = B(palette.Border), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4) } } };
            var right = new Border { Background = B(palette.Surface), BorderBrush = B(palette.Border), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4) };
            body.Children.Add(left); Grid.SetColumn(right, 1); body.Children.Add(right);
            Grid.SetRow(body, 1); root.Children.Add(body);
            return new Border { CornerRadius = new CornerRadius(7), ClipToBounds = true, BorderBrush = B("#234267"), BorderThickness = new Thickness(1), Child = root, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
        }
        var miniature = new Grid { ColumnDefinitions = new ColumnDefinitions("30,*"), Width = 112, Height = 76, Background = B(palette.Background), ClipToBounds = true };
        miniature.Children.Add(new Border { Background = B(palette.Sidebar), BorderBrush = B(palette.Border), BorderThickness = new Thickness(0, 0, 1, 0), Child = new StackPanel { Margin = new Thickness(4, 8), Spacing = 5, Children = { new Border { Height = 5, Background = B(palette.Accent), CornerRadius = new CornerRadius(2) }, new Border { Height = 5, Background = B(palette.Border) }, new Border { Height = 5, Background = B(palette.Border) } } } });
        var miniContent = new StackPanel { Margin = new Thickness(7, 9), Spacing = 7, Children = { new Border { Height = 5, Width = 37, Background = B(palette.Text), HorizontalAlignment = HorizontalAlignment.Left }, new Border { Height = 21, Background = B(palette.Surface), BorderBrush = B(palette.Border), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(palette.Radius / 2) }, new Border { Height = 12, Background = B(palette.Surface), BorderBrush = B(palette.Border), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(palette.Radius / 2) } } };
        Grid.SetColumn(miniContent, 1); miniature.Children.Add(miniContent);
        return new Border { CornerRadius = new CornerRadius(7), ClipToBounds = true, BorderBrush = B(palette.Border), BorderThickness = new Thickness(1), Child = miniature, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
    }
}
