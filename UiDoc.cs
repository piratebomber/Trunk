namespace trunk;

public static class UiDoc
{
    private const string Css = @"/* trunk UI - Chrome-inspired but softer */
:root {
  --bg: #0f1115;
  --surface: #161c24;
  --surface-2: #1b232d;
  --border: #222832;
  --text: #e5e7eb;
  --muted: #a0a6b0;
  --accent: #5b9bd5;
  --radius: 14px;
  --radius-big: 18px;
  --shadow: 0 8px 24px rgba(0,0,0,0.35);
  --trans-fast: 120ms cubic-bezier(.2,.8,.2,1);
  --trans-med: 240ms cubic-bezier(.2,.8,.2,1);
}

html, body {
  height: 100%;
  margin: 0;
  padding: 0;
  background: var(--bg);
  color: var(--text);
  overflow: hidden; /* prevent any scrollbar in topbar */
  font: 14px/1.4 system-ui, -apple-system, Segoe UI, Roboto, Ubuntu, Cantarell, Noto Sans, Arial, ""Apple Color Emoji"", ""Segoe UI Emoji"";
}

#titlebar {
  display: grid;
  grid-template-columns: 1fr minmax(480px, 800px) 1fr;
  align-items: center;
  gap: 12px;
  height: 72px;
  padding: 10px 12px;
  background: var(--bg);
  /* No border and no overflow to match background */
  overflow: hidden;
  user-select: none;
}

#tabs {
  position: relative;
  min-width: 0; /* allow shrinking inside grid without overflow */
}
#tabsScroller {
  display: flex;
  align-items: center;
  gap: 8px;
  overflow-x: auto;
  overflow-y: hidden;
  scroll-behavior: smooth;
  padding-bottom: 2px; /* space for custom scrollbar */
}
/* Elegant thin scrollbar for the tabs scroller */
#tabsScroller::-webkit-scrollbar { height: 8px; }
#tabsScroller::-webkit-scrollbar-track { background: transparent; }
#tabsScroller::-webkit-scrollbar-thumb {
  background: var(--surface-2);
  border-radius: 8px;
  border: 2px solid transparent; /* creates inset track look */
  background-clip: content-box;
}
#tabsScroller:hover::-webkit-scrollbar-thumb { background: linear-gradient(180deg, var(--surface-2), var(--surface)); background-clip: content-box; }

/* Subtle fade edges when scrollable */
#tabs::before, #tabs::after {
  content: '';
  position: absolute;
  top: 0; bottom: 0;
  width: 24px;
  pointer-events: none;
}
#tabs::before { left: 0; background: linear-gradient(90deg, var(--bg), transparent); opacity: 0; transition: opacity var(--trans-fast); }
#tabs::after  { right: 0; background: linear-gradient(270deg, var(--bg), transparent); opacity: 0; transition: opacity var(--trans-fast); }
#tabs.has-left::before { opacity: 1; }
#tabs.has-right::after { opacity: 1; }

.tab {
  display: inline-flex;
  align-items: center;
  flex: 0 0 auto; /* prevent shrinking */
  max-width: 220px;
  height: 36px;
  padding: 0 12px;
  background: var(--surface);
  border: 1px solid var(--border);
  border-radius: var(--radius);
  color: var(--text);
  opacity: 0.9;
  transition: background var(--trans-fast), transform var(--trans-fast), opacity var(--trans-fast), border-color var(--trans-fast);
  box-shadow: none;
}
.tab:hover { background: var(--surface-2); opacity: 1; }
.tab.active { border-color: var(--accent); box-shadow: var(--shadow); }
.tab .title { white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
.tab .close { margin-left: 8px; opacity: .7; border: 0; background: transparent; color: var(--muted); cursor: pointer; }
.tab .close:hover { opacity: 1; color: var(--text); }

#newTab {
  width: 36px; height: 36px;
  border-radius: 18px;
  background: var(--surface);
  border: 1px solid var(--border);
  color: var(--text);
  cursor: pointer;
  transition: background var(--trans-fast), transform var(--trans-fast);
}
#newTab:hover { background: var(--surface-2); }
#newTab:active { transform: scale(.97); }

#omnibox {
  display: flex;
  justify-content: center;
}
#address {
  width: 100%;
  height: 40px;
  padding: 0 14px;
  border-radius: var(--radius-big);
  border: 1px solid var(--border);
  background: var(--surface);
  color: var(--text);
  outline: none;
  transition: background var(--trans-fast), border-color var(--trans-fast), transform var(--trans-fast), box-shadow var(--trans-med);
  box-shadow: none;
}
#address:hover { background: var(--surface-2); }
#address:focus {
  border-color: var(--accent);
  background: var(--surface-2);
  box-shadow: 0 0 0 3px rgba(91,155,213,.15);
  transform: translateZ(0) scale(1.01);
}

#status {
  display: flex;
  justify-content: flex-end;
  align-items: center;
  color: var(--muted);
  overflow: hidden;
}
#htmlTag { opacity: .9; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; max-width: 100%; }

/* enter animations */
@keyframes fadeInUp {
  from { opacity: 0; transform: translateY(6px); }
  to { opacity: 1; transform: translateY(0); }
}
#titlebar { animation: fadeInUp var(--trans-med); }
.tab { animation: fadeInUp var(--trans-med); }";

    private const string Js = @"(() => {
  const tabsWrap = document.getElementById('tabs');
  const scroller = document.getElementById('tabsScroller');
  const newTabBtn = document.getElementById('newTab');
  const address = document.getElementById('address');
  const htmlTag = document.getElementById('htmlTag');

  /** @type {Map<string,{id:string,title:string,url?:string}>} */
  const tabs = new Map();
  let activeId = null;

  function send(msg) {
    if (window.chrome?.webview?.postMessage) {
      window.chrome.webview.postMessage(msg);
    }
  }

  function createTabEl(tab) {
    const btn = document.createElement('button');
    btn.className = 'tab';
    btn.dataset.id = tab.id;
    const span = document.createElement('span');
    span.className = 'title';
    span.textContent = tab.title || 'New Tab';
    const close = document.createElement('button');
    close.className = 'close';
    close.textContent = '×';

    btn.appendChild(span);
    btn.appendChild(close);

    btn.addEventListener('click', (e) => {
      if (e.target === close) return; // let close handler run
      send({ type: 'activate-tab', id: tab.id });
    });
    close.addEventListener('click', (e) => {
      e.stopPropagation();
      send({ type: 'close-tab', id: tab.id });
    });
    return btn;
  }

  function renderTabs() {
    // keep + button at the end
    const plus = newTabBtn;
    scroller.textContent = '';
    for (const t of tabs.values()) {
      const el = createTabEl(t);
      if (t.id === activeId) el.classList.add('active');
      scroller.appendChild(el);
    }
    scroller.appendChild(plus);
    updateOverflow();
  }

  function setActive(id) {
    activeId = id;
    for (const el of scroller.querySelectorAll('.tab')) {
      el.classList.toggle('active', el.dataset.id === id);
    }
    scrollTabIntoView(id);
    const t = tabs.get(id);
    address.value = (t?.url) || '';
  }

  function navigateFromUI() {
    const input = address.value.trim();
    if (!activeId || !input) return;
    send({ type: 'navigate', id: activeId, input });
  }

  function updateOverflow() {
    const hasLeft = scroller.scrollLeft > 0;
    const hasRight = scroller.scrollLeft + scroller.clientWidth < scroller.scrollWidth - 1;
    tabsWrap.classList.toggle('has-left', hasLeft);
    tabsWrap.classList.toggle('has-right', hasRight);
  }

  function scrollTabIntoView(id) {
    const el = [...scroller.querySelectorAll('.tab')].find(x => x.dataset.id === id);
    if (el) el.scrollIntoView({ behavior: 'smooth', inline: 'nearest', block: 'nearest' });
  }

  // Smooth horizontal wheel scrolling
  tabsWrap.addEventListener('wheel', (e) => {
    if (Math.abs(e.deltaY) > 0 || Math.abs(e.deltaX) > 0) {
      e.preventDefault();
      scroller.scrollBy({ left: (e.deltaY || e.deltaX), behavior: 'smooth' });
    }
  }, { passive: false });

  scroller.addEventListener('scroll', updateOverflow);
  window.addEventListener('resize', updateOverflow);

  // Events from host
  window.chrome?.webview?.addEventListener('message', (ev) => {
    const msg = ev.data;
    switch (msg.type) {
      case 'history':
        // could wire up datalist/autocomplete here
        break;
      case 'tab-created':
        tabs.set(msg.id, { id: msg.id, title: msg.title || 'New Tab' });
        renderTabs();
        // Scroll to end to reveal new tab button and recently added tab
        scroller.scrollTo({ left: scroller.scrollWidth, behavior: 'smooth' });
        break;
      case 'tab-activated':
        setActive(msg.id);
        break;
      case 'tab-closed':
        tabs.delete(msg.id);
        if (activeId === msg.id) activeId = null;
        renderTabs();
        break;
      case 'tab-updated':
        if (tabs.has(msg.id)) {
          const t = tabs.get(msg.id);
          t.title = msg.title || t.title;
          t.url = msg.url || t.url;
          const el = [...scroller.querySelectorAll('.tab')].find(x => x.dataset.id === msg.id);
          if (el) el.querySelector('.title').textContent = t.title;
          if (msg.id === activeId && msg.url) address.value = msg.url;
        }
        break;
      case 'html-tag':
        if (msg.id === activeId) htmlTag.textContent = msg.tag || '';
        break;
    }
  });

  // Wire controls
  newTabBtn.addEventListener('click', () => send({ type: 'new-tab' }));
  address.addEventListener('keydown', (e) => {
    if (e.key === 'Enter') navigateFromUI();
  });

  // Init handshake
  send({ type: 'init' });
})();";

    public static string Build()
    {
        return "" +
$"<!doctype html>\n" +
"<html lang=\"en\">\n" +
"  <head>\n" +
"    <meta charset=\"utf-8\" />\n" +
"    <meta name=\"viewport\" content=\"width=device-width, initial-scale=1\" />\n" +
"    <title>trunk</title>\n" +
"    <style>" + Css + "</style>\n" +
"  </head>\n" +
"  <body>\n" +
"    <div id=\"titlebar\">\n" +
"      <div id=\"tabs\">\n" +
"        <div id=\"tabsScroller\">\n" +
"          <!-- tabs inserted dynamically -->\n" +
"          <button id=\"newTab\" title=\"New tab\">+</button>\n" +
"        </div>\n" +
"      </div>\n" +
"      <div id=\"omnibox\">\n" +
"        <input id=\"address\" placeholder=\"Search Google or type a URL\" spellcheck=\"false\" />\n" +
"      </div>\n" +
"      <div id=\"status\">\n" +
"        <span id=\"htmlTag\" title=\"Opening <html> tag of the page\"></span>\n" +
"      </div>\n" +
"    </div>\n" +
"    <script>" + Js + "</script>\n" +
"  </body>\n" +
"</html>\n";
    }
}
