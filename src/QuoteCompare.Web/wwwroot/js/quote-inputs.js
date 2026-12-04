const digits = '۰۱۲۳۴۵۶۷۸۹';
const arabic = '٠١٢٣٤٥٦٧٨٩';
const separators = /[٬,]/g;

function normalize(text) {
    return text.replace(/[۰-۹٠-٩]/g, character => {
        const index = digits.indexOf(character);
        return index >= 0 ? index : arabic.indexOf(character);
    }).replace(/٫/g, '.');
}

export function formatRial(text) {
    return normalize(text).replace(/[^0-9]/g, '')
        .replace(/\B(?=(\d{3})+(?!\d))/g, '٬')
        .replace(/[0-9]/g, digit => digits[Number(digit)]);
}

export function allowsRial(text, limit) {
    const ungrouped = normalize(text).replace(separators, '');
    return /^[0-9]*$/.test(ungrouped) && ungrouped.length <= limit;
}

function formatField(field) {
    const position = field.selectionStart;
    const before = normalize(field.value.slice(0, position)).replace(/[^0-9]/g, '').length;
    field.value = formatRial(field.value);

    // Keep the caret after the same digit when a thousands separator appears or disappears.
    let cursor = 0;
    let remaining = before;
    while (cursor < field.value.length && remaining > 0) {
        if (field.value[cursor] !== '٬') remaining--;
        cursor++;
    }
    field.setSelectionRange(cursor, cursor);
}

export function updateDeposit(offer, clearValue = false) {
    const mode = offer.querySelector('[data-deposit-mode]');
    const field = offer.querySelector('[data-deposit-value]');
    const percent = mode.value === 'percent';
    field.inputMode = percent ? 'decimal' : 'numeric';
    field.toggleAttribute('data-rial', !percent);
    offer.querySelector('[data-deposit-label]').textContent = percent ? 'درصد پیش‌پرداخت' : 'مبلغ پیش‌پرداخت';
    offer.querySelector('[data-percent-mark]').hidden = !percent;
    if (clearValue) field.value = '۰';
}

export function wireQuoteInputs(rows) {
    const selector = 'input[data-rial], input[data-deposit-value]';
    const isRial = field => field.hasAttribute('data-rial');
    const lastValid = new WeakMap();
    const allowed = (field, text) => isRial(field)
        ? allowsRial(text, Number(field.dataset.maxRialDigits))
        : /^[0-9]*\.?[0-9]*$/.test(normalize(text));

    rows.addEventListener('change', event => {
        if (!event.target.matches('[data-deposit-mode]')) return;
        const offer = event.target.closest('.quote-row');
        updateDeposit(offer, true);
        const field = offer.querySelector('[data-deposit-value]');
        lastValid.set(field, field.value);
    });

    rows.addEventListener('focusin', event => {
        const field = event.target;
        if (field.matches(selector) && allowed(field, field.value)) lastValid.set(field, field.value);
    });

    rows.addEventListener('beforeinput', event => {
        const field = event.target;
        if (!field.matches(selector) || event.isComposing) return;
        const start = field.selectionStart;
        const end = field.selectionEnd;
        if (allowed(field, field.value)) lastValid.set(field, field.value);
        if (event.inputType === 'deleteContentBackward' && isRial(field) && start === end && field.value[start - 1] === '٬') {
            event.preventDefault();
            field.setRangeText('', start - 2, start, 'end');
            formatField(field);
            lastValid.set(field, field.value);
            return;
        }
        if (event.data != null && !allowed(field, field.value.slice(0, start) + event.data + field.value.slice(end))) {
            event.preventDefault();
        }
    });

    rows.addEventListener('paste', event => {
        const field = event.target;
        if (!field.matches(selector) || !event.clipboardData) return;
        const text = event.clipboardData.getData('text/plain').trim();
        const start = field.selectionStart;
        const end = field.selectionEnd;
        event.preventDefault();
        if (!allowed(field, field.value.slice(0, start) + text + field.value.slice(end))) return;
        field.setRangeText(text, start, end, 'end');
        if (isRial(field)) formatField(field);
        lastValid.set(field, field.value);
    });

    function clean(field) {
        if (!field.matches(selector)) return;
        if (isRial(field)) {
            if (!allowed(field, field.value)) {
                field.value = lastValid.get(field) ?? '';
                return;
            }
            formatField(field);
        } else if (!allowed(field, field.value)) {
            const [whole, ...fraction] = normalize(field.value).replace(/[^0-9.]/g, '').split('.');
            field.value = fraction.length ? whole + '.' + fraction.join('') : whole;
        }
        lastValid.set(field, field.value);
    }
    rows.addEventListener('input', event => { if (!event.isComposing) clean(event.target); });
    rows.addEventListener('compositionend', event => clean(event.target));

    rows.querySelectorAll('.quote-row').forEach(offer => {
        updateDeposit(offer);
        offer.querySelectorAll('input[data-rial]').forEach(field => { if (allowed(field, field.value)) clean(field); });
    });
}
