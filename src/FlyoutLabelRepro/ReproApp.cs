using Microsoft.Maui;
using Microsoft.Maui.Controls;

namespace FlyoutLabelRepro;

public class ReproApp : Application
{
	protected override Window CreateWindow(IActivationState? activationState) => new(new ReproShell());
}

public class ReproShell : Shell
{
	public ReproShell()
	{
		FlyoutBehavior = FlyoutBehavior.Flyout;
		Items.Add(new ShellContent { Title = "Home", Content = new ReproPage() });
		Items.Add(new ShellContent { Title = "Other", Content = new ContentPage { Title = "Other" } });
	}
}

public class ReproPage : ContentPage
{
	public ReproPage()
	{
		Title = "Home";
		Content = new Label { Text = "Flyout label repro", HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
		Loaded += async (_, _) => await FlyoutLabelProbe.RunAsync(ReproMode.Current, () => Shell.Current.FlyoutIsPresented = true);
	}
}
