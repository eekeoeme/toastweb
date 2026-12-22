(() => {
  if (location.href !== 'https://toastnet-home.sturdy-cake-8631.chatgpt.site/' || !document.querySelector('#shortcuts')) return;
  const icons = ICONS;
  document.title = 'Home · ToastNet';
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
