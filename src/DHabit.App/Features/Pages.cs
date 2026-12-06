using DHabit.App.Controls;
using DHabit.App.ViewModels;

namespace DHabit.App.Features;

public partial class TodayPage : ContentPage
{
    readonly TodayViewModel _vm;

    public TodayPage(TodayViewModel vm)
    {
        InitializeComponent();
        this.ConstrainWidth();
        BindingContext = _vm = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadAsync();
    }
}

public partial class HabitDetailPage : ContentPage
{
    readonly HabitDetailViewModel _vm;

    public HabitDetailPage(HabitDetailViewModel vm)
    {
        InitializeComponent();
        this.ConstrainWidth();
        BindingContext = _vm = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _vm.Attach();
        await _vm.LoadAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _vm.Detach();
    }
}

public partial class HabitEditorPage : ContentPage
{
    public HabitEditorPage(HabitEditorViewModel vm)
    {
        InitializeComponent();
        this.ConstrainWidth();
        BindingContext = vm;
    }
}

public partial class StatsPage : ContentPage
{
    readonly StatsViewModel _vm;

    public StatsPage(StatsViewModel vm)
    {
        InitializeComponent();
        this.ConstrainWidth();
        BindingContext = _vm = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadAsync();
    }
}

public partial class SettingsPage : ContentPage
{
    readonly SettingsViewModel _vm;

    public SettingsPage(SettingsViewModel vm)
    {
        InitializeComponent();
        this.ConstrainWidth();
        BindingContext = _vm = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadAsync();
    }
}

public partial class ArchivedPage : ContentPage
{
    readonly ArchivedViewModel _vm;

    public ArchivedPage(ArchivedViewModel vm)
    {
        InitializeComponent();
        this.ConstrainWidth();
        BindingContext = _vm = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadAsync();
    }
}

public partial class AboutPage : ContentPage
{
    public AboutPage()
    {
        InitializeComponent();
        this.ConstrainWidth();
        VersionLabel.Text = Loc.T("version", Services.BackupService.AppVersion);
        _ = LoadLicensesAsync();
    }

    async void OnPrivacyClicked(object? sender, EventArgs e)
    {
        const string baseUrl = "https://juanvelez89.github.io/d-habit/privacy/";
        var url = Loc.Language == "es" ? baseUrl : baseUrl + "en.html";
        try { await Launcher.Default.OpenAsync(new Uri(url)); }
        catch (Exception) { await Services.Dialogs.InfoAsync(url); }
    }

    async Task LoadLicensesAsync()
    {
        try
        {
            var parts = new List<string>();
            foreach (var f in new[] { "OFL-Bricolage.txt", "OFL-IBMPlex.txt" })
            {
                await using var s = await FileSystem.OpenAppPackageFileAsync(f);
                using var r = new StreamReader(s);
                parts.Add(await r.ReadToEndAsync());
            }
            LicenseLabel.Text = string.Join("\n\n————————\n\n", parts);
        }
        catch { LicenseLabel.Text = "SIL Open Font License 1.1 — Bricolage Grotesque, IBM Plex Sans, IBM Plex Mono."; }
    }
}

public partial class OnboardingPage : ContentPage
{
    public OnboardingPage(OnboardingViewModel vm)
    {
        InitializeComponent();
        this.ConstrainWidth();
        BindingContext = vm;
    }
}



