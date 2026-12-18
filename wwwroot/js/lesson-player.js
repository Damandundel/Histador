(() => {
    const player = document.getElementById('lesson-player');
    const cards = [...player.querySelectorAll('.player-card:not(#lesson-end)')];
    if (cards.length === 0) return;

    const byId = id => document.getElementById(id);
    const gate = byId('lesson-gate'), end = byId('lesson-end'), nav = byId('lesson-nav'), error = byId('lesson-error');
    const back = byId('lesson-back'), next = byId('lesson-next'), bar = byId('lesson-progress');
    const canSave = player.dataset.save === 'true';
    let index = 0;
    let saving = Promise.resolve(true); // saves run one after another so the newest card wins

    const post = (url, data) => saving = saving.then(async () => {
        if (!canSave) return true;
        let ok = false;
        try {
            const response = await fetch(url, {
                method: 'POST', keepalive: true, body: new URLSearchParams(data),
                headers: { RequestVerificationToken: player.dataset.token },
            });
            ok = response.ok && !response.redirected; // a redirect means the login expired
        } catch { /* offline */ }
        error.hidden = ok;
        return ok;
    });

    function draw(focus = true) {
        gate.hidden = true;
        end.hidden = true;
        nav.hidden = false;
        cards.forEach((card, i) => card.hidden = i !== index);
        back.disabled = index === 0;
        next.textContent = index === cards.length - 1 ? 'Finish' : 'Next';
        setProgress(index + 1);
        if (focus) cards[index].focus();
    }

    function setProgress(done) {
        bar.style.width = `${100 * done / cards.length}%`;
        bar.setAttribute('aria-valuenow', done);
        byId('lesson-position').textContent = `${done} / ${cards.length}`;
    }

    function goTo(i) {
        index = i;
        draw();
        return post(player.dataset.saveUrl, { cardIndex: i });
    }

    async function finish() {
        next.disabled = true;
        // Resend the last card first, in case an earlier save failed.
        await post(player.dataset.saveUrl, { cardIndex: index });
        const ok = await post(player.dataset.completeUrl, {});
        next.disabled = false;
        if (!ok) return;
        cards[index].hidden = true;
        nav.hidden = true;
        end.hidden = false;
        end.focus();
    }

    const goNext = () => index < cards.length - 1 ? goTo(index + 1) : finish();
    const goBack = () => { if (index > 0) goTo(index - 1); };

    next.addEventListener('click', goNext);
    back.addEventListener('click', goBack);
    gate.querySelectorAll('[data-start]').forEach(b => b.addEventListener('click', () => goTo(Number(b.dataset.start))));
    document.addEventListener('keydown', e => {
        if (nav.hidden || next.disabled || e.repeat || e.altKey || e.ctrlKey || e.metaKey) return;
        // The arrows only turn pages; finishing takes a deliberate press.
        if (e.key === 'ArrowRight' && index < cards.length - 1) goNext();
        if (e.key === 'ArrowLeft') goBack();
    });
    byId('lesson-quit')?.addEventListener('click', e => {
        if (!nav.hidden && !confirm('Leave lesson? Your progress is saved.')) e.preventDefault();
    });

    if (gate.hidden) draw(false);
    else setProgress(Number(player.dataset.resume) + 1);
})();
