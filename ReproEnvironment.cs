namespace Issue14230Maui;

internal static class ReproEnvironment
{
    public static event Action<string>? LifecycleChanged;

    public static void ReportLifecycle(string state) => LifecycleChanged?.Invoke(state);
}
