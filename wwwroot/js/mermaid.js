let loading;
function load() {
  loading ??= new Promise((resolve, reject) => {
    if (window.mermaid) return resolve(window.mermaid);
    const script = document.createElement('script'); script.src = '/vendor/mermaid.min.js'; script.onload = () => resolve(window.mermaid); script.onerror = () => reject(new Error('Mermaid could not be loaded.')); document.head.appendChild(script);
  });
  return loading;
}
export async function render(element, source, id) {
  try { const mermaid = await load(); mermaid.initialize({ startOnLoad: false, securityLevel: 'strict', theme: document.documentElement.classList.contains('dark') ? 'dark' : 'default' }); const result = await mermaid.render(`diagram-${id.replaceAll('-', '')}`, source); element.innerHTML = result.svg; return null; }
  catch (error) { element.innerHTML = ''; return error?.message || String(error); }
}
export function exportSvg(element, filename) {
  const svg = element.querySelector('svg'); if (!svg) return false;
  const blob = new Blob([svg.outerHTML], { type: 'image/svg+xml' }); const url = URL.createObjectURL(blob); const link = document.createElement('a'); link.href = url; link.download = filename; link.click(); URL.revokeObjectURL(url); return true;
}
