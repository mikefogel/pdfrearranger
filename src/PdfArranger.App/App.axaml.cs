using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Microsoft.Extensions.DependencyInjection;
using PdfArranger.App.Dienste;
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
            desktop.Exit += (_, _) => _services.Dispose();
        }

        base.OnFrameworkInitializationCompleted();
    }
}
