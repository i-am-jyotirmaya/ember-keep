const gallery = document.querySelector('.gallery-grid');
const lightbox = document.querySelector('.lightbox');

if (lightbox && typeof lightbox.showModal === 'function') {
  const title = lightbox.querySelector('h2');
  const image = lightbox.querySelector('img');
  let selected;

  gallery.addEventListener('click', (event) => {
    const shot = event.target.closest('a.shot');
    if (!shot || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;

    event.preventDefault();
    selected = shot;
    title.textContent = shot.querySelector('span').firstChild.textContent.trim();
    image.alt = shot.querySelector('img').alt;
    image.src = shot.href;
    lightbox.showModal();
  });

  lightbox.addEventListener('click', (event) => {
    if (event.target === lightbox) lightbox.close();
  });
  lightbox.addEventListener('close', () => selected?.focus());
}
