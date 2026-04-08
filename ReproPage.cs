using Esri.ArcGISRuntime.Geometry;
using Esri.ArcGISRuntime.Mapping;
using Esri.ArcGISRuntime.Maui;
using Esri.ArcGISRuntime.UI;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;

namespace Issue14230Maui;

public sealed class ReproPage : ContentPage
{
    private readonly Label _statusLabel;
    private readonly Button _stressButton;
    private readonly ContentView _mapHost;
    private MapView? _mapView;
    private CancellationTokenSource? _stressTokenSource;
    private int _stepCounter;
    private int _mapGeneration;
    private int _contentGeneration;

    public ReproPage()
    {
        Title = "Issue 14230 Repro";
        BackgroundColor = Colors.White;

        _statusLabel = new Label
        {
            Text = "Ready",
            FontSize = 14,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#0F172A"),
        };

        _stressButton = new Button
        {
            Text = "Start Stress",
            BackgroundColor = Color.FromArgb("#1D4ED8"),
            TextColor = Colors.White,
            FontAttributes = FontAttributes.Bold,
        };
        _stressButton.Clicked += (_, _) => ToggleStress();

        _mapHost = new ContentView
        {
            HeightRequest = 420,
        };
        ReplaceMapView();

        Content = BuildRootContent();

        ReproEnvironment.LifecycleChanged += OnLifecycleChanged;
    }

    protected override void OnDisappearing()
    {
        ReproEnvironment.LifecycleChanged -= OnLifecycleChanged;
        StopStress();
        base.OnDisappearing();
    }

    private View BuildRootContent()
    {
        _contentGeneration++;
        return new VerticalStackLayout
        {
            Padding = new Thickness(16),
            Spacing = 12,
            Children =
            {
                new Label
                {
                    Text = "Plain MAUI UI above the ArcGIS view. Stress mode animates, hides/shows, replaces the MapView, replaces the root content, and reacts to app background/foreground.",
                    FontSize = 14,
                    TextColor = Color.FromArgb("#334155"),
                },
                _stressButton,
                _statusLabel,
                new Label
                {
                    Text = $"Root content generation {_contentGeneration}",
                    FontSize = 13,
                    TextColor = Color.FromArgb("#64748B"),
                },
                _mapHost,
            },
        };
    }

    private void ToggleStress()
    {
        if (_stressTokenSource == null)
        {
            _stressTokenSource = new CancellationTokenSource();
            _stressButton.Text = "Stop Stress";
            _statusLabel.Text = "Stress running";
            _ = RunStressLoopAsync(_stressTokenSource.Token);
            return;
        }

        StopStress();
    }

    private void StopStress()
    {
        if (_stressTokenSource == null)
        {
            return;
        }

        _stressTokenSource.Cancel();
        _stressTokenSource.Dispose();
        _stressTokenSource = null;
        _stressButton.Text = "Start Stress";
        _statusLabel.Text = "Stress stopped";
    }

    private async Task RunStressLoopAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                await RunStressStepAsync("animate", AnimateMapAsync);
                await RunStressStepAsync("hide", async () =>
                {
                    await MainThread.InvokeOnMainThreadAsync(() =>
                    {
                        if (_mapView != null)
                        {
                            _mapView.IsVisible = false;
                        }
                    });
                });
                await Task.Delay(60, cancellationToken);
                await RunStressStepAsync("show", async () =>
                {
                    await MainThread.InvokeOnMainThreadAsync(() =>
                    {
                        if (_mapView != null)
                        {
                            _mapView.IsVisible = true;
                        }
                    });
                });
                await Task.Delay(120, cancellationToken);

                if (_stepCounter % 5 == 0)
                {
                    await RunStressStepAsync("replace", ReplaceMapViewAsync);
                    await Task.Delay(120, cancellationToken);
                }

                if (_stepCounter % 9 == 0)
                {
                    await RunStressStepAsync("root", ReplaceRootContentAsync);
                    await Task.Delay(120, cancellationToken);
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            if (_stressTokenSource != null && cancellationToken == _stressTokenSource.Token)
            {
                StopStress();
            }
        }
    }

    private async Task RunStressStepAsync(string stepName, Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _statusLabel.Text = $"{stepName}: {ex.GetType().Name}";
        }
    }

    private async Task AnimateMapAsync()
    {
        if (_mapView == null)
        {
            return;
        }

        _stepCounter++;
        int phase = _stepCounter % 4;
        (double X, double Y) center = phase switch
        {
            0 => (-120, 35),
            1 => (-80, 40),
            2 => (0, 20),
            _ => (80, 10),
        };
        double scale = phase % 2 == 0 ? 80_000_000 : 25_000_000;

        try
        {
            await MainThread.InvokeOnMainThreadAsync(() =>
                _mapView.SetViewpointAsync(new Viewpoint(center.Y, center.X, scale)));
            _statusLabel.Text = $"Step {_stepCounter} map {_mapGeneration}";
        }
        catch (Exception ex)
        {
            _statusLabel.Text = ex.GetType().Name;
        }
    }

    private async Task ReplaceMapViewAsync()
    {
        await MainThread.InvokeOnMainThreadAsync(ReplaceMapView);
    }

    private async Task ReplaceRootContentAsync()
    {
        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            Content = BuildRootContent();
            _statusLabel.Text = $"Replaced root {_contentGeneration}";
        });
    }

    private void ReplaceMapView()
    {
        _mapGeneration++;
        _mapView = CreateMapView(_mapGeneration);
        _mapHost.Content = _mapView;
        _statusLabel.Text = $"Replaced map {_mapGeneration}";
    }

    private MapView CreateMapView(int generation)
    {
        MapView mapView = new()
        {
            HeightRequest = 420,
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.FillAndExpand,
            IsAttributionTextVisible = false,
            BackgroundGrid = new BackgroundGrid
            {
                Color = System.Drawing.Color.IndianRed,
                GridLineWidth = 0,
            },
            Map = new Esri.ArcGISRuntime.Mapping.Map(SpatialReferences.Wgs84)
            {
                InitialViewpoint = new Viewpoint(20, 0, 80_000_000),
            },
        };

        mapView.DrawStatusChanged += (_, args) =>
        {
            if (args.Status == DrawStatus.Completed)
            {
                MainThread.BeginInvokeOnMainThread(() => _statusLabel.Text = $"Draw {_stepCounter} map {generation}");
            }
        };

        return mapView;
    }

    private void OnLifecycleChanged(string state)
    {
        if (_stressTokenSource == null)
        {
            return;
        }

        MainThread.BeginInvokeOnMainThread(async () =>
        {
            _statusLabel.Text = $"Lifecycle {state}";
            await ReplaceMapViewAsync();
            await ReplaceRootContentAsync();
        });
    }
}
