(() => {
  if (location.href !== 'https://toastnet-home.sturdy-cake-8631.chatgpt.site/' || !document.querySelector('#shortcuts')) return;
  const icons = ICONS;
  // Rename only the former exact brand labels on the trusted homepage.
  for(const label of document.querySelectorAll('h1, header strong')) {
    if(label.textContent.trim()==='ToastNet')label.textContent='ToastWeb';
  }
  document.title = 'Home · ToastWeb';
  document.querySelector('#search')?.addEventListener('submit',event=>{
    const value=document.querySelector('#query').value.trim();
    const host=value.split(/[/?#]/)[0].split(':')[0];
    if(!/^[0-9.]+$/.test(host))return;
    const octets=host.split('.');
    if(octets.length===4&&octets.every(o=>/^(0|[1-9][0-9]{0,2})$/.test(o)&&+o<256))return;
    event.preventDefault();event.stopImmediatePropagation();
    const targets={brave:'https://search.brave.com/search?q=',google:'https://www.google.com/search?safe=active&q=',bing:'https://www.bing.com/search?adlt=strict&q='};
    location.assign(targets[document.querySelector('#engine').value]+encodeURIComponent(value));
  },true);
  const q = document.querySelector('#query');
  if (q) q.placeholder = 'ToasterSearch or enter address';
  const engine = document.querySelector('#engine');
  if (engine) engine.value = 'PROVIDER';
  function fixLogos(){
    document.querySelectorAll('.tile a').forEach(a => {
      const box = a.querySelector('.symbol');
      const key = ({'www.youtube.com':'youtube','github.com':'github','chatgpt.com':'chatgpt','en.wikipedia.org':'wikipedia','open.spotify.com':'spotify'})[new URL(a.href).hostname];
      const logo = icons[key];
      if (box && typeof logo === 'string' && !box.querySelector('svg')) {
        box.innerHTML = logo;
        const svg=box.firstElementChild;
        svg.setAttribute('width','33');
        svg.setAttribute('height','33');
        svg.setAttribute('fill',({youtube:'#ff0033',spotify:'#1ed760'})[key]||'currentColor');
      }
    });
  }
  fixLogos();
  new MutationObserver(fixLogos).observe(document.querySelector('#shortcuts'),{childList:true});
  const theme = document.querySelector('#theme');
  const repair = () => {
    const symbol = document.querySelector('#themeIcon');
    if (symbol) symbol.textContent = document.body.classList.contains('light') ? '☾' : '☼';
  };
  if(theme) {
    if (document.body.classList.contains('light') !== LIGHTMODE) theme.click();
    theme.addEventListener('click', repair);
    repair();
  }
})();
