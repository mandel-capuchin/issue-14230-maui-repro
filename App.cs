namespace Issue14230Maui;

public sealed class App : Application
{
    protected override Window CreateWindow(IActivationState? activationState)
    {
        Window window = new(new ReproPage());
        window.Stopped += (_, _) => ReproEnvironment.ReportLifecycle("Stopped");
        window.Resumed += (_, _) => ReproEnvironment.ReportLifecycle("Resumed");
        return window;
    }
}
