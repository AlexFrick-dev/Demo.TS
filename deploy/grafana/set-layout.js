// The embedded TS.Net window uses one dashboard so hover and zoom stay synchronized.
(async () => {
  const uid = location.pathname.match(/\/d\/(set-[a-f0-9]+)(?:\/|$)/)?.[1];
  if (!uid || window.parent === window || !new URLSearchParams(location.search).has("autofitpanels")) return;

  const response = await fetch(new URL("api/dashboards/uid/" + uid, document.baseURI));
  if (!response.ok) return;
  const { dashboard } = await response.json();
  const panels = dashboard.panels;
  if (!panels.length) return;
  const rows = Math.max(...panels.map(({ gridPos }) => gridPos.y + gridPos.h));
  const grid = ".react-grid-layout:has(> [data-griditem-key])";
  const style = document.createElement("style");
  style.textContent = [
    grid + " { display:grid; grid-template-columns:repeat(24,minmax(0,1fr)); grid-template-rows:repeat(" +
      rows + ",minmax(0,1fr)); gap:8px; height:var(--ts-grid-height,100%) !important; }",
    ...panels.map(({ id, gridPos: { x, y, w, h } }) =>
      grid + ' > [data-griditem-key="grid-item-' + id + '"] { grid-area:' +
      (y + 1) + "/" + (x + 1) + "/span " + h + "/span " + w +
      "; position:relative !important; transform:none !important; width:100% !important; height:100% !important; }"
    ),
  ].join("\n");
  document.head.append(style);
  function fit() {
    const element = document.querySelector(grid);
    if (!element) return;
    const top = element.getBoundingClientRect().top + window.scrollY;
    element.style.setProperty("--ts-grid-height", Math.max(0, window.innerHeight - top) + "px");
  }
  const observer = new MutationObserver(() => {
    if (!document.querySelector(grid)) return;
    observer.disconnect();
    fit();
    new ResizeObserver(fit).observe(document.querySelector(grid).parentElement);
  });
  observer.observe(document.body, { childList: true, subtree: true });
  fit();
  window.addEventListener("resize", fit);
})().catch(error => console.warn("TS.Net dashboard layout", error));
