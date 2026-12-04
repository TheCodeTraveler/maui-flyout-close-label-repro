using Android.App;
using Android.OS;
using Microsoft.Maui;

namespace FlyoutLabelRepro;

// A fixed Name lets ci/run-legs.sh start the activity by component name
[Activity(Name = "com.example.flyoutlabelrepro.MainActivity", Theme = "@style/Maui.SplashTheme", MainLauncher = true, Exported = true)]
public class MainActivity : MauiAppCompatActivity
{
	protected override void OnCreate(Bundle? savedInstanceState)
	{
		ReproMode.Current = Intent?.GetStringExtra("mode") ?? ReproMode.Bug;
		base.OnCreate(savedInstanceState);
	}
}

public static class ReproMode
{
	public const string Bug = "bug";
	public const string Control = "control";
	public const string Fix = "fix";

	public static string Current { get; set; } = Bug;
}
