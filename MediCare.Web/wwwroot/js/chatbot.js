// MediCare Assistant widget: open/close panel, send messages to /Chatbot/SendMessage, keep short history.
(function () {
    const root = document.getElementById('mcChat');
    if (!root) return;

    const toggle = document.getElementById('mcChatToggle');
    const panel = document.getElementById('mcChatPanel');
    const closeBtn = document.getElementById('mcChatClose');
    const log = document.getElementById('mcChatLog');
    const form = document.getElementById('mcChatForm');
    const input = document.getElementById('mcChatInput');
    const sendBtn = document.getElementById('mcChatSend');
    const endpoint = root.dataset.endpoint || '/Chatbot/SendMessage';
    const tokenInput = root.querySelector('input[name="__RequestVerificationToken"]');

    const STORAGE_KEY = 'mcChatHistory';
    const MAX_STORED = 20;
    let history = [];
    let busy = false;

    function setOpen(open) {
        panel.hidden = !open;
        root.classList.toggle('is-open', open);
        toggle.setAttribute('aria-expanded', String(open));
        toggle.setAttribute('aria-label', open ? 'Close MediCare Assistant' : 'Open MediCare Assistant');
        if (open) {
            input.focus();
            scrollToEnd();
        }
    }

    function scrollToEnd() {
        log.scrollTop = log.scrollHeight;
    }

    // Text only (textContent) so AI replies can never inject HTML.
    function addMessage(text, kind) {
        const div = document.createElement('div');
        div.className = 'mc-chat-msg mc-chat-' + kind;
        div.dir = 'auto';
        div.textContent = text;
        log.appendChild(div);
        scrollToEnd();
        return div;
    }

    function addTyping() {
        const div = document.createElement('div');
        div.className = 'mc-chat-msg mc-chat-bot';
        div.setAttribute('aria-label', 'Assistant is typing');
        div.innerHTML = '<span class="mc-chat-typing"><span></span><span></span><span></span></span>';
        log.appendChild(div);
        scrollToEnd();
        return div;
    }

    function saveHistory() {
        try { sessionStorage.setItem(STORAGE_KEY, JSON.stringify(history.slice(-MAX_STORED))); } catch (e) { }
    }

    function loadHistory() {
        try {
            const saved = JSON.parse(sessionStorage.getItem(STORAGE_KEY) || '[]');
            if (Array.isArray(saved)) {
                history = saved.filter(m => m && (m.role === 'user' || m.role === 'assistant') && typeof m.content === 'string');
                history.forEach(m => addMessage(m.content, m.role === 'user' ? 'user' : 'bot'));
            }
        } catch (e) { history = []; }
    }

    function autoGrow() {
        input.style.height = 'auto';
        input.style.height = Math.min(input.scrollHeight, 110) + 'px';
    }

    async function send(text) {
        busy = true;
        sendBtn.disabled = true;
        addMessage(text, 'user');
        const typing = addTyping();

        try {
            const res = await fetch(endpoint, {
                method: 'POST',
                credentials: 'same-origin',
                headers: {
                    'Content-Type': 'application/json',
                    'RequestVerificationToken': tokenInput ? tokenInput.value : ''
                },
                body: JSON.stringify({ message: text, history: history.slice(-4) })
            });

            let data = null;
            try { data = await res.json(); } catch (e) { }
            typing.remove();

            if (res.ok && data && data.reply) {
                addMessage(data.reply, 'bot');
                history.push({ role: 'user', content: text }, { role: 'assistant', content: data.reply });
                saveHistory();
            } else if (res.status === 429) {
                addMessage('Too many messages. Please wait a few minutes and try again.', 'error');
            } else if (res.status === 400 && data && data.error) {
                addMessage(data.error, 'error');
            } else {
                addMessage((data && data.error) || 'The assistant is unavailable right now. Please try again later.', 'error');
            }
        } catch (e) {
            typing.remove();
            addMessage('Connection problem. Check your internet and try again.', 'error');
        } finally {
            busy = false;
            sendBtn.disabled = false;
            input.focus();
        }
    }

    toggle.addEventListener('click', () => setOpen(panel.hidden));
    closeBtn.addEventListener('click', () => { setOpen(false); toggle.focus(); });

    document.addEventListener('keydown', e => {
        if (e.key === 'Escape' && !panel.hidden) { setOpen(false); toggle.focus(); }
    });

    form.addEventListener('submit', e => {
        e.preventDefault();
        const text = input.value.trim();
        if (!text || busy) return;
        input.value = '';
        autoGrow();
        send(text);
    });

    // Enter sends, Shift+Enter adds a new line.
    input.addEventListener('keydown', e => {
        if (e.key === 'Enter' && !e.shiftKey && !e.isComposing) {
            e.preventDefault();
            form.requestSubmit();
        }
    });
    input.addEventListener('input', autoGrow);

    loadHistory();
})();
