/*
 * MyBUPGI service worker.
 * Scope: /MyBUPGI/ (the whole project site: landing page + playable build).
 *
 * Strategy
 *  - WebGL build payload (docs/Build/*): cache-first forever. The files are
 *    immutable and carry a ?v= cache-bust, so this is safe and removes the
 *    multi-megabyte re-download on every visit.
 *  - Page navigations: network-first so a new deploy shows up immediately,
 *    with the cached page as an offline fallback.
 *  - Everything else same-origin: stale-while-revalidate.
 *  - Cross-origin (fonts, PeerJS CDN) is never cached here.
 */
const SW_VERSION = "mybupgi-v1.6.3";
const CORE_CACHE = SW_VERSION + "-core";
const RUNTIME_CACHE = SW_VERSION + "-runtime";

const CORE_ASSETS = [
  "./",
  "./index.html",
  "./privacy.html",
  "./web/site.css",
  "./web/analytics.js",
  "./web/analytics-config.js",
  "./web/og-cover.png",
  "./docs/",
  "./docs/index.html",
  "./docs/multiplayer.js",
  "./docs/analytics.js",
  "./docs/analytics-config.js"
];

self.addEventListener("install", (event) => {
  event.waitUntil(
    caches.open(CORE_CACHE).then((cache) =>
      // addAll fails the whole install if one asset 404s, so add individually.
      Promise.all(
        CORE_ASSETS.map((url) =>
          cache.add(new Request(url, { cache: "reload" })).catch(() => null)
        )
      )
    ).then(() => self.skipWaiting())
  );
});

self.addEventListener("activate", (event) => {
  event.waitUntil(
    caches.keys().then((keys) =>
      Promise.all(
        keys
          .filter((key) => key !== CORE_CACHE && key !== RUNTIME_CACHE)
          .map((key) => caches.delete(key))
      )
    ).then(() => self.clients.claim())
  );
});

function isBuildAsset(url) {
  return (
    url.pathname.indexOf("/docs/Build/") !== -1 ||
    /\.(unityweb|wasm|data|loader\.js)$/.test(url.pathname)
  );
}

async function cacheFirst(request) {
  const cached = await caches.match(request, { ignoreSearch: false });
  if (cached) return cached;
  const response = await fetch(request);
  if (response && response.ok) {
    const cache = await caches.open(RUNTIME_CACHE);
    cache.put(request, response.clone());
  }
  return response;
}

async function networkFirst(request, fallbackUrl) {
  try {
    const response = await fetch(request);
    if (response && response.ok) {
      const cache = await caches.open(RUNTIME_CACHE);
      cache.put(request, response.clone());
    }
    return response;
  } catch (err) {
    const cached = await caches.match(request);
    if (cached) return cached;
    if (fallbackUrl) {
      const fallback = await caches.match(fallbackUrl);
      if (fallback) return fallback;
    }
    return new Response(
      "<!doctype html><meta charset=utf-8><title>غير متصل</title>" +
      "<body style='font-family:Tahoma;background:#0b1018;color:#fff;display:grid;place-items:center;height:100vh;margin:0'>" +
      "<div style='text-align:center'><h1>لا يوجد اتصال</h1><p>افتح الصفحة مرة واحدة وأنت متصل ليتم تخزينها.</p></div></body>",
      { headers: { "Content-Type": "text/html; charset=utf-8" }, status: 503 }
    );
  }
}

async function staleWhileRevalidate(request) {
  const cached = await caches.match(request);
  const network = fetch(request)
    .then((response) => {
      if (response && response.ok) {
        caches.open(RUNTIME_CACHE).then((cache) => cache.put(request, response.clone()));
      }
      return response;
    })
    .catch(() => null);
  return cached || network || fetch(request);
}

self.addEventListener("fetch", (event) => {
  const request = event.request;
  if (request.method !== "GET") return;

  let url;
  try {
    url = new URL(request.url);
  } catch (e) {
    return;
  }

  if (url.origin !== self.location.origin) return;

  if (request.mode === "navigate") {
    const fallback = url.pathname.indexOf("/docs/") !== -1 ? "./docs/" : "./";
    event.respondWith(networkFirst(request, fallback));
    return;
  }

  if (isBuildAsset(url)) {
    event.respondWith(cacheFirst(request));
    return;
  }

  event.respondWith(staleWhileRevalidate(request));
});

// Allow the page to force an update after a deploy.
self.addEventListener("message", (event) => {
  if (event.data === "SKIP_WAITING") self.skipWaiting();
});
