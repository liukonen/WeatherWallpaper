(async () => {
    try {
        /**
         * Builds a scene object from a compact config so that the repeated
         * property keys (label, skyTop, …, wallpaper) live in one place instead
         * of being duplicated on every scene entry. Only the *values* change
         * per scene.
         */
        const createScene = (cfg) => ({
            label: cfg.label,
            skyTop: cfg.skyTop,
            skyMid: cfg.skyMid,
            skyBottom: cfg.skyBottom,
            ambientA: cfg.ambientA,
            ambientB: cfg.ambientB,
            dot: cfg.dot,
            isDay: cfg.isDay,
            precip: cfg.precip,
            lightning: cfg.lightning,
            wallpaper: cfg.wallpaper.join(', ')
        });

        const scenesData = [
            {
                key: 'clear-day',
                label: 'Clear Day',
                skyTop: '#0369a1',
                skyMid: '#0ea5e9',
                skyBottom: '#bae6fd',
                ambientA: 'rgba(14, 165, 233, 0.24)',
                ambientB: 'rgba(250, 204, 21, 0.16)',
                dot: 'bg-sky-300',
                isDay: true,
                precip: 'none',
                lightning: false,
                wallpaper: [
                    'radial-gradient(circle at 76% 24%, rgba(254, 249, 195, 0.92) 0%, rgba(251, 191, 36, 0.35) 14%, transparent 34%)',
                    'linear-gradient(180deg, #0369a1 0%, #0ea5e9 56%, #bae6fd 100%)'
                ]
            },
            {
                key: 'clear-night',
                label: 'Clear Night',
                skyTop: '#050811',
                skyMid: '#0f172a',
                skyBottom: '#1e293b',
                ambientA: 'rgba(56, 189, 248, 0.16)',
                ambientB: 'rgba(99, 102, 241, 0.14)',
                dot: 'bg-indigo-300',
                isDay: false,
                precip: 'none',
                lightning: false,
                wallpaper: [
                    'radial-gradient(circle at 78% 22%, rgba(241, 245, 249, 0.85) 0%, rgba(148, 163, 184, 0.2) 10%, transparent 26%)',
                    'radial-gradient(2px 2px at 18% 20%, rgba(255,255,255,0.7), transparent)',
                    'radial-gradient(1.5px 1.5px at 42% 14%, rgba(255,255,255,0.6), transparent)',
                    'radial-gradient(2px 2px at 63% 28%, rgba(255,255,255,0.65), transparent)',
                    'linear-gradient(180deg, #050811 0%, #0f172a 58%, #1e293b 100%)'
                ]
            },
            {
                key: 'rain-day',
                label: 'Rain Day',
                skyTop: '#1e293b',
                skyMid: '#475569',
                skyBottom: '#94a3b8',
                ambientA: 'rgba(100, 116, 139, 0.24)',
                ambientB: 'rgba(56, 189, 248, 0.14)',
                dot: 'bg-sky-400',
                isDay: true,
                precip: 'rain',
                lightning: false,
                wallpaper: [
                    'repeating-linear-gradient(104deg, rgba(226,232,240,0.22) 0 1px, transparent 1px 18px)',
                    'linear-gradient(180deg, #1e293b 0%, #475569 58%, #94a3b8 100%)'
                ]
            },
            {
                key: 'rain-night',
                label: 'Rain Night',
                skyTop: '#070b14',
                skyMid: '#172033',
                skyBottom: '#26354d',
                ambientA: 'rgba(59, 130, 246, 0.18)',
                ambientB: 'rgba(30, 41, 59, 0.25)',
                dot: 'bg-blue-400',
                isDay: false,
                precip: 'rain',
                lightning: false,
                wallpaper: [
                    'repeating-linear-gradient(104deg, rgba(186,230,253,0.18) 0 1px, transparent 1px 20px)',
                    'linear-gradient(180deg, #070b14 0%, #172033 58%, #26354d 100%)'
                ]
            },
            {
                key: 'snow-day',
                label: 'Snow Day',
                skyTop: '#475569',
                skyMid: '#94a3b8',
                skyBottom: '#e2e8f0',
                ambientA: 'rgba(226, 232, 240, 0.22)',
                ambientB: 'rgba(148, 163, 184, 0.18)',
                dot: 'bg-slate-100',
                isDay: true,
                precip: 'snow',
                lightning: false,
                wallpaper: [
                    'radial-gradient(2.5px 2.5px at 22% 28%, rgba(255,255,255,0.85), transparent)',
                    'radial-gradient(3px 3px at 56% 42%, rgba(255,255,255,0.75), transparent)',
                    'radial-gradient(2px 2px at 81% 31%, rgba(255,255,255,0.8), transparent)',
                    'linear-gradient(180deg, #475569 0%, #94a3b8 58%, #e2e8f0 100%)'
                ]
            },
            {
                key: 'snow-night',
                label: 'Snow Night',
                skyTop: '#090f1d',
                skyMid: '#1e293b',
                skyBottom: '#334155',
                ambientA: 'rgba(186, 230, 253, 0.16)',
                ambientB: 'rgba(71, 85, 105, 0.2)',
                dot: 'bg-slate-200',
                isDay: false,
                precip: 'snow',
                lightning: false,
                wallpaper: [
                    'radial-gradient(2px 2px at 25% 24%, rgba(248,250,252,0.75), transparent)',
                    'radial-gradient(2.5px 2.5px at 64% 48%, rgba(248,250,252,0.65), transparent)',
                    'linear-gradient(180deg, #090f1d 0%, #1e293b 58%, #334155 100%)'
                ]
            },
            {
                key: 'thunderstorm-day',
                label: 'Thunderstorm Day',
                skyTop: '#111827',
                skyMid: '#334155',
                skyBottom: '#475569',
                ambientA: 'rgba(250, 204, 21, 0.16)',
                ambientB: 'rgba(71, 85, 105, 0.24)',
                dot: 'bg-amber-300',
                isDay: true,
                precip: 'rain',
                lightning: true,
                wallpaper: [
                    'radial-gradient(circle at 66% 32%, rgba(254, 249, 195, 0.26), transparent 36%)',
                    'repeating-linear-gradient(106deg, rgba(226,232,240,0.2) 0 1px, transparent 1px 16px)',
                    'linear-gradient(180deg, #111827 0%, #334155 60%, #475569 100%)'
                ]
            },
            {
                key: 'thunderstorm-night',
                label: 'Thunderstorm Night',
                skyTop: '#04060c',
                skyMid: '#111827',
                skyBottom: '#1f2937',
                ambientA: 'rgba(250, 204, 21, 0.14)',
                ambientB: 'rgba(79, 70, 229, 0.18)',
                dot: 'bg-amber-300',
                isDay: false,
                precip: 'rain',
                lightning: true,
                wallpaper: [
                    'radial-gradient(circle at 70% 28%, rgba(254, 249, 195, 0.2), transparent 32%)',
                    'repeating-linear-gradient(106deg, rgba(186,230,253,0.16) 0 1px, transparent 1px 17px)',
                    'linear-gradient(180deg, #04060c 0%, #111827 60%, #1f2937 100%)'
                ]
            }
        ];

        const SCENES = {};
        scenesData.forEach((cfg) => { SCENES[cfg.key] = createScene(cfg); });

        const prefersReduced = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
        let motionPaused = Boolean(prefersReduced);

        let currentScene = 'clear-night';
        let prevScene = 'clear-night';
        let crossfade = 1;
        let currentTemp = null;
        let currentSource = 'fallback';
        let currentLocation = 'Local clock fallback';
        let tempUnit = 'C'; // 'F' for US, 'C' elsewhere
        let unitOverride = null; // null = auto, 'F' or 'C' = manual
        let detectedRegionSource = 'default';

        // --- localStorage cache layer ---
        const CACHE_LOCATION_KEY = 'ww:location';
        const CACHE_WEATHER_PREFIX = 'ww:weather:';
        const WEATHER_CACHE_TTL = 30 * 60 * 1000; // 30 minutes

        function cacheGet(key) {
            try {
                const raw = localStorage.getItem(key);
                if (!raw) return null;
                return JSON.parse(raw);
            } catch (_) { return null; }
        }

        function cacheSet(key, value) {
            try {
                localStorage.setItem(key, JSON.stringify(value));
            } catch (_) { }
        }

        // Round to ~1 km resolution so GPS jitter does not defeat the cache.
        function roundCoord(value) {
            return Math.round(value * 1000) / 1000;
        }

        // Location: cached indefinitely; only live-looked-up when missing or force-refreshed.
        async function getCachedLocation(timeoutMs = 4500, forceRefresh = false) {
            if (!forceRefresh) {
                const cached = cacheGet(CACHE_LOCATION_KEY);
                if (cached) return cached;
            }
            const loc = (await getGeo(timeoutMs)) || (await getIpLocation());
            if (loc) {
                cacheSet(CACHE_LOCATION_KEY, { ...loc, cachedAt: Date.now() });
            }
            return loc;
        }

        // Weather: cached 30 minutes; live call only when missing, expired, or force-refreshed.
        // Falls back to a stale cache entry if the live call fails (e.g., offline).
        async function getCachedWeather(lat, lon, forceRefresh = false) {
            const rLat = roundCoord(lat);
            const rLon = roundCoord(lon);
            const key = `${CACHE_WEATHER_PREFIX}${rLat}:${rLon}`;
            let stale = null;
            if (!forceRefresh) {
                const cached = cacheGet(key);
                if (cached && Date.now() - cached.cachedAt < WEATHER_CACHE_TTL) {
                    return cached.data;
                }
                stale = cached; // keep expired entry as a best-effort fallback
            }
            try {
                const url = `https://api.open-meteo.com/v1/forecast?latitude=${encodeURIComponent(rLat)}&longitude=${encodeURIComponent(rLon)}&current=temperature_2m,weather_code,is_day`;
                const data = await fetchJson(url);
                const cur = data && data.current;
                if (!cur) throw new Error('Missing current weather');
                cacheSet(key, { data: cur, cachedAt: Date.now() });
                return cur;
            } catch (err) {
                if (!forceRefresh && stale) return stale.data;
                throw err;
            }
        }

        const US_TIMEZONES = new Set([
            'America/New_York', 'America/Detroit', 'America/Indiana/Indianapolis',
            'America/Chicago', 'America/Menominee', 'America/North_Dakota/Center',
            'America/Denver', 'America/Boise', 'America/Phoenix',
            'America/Los_Angeles', 'America/Anchorage', 'America/Juneau',
            'America/Sitka', 'America/Nome', 'America/Yakutat', 'America/Metlakatla',
            'Pacific/Honolulu', 'America/Adak'
        ]);

        const el = {
            ambient: document.getElementById('ambient-glow'),
            canvas: document.getElementById('bg-canvas'),
            statusDot: document.getElementById('sync-status-dot'),
            statusText: document.getElementById('sync-status-text'),
            syncBtn: document.getElementById('sync-weather-btn'),
            unitFBt: document.getElementById('unit-f-btn'),
            unitCBt: document.getElementById('unit-c-btn'),
            unitMeta: document.getElementById('unit-meta'),
            pauseBtn: document.getElementById('pause-motion-btn'),
            sceneBtns: Array.from(document.querySelectorAll('.scene-btn')),
            previewMeta: document.getElementById('preview-meta'),
            wallpaper: document.getElementById('still-wallpaper'),
            hudTemp: document.getElementById('hud-temp'),
            hudUnitBadge: document.getElementById('hud-unit-badge'),
            hudScene: document.getElementById('hud-scene'),
            hudCondition: document.getElementById('hud-condition'),
            hudLocation: document.getElementById('hud-location'),
            hudTime: document.getElementById('hud-time'),
            taskbarDot: document.getElementById('taskbar-dot'),
            taskbarWeather: document.getElementById('taskbar-weather'),
            taskbarTime: document.getElementById('taskbar-time'),
            taskbarDate: document.getElementById('taskbar-date'),
            copyStatus: document.getElementById('copy-status'),
            copyBtns: Array.from(document.querySelectorAll('.copy-btn'))
        };

        function extractRegionFromLocale(locale) {
            if (!locale || typeof locale !== 'string') return null;
            try {
                if (typeof Intl !== 'undefined' && typeof Intl.Locale === 'function') {
                    const reg = new Intl.Locale(locale).region;
                    if (reg) return reg.toUpperCase();
                }
            } catch (_) { }
            const parts = locale.replace('_', '-').split('-');
            const candidate = parts[parts.length - 1];
            if (candidate && /^[A-Za-z]{2}$/.test(candidate)) return candidate.toUpperCase();
            return null;
        }

        function detectLocaleRegion() {
            const candidates = Array.isArray(navigator.languages) && navigator.languages.length
                ? navigator.languages
                : [navigator.language].filter(Boolean);
            for (const loc of candidates) {
                const reg = extractRegionFromLocale(loc);
                if (reg) return { countryCode: reg, source: `locale:${reg}` };
            }
            try {
                const tz = Intl.DateTimeFormat().resolvedOptions().timeZone;
                if (tz && US_TIMEZONES.has(tz)) {
                    return { countryCode: 'US', source: `tz:${tz}` };
                }
            } catch (_) { }
            return { countryCode: null, source: 'default' };
        }

        function syncTempUnitFromSignals(ipCountryCode) {
            if (unitOverride === 'F' || unitOverride === 'C') {
                tempUnit = unitOverride;
                if (el.unitMeta) el.unitMeta.textContent = `Units: manual °${tempUnit}`;
                return;
            }
            if (ipCountryCode && typeof ipCountryCode === 'string') {
                const code = ipCountryCode.trim().toUpperCase();
                tempUnit = code === 'US' ? 'F' : 'C';
                detectedRegionSource = `ip:${code}`;
            } else {
                const loc = detectLocaleRegion();
                tempUnit = loc.countryCode === 'US' ? 'F' : 'C';
                detectedRegionSource = loc.source;
            }
            if (el.unitMeta) el.unitMeta.textContent = `Units: auto °${tempUnit} (${detectedRegionSource})`;
        }

        function formatTemp(tempC) {
            if (typeof tempC !== 'number' || Number.isNaN(tempC)) return '--°';
            const val = tempUnit === 'F' ? (tempC * 9) / 5 + 32 : tempC;
            return `${Math.round(val)}°`;
        }

        function renderUnitButtons() {
            const activeCls = 'unit-btn px-2.5 py-1.5 rounded-[10px] text-xs font-mono font-semibold bg-sky-400/25 text-sky-100 border border-sky-400/45 transition-colors';
            const idleCls = 'unit-btn px-2.5 py-1.5 rounded-[10px] text-xs font-mono font-medium text-slate-300 hover:text-white border border-transparent transition-colors';
            if (el.unitFBt) el.unitFBt.className = tempUnit === 'F' ? activeCls : idleCls;
            if (el.unitCBt) el.unitCBt.className = tempUnit === 'C' ? activeCls : idleCls;
            if (el.hudUnitBadge) el.hudUnitBadge.textContent = `°${tempUnit}`;
        }

        function mapWmoToScene(code, isDay) {
            const day = Number(isDay) === 1;
            const c = Number(code);
            if (c === 95 || c === 96 || c === 99) return day ? 'thunderstorm-day' : 'thunderstorm-night';
            if ((c >= 71 && c <= 77) || c === 85 || c === 86) return day ? 'snow-day' : 'snow-night';
            if ((c >= 51 && c <= 67) || (c >= 80 && c <= 82)) return day ? 'rain-day' : 'rain-night';
            return day ? 'clear-day' : 'clear-night';
        }

        function applyMotionState() {
            document.body.classList.toggle('motion-paused', motionPaused);
            if (el.pauseBtn) {
                el.pauseBtn.setAttribute('aria-pressed', String(motionPaused));
                el.pauseBtn.textContent = motionPaused ? 'Resume Motion' : 'Pause Motion';
            }
        }

        function renderScene(sceneKey, opts = {}) {
            const next = SCENES[sceneKey] ? sceneKey : 'clear-night';
            if (next !== currentScene) {
                prevScene = currentScene;
                crossfade = 0;
            }
            currentScene = next;
            if (Object.prototype.hasOwnProperty.call(opts, 'temp')) currentTemp = opts.temp;
            if (opts.source) currentSource = opts.source;
            if (opts.location) currentLocation = opts.location;

            const s = SCENES[currentScene];
            document.documentElement.style.setProperty('--ambient-a', s.ambientA);
            document.documentElement.style.setProperty('--ambient-b', s.ambientB);

            if (el.wallpaper) {
                el.wallpaper.style.backgroundImage = s.wallpaper;
                el.wallpaper.setAttribute('aria-label', `Static ${s.label} wallpaper`);
            }
            if (el.hudScene) el.hudScene.textContent = currentScene;
            if (el.hudCondition) el.hudCondition.textContent = s.label;
            if (el.hudLocation) el.hudLocation.textContent = currentLocation;
            const formattedTemp = formatTemp(currentTemp);
            if (el.hudTemp) el.hudTemp.textContent = formattedTemp;
            renderUnitButtons();
            if (el.taskbarDot) el.taskbarDot.className = `w-2.5 h-2.5 rounded-full ${s.dot}`;
            if (el.taskbarWeather) {
                el.taskbarWeather.textContent = typeof currentTemp === 'number' && !Number.isNaN(currentTemp)
                    ? `${formattedTemp}${tempUnit} · ${currentScene}`
                    : currentScene;
            }
            if (el.previewMeta) el.previewMeta.textContent = `${currentScene} · ${currentSource}`;

            if (opts.statusText && el.statusText) el.statusText.textContent = opts.statusText;
            if (opts.statusDot && el.statusDot) el.statusDot.className = `w-2 h-2 rounded-full ${opts.statusDot}`;

            el.sceneBtns.forEach((btn) => {
                const active = btn.dataset.scene === currentScene;
                btn.className = active
                    ? 'scene-btn px-2.5 py-1.5 rounded-lg text-xs font-mono border bg-sky-400/20 text-sky-100 border-sky-400/45 transition-colors'
                    : 'scene-btn px-2.5 py-1.5 rounded-lg text-xs font-mono border bg-white/[0.04] text-slate-300 border-white/[0.09] hover:bg-white/[0.08] transition-colors';
            });

                        const SCENE_ICONS = {
                'clear-day': '☀',
                'clear-night': '☾',
                'rain-day': '🌧',
                'rain-night': '🌧',
                'snow-day': '❄',
                'snow-night': '❄',
                'thunderstorm-day': '⛈',
                'thunderstorm-night': '⛈'
            };

            // Inside your applyScene(scene) or renderWeatherReadouts() function:
            const icon = SCENE_ICONS[sceneKey] || '☀';
            const currentIconEl = document.getElementById('hud-icon-current');
            const todayIconEl = document.getElementById('hud-icon-today');

            if (currentIconEl) currentIconEl.textContent = icon;
            if (todayIconEl) todayIconEl.textContent = icon;
        }

        function updateClock() {
            const now = new Date();
            const timeStr = now.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
            const dateStr = now.toLocaleDateString([], { month: 'short', day: 'numeric' });
            if (el.taskbarTime) el.taskbarTime.textContent = timeStr;
            if (el.hudTime) el.hudTime.textContent = timeStr;
            if (el.taskbarDate) el.taskbarDate.textContent = dateStr;
        }

        // Canvas animation (strictly outside #win11-preview)
        const ctx = el.canvas ? el.canvas.getContext('2d') : null;
        const raindrops = Array.from({ length: 68 }, (_, i) => ({
            x: ((i * 73) % 1000) / 1000,
            y: ((i * 41) % 1000) / 1000,
            len: 12 + (i % 4) * 4,
            speed: 0.00095 + (i % 5) * 0.0002,
            drift: -0.00024,
            alpha: 0.16 + (i % 4) * 0.05
        }));
        const snowflakes = Array.from({ length: 58 }, (_, i) => ({
            x: ((i * 89) % 1000) / 1000,
            y: ((i * 59) % 1000) / 1000,
            r: 1.4 + (i % 3) * 1.1,
            speed: 0.00014 + (i % 4) * 0.00005,
            phase: i * 0.7,
            alpha: 0.35 + (i % 4) * 0.12
        }));
        const stars = Array.from({ length: 52 }, (_, i) => ({
            x: ((i * 137) % 1000) / 1000,
            y: ((i * 67) % 600) / 1000,
            r: 0.8 + (i % 3) * 0.6,
            phase: i * 0.9,
            alpha: 0.3 + (i % 5) * 0.12
        }));
        let lightningAlpha = 0;
        let nextLightningAt = 2400;
        let lastTime = performance.now();

        function resizeCanvas() {
            if (!el.canvas || !ctx) return;
            const dpr = Math.min(window.devicePixelRatio || 1, 2);
            const w = window.innerWidth;
            const h = window.innerHeight;
            el.canvas.width = Math.floor(w * dpr);
            el.canvas.height = Math.floor(h * dpr);
            ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
        }

        function drawSceneLayer(sceneKey, w, h, alpha, now) {
            if (!ctx || alpha <= 0.01) return;
            const s = SCENES[sceneKey] || SCENES['clear-night'];
            ctx.save();
            ctx.globalAlpha = alpha;

            const sky = ctx.createLinearGradient(0, 0, 0, h);
            sky.addColorStop(0, s.skyTop);
            sky.addColorStop(0.58, s.skyMid);
            sky.addColorStop(1, s.skyBottom);
            ctx.fillStyle = sky;
            ctx.fillRect(0, 0, w, h);

            if (s.isDay) {
                const sunX = w * 0.76;
                const sunY = h * 0.22;
                const sunGlow = ctx.createRadialGradient(sunX, sunY, 8, sunX, sunY, Math.max(w, h) * 0.26);
                if (sceneKey === 'clear-day') {
                    sunGlow.addColorStop(0, 'rgba(254, 249, 195, 0.7)');
                    sunGlow.addColorStop(0.25, 'rgba(251, 191, 36, 0.24)');
                    sunGlow.addColorStop(1, 'rgba(56, 189, 248, 0)');
                } else {
                    sunGlow.addColorStop(0, 'rgba(226, 232, 240, 0.3)');
                    sunGlow.addColorStop(1, 'rgba(148, 163, 184, 0)');
                }
                ctx.fillStyle = sunGlow;
                ctx.fillRect(0, 0, w, h);
            } else {
                for (const st of stars) {
                    const tw = motionPaused ? 0.8 : 0.65 + 0.35 * Math.sin(now * 0.002 + st.phase);
                    ctx.fillStyle = `rgba(241, 245, 249, ${st.alpha * tw})`;
                    ctx.beginPath();
                    ctx.arc(st.x * w, st.y * h, st.r, 0, Math.PI * 2);
                    ctx.fill();
                }
                const moonX = w * 0.78;
                const moonY = h * 0.21;
                const moonGlow = ctx.createRadialGradient(moonX, moonY, 6, moonX, moonY, Math.max(w, h) * 0.18);
                moonGlow.addColorStop(0, 'rgba(226, 232, 240, 0.5)');
                moonGlow.addColorStop(1, 'rgba(15, 23, 42, 0)');
                ctx.fillStyle = moonGlow;
                ctx.fillRect(0, 0, w, h);
            }

            const drift = motionPaused ? 0 : Math.sin(now * 0.00018) * 26;
            ctx.fillStyle = s.isDay ? 'rgba(241, 245, 249, 0.12)' : 'rgba(15, 23, 42, 0.28)';
            ctx.beginPath();
            ctx.ellipse(w * 0.25 + drift, h * 0.24, w * 0.24, h * 0.08, 0, 0, Math.PI * 2);
            ctx.ellipse(w * 0.6 - drift * 0.7, h * 0.19, w * 0.28, h * 0.09, 0, 0, Math.PI * 2);
            ctx.fill();

            if (s.precip === 'rain') {
                ctx.strokeStyle = s.isDay ? 'rgba(224, 242, 254, 0.58)' : 'rgba(186, 230, 253, 0.52)';
                ctx.lineWidth = 1.8;
                for (const d of raindrops) {
                    const x = d.x * w;
                    const y = d.y * h;
                    ctx.beginPath();
                    ctx.moveTo(x, y);
                    ctx.lineTo(x - d.len * 0.28, y + d.len);
                    ctx.stroke();
                }
            } else if (s.precip === 'snow') {
                for (const f of snowflakes) {
                    const sway = motionPaused ? 0 : Math.sin(now * 0.0014 + f.phase) * 14;
                    ctx.fillStyle = `rgba(248, 250, 252, ${f.alpha})`;
                    ctx.beginPath();
                    ctx.arc(f.x * w + sway, f.y * h, f.r, 0, Math.PI * 2);
                    ctx.fill();
                }
            }

            const vig = ctx.createLinearGradient(0, 0, 0, h);
            vig.addColorStop(0, 'rgba(15, 17, 21, 0.56)');
            vig.addColorStop(0.55, 'rgba(15, 17, 21, 0.42)');
            vig.addColorStop(1, 'rgba(15, 17, 21, 0.82)');
            ctx.fillStyle = vig;
            ctx.fillRect(0, 0, w, h);

            ctx.restore();
        }

        function animate(now) {
            if (ctx && el.canvas) {
                const dt = Math.min(now - lastTime, 64);
                lastTime = now;
                const w = window.innerWidth;
                const h = window.innerHeight;
                ctx.clearRect(0, 0, w, h);

                crossfade = Math.min(1, crossfade + dt / 750);
                const s = SCENES[currentScene] || SCENES['clear-night'];

                if (!motionPaused) {
                    if (s.precip === 'rain') {
                        for (const d of raindrops) {
                            d.x += d.drift * dt;
                            d.y += d.speed * dt;
                            if (d.y > 1.06) { d.y = -0.06; d.x = ((d.x + 0.19) % 1 + 1) % 1; }
                            if (d.x < -0.06) d.x = 1.06;
                        }
                    } else if (s.precip === 'snow') {
                        for (const f of snowflakes) {
                            f.y += f.speed * dt;
                            if (f.y > 1.05) f.y = -0.05;
                        }
                    }
                }

                if (crossfade < 1 && prevScene !== currentScene) {
                    drawSceneLayer(prevScene, w, h, 1 - crossfade, now);
                }
                drawSceneLayer(currentScene, w, h, crossfade, now);

                if (!motionPaused && s.lightning) {
                    if (now >= nextLightningAt) {
                        lightningAlpha = 0.22;
                        nextLightningAt = now + 3400 + Math.random() * 4800;
                    }
                    if (lightningAlpha > 0.005) {
                        ctx.save();
                        ctx.fillStyle = `rgba(254, 249, 195, ${lightningAlpha})`;
                        ctx.fillRect(0, 0, w, h);
                        ctx.restore();
                        lightningAlpha *= Math.pow(0.86, dt / 16);
                    }
                } else {
                    lightningAlpha = 0;
                }
            }
            requestAnimationFrame(animate);
        }

        // Network helpers with strict timeouts
        async function fetchJson(url, timeoutMs = 5000) {
            const ctrl = new AbortController();
            const id = setTimeout(() => ctrl.abort(), timeoutMs);
            try {
                const res = await fetch(url, { signal: ctrl.signal, cache: 'no-store' });
                if (!res.ok) throw new Error(`HTTP ${res.status}`);
                return await res.json();
            } finally {
                clearTimeout(id);
            }
        }

        function getGeo(timeoutMs = 4500) {
            return new Promise((resolve) => {
                if (!navigator.geolocation) return resolve(null);
                let done = false;
                const timer = setTimeout(() => {
                    if (!done) { done = true; resolve(null); }
                }, timeoutMs);
                navigator.geolocation.getCurrentPosition(
                    (pos) => {
                        if (done) return;
                        done = true;
                        clearTimeout(timer);
                        resolve({ lat: pos.coords.latitude, lon: pos.coords.longitude, label: 'GPS location' });
                    },
                    () => {
                        if (done) return;
                        done = true;
                        clearTimeout(timer);
                        resolve(null);
                    },
                    { timeout: timeoutMs, maximumAge: 600000 }
                );
            });
        }

        async function getIpLocation() {
            try {
                const d = await fetchJson('https://ipwho.is/');
                if (d && d.success !== false && typeof d.latitude === 'number' && typeof d.longitude === 'number') {
                    return {
                        lat: d.latitude,
                        lon: d.longitude,
                        countryCode: d.country_code || null,
                        label: [d.city, d.region].filter(Boolean).join(', ') || 'IP location'
                    };
                }
            } catch (_) { }
            try {
                const d = await fetchJson('https://ipapi.co/json/');
                if (d && typeof d.latitude === 'number' && typeof d.longitude === 'number') {
                    return {
                        lat: d.latitude,
                        lon: d.longitude,
                        countryCode: d.country_code || d.country || null,
                        label: [d.city, d.region].filter(Boolean).join(', ') || 'IP location'
                    };
                }
            } catch (_) { }
            return null;
        }

        async function syncWeather(forceRefresh = false) {
            renderScene(currentScene, { statusText: 'Syncing local weather…', statusDot: 'bg-amber-300' });
            try {

                const loc = await getCachedLocation(4500, forceRefresh);
                syncTempUnitFromSignals(loc && loc.countryCode ? loc.countryCode : null);

                if (!loc) {
                    const hr = new Date().getHours();
                    const fb = hr >= 7 && hr < 19 ? 'clear-day' : 'clear-night';
                    renderScene(fb, {
                        temp: null,
                        source: 'clock-fallback',
                        location: 'Local clock fallback',
                        statusText: 'Fallback: local clock day/night',
                        statusDot: 'bg-slate-400'
                    });
                    return;
                }
                const cur = await getCachedWeather(loc.lat, loc.lon, forceRefresh);
                const scene = mapWmoToScene(cur.weather_code, cur.is_day);
                renderScene(scene, {
                    temp: cur.temperature_2m,
                    source: 'open-meteo',
                    location: loc.label,
                    statusText: `Live Sync · ${loc.label}`,
                    statusDot: 'bg-emerald-400'
                });
            } catch (_) {
                syncTempUnitFromSignals(null);
                const hr = new Date().getHours();
                const fb = hr >= 7 && hr < 19 ? 'clear-day' : 'clear-night';
                renderScene(fb, {
                    temp: null,
                    source: 'clock-fallback',
                    location: 'Local clock fallback',
                    statusText: 'Fallback: local clock day/night',
                    statusDot: 'bg-slate-400'
                });
            }


        }

        function copyText(text) {
            const done = (msg) => {
                if (!el.copyStatus) return;
                el.copyStatus.textContent = msg;
                setTimeout(() => { if (el.copyStatus.textContent === msg) el.copyStatus.textContent = ''; }, 2000);
            };
            if (navigator.clipboard && window.isSecureContext) {
                navigator.clipboard.writeText(text).then(() => done('Copied'), () => fallbackCopy(text, done));
            } else {
                fallbackCopy(text, done);
            }
        }

        function fallbackCopy(text, done) {
            try {
                const ta = document.createElement('textarea');
                ta.value = text;
                ta.style.position = 'fixed';
                ta.style.opacity = '0';
                document.body.appendChild(ta);
                ta.select();
                document.execCommand('copy');
                document.body.removeChild(ta);
                done('Copied');
            } catch (_) {
                done('Copy failed');
            }
        }

        el.sceneBtns.forEach((btn) => {
            btn.addEventListener('click', () => {
                renderScene(btn.dataset.scene, {
                    source: 'manual',
                    location: 'Manual scene override',
                    statusText: `Manual · ${btn.dataset.scene}`,
                    statusDot: 'bg-sky-300'
                });
            });
        });

        if (el.syncBtn) el.syncBtn.addEventListener('click', () => syncWeather(true));
        [el.unitFBt, el.unitCBt].forEach((btn) => {
            if (!btn) return;
            btn.addEventListener('click', () => {
                unitOverride = btn.dataset.unit === 'F' ? 'F' : 'C';
                syncTempUnitFromSignals(null);
                renderScene(currentScene);
            });
        });
        if (el.pauseBtn) {
            el.pauseBtn.addEventListener('click', () => {
                motionPaused = !motionPaused;
                applyMotionState();
            });
        }
        el.copyBtns.forEach((btn) => btn.addEventListener('click', () => copyText(btn.dataset.copy || '')));

        resizeCanvas();
        window.addEventListener('resize', resizeCanvas, { passive: true });
        requestAnimationFrame(animate);

        syncTempUnitFromSignals(null);
        applyMotionState();
        renderScene('clear-night', {
            source: 'fallback',
            location: 'Local clock fallback',
            statusText: 'Ready · syncing local weather',
            statusDot: 'bg-sky-400'
        });
        updateClock();
        setInterval(updateClock, 15000);
        await syncWeather(false);
    } catch (_) {
        // Guard against any unexpected runtime error
    }




})().catch(() => { /* IIFE errors already handled inside */ });