using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace trunk;

public partial class MainWindow : Window
{
    private class Tab
    {
        public Guid Id { get; init; }
        public Grid Host { get; init; } = null!;
        public WebView2 View { get; init; } = null!;
        public string? Title { get; set; }
        public string? Url { get; set; }
    }

    private readonly Dictionary<Guid, Tab> _tabs = new();
    private Guid? _activeTab;
    private readonly ObservableCollection<string> _history = new();

    public MainWindow()
    {
        InitializeComponent();
        foreach (var h in HistoryManager.Load()) _history.Add(h);
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object? sender, RoutedEventArgs e)
    {
        // Hide system chrome and allow custom titlebar
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.CanResize;

        await EnsureCoreAsync(UiView);
        UiView.CoreWebView2.WebMessageReceived += UiMessageReceived;

        // Load HTML UI from embedded strings (single-file friendly)
        UiView.NavigateToString(UiDoc.Build());

        // Create first tab
        var tab = await CreateTabAndActivate();
        tab.View.CoreWebView2.Navigate("https://www.google.com");
    }

    private async Task EnsureCoreAsync(WebView2 w)
    {
        if (w.CoreWebView2 == null)
            await w.EnsureCoreWebView2Async();
    }

    private async Task<Tab> CreateTabAndActivate()
    {
        var id = Guid.NewGuid();
        var host = new Grid { Opacity = 0 };
        var wv = new WebView2();
        host.Children.Add(wv);
        ContentHost.Children.Add(host);
        await EnsureCoreAsync(wv);

        var tab = new Tab { Id = id, Host = host, View = wv };
        _tabs[id] = tab;

        wv.NavigationCompleted += async (_, __) =>
        {
            await UpdateHtmlTagAsync(tab);
            FadeIn(tab.Host);
            if (UiView.CoreWebView2 != null)
            {
                var title = wv.CoreWebView2.DocumentTitle;
                tab.Title = string.IsNullOrWhiteSpace(title) ? "(untitled)" : title;
                SendToUi(new { type = "tab-updated", id, title = tab.Title, url = wv.Source?.ToString() });
            }
        };

        wv.CoreWebView2.DocumentTitleChanged += (_, __) =>
        {
            tab.Title = wv.CoreWebView2.DocumentTitle;
            SendToUi(new { type = "tab-updated", id, title = tab.Title, url = wv.Source?.ToString() });
        };

        ActivateTab(id);
        SendToUi(new { type = "tab-created", id, title = "New Tab" });
        return tab;
    }

    private void ActivateTab(Guid id)
    {
        _activeTab = id;
        foreach (var kv in _tabs)
            kv.Value.Host.Visibility = kv.Key == id ? Visibility.Visible : Visibility.Collapsed;
        SendToUi(new { type = "tab-activated", id });
    }

    private async void UiMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            var msg = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(e.WebMessageAsJson);
            if (msg == null || !msg.TryGetValue("type", out var typeEl)) return;
            var type = typeEl.GetString();
            switch (type)
            {
                case "init":
                    // seed history
                    SendToUi(new { type = "history", items = _history });
                    if (_activeTab is Guid actId && _tabs.TryGetValue(actId, out var t))
                        SendToUi(new { type = "tab-activated", id = actId });
                    break;
                case "new-tab":
                    await CreateTabAndActivate();
                    break;
                case "activate-tab":
                    if (msg.TryGetValue("id", out var idEl) && Guid.TryParse(idEl.GetString(), out var id))
                        if (_tabs.ContainsKey(id)) ActivateTab(id);
                    break;
                case "close-tab":
                    if (msg.TryGetValue("id", out var cidEl) && Guid.TryParse(cidEl.GetString(), out var cid))
                        CloseTab(cid);
                    break;
                case "navigate":
                    if (msg.TryGetValue("id", out var nidEl) && Guid.TryParse(nidEl.GetString(), out var nid)
                        && msg.TryGetValue("input", out var inpEl))
                    {
                        var input = inpEl.GetString() ?? string.Empty;
                        await NavigateAsync(nid, input);
                        AddToHistory(input);
                    }
                    break;
            }
        }
        catch { /* ignore malformed */ }
    }

    private void CloseTab(Guid id)
    {
        if (_tabs.Remove(id, out var tab))
        {
            ContentHost.Children.Remove(tab.Host);
            SendToUi(new { type = "tab-closed", id });

            if (_activeTab == id)
            {
                var next = _tabs.Keys.FirstOrDefault();
                if (next != Guid.Empty) ActivateTab(next);
            }
        }
    }

    private async Task NavigateAsync(Guid id, string input)
    {
        if (!_tabs.TryGetValue(id, out var tab)) return;
        await EnsureCoreAsync(tab.View);
        var url = BuildUrl(input);
        tab.Host.Opacity = 0;
        tab.View.CoreWebView2.Navigate(url);
    }

    private static string BuildUrl(string input)
    {
        if (Uri.TryCreate(input, UriKind.Absolute, out var absolute) && (absolute.Scheme == Uri.UriSchemeHttp || absolute.Scheme == Uri.UriSchemeHttps))
            return absolute.ToString();
        if (input.Contains('.') && !input.Contains(' '))
            return $"https://{input}";
        var q = Uri.EscapeDataString(input);
        return $"https://www.google.com/search?q={q}";
    }

    private async Task UpdateHtmlTagAsync(Tab tab)
    {
        try
        {
            if (tab.View.CoreWebView2 == null) return;
            const string js = @"(function(){var e=document.documentElement;var s='<html';for (var i=0;i<e.attributes.length;i++){var a=e.attributes[i];s+= ' ' + a.name + '=""' + a.value + '""'; } return s+'>';})()";
            var result = await tab.View.ExecuteScriptAsync(js);
            if (!string.IsNullOrWhiteSpace(result))
            {
                if (result.StartsWith("\"") && result.EndsWith("\""))
                    result = JsonSerializer.Deserialize<string>(result) ?? result.Trim('"');
                SendToUi(new { type = "html-tag", id = tab.Id, tag = result });
            }
        }
        catch { }
    }

    private void AddToHistory(string entry)
    {
        if (_history.Contains(entry)) return;
        _history.Insert(0, entry);
        while (_history.Count > 100) _history.RemoveAt(_history.Count - 1);
        HistoryManager.Save(_history.ToList());
        SendToUi(new { type = "history", items = _history });
    }

    private static void FadeIn(UIElement element)
    {
        var anim = new DoubleAnimation { From = 0, To = 1, Duration = TimeSpan.FromMilliseconds(360), EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };
        element.BeginAnimation(UIElement.OpacityProperty, anim);
    }

    private void SendToUi(object payload)
    {
        try
        {
            if (UiView.CoreWebView2 != null)
                UiView.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(payload));
        }
        catch { }
    }
    private static bool HasAncestor<T>(DependencyObject? d) where T : DependencyObject
    {
        while (d != null)
        {
            if (d is T) return true;
            d = VisualTreeHelper.GetParent(d);
        }
        return false;
    }

    private void TitleBar_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        // Allow dragging anywhere in the title row except when clicking buttons
        if (HasAncestor<Button>(e.OriginalSource as DependencyObject)) return;
        try { DragMove(); } catch { }
    }

    private void MinBtn_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void MaxBtn_Click(object sender, RoutedEventArgs e)
    {
        if (WindowState == WindowState.Maximized)
        {
            WindowState = WindowState.Normal;
            MaxBtn.ToolTip = "Maximize";
        }
        else
        {
            WindowState = WindowState.Maximized;
            MaxBtn.ToolTip = "Restore";
        }
    }

    private void CloseBtn_Click(object sender, RoutedEventArgs e) => Close();
}
