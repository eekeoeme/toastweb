(() => {
  if (location.hostname !== HOST) return;
  const id='toastweb-cosmetics-v11';
  const current=document.getElementById(id);
  if(!ENABLED) { if(current?.tagName==='STYLE')current.remove(); return; }
  if(current || !document.documentElement) return;
  const style=document.createElement('style');
  style.id=id;
  style.textContent=`
    ins.adsbygoogle, [data-ad-slot][data-ad-client], [data-google-query-id],
    iframe[id^="google_ads_iframe_"], iframe[src*="//googleads.g.doubleclick.net/"],
    [id^="div-gpt-ad-"], .ad-banner, .advertisement-banner, .adsbygoogle,
    .ad-interstitial, .interstitial-ad, #ad-interstitial, #interstitial-ad,
    [data-ad-format="interstitial"], .ad-overlay, .ad-modal, .advertisement-overlay,
    [aria-label="Advertisement"][role="dialog"], [id^="google_vignette"],
    [data-ad-unit-path], [data-ad-type="banner"], [data-ad-type="interstitial"]
    {display:none!important;visibility:hidden!important;pointer-events:none!important}
  `;
  (document.head||document.documentElement).append(style);
})();
