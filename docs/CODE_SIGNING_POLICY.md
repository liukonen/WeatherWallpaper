# Code signing policy

Free code signing provided by SignPath.io, certificate by SignPath Foundation.

> **Before applying:** complete the role assignments below with real project members and confirm the policy against the current SignPath Foundation terms. Do not treat this template as a completed approval policy.

## Project and scope

- Project: WeatherWallpaper
- Source repository: https://github.com/liukonen/WeatherWallpaper
- Only release binaries built from this repository's reviewed source and build scripts may be submitted for signing.
- Every proposed release must be reviewed and explicitly approved by a designated approver before signing.

## Signing roles

- Authors/committers: **TODO — list the people trusted to commit directly.**
- Reviewers: **TODO — list the people who review external pull requests and release/build changes.**
- Approvers: **TODO — list the people authorized to approve each SignPath request.**

## Privacy

WeatherWallpaper does not send telemetry. When the user selects a weather provider, the app sends the configured location coordinates to that provider to retrieve weather. OpenWeather receives its API key with those requests. Approximate IP geolocation is requested only after the user explicitly consents; the user's IP address is then sent to the selected geolocation service. System location uses Windows location services. Provider and service privacy terms also apply.

## System changes and uninstall

WeatherWallpaper changes the desktop wallpaper when the user selects or enables that behavior. It does not install a driver or run an elevated service. Microsoft Store installations can be removed through **Settings → Apps → Installed apps → WeatherWallpaper → Uninstall**.
