# Readme for future me. How to recompile parts of your code

Seting this up since this is as bare bones of a setup as you can get, and I want it that way.
No Package.json.
All commands run on demand via `npx` so the site folder stays plain HTML, CSS, and JS.

## Minify JS

```bash
npx -y terser app.js -o app.min.js -c -m
```

## Minify CSS

```bash
npx -y clean-css-cli -o ./index.min.css ./index.css
```

### Extract Tailwind CSS

Tailwind 4 seperated the cli from the actual code, so Im stuck with 3 for now, as there is no clean way
of joining the two without installing a bunch of things. I want this as portable as posible.

```bash
npx -y tailwindcss@3 -c ./tailwind.config.js -i ./tailwind.base.css -o ./tailwind.min.css --minify
```

