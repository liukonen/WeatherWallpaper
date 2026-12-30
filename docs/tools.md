# Readme for future me. How to recompile parts of your code

Seting this up since this is as bare bones of a setup as you can get, and I want it that way. No Package.json. All commands run on demand via `npx` so the site folder stays plain HTML, CSS, and JS.

## Minify JS

npx -y terser index.js -o index.min.js -c -m

## Compile SASS to CSS (writes index.css intermediate)

npx -y sass assets/scss/index.sass index.css

## Minify CSS (includes Tailwind processing; writes index.min.css)

npx -y tailwindcss@3 -c tailwind.config.js -i index.css -o index.min.css --minify

## Build pipeline (run in order)

1. npx -y sass assets/scss/index.sass index.css
2. npx -y tailwindcss@3 -c tailwind.config.js -i index.css -o index.min.css --minify

## Verify build

- Open index.html in a browser — layout should match previous render exactly
- Confirm index.min.css contains class names like page-container, glass-panel, header, feature-card, taskbar, popup-window, scene-btn
- Confirm assets/images/*.svg files exist for weather icons and UI elements