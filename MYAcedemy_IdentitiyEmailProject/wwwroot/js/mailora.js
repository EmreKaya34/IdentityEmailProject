/* ======================================================================
   MAILORA — tüm panel sayfalarında ortak davranışlar
   Toast, sidebar (daralt / mobil menü), yıldızlama, satır tıklama,
   toplu seçim ve onay pencereleri.
   Sayfalar bu fonksiyonlara window.Mailora üzerinden erişir.
   ====================================================================== */
(() => {
    const body = document.body;
    const SIDEBAR_KEY = 'mailora.sidebarCollapsed';

    const $ = (sel, root = document) => root.querySelector(sel);
    const $$ = (sel, root = document) => [...root.querySelectorAll(sel)];
    const readJSON = k => { try { return JSON.parse(localStorage.getItem(k)); } catch (e) { return null; } };
    const writeJSON = (k, v) => { try { localStorage.setItem(k, JSON.stringify(v)); } catch (e) { /* yok say */ } };

    /* --- Toast bildirimi --- */
    function showToast(text, icon = 'bi-check2-circle') {
        const stack = $('#toastStack');
        if (!stack || !text) return;
        const el = document.createElement('div');
        el.className = 'm-toast';
        const i = document.createElement('i');
        i.className = `bi ${icon} lead-ic`;
        const span = document.createElement('span');
        span.textContent = text;
        el.append(i, span);
        stack.appendChild(el);
        setTimeout(() => { el.classList.add('out'); setTimeout(() => el.remove(), 250); }, 3200);
    }

    /* --- Sunucuya POST (AntiForgery token otomatik eklenir) --- */
    async function post(url, data = {}) {
        const form = new FormData();
        Object.entries(data).forEach(([k, v]) => [].concat(v).forEach(x => form.append(k, x)));
        const token = $('#afToken input[name="__RequestVerificationToken"]');
        if (token) form.append('__RequestVerificationToken', token.value);

        const res = await fetch(url, { method: 'POST', body: form, headers: { 'X-Requested-With': 'XMLHttpRequest' } });
        if (res.status === 401) { location.href = body.dataset.loginUrl || '/Login/SignIn'; throw new Error('401'); }
        if (!res.ok) throw new Error(res.status);
        return res.json();
    }

    /* --- Sidebar rozetleri --- */
    function setBadge(id, n) {
        const el = document.getElementById(id);
        if (el) el.textContent = n > 0 ? n : '';
    }

    /* --- Sidebar: masaüstünde daralt, tablet & mobilde açılır menü --- */
    const openSidebar = () => body.classList.add('sidebar-open');
    const closeSidebar = () => body.classList.remove('sidebar-open');

    function setSidebarCollapsed(on, persist = true) {
        body.classList.toggle('sidebar-collapsed', on);
        const t = $('#sidebarToggle');
        if (t) {
            t.title = on ? 'Menüyü genişlet' : 'Menüyü daralt';
            t.setAttribute('aria-expanded', String(!on));
        }
        if (persist) writeJSON(SIDEBAR_KEY, on);
    }

    $('#sidebarToggle')?.addEventListener('click', () => {
        if (window.innerWidth >= 992) setSidebarCollapsed(!body.classList.contains('sidebar-collapsed'));
        else openSidebar();
    });
    $('#sidebarBackdrop')?.addEventListener('click', closeSidebar);
    window.addEventListener('resize', () => { if (window.innerWidth >= 992) closeSidebar(); });

    /* --- Klavye kısayolları --- */
    document.addEventListener('keydown', e => {
        if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') { e.preventDefault(); $('#globalSearch')?.focus(); }
        if (e.key === 'Escape') closeSidebar();
    });

    /* --- Yıldızla / yıldızı kaldır: [data-star-id] --- */
    document.addEventListener('click', async e => {
        const btn = e.target.closest('[data-star-id]');
        if (!btn) return;
        e.preventDefault();
        e.stopPropagation();
        if (btn.disabled) return;
        btn.disabled = true;
        try {
            const res = await post(btn.dataset.starUrl || '/Message/ToggleStar', { id: btn.dataset.starId, folder: btn.dataset.folder || '' });
            if (!res.success) throw new Error(res.message);
            $$(`[data-star-id="${btn.dataset.starId}"]`).forEach(b => {
                b.classList.toggle('on', res.starred);
                const icon = $('i', b);
                if (icon) icon.className = `bi ${res.starred ? 'bi-star-fill' : 'bi-star'}`;
                const label = $('.star-label', b);
                if (label) label.textContent = res.starred ? 'Yıldızı Kaldır' : 'Yıldızla';
                b.classList.remove('pop'); void b.offsetWidth; b.classList.add('pop');
            });
            setBadge('badgeStarred', res.starredCount);
            showToast(res.starred ? 'Mesaj yıldızlandı.' : 'Yıldız kaldırıldı.', res.starred ? 'bi-star-fill' : 'bi-star');
        } catch (err) {
            showToast('İşlem kaydedilemedi.', 'bi-exclamation-circle');
        } finally {
            btn.disabled = false;
        }
    });

    /* --- Liste satırına tıklayınca mesajı aç --- */
    document.addEventListener('click', e => {
        const row = e.target.closest('.msg-item[data-href]');
        if (!row || e.target.closest('input, button, a, label')) return;
        location.href = row.dataset.href;
    });
    document.addEventListener('keydown', e => {
        const row = e.target.closest?.('.msg-item[data-href]');
        if (row && e.key === 'Enter' && !e.target.closest('input, button, a')) location.href = row.dataset.href;
    });

    /* --- Toplu seçim (Gelen Kutusu vb. listeler) --- */
    const checkAll = $('#checkAll');
    if (checkAll) {
        const rowChecks = () => $$('.row-check');
        const update = () => {
            const checks = rowChecks();
            const n = checks.filter(c => c.checked).length;
            checkAll.checked = checks.length > 0 && n === checks.length;
            checkAll.indeterminate = n > 0 && n < checks.length;
            const info = $('#selInfo');
            if (info) info.textContent = n ? `${n} mesaj seçildi` : 'Tümünü seç';
            $$('[data-bulk]').forEach(b => { b.disabled = !n; });
            checks.forEach(c => c.closest('.msg-item')?.classList.toggle('checked', c.checked));
        };
        checkAll.addEventListener('change', () => { rowChecks().forEach(c => { c.checked = checkAll.checked; }); update(); });
        document.addEventListener('change', e => { if (e.target.classList.contains('row-check')) update(); });
        update();
    }

    /* --- Onay isteyen butonlar / formlar: data-confirm="..." --- */
    document.addEventListener('submit', e => {
        const msg = e.submitter?.dataset.confirm || e.target.dataset.confirm;
        if (msg && !window.confirm(msg)) e.preventDefault();
    });

    /* --- Yeni mesaj bildirimi ---
       Sayfa açıkken 30 sn'de bir okunmamış mesaj durumunu sorar; yeni mesaj geldiyse
       bildirim gösterir, sidebar rozetini ve zil noktasını günceller. */
    const unreadUrl = body.dataset.unreadUrl;
    if (unreadUrl) {
        let lastId = null;
        const poll = async () => {
            if (document.hidden) return;
            try {
                const res = await fetch(unreadUrl, { headers: { 'X-Requested-With': 'XMLHttpRequest' } });
                if (!res.ok) return;
                const s = await res.json();
                setBadge('badgeInbox', s.unread);
                document.querySelectorAll('.icon-btn .bi-bell').forEach(bell => {
                    const btn = bell.closest('.icon-btn');
                    let pip = btn.querySelector('.pip');
                    if (s.unread > 0 && !pip) { pip = document.createElement('span'); pip.className = 'pip'; btn.appendChild(pip); }
                    if (s.unread === 0 && pip) pip.remove();
                });
                if (lastId !== null && s.latestId > lastId && s.latestUnread) {
                    showToast(`Yeni mesaj: ${s.latestFrom} — ${s.latestSubject || '(Konu yok)'}`, 'bi-envelope-paper-heart');
                    if ('Notification' in window && Notification.permission === 'granted') {
                        try { new Notification('Mailora · Yeni mesaj', { body: `${s.latestFrom}: ${s.latestSubject || ''}` }); } catch (e) { }
                    }
                }
                lastId = s.latestId;
            } catch (e) { /* ağ hatası: bir sonraki denemede tekrar */ }
        };
        poll();
        setInterval(poll, 30000);
        document.addEventListener('visibilitychange', () => { if (!document.hidden) poll(); });
    }

    /* --- Sunucudan gelen bildirim (TempData["Toast"]) --- */
    if (body.dataset.toast) setTimeout(() => showToast(body.dataset.toast, body.dataset.toastIcon || 'bi-check2-circle'), 150);

    /* --- Sayfaların kullanacağı ortak API --- */
    window.Mailora = { $, $$, showToast, post, setBadge, openSidebar, closeSidebar };

    /* --- Başlangıç --- */
    setSidebarCollapsed(readJSON(SIDEBAR_KEY) === true, false);
    requestAnimationFrame(() => requestAnimationFrame(() => body.classList.remove('preload')));
})();
