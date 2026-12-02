using System.Diagnostics;
using System.Windows;

namespace RecipeManager.Views.Dialogs;

public partial class VideoPlayerDialog : Window
{
    private readonly string _videoUrl;
    private readonly string _embedUrl;

    public VideoPlayerDialog(string title, string videoUrl, string embedUrl)
    {
        InitializeComponent();
        _videoUrl = videoUrl;
        _embedUrl = embedUrl;

        VideoTitleText.Text = title;
        FallbackUrlText.Text = videoUrl;

        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        try
        {
            // Initialize WebView2
            await VideoWebView.EnsureCoreWebView2Async();
            VideoWebView.CoreWebView2.Navigate(_embedUrl);
        }
        catch
        {
            // If WebView2 fails to initialize, show the fallback panel
            VideoWebView.Visibility = Visibility.Collapsed;
            FallbackPanel.Visibility = Visibility.Visible;
        }
    }

    private void OnOpenInBrowserClick(object sender, RoutedEventArgs e)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = _videoUrl,
                UseShellExecute = true
            };
            Process.Start(psi);
        }
        catch
        {
            MessageBox.Show($"Could not open browser for URL:\n{_videoUrl}", "Playback Error", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void OnCloseClick(object sender, RoutedEventArgs e)
    {
        try
        {
            VideoWebView.Dispose();
        }
        catch
        {
            // Ignore
        }
        Close();
    }

    protected override void OnClosed(EventArgs e)
    {
        try
        {
            VideoWebView.Dispose();
        }
        catch
        {
            // Ignore
        }
        base.OnClosed(e);
    }
}
