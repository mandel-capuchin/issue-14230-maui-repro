# Issue 14230 Repro App

This repository contains a focused MAUI repro harness created while investigating `runtime/dotnet-api` issue `14230` (`Triage crash dump from iOS App`).

## Purpose

The original customer report included an iOS crash dump showing:

- `EXC_BAD_ACCESS`
- native null-pointer dereference
- crash on the iOS Metal render path
- stack segment: `MTKView draw -> CoreGeoView.Pulse() -> RT_GeoView_pulse`

That identifies the crash site as the SDK/native render path, but it does not identify the triggering scenario.

This sample app was built to answer a narrower question:

- can we reproduce the crash by applying generalized `MapView` lifecycle and render pressure in a minimal app?

## What The App Does

The app is intentionally small and self-contained.

UI:

- one plain MAUI page
- one `MapView`
- one stress toggle button
- one status label

Stress behavior:

- repeatedly calls `SetViewpointAsync` to keep drawing active
- briefly hides and shows the `MapView`
- periodically replaces the hosted `MapView` instance
- periodically replaces the root page content
- reacts to app background/foreground by applying additional churn when stress is active

The app uses a local `BackgroundGrid` rather than online map content so it can focus on view/render lifecycle without depending on network or service availability.

## What We Investigated Before Building This App

We first reviewed the original crash dump and SDK code path.

Managed/iOS side:

- `MTKView draw` enters the MAUI/iOS renderer
- the renderer calls `CoreGeoView.Pulse()`
- that crosses into native runtime
- the crash occurs in `RT_GeoView_pulse`

Native side:

- `Map_view_mr::pulse()` is very thin and delegates directly into the renderer
- the native path did not reveal an obvious single smoking gun from inspection alone
- the likely failure class still looked like lifecycle/render-state timing rather than a simple API misuse seen in the dump itself

## What We Learned From The Repro App

We exercised the app on simulator and physical device.

We tested:

- repeated viewpoint animation
- repeated visibility toggling
- repeated `MapView` replacement
- repeated root-content replacement
- app background / foreground transitions during active stress
- long-running stress on physical device

We did **not** reproduce the native crash.

## Current Conclusion

At the time this sample was captured, the evidence was:

- the crash site in the original dump is in the SDK/native render path
- but we could not reproduce it with generalized lifecycle/render churn alone
- therefore the trigger is likely more scenario-specific than simple `MapView` pressure

Most likely missing factors include one or more of:

- the client's exact navigation pattern
- disposal timing in the client app
- toolkit involvement on the affected page
- specific map/layer/content configuration
- device/iOS/version/timing sensitivity
- a long-running real-world usage pattern we have not mirrored yet

Because of that, the next recommended step is to obtain a more specific client repro scenario or a minimal client sample.

## Relationship To The Main SDK Repo

This repository only contains the repro app itself.

The project still references SDK projects from the main `dotnet-api` source tree through `References.targets`, so it is intended as an investigation harness, not a standalone redistributable sample.

## Files Of Interest

- `Issue14230Maui.csproj`
- `ReproPage.cs`
- `ReproEnvironment.cs`
- `Platforms/iOS/Info.plist`
- `References.targets`

## Build Notes

Typical simulator build:

```bash
dotnet build /Users/man15042/Work/issues/14230/Issue14230Maui.csproj -f net9.0-ios18.0 -p:RuntimeIdentifier=iossimulator-arm64
```

Typical device build:

```bash
dotnet build /Users/man15042/Work/issues/14230/Issue14230Maui.csproj -f net9.0-ios18.0 -p:RuntimeIdentifier=ios-arm64
```

Provisioning/signing requirements are outside the sample itself and depend on the local Apple/Xcode environment.
