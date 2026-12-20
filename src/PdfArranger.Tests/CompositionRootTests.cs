using Microsoft.Extensions.DependencyInjection;
using PdfArranger.App;
using PdfArranger.App.ViewModels;

namespace PdfArranger.Tests;

public class CompositionRootTests
{
    [Fact]
    public void BuildServices_liefert_MainWindowViewModel()
    {
        using var services = CompositionRoot.BuildServices();

        var viewModel = services.GetRequiredService<MainWindowViewModel>();

        Assert.NotNull(viewModel);
    }

    [Fact]
    public void Speichern_ist_ohne_Markierung_nicht_ausfuehrbar()
    {
        var viewModel = new MainWindowViewModel();

        Assert.False(viewModel.MarkierteBlaetterSpeichernCommand.CanExecute(null));
        Assert.True(viewModel.PdfLadenCommand.CanExecute(null));
    }
}
