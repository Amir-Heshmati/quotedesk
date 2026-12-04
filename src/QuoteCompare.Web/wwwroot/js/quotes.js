import { updateDeposit, wireQuoteInputs } from './quote-inputs.js';
import { wireTableScroll } from './table-scroll.js';

const rows = document.querySelector('#quote-rows');
const add = document.querySelector('#add-offer');
if (rows && add && rows.firstElementChild) {
    const offerTemplate = rows.firstElementChild.cloneNode(true);
    function renumber() {
        const offers = [...rows.children];
        offers.forEach((offer, index) => {
            offer.querySelector('[data-row-title]').textContent = 'پیشنهاد ' + new Intl.NumberFormat('fa-IR').format(index + 1);
            offer.querySelectorAll('input, select').forEach(input => {
                const field = input.name.split('.').at(-1);
                input.name = 'Quotes[' + index + '].' + field;
                input.id = 'Quotes_' + index + '__' + field;
                const label = input.closest('label');
                label.htmlFor = input.id;
                const error = label.querySelector('[data-valmsg-for]');
                error.setAttribute('data-valmsg-for', input.name);
                error.id = input.id + '-error';
                input.setAttribute('aria-describedby', error.id);
            });
            offer.querySelector('[data-remove-offer]').hidden = offers.length <= 2;
        });
        add.disabled = offers.length >= 10;
    }

    add.hidden = false;
    add.addEventListener('click', () => {
        if (rows.children.length >= 10) return;
        const offer = offerTemplate.cloneNode(true);
        offer.querySelectorAll('input').forEach(input => {
            const defaultsToZero = /\.(Price|Shipping|DepositValue)$/.test(input.name);
            input.value = defaultsToZero ? '۰' : '';
            input.dataset.defaultZero = String(defaultsToZero);
            input.classList.remove('input-validation-error');
            input.removeAttribute('aria-invalid');
        });
        offer.querySelector('select').value = 'percent';
        offer.querySelectorAll('[data-valmsg-for]').forEach(error => {
            error.textContent = '';
            error.className = 'field-validation-valid';
        });
        updateDeposit(offer);
        rows.append(offer);
        renumber();
        offer.querySelector('input').focus();
    });

    rows.addEventListener('click', event => {
        const remove = event.target.closest('[data-remove-offer]');
        if (!remove || rows.children.length <= 2) return;
        remove.closest('.quote-row').remove();
        renumber();
        add.focus();
    });
    renumber();
    wireQuoteInputs(rows);
}
const scrollTable = document.querySelector('[data-scroll-table]');
if (scrollTable) wireTableScroll(scrollTable);

document.querySelectorAll('[data-delete-comparison]').forEach(form => {
    form.addEventListener('submit', event => {
        if (!window.confirm('این مقایسه و همه پیشنهادهای آن حذف شوند؟')) event.preventDefault();
    });
});

const sort = document.querySelector('#compare-sort');
const comparison = document.querySelector('#comparison-rows');
if (sort && comparison) {
    sort.addEventListener('change', () => {
        const key = sort.value;
        const value = row => {
            const raw = row.dataset[key];
            if (key === 'days') return raw ? Number(raw) : Infinity;
            // Money is stored in whole rial and can exceed JavaScript's safe integer range.
            return BigInt(raw.split('.')[0]);
        };
        const sorted = [...comparison.rows].sort((a, b) => {
            const left = value(a), right = value(b);
            return left < right ? -1 : left > right ? 1 : 0;
        });
        comparison.append(...sorted);
    });
}
