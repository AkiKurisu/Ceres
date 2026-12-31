# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.3.1] - 2026-12-31

### Changed

- `GraphicsConfig.Upscaler` (`r.upscaler`) replaces `GraphicsConfig.DLSSSuperResolution` (`r.dlss`) to persist and forward a preferred upscaler ID, with an empty value deferring to the render pipeline's automatic selection.

### Fixed

- Restored UI Toolkit runtime preview rendering and input on Unity 6.7.
- Stopped requiring the `AndroidJNI` module in the Unity Editor.
- Declared the required Unity built-in module and uGUI dependencies in `package.json`.

## [1.3.0] - 2026-12-26

### Added

- Added Unity 6.7 and Addressables 4.2 support. Rebuild existing binary catalogs when upgrading from Addressables 2.9.
- Added a content directory build backend for Unity 6.6 and later with Addressables 4.2. `ResourceSystem.LoadCatalog` and `LoadCatalogAsync` also load its output. Its builds cannot be mixed with asset bundle builds, so use a separate channel.
- Added `ResourceSystem.CatalogExists` to check whether a path contains content to load.
- Added DLSS Super Resolution and quality mode settings to the graphics config.
- The DataTable Editor window can accept dropped assets through `DataTableEditor.OnDropObjects`.

### Changed

- On Unity 6.3 and later, `PoolKey(string, EntityId)` replaces `PoolKey(string, int)`. Use `GetEntityId()` for object keys and recompile dependent assemblies.
- `GetCurrentBaselineManifestPath` and `GetCurrentContentManifestPath` moved from `AddressablesContentBuildBackend` to `ContentBuildStore`.
- `SettingsWindowView.SetSafeArea` now also takes the panel size.
- Inline Row ReadOnly now locks the whole Data Table in the Inspector. Edit it in the DataTable Editor window.

### Fixed

- Scheduled audio clips can now be found and stopped by clip, even when several clips share a name.
- Incremental content builds no longer fail after a scope is removed.
- The settings window keeps its content inside the safe area when the UI scale changes.
- Resource handles left over from Play Mode are no longer treated as valid in Edit Mode.

## [1.2.0] - 2026-12-13

### Added

- World subsystems can run after all `LateUpdate` calls with `LateTick` and set their execution order in each tick phase with `[WorldSubsystemOrder]`.
- Added `MathUtils.FromToRotation` to compute the rotation between two directions.

### Changed

- Camera screenshots now render offscreen without waiting for game frames or changing the source camera.
- Await `ScreenshotUtility.CaptureRawScreenshotAsync` to receive the texture instead of passing a callback. The caller must destroy the texture after use.
- The Ceres pages in Project Settings are now named Flow, Gameplay and Runtime Console.

### Removed

- Removed the screenshot delay and warmup frame settings.
- Removed the global Depth of Field toggle. Review Motion Blur in existing graphics settings assets because its flag now occupies the former Depth of Field bit.

### Fixed

- `MathUtils.Angle` now returns the correct angle for non-unit vectors.
- Merged events now return to the pool after a batch is flushed.

## [1.1.2] - 2026-10-17

### Added

- Added string table localization with live language switching.
- Added inline Data Tables stored inside their owner asset.
- Added a path tracing toggle to the graphics config.

### Changed

- The settings window keeps its state when the language changes and keeps a single selected row per page.
- The settings window fills the screen while keeping its content inside the safe area.

### Fixed

- Graphics config switches no longer stay applied to the Editor after Play Mode ends.

## [1.1.1] - 2026-10-12

### Added

- `[EditorOnly]` keeps a Data Table row member in the source and out of the runtime table.
- Added preview images to the settings window.

### Changed

- Data Tables are authored as `.datatable` text files and imported as read-only binary tables.

### Removed

- Removed the earlier Data Table asset format and runtime editing of Data Tables.

## [1.1.0] - 2026-10-11

### Added

- Added animation binary packing, importing and extraction for lossless `.animbin` animation assets.
- Added an Editor-only UI Toolkit preview host with deterministic fixtures, viewport simulation, live asset reload and automation APIs.
- Added the Ceres Neutral runtime theme with shared buttons, toggles, sliders and a framework-owned component catalog.
- Added runtime settings: pages, sections and settings bound to configs, with edit states, presets, confirmed changes and sessions that save changed configs.
- Added a settings window framework that binds a settings registry to product-owned UXML templates.
- Added `DisplayConfig` for display mode, resolution, vertical sync, frame-rate limit and FPS display.
- Added ray traced GI (`r.rtgi`), sun shafts (`r.sunshafts`) and texture mipmap limit to `GraphicsConfig`.
- Added per-asset build dependency digests to the content pipeline, so cached bundles rebuild when inputs outside Unity's dependency hash change.

### Changed

- `GraphicsSettingsModule` and `DisplaySettingsModule` apply graphics and display configs for the whole process; `GraphicsController` only applies scene-side state.
- `GraphicsConfig.RenderScaleRatio` and `DisplayConfig.FrameRateLimit` replace the preset indices `RenderScale` and `FrameRate`.
- The `GraphicsController` inspector edits the frame-rate limit and render scale in Play Mode.

### Removed

- Removed `GraphicsConfig.Vignette` and `GraphicsSettingsAsset.frameRateOptions`.

### Fixed

- Resources and Data Table managers initialize reliably in Edit Mode, and concurrent initialization calls share one pass.

## [1.0.1] - 2026-09-05

### Added

- Content pipeline automates incremental package reuse and indexes releases without bundle duplication.
- `Ceres.Capture.RenderPipelineCaptureHooks` lets a render pipeline supply temporal readiness and camera data copying to screenshot capture.
- `[BindConfigVariable]` and `ConfigVariable.SetValue(value, save)` forward config members to config variables by name.

### Changed

- `GraphicsController` forwards pipeline feature toggles through `ConfigVariableRegistry`; `Ceres.Gameplay` has no assembly reference to IllusionRP.

### Fixed

- Screenshot capture preserves the per-object shadow light source on the isolated camera.

## [1.0.0] - 2026-08-15

Initial stable release.
