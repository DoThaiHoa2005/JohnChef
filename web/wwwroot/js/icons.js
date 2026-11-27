/* Icon: món ăn (nhiều màu) + giao diện (hai tông). Tự thay emoji còn sót bằng icon SVG. */
(() => {
const FOOD = { '🥗': ['salad', 'green'], '🍤': ['shrimp', 'sea'], '🍲': ['soup', 'warm'], '🥖': ['bread', 'warm'], '🍜': ['bowl', 'warm'], '🍚': ['rice', 'warm'], '🥩': ['steak', 'meat'], '🐟': ['fish', 'sea'], '🍝': ['pasta', 'warm'], '🍕': ['pizza', 'gold'], '🍔': ['burger', 'gold'], '🍣': ['fish', 'sea'], '🍖': ['meat', 'meat'], '🦞': ['crab', 'sea'], '🦪': ['shell', 'sea'], '🦑': ['squid', 'sea'], '🐚': ['shell', 'sea'], '🦀': ['crab', 'sea'], '🍟': ['fries', 'gold'], '🥬': ['leaf', 'green'], '🍰': ['cake', 'sweet'], '🍮': ['flan', 'sweet'], '🍧': ['icecream', 'sweet'], '☕': ['coffee', 'drink'], '🍹': ['tea', 'drink'], '🍊': ['juice', 'drink'], '🥑': ['smoothie', 'drink'], '🍷': ['wine', 'drink'], '🍺': ['beer', 'drink'], '🥤': ['cola', 'drink'], '💧': ['water', 'drink'], '🍸': ['cocktail', 'drink'], '🌭': ['sausage', 'meat'], '🍗': ['drumstick', 'meat'], '🥘': ['pot', 'warm'], '🎋': ['bamboo', 'green'], '🌿': ['leaf', 'green'], '🎍': ['bamboo', 'green'], '🥞': ['pancake', 'warm'], '🍢': ['skewer', 'meat'], '🦆': ['duck', 'gold'], '🍫': ['chocolate', 'sweet'], '⭐': ['star', 'gold'], '🏔': ['mountain', 'green'], '🍽': ['plate', 'warm'], '🍴': ['plate', 'warm'] };
const UI = { '🔥': 'flame', '✅': 'check-c', '⏳': 'clock', '↩': 'undo', '🕒': 'clock', '🕖': 'clock', '✎': 'edit', '☁': 'cloud', '🧾': 'receipt', '💳': 'card', '📷': 'camera', '💵': 'cash', '📲': 'phone', '🖨': 'print', '⬇': 'download', '⬆': 'upload', '📄': 'file', '📈': 'trend', '💰': 'money', '📦': 'box', '📊': 'chart', '🎁': 'gift', '🎉': 'sparkle', '📡': 'wifioff', '📭': 'inbox', '🪑': 'table', '🛒': 'cart', '💡': 'bulb', '🏆': 'trophy', '👥': 'users', '❤': 'heart', '💛': 'heart', '📞': 'phone', '✓': 'check', '✗': 'x', '😕': 'sad', '📸': 'camera', '🎫': 'ticket', '👨‍🍳': 'hat', '🍽': 'utensils', '⭐': 'star', '🏔': 'mountain', '🌿': 'leaf', '🍷': 'wine', '☕': 'coffee', '👋': '', '🍜': 'utensils' };
const norm = s => (s || '').replace(/\uFE0F/g, '').trim();
const foodOf = h => FOOD[norm(h)] || ['plate', 'warm'];
const CATS = [[/khai/i, 'salad'], [/hải|hai/i, 'crab'], [/phụ|phu/i, 'fries'], [/tráng|trang/i, 'cake'], [/uống|uong/i, 'cocktail'], [/đặc|dac/i, 'star'], [/tây bắc|tay bac/i, 'mountain'], [/chính|chinh/i, 'steak']];
const Ico = {
  foodSvg: (h, cls = '') => `<svg class="fd ${cls}" viewBox="0 0 48 48" aria-hidden="true"><use href="#fd-${foodOf(h)[0]}"/></svg>`,
  tint: h => 't-' + foodOf(h)[1],
  cat: (name, icon = '', cls = 'sm') => {
    const ic = (icon || '').trim().toLowerCase();
    const id = ic || (CATS.find(c => c[0].test(name || '')) || [0, 'plate'])[1];
    return `<svg class="fd ${cls}" viewBox="0 0 48 48" aria-hidden="true"><use href="#fd-${id}"/></svg>`;
  },
  ic: (n, cls = '') => `<svg class="ic ${cls}" viewBox="0 0 24 24" aria-hidden="true"><use href="#i-${n}"/></svg>`,
  isImg: h => /^(https?:|\/)/.test((h || '').trim())
};
const keys = Object.keys(UI).sort((a, b) => b.length - a.length).map(k => k.replace(/[.*+?^${}()|[\]\\]/g, '\\$&'));
const RE = new RegExp('(' + keys.join('|') + ')\\uFE0F?', 'g');
function walk(root) {
  if (!root || root.nodeType === 8) return;
  if (root.nodeType === 3) return fix(root);
  if (root.nodeType !== 1 || /^(SCRIPT|STYLE|TEXTAREA|INPUT|SVG|CODE)$/i.test(root.tagName) || root.closest?.('[data-noemoji]')) return;
  if (!/[\u2190-\u2BFF\uD800-\uDBFF]/.test(root.textContent || '')) return;   // không có emoji -> bỏ qua nhanh (đỡ tốn CPU khi render danh sách lớn)
  const w = document.createTreeWalker(root, NodeFilter.SHOW_TEXT), list = []; let n; while ((n = w.nextNode())) list.push(n);
  list.forEach(fix);
}
function fix(t) {
  const s = t.nodeValue; RE.lastIndex = 0; if (!s || !RE.test(s)) return;
  const p = t.parentElement; if (!p || /^(SCRIPT|STYLE|TEXTAREA|TITLE|OPTION)$/i.test(p.tagName)) return;
  RE.lastIndex = 0; const frag = document.createDocumentFragment(); let last = 0, m;
  while ((m = RE.exec(s))) {
    frag.appendChild(document.createTextNode(s.slice(last, m.index))); last = m.index + m[0].length;
    const name = UI[m[1]]; if (!name) continue;
    const span = document.createElement('span'); span.innerHTML = Ico.ic(name, 'ei'); frag.appendChild(span.firstChild);
  }
  frag.appendChild(document.createTextNode(s.slice(last))); t.replaceWith(frag);
}
let busy = false;
function start() {
  walk(document.body);
  new MutationObserver(ms => { if (busy) return; busy = true; try { ms.forEach(m => { m.addedNodes.forEach(walk); if (m.type === 'characterData') fix(m.target); }); } finally { busy = false; } }).observe(document.body, { childList: true, subtree: true, characterData: true });
}
window.Ico = Ico;
document.readyState === 'loading' ? document.addEventListener('DOMContentLoaded', start) : start();
})();
