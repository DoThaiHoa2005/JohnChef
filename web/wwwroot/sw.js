/* JOHN CHEF — Service Worker v11
   Nguyên tắc: CHỈ dùng bản lưu khi mạng THỰC SỰ lỗi (fetch bị từ chối).
   Server chậm (khởi động, CSDL đang thức) → cứ chờ, không bao giờ báo "ngoại tuyến" giả. */
const V = 'jc-v22';
const SHELL = ['/offline.html', '/css/app.css', '/js/app.js', '/lib/qr.js', '/manifest.webmanifest', '/icons/icon-192.png', '/icons/favicon.png', '/fonts/inter-400.woff', '/fonts/inter-600.woff'];
self.addEventListener('install', e => { e.waitUntil(caches.open(V).then(c => c.addAll(SHELL)).then(() => self.skipWaiting())); });
self.addEventListener('activate', e => { e.waitUntil(caches.keys().then(ks => Promise.all(ks.filter(k => k !== V).map(k => caches.delete(k)))).then(() => self.clients.claim())); });
const tooBig = r => +(r.headers.get('content-length') || 0) > 2e6 || /octet-stream|android\.package/i.test(r.headers.get('content-type') || '') || /attachment/i.test(r.headers.get('content-disposition') || '');
const fromCache = r => { const h = new Headers(r.headers); h.set('x-sw-cache', '1'); return new Response(r.body, { status: r.status, statusText: r.statusText, headers: h }); };
async function networkFirst(req, { page }) {
  const LIMIT = page ? 3500 : 0;   // API: không đặt hạn chót — server/DB chậm (đang thức dậy) thì cứ chờ, tuyệt đối không báo ngoại tuyến giả
  /*   // trang: chờ tối đa 3,5s rồi hiện bản lưu cho khỏi trắng/đơ */
  const cache = await caches.open(V);
  const live = fetch(req).then(res => { if (res.ok && !res.redirected && !tooBig(res)) cache.put(req, res.clone()); return res; });
  const cached = () => cache.match(req, { ignoreVary: true });
  try {
    return LIMIT ? await Promise.race([live, new Promise((_, rej) => setTimeout(() => rej('slow'), LIMIT))]) : await live;
  } catch (e) {
    const hit = await cached();
    if (e === 'slow') { if (hit) return fromCache(hit); try { return await live; } catch { } }
    if (hit) return fromCache(hit);
    if (page) return (await cache.match('/offline.html')) || Response.error();
    return new Response(JSON.stringify({ error: 'offline' }), { status: 503, headers: { 'Content-Type': 'application/json', 'x-sw-cache': '1' } });
  }
}
async function swr(req) {
  const cache = await caches.open(V); const hit = await cache.match(req);
  const net = fetch(req).then(r => { if (r.ok && !tooBig(r)) cache.put(req, r.clone()); return r; }).catch(() => hit || Response.error());
  return hit || net;
}
self.addEventListener('fetch', e => {
  const req = e.request; if (req.method !== 'GET') return;
  const u = new URL(req.url); if (u.origin !== location.origin) return;
  // File tải về (APK...) KHÔNG đi qua Service Worker: tránh bị sao chép 17 MB vào cache làm đơ/đứt tải
  if (u.pathname === '/download-apk' || u.pathname.startsWith('/apk/') || /\.(apk|zip|pdf)$/i.test(u.pathname)) return;
  if (req.headers.has('range')) return;
  if (u.pathname === '/api/events' || u.pathname === '/healthz') return;
  if (u.pathname.startsWith('/api/')) return e.respondWith(networkFirst(req, { page: false }));
  if (req.mode === 'navigate') {
    if (u.pathname.startsWith('/r/') || u.pathname === '/dang-nhap' || u.pathname === '/dang-xuat') return;
    return e.respondWith(networkFirst(req, { page: true }));
  }
  e.respondWith(swr(req));
});
