// Sửa tại chỗ: bấm nút có data-start thì hiện biểu mẫu data-edit trong cùng khối (và ẩn phần data-view nếu có);
// bấm data-cancel thì quay lại. Dùng cho đổi tên hạng mục, đổi hạn mức ngân sách, cập nhật giá tài sản.
document.querySelectorAll('[data-start]').forEach(function (button) {
    const box = button.closest('[data-row], [data-budget], [data-editable]');
    if (!box) return;
    const form = box.querySelector('[data-edit]');
    const toggle = function (editing) {
        box.querySelectorAll('[data-view]').forEach(function (el) { el.classList.toggle('d-none', editing); });
        form.classList.toggle('d-none', !editing);
        form.classList.toggle('d-flex', editing);
        if (editing) {
            const input = form.querySelector('input:not([type=hidden])');
            if (input) input.select();
        }
    };
    button.addEventListener('click', function () { toggle(true); });
    const cancel = box.querySelector('[data-cancel]');
    if (cancel) cancel.addEventListener('click', function () { toggle(false); });
});

// ---------------------------------------------------------------------------
// Tùy chỉnh giao diện: chế độ sáng/tối, màu thanh trên, màu menu, kiểu thanh menu.
// Lựa chọn ghi lên thẻ <html> (data-bs-theme, data-topbar, data-menu, data-sidebar) và lưu ở localStorage.
// Đoạn script nhỏ trong <head> của _Layout đọc lại khi tải trang để không bị nháy màu.
// ---------------------------------------------------------------------------
(function () {
    const KEY = 'pf.ui';
    const DEFAULTS = { theme: 'light', topbar: 'light', menu: 'dark', sidebar: 'full' };
    const html = document.documentElement;
    const darkQuery = window.matchMedia('(prefers-color-scheme: dark)');

    function load() {
        try { return Object.assign({}, DEFAULTS, JSON.parse(localStorage.getItem(KEY) || '{}')); }
        catch (e) { return Object.assign({}, DEFAULTS); }
    }
    function save(s) {
        try { localStorage.setItem(KEY, JSON.stringify(s)); } catch (e) { /* trình duyệt chặn lưu thì vẫn áp cho trang hiện tại */ }
    }
    function apply(s) {
        const theme = s.theme === 'auto' ? (darkQuery.matches ? 'dark' : 'light') : s.theme;
        html.setAttribute('data-bs-theme', theme);
        html.dataset.topbar = s.topbar;
        html.dataset.menu = s.menu;
        html.dataset.sidebar = s.sidebar;
        if (s.sidebar !== 'hidden') html.classList.remove('pf-side-open');
        const toggle = document.querySelector('[data-side-toggle] use');
        if (toggle) toggle.setAttribute('href', toggle.getAttribute('href').replace(/#.*$/, s.sidebar === 'small' ? '#left_panel_open' : '#left_panel_close'));
        syncForm(s);
    }
    function syncForm(s) {
        const form = document.querySelector('[data-ui-settings]');
        if (!form) return;
        Object.keys(DEFAULTS).forEach(function (name) {
            const input = form.querySelector('input[name="' + name + '"][value="' + s[name] + '"]');
            if (input) input.checked = true;
        });
    }

    let state = load();
    apply(state);

    function set(changes) {
        state = Object.assign({}, state, changes);
        save(state);
        apply(state);
    }

    const form = document.querySelector('[data-ui-settings]');
    if (form) {
        form.addEventListener('change', function (e) {
            if (e.target.name in DEFAULTS) set({ [e.target.name]: e.target.value });
        });
        const reset = form.querySelector('[data-ui-reset]');
        if (reset) reset.addEventListener('click', function () { set(Object.assign({}, DEFAULTS)); });
    }

    // Nút mặt trăng / mặt trời trên thanh trên: đổi nhanh sáng ↔ tối
    document.querySelectorAll('[data-theme-toggle]').forEach(function (b) {
        b.addEventListener('click', function () {
            set({ theme: html.getAttribute('data-bs-theme') === 'dark' ? 'light' : 'dark' });
        });
    });
    darkQuery.addEventListener('change', function () { if (state.theme === 'auto') apply(state); });

    // Nút cạnh logo: đầy đủ ↔ thu gọn
    document.querySelectorAll('[data-side-toggle]').forEach(function (b) {
        b.addEventListener('click', function () { set({ sidebar: state.sidebar === 'small' ? 'full' : 'small' }); });
    });

    // Kiểu "Ẩn": nút ☰ mở menu đè lên trang; bấm ra ngoài hoặc Esc để đóng
    document.querySelectorAll('[data-side-open]').forEach(function (b) {
        b.addEventListener('click', function () { html.classList.toggle('pf-side-open'); });
    });
    document.querySelectorAll('[data-side-close]').forEach(function (b) {
        b.addEventListener('click', function () { html.classList.remove('pf-side-open'); });
    });
    document.addEventListener('keydown', function (e) { if (e.key === 'Escape') html.classList.remove('pf-side-open'); });
})();
