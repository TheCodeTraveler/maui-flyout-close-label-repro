using Microsoft.Maui.Controls.Hosting;
using Microsoft.Maui.Hosting;

namespace FlyoutLabelRepro;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp() => MauiApp.CreateBuilder().UseMauiApp<ReproApp>().Build();
}
