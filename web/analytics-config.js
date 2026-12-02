/*
 * MyBUPGI analytics configuration.
 * Leave every value empty to keep analytics fully disabled (no requests, no cookies).
 *
 * Pick ONE provider (or a custom endpoint):
 *  - plausibleDomain: your site domain as registered in Plausible, e.g. "mybupgi.com"
 *  - ga4: your Google Analytics 4 measurement ID, e.g. "G-XXXXXXXXXX"
 *  - endpoint: any URL that accepts a JSON POST/beacon payload
 *
 * The game also emits custom events: game_loaded, game_start, level_complete,
 * run_end, gift_claim, share_result, pause_open, browser_overlay, group_create,
 * voice_toggle.
 */
window.MYBUPGI_ANALYTICS = {
  plausibleDomain: "",
  ga4: "",
  endpoint: ""
};
