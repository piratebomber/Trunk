(() => {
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
          const el = [...tabsEl.querySelectorAll('.tab')].find(x => x.dataset.id === msg.id);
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
})();
