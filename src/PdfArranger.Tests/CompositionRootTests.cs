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
}
