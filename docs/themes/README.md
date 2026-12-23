# Theme archive schema (version 1)

Every new theme ZIP must contain a root-level `config.yml` and image assets referenced by that file. `id` is a lowercase slug (`a-z`, digits, `-`, `_`); it becomes the installed folder name. All paths are relative forward-slash paths inside the theme. Only `.png`, `.jpg`, `.jpeg`, `.bmp`, and `.gif` are accepted.

`slots.dayNight.day` and `slots.dayNight.night` are the required no-weather slots. `slots.weather` maps a known `WeatherCondition` name (lowercase in YAML) to day/night images. With `fallbacks.weatherToDayNight: true`, a missing weather slot resolves to the same-period day/night slot. If the active theme lacks a usable slot, Core resolves against the seeded `default` theme.

Archives are data-only. Import rejects path traversal, links, scripts, assemblies, unsupported extensions, oversized entries/archives, and archives with too many entries. The importer stages beside the Themes root and renames the completed directory into place.
