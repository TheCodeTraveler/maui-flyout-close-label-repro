using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Android.Util;
using AndroidX.Core.View;
using AndroidX.DrawerLayout.Widget;
using Microsoft.Maui.ApplicationModel;
using AToolbar = AndroidX.AppCompat.Widget.Toolbar;

namespace FlyoutLabelRepro;

public static class FlyoutLabelProbe
{
	const string logTag = "FlyoutLabelRepro";
	const string fixedCloseLabel = "Close navigation drawer";
	static readonly TimeSpan findViewsTimeout = TimeSpan.FromSeconds(30);
	static readonly TimeSpan drawerOpenTimeout = TimeSpan.FromSeconds(15);
	static readonly TimeSpan settleDelay = TimeSpan.FromMilliseconds(1500);

	public static async Task RunAsync(string mode, Action openFlyout)
	{
		try
		{
			var (toolbar, drawer) = await WaitForShellViewsAsync();

			if (mode is ReproMode.Fix)
			{
				// DrawerLayout notifies the newest listener first, so Shell's toggle runs after this one; posting the label defers it until the toggle has set "OK"
				drawer.AddDrawerListener(new CloseLabelListener(toolbar));
			}

			// A late startup UpdateLeftBarButtonItem rewrites the label
			await Task.Delay(settleDelay);

			var drawerIsOpen = false;
			if (mode is not ReproMode.Control)
			{
				openFlyout();
				drawerIsOpen = await WaitForDrawerToOpenAsync(drawer);
			}

			await Task.Delay(settleDelay);

			Report(new Dictionary<string, object?>
			{
				["mode"] = mode,
				["drawerOpen"] = drawerIsOpen,
				["description"] = toolbar.NavigationContentDescription,
				["apiLevel"] = (int)Android.OS.Build.VERSION.SdkInt,
			});
		}
		catch (Exception exception)
		{
			Log.Error(logTag, "FLYOUT_ERROR " + exception);
		}
	}

	static void Report(Dictionary<string, object?> result) => Log.Info(logTag, "FLYOUT_RESULT " + JsonSerializer.Serialize(result));

	static async Task<bool> WaitForDrawerToOpenAsync(DrawerLayout drawer)
	{
		var stopwatch = Stopwatch.StartNew();
		while (stopwatch.Elapsed < drawerOpenTimeout)
		{
			if (drawer.IsDrawerOpen(GravityCompat.Start))
			{
				return true;
			}

			await Task.Delay(100);
		}

		return false;
	}

	static async Task<(AToolbar Toolbar, DrawerLayout Drawer)> WaitForShellViewsAsync()
	{
		var stopwatch = Stopwatch.StartNew();
		while (stopwatch.Elapsed < findViewsTimeout)
		{
			var root = Platform.CurrentActivity?.Window?.DecorView;
			if (root is not null)
			{
				var toolbar = FindAll<AToolbar>(root).FirstOrDefault(static candidate => candidate.NavigationIcon is not null && !string.IsNullOrEmpty(candidate.NavigationContentDescription));
				var drawer = FindAll<DrawerLayout>(root).FirstOrDefault();
				if (toolbar is not null && drawer is not null)
				{
					return (toolbar, drawer);
				}
			}

			await Task.Delay(200);
		}

		throw new TimeoutException("The Shell toolbar with a navigation button and its DrawerLayout were not found.");
	}

	static IEnumerable<T> FindAll<T>(Android.Views.View view) where T : Android.Views.View
	{
		if (view is T match)
		{
			yield return match;
		}

		if (view is Android.Views.ViewGroup group)
		{
			for (var index = 0; index < group.ChildCount; index++)
			{
				foreach (var child in FindAll<T>(group.GetChildAt(index)!))
				{
					yield return child;
				}
			}
		}
	}

	sealed class CloseLabelListener(AToolbar toolbar) : Java.Lang.Object, DrawerLayout.IDrawerListener
	{
		public void OnDrawerOpened(Android.Views.View drawerView) => toolbar.Post(() => toolbar.NavigationContentDescription = fixedCloseLabel);

		public void OnDrawerClosed(Android.Views.View drawerView)
		{
		}

		public void OnDrawerSlide(Android.Views.View drawerView, float slideOffset)
		{
		}

		public void OnDrawerStateChanged(int newState)
		{
		}
	}
}
