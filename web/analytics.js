/*
 * Tiny, privacy-first analytics facade for MyBUPGI.
 * - No provider configured => no network requests at all.
 * - Plausible / GA4 / custom endpoint are all optional.
 * - Keeps a small in-memory ring buffer for debugging: window.__mybupgiEvents
 */
(function () {
  "use strict";

  var cfg = window.MYBUPGI_ANALYTICS || {};
  var buffer = (window.__mybupgiEvents = window.__mybupgiEvents || []);
  var MAX_BUFFER = 200;

  function normaliseProps(props) {
    if (!props) return {};
    if (typeof props === "string") {
      try { return JSON.parse(props); } catch (e) { return { value: props.slice(0, 120) }; }
    }
    if (typeof props === "object") return props;
    return { value: String(props) };
  }

  function send(name, props) {
    if (!name) return;
    var data = normaliseProps(props);
    var record = {
      name: String(name).slice(0, 64),
      props: data,
      path: location.pathname,
      referrer: document.referrer || "",
      ts: Date.now()
    };

    buffer.push(record);
    if (buffer.length > MAX_BUFFER) buffer.shift();

    try {
      if (cfg.plausibleDomain && typeof window.plausible === "function") {
        window.plausible(record.name, { props: data });
      }
    } catch (e) {}

    try {
      if (cfg.ga4 && typeof window.gtag === "function") {
        window.gtag("event", record.name, data);
      }
    } catch (e) {}

    try {
      if (cfg.endpoint && navigator.sendBeacon) {
        navigator.sendBeacon(cfg.endpoint, JSON.stringify(record));
      }
    } catch (e) {}
  }

  window.mybupgiTrack = function (name, props) {
    send(name, props);
  };

  function injectScript(src, attrs) {
    var s = document.createElement("script");
    s.src = src;
    s.defer = true;
    if (attrs) {
      Object.keys(attrs).forEach(function (k) { s.setAttribute(k, attrs[k]); });
    }
    document.head.appendChild(s);
  }

  if (cfg.plausibleDomain) {
    window.plausible = window.plausible || function () {
      (window.plausible.q = window.plausible.q || []).push(arguments);
    };
    injectScript("https://plausible.io/js/script.js", { "data-domain": cfg.plausibleDomain });
  }

  if (cfg.ga4) {
    window.dataLayer = window.dataLayer || [];
    window.gtag = function () { window.dataLayer.push(arguments); };
    window.gtag("js", new Date());
    window.gtag("config", cfg.ga4, { anonymize_ip: true, send_page_view: false });
    injectScript("https://www.googletagmanager.com/gtag/js?id=" + encodeURIComponent(cfg.ga4));
  }

  // One page_view per real page load (not per SPA navigation, there is none here).
  send("page_view", {});

  // Declarative click tracking: <a data-track="play_click"> or <button data-track="...">
  document.addEventListener("click", function (e) {
    var el = e.target && e.target.closest ? e.target.closest("[data-track]") : null;
    if (!el) return;
    var label = (el.getAttribute("aria-label") || el.textContent || "").replace(/\s+/g, " ").trim().slice(0, 60);
    send(el.getAttribute("data-track"), { label: label, href: el.getAttribute("href") || "" });
  }, true);

  // Outbound links (GitHub, WhatsApp, etc.).
  document.addEventListener("click", function (e) {
    var a = e.target && e.target.closest ? e.target.closest("a[href]") : null;
    if (!a) return;
    try {
      var url = new URL(a.href, location.href);
      if (url.origin !== location.origin) send("outbound_click", { href: url.href.slice(0, 200) });
    } catch (err) {}
  }, true);
})();
