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
