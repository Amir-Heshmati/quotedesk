export function wireTableScroll(region) {
    let drag;
    const resize = new ResizeObserver(() => {
        region.classList.toggle('can-drag', region.scrollWidth > region.clientWidth);
    });
    resize.observe(region);
    resize.observe(region.querySelector('table'));

    region.addEventListener('pointerdown', event => {
        // Native touch scrolling keeps the browser's vertical gesture and inertia available.
        if (event.pointerType !== 'mouse' || event.button !== 0 || !region.classList.contains('can-drag')) return;
        drag = { id: event.pointerId, x: event.clientX, scroll: region.scrollLeft, active: false };
    });

    region.addEventListener('pointermove', event => {
        if (!drag || drag.id !== event.pointerId || (event.buttons & 1) === 0) return;
        const delta = event.clientX - drag.x;
        if (!drag.active && Math.abs(delta) < 5) return;
        if (!drag.active) {
            region.setPointerCapture(event.pointerId);
            region.classList.add('is-dragging');
            drag.active = true;
        }
        event.preventDefault();
        region.scrollLeft = drag.scroll - delta;
    });

    function end(event) {
        if (drag?.id !== event.pointerId) return;
        drag = undefined;
        region.classList.remove('is-dragging');
    }
    region.addEventListener('pointerup', end);
    region.addEventListener('pointercancel', end);
    region.addEventListener('lostpointercapture', end);
    region.addEventListener('pointerleave', event => { if (!drag?.active) end(event); });
}
