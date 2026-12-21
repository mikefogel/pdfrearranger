using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Microsoft.Extensions.DependencyInjection;
using PdfArranger.App.Dienste;
using PdfArranger.Core.Dienste;
using PdfArranger.App.ViewModels;
using PdfArranger.App.Views;

namespace PdfArranger.App;

public partial class App : Application
{
    private ServiceProvider? _services;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        _services = CompositionRoot.BuildServices();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var hauptansicht = _services.GetRequiredService<HauptansichtViewModel>();
            _ = hauptansicht.InitialisierenAsync();
            _ = _services.GetRequiredService<SammelspalteViewModel>().InitialisierenAsync();
            var fenster = new MainWindow
            {
                DataContext = _services.GetRequiredService<MainWindowViewModel>()
            };
            _services.GetRequiredService<FensterProvider>().Setzen(fenster);
            desktop.MainWindow = fenster;
            StartDateienLaden(desktop.Args, (MainWindowViewModel)fenster.DataContext!);
            desktop.Exit += (_, _) => _services.Dispose();
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>Lädt per Kommandozeile übergebene Dateien, sobald die UI-Schleife läuft.</summary>
    private void StartDateienLaden(string[]? args, MainWindowViewModel vm)
    {
        var pfade = StartArgumente.Pfade(args ?? [], Environment.CurrentDirectory);
        if (pfade.Count == 0)
            return;
        var meldungen = _services!.GetRequiredService<IMeldungsDienst>();
        Dispatcher.UIThread.Post(async () =>
        {
            try
            {
                await vm.LadePfadeAsync(pfade);
            }
            catch (Exception ex)
            {
                meldungen.FehlerMelden($"Start-Dateien konnten nicht geladen werden: {ex.Message}");
            }
        }, DispatcherPriority.Background);
    }
}
