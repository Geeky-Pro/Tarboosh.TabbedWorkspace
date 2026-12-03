using System;
using System.Threading;
using System.Windows;
using System.Windows.Shell;
using Tarboosh.UI;
using Xunit;

namespace Tarboosh.TabbedWorkspace.IntegrationTests;

public sealed class ChromelessWindowTests
{
    [Fact]
    public void ChromelessWindow_UsesCustomResizableCaptionFrame()
    {
        RunOnStaThread(() =>
        {
            var window = new ChromelessWindow();
            var chrome = WindowChrome.GetWindowChrome(window);

            Assert.Equal(WindowStyle.None, window.WindowStyle);
            Assert.Equal(ResizeMode.CanResize, window.ResizeMode);
            Assert.NotNull(chrome);
            Assert.Equal(44, chrome.CaptionHeight);
            Assert.Equal(new Thickness(6), chrome.ResizeBorderThickness);
            Assert.Equal(new Thickness(0), chrome.GlassFrameThickness);
            Assert.False(chrome.UseAeroCaptionButtons);
            window.Close();
        });
    }

    private static void RunOnStaThread(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (failure is not null)
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
    }
}
