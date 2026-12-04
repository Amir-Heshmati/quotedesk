const digits = '۰۱۲۳۴۵۶۷۸۹';
const arabic = '٠١٢٣٤٥٦٧٨٩';
const separators = /[٬,]/g;
const groupedRial = /^(?:[0-9]+|[0-9]{1,3}(?:[٬,][0-9]{3})+)$/;
const amountError = 'مبلغ را به ریال و با رقم وارد کنید. جداکننده باید هر سه رقم باشد، مثل ۱٬۲۳۴.';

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

function validRialText(text) {
    return groupedRial.test(normalize(text));
}

export function allowsPercent(text) {
    const value = normalize(text);
    if (!/^[0-9]*\.?[0-9]*$/.test(value)) return false;
    const [whole, fraction = ''] = value.split('.');
    const integral = whole.replace(/^0+/, '');
    if (integral.length > 3 || Number(integral) > 100) return false;
    return integral !== '100' || !/[1-9]/.test(fraction);
}

export function formatPercent(text) {
    return normalize(text).replace(/[0-9]/g, digit => digits[Number(digit)]).replace('.', '٫');
}

function isDefaultZero(field) {
    return field.dataset.defaultZero === 'true' && normalize(field.value) === '0';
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
    if (clearValue) {
        field.value = '۰';
        field.dataset.defaultZero = 'true';
    } else if (percent && allowsPercent(field.value)) {
        field.value = formatPercent(field.value);
    }
}

export function wireQuoteInputs(rows) {
    const selector = 'input[data-rial], input[data-deposit-value]';
    const isRial = field => field.hasAttribute('data-rial');
    const lastValid = new WeakMap();
    const rejectedAmounts = new Set();
    const allowed = (field, text) => isRial(field)
        ? allowsRial(text, Number(field.dataset.maxRialDigits))
        : allowsPercent(text);

    function showAmountError(field) {
        rejectedAmounts.add(field);
        const message = field.closest('label').querySelector('[data-valmsg-for]');
        message.textContent = amountError;
        message.className = 'field-validation-error';
        field.setAttribute('aria-invalid', 'true');
    }

    function clearAmountError(field) {
        if (!rejectedAmounts.delete(field)) return;
        const message = field.closest('label').querySelector('[data-valmsg-for]');
        message.textContent = '';
        message.className = 'field-validation-valid';
        field.removeAttribute('aria-invalid');
    }

    rows.closest('form').addEventListener('submit', event => {
        const invalid = [...rejectedAmounts].find(field => rows.contains(field));
        if (!invalid) return;
        event.preventDefault();
        invalid.focus();
    });

    rows.addEventListener('change', event => {
        if (!event.target.matches('[data-deposit-mode]')) return;
        const offer = event.target.closest('.quote-row');
        updateDeposit(offer, true);
        const field = offer.querySelector('[data-deposit-value]');
        clearAmountError(field);
        lastValid.set(field, field.value);
    });

    rows.addEventListener('focusin', event => {
        const field = event.target;
        if (!field.matches(selector)) return;
        if (allowed(field, field.value)) lastValid.set(field, field.value);
        if (isDefaultZero(field)) field.select();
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
            clean(field);
            return;
        }
        if (event.data != null) {
            const replaceDefault = isDefaultZero(field);
            const candidate = replaceDefault ? event.data : field.value.slice(0, start) + event.data + field.value.slice(end);
            if (isRial(field) && !validRialText(event.data)) {
                if (!event.cancelable) return;
                event.preventDefault();
                showAmountError(field);
            } else if (!allowed(field, candidate)) {
                event.preventDefault();
            } else if (replaceDefault && event.cancelable) {
                event.preventDefault();
                field.setRangeText(event.data, 0, field.value.length, 'end');
                clean(field);
            }
        }
    });

    rows.addEventListener('paste', event => {
        const field = event.target;
        if (!field.matches(selector) || !event.clipboardData) return;
        const text = event.clipboardData.getData('text/plain').trim();
        const replaceDefault = isDefaultZero(field);
        const start = replaceDefault ? 0 : field.selectionStart;
        const end = replaceDefault ? field.value.length : field.selectionEnd;
        event.preventDefault();
        if (isRial(field) && !validRialText(text)) {
            showAmountError(field);
            return;
        }
        if (!allowed(field, field.value.slice(0, start) + text + field.value.slice(end))) return;
        field.setRangeText(text, start, end, 'end');
        clean(field);
    });

    function clean(field) {
        if (!field.matches(selector)) return;
        if (!allowed(field, field.value)) {
            field.value = lastValid.get(field) ?? '';
            return;
        }
        clearAmountError(field);
        field.removeAttribute('data-default-zero');
        if (isRial(field)) {
            formatField(field);
        } else {
            const position = field.selectionStart;
            field.value = formatPercent(field.value);
            field.setSelectionRange(position, position);
        }
        lastValid.set(field, field.value);
    }
    function finishInput(event) {
        const field = event.target;
        if (!field.matches(selector) || event.isComposing) return;

        if (isRial(field) && ((event.data && !validRialText(event.data))
            || (event.inputType === 'insertFromDrop' && !event.data && !validRialText(field.value)))) {
            field.value = lastValid.get(field) ?? '';
            showAmountError(field);
            return;
        }

        // Some keyboards apply the edit before it can be intercepted in beforeinput.
        if (field.dataset.defaultZero === 'true' && event.data && allowed(field, event.data)) {
            field.value = event.data;
            field.setSelectionRange(field.value.length, field.value.length);
        }
        clean(field);
    }

    rows.addEventListener('input', finishInput);
    rows.addEventListener('compositionend', finishInput);

    rows.querySelectorAll('.quote-row').forEach(offer => {
        updateDeposit(offer);
        offer.querySelectorAll('input[data-rial]').forEach(field => {
            if (validRialText(field.value) && allowed(field, field.value)) field.value = formatRial(field.value);
        });
    });
}
