// Loads Amy's thumbnails, each one only when it's about to scroll into view.
// An <img src> can't send Amy's private code, so the picture is fetched and then handed to the <img>.

const waiting = new WeakMap();

const watcher = new IntersectionObserver(entries => {
    for (const entry of entries) {
        if (!entry.isIntersecting) continue;
        watcher.unobserve(entry.target);
        load(entry.target, waiting.get(entry.target));
    }
}, { rootMargin: '300px' });

export function show(img, url, header, code) {
    waiting.set(img, { url, headers: { [header]: code } });
    watcher.observe(img);
}

export function forget(img) {
    if (img) watcher.unobserve(img);
}

async function load(img, { url, headers }) {
    try {
        const response = await fetch(url, { headers });
        if (!response.ok || !img.isConnected) return; // no thumbnail: the icon behind it stays
        const picture = URL.createObjectURL(await response.blob());
        img.onload = () => {
            URL.revokeObjectURL(picture);
            img.classList.add('loaded');
        };
        img.src = picture;
    } catch { /* Amy stopped answering; the icon stays */ }
}
