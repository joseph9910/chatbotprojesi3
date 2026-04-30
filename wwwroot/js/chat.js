const chatMessages = document.getElementById('chatMessages');
const typingIndicator = document.getElementById('typingIndicator');
const userInput = document.getElementById('userInput');
const btnSend = document.getElementById('btnSend');
const btnReset = document.getElementById('btnReset');
const inputHint = document.getElementById('inputHint');
const appTitle = document.getElementById('appTitle');
const chatTitle = document.getElementById('chatTitle');
const statusText = document.getElementById('statusText');
const sessionSummary = document.getElementById('sessionSummary');
const languageButtons = document.querySelectorAll('.segment[data-lang]');

let currentInputType = null;
let isInputMode = false;
let isProcessing = false;
let currentLanguage = 'tr';

const labels = {
    tr: {
        title: 'BT Destek Chatbot',
        status: 'Cevrimici - yanit vermeye hazir',
        placeholder: 'Sorununuzu buraya yazabilirsiniz...',
        hint: 'Sorununuzu kendi cumlelerinizle yazabilir veya kategori secebilirsiniz.',
        summary: 'Size nasil yardimci olabiliriz?',
        connectionError: 'Baglanti hatasi olustu. Lutfen tekrar deneyin.',
        typingName: 'BT'
    },
    en: {
        title: 'IT Support Chatbot',
        status: 'Online - ready to respond',
        placeholder: 'Describe your issue here...',
        hint: 'Describe the issue in your own words or choose a category.',
        summary: 'How can we help you?',
        connectionError: 'Connection error. Please try again.',
        typingName: 'IT'
    }
};

document.addEventListener('DOMContentLoaded', () => {
    btnSend.addEventListener('click', sendMessage);
    btnReset.addEventListener('click', resetChat);
    userInput.addEventListener('keydown', (event) => {
        if (event.key === 'Enter') {
            event.preventDefault();
            sendMessage();
        }
    });

    languageButtons.forEach((button) => {
        button.addEventListener('click', () => changeLanguage(button.dataset.lang));
    });

    applyStaticLabels();
    loadWelcome();
});

async function loadWelcome() {
    showTyping();
    try {
        const response = await fetch(`/api/chat/welcome?language=${currentLanguage}`);
        const messages = await response.json();
        hideTyping();
        await displayMessages(messages, true);
    } catch {
        hideTyping();
        addBotMessage(labels[currentLanguage].connectionError, 'status');
    }
}

async function changeLanguage(language) {
    if (isProcessing || language === currentLanguage) return;
    currentLanguage = language;
    applyStaticLabels();
    chatMessages.innerHTML = '';
    currentInputType = null;
    isInputMode = false;

    try {
        const response = await fetch('/api/chat/language', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ language })
        });
        const data = await response.json();
        if (data.title) {
            appTitle.textContent = data.title;
            chatTitle.textContent = data.title;
            statusText.textContent = data.status;
            userInput.placeholder = data.placeholder;
            inputHint.textContent = data.hint;
        }
        await displayMessages(data.welcome, true);
    } catch {
        addBotMessage(labels[currentLanguage].connectionError, 'status');
    }
}

async function selectOption(value, button) {
    if (isProcessing) return;
    isProcessing = true;

    document.querySelectorAll('.option-btn:not(.disabled)').forEach((option) => {
        option.classList.add('disabled');
    });

    if (button) {
        addUserMessage(button.textContent.trim());
    }

    showTyping();
    resetInputMode();

    try {
        const response = await fetch('/api/chat/select', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ optionValue: value, language: currentLanguage })
        });
        const messages = await response.json();
        hideTyping();
        await displayMessages(messages);
    } catch {
        hideTyping();
        addBotMessage(labels[currentLanguage].connectionError, 'status');
    }

    isProcessing = false;
}

async function sendMessage() {
    const text = userInput.value.trim();
    if (!text || isProcessing) return;
    isProcessing = true;

    addUserMessage(text);
    userInput.value = '';
    showTyping();

    try {
        const response = await fetch('/api/chat/message', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({
                message: text,
                optionValue: isInputMode ? currentInputType : 'free_text',
                language: currentLanguage
            })
        });
        const messages = await response.json();
        hideTyping();
        await displayMessages(messages);
        resetInputMode();
    } catch {
        hideTyping();
        addBotMessage(labels[currentLanguage].connectionError, 'status');
    }

    isProcessing = false;
}

async function resetChat() {
    if (isProcessing) return;
    chatMessages.innerHTML = '';
    resetInputMode();
    sessionSummary.textContent = labels[currentLanguage].summary;
    await loadWelcome();
}

async function displayMessages(messages, firstOptionsAreCategories = false) {
    for (let index = 0; index < messages.length; index++) {
        if (index > 0) await delay(260);
        addBotMessageObject(messages[index], firstOptionsAreCategories && index === 0);
    }
}

function addBotMessageObject(message, categoryOptions) {
    const wrapper = document.createElement('div');
    wrapper.className = 'message bot animate-in';

    const avatar = document.createElement('div');
    avatar.className = 'avatar';
    avatar.textContent = labels[currentLanguage].typingName;
    wrapper.appendChild(avatar);

    const content = document.createElement('div');
    const bubble = document.createElement('div');
    bubble.className = `bubble ${message.messageType || 'text'}`;
    bubble.innerHTML = formatText(message.text || '');
    content.appendChild(bubble);

    if (message.ticket) {
        content.appendChild(createTicketCard(message.ticket));
    }

    if (message.options && message.options.length > 0) {
        const options = document.createElement('div');
        options.className = 'options-container';
        message.options.forEach((option) => {
            const button = document.createElement('button');
            button.type = 'button';
            button.className = `option-btn ${categoryOptions ? 'category' : ''}`;
            button.textContent = option.text;
            button.addEventListener('click', () => selectOption(option.value, button));
            options.appendChild(button);
        });
        content.appendChild(options);
    }

    if (message.isInput) {
        isInputMode = true;
        currentInputType = message.inputType;
        userInput.placeholder = message.inputPlaceholder || labels[currentLanguage].placeholder;
        userInput.focus();
    }

    const meta = document.createElement('div');
    meta.className = 'message-meta';
    meta.textContent = new Date().toLocaleTimeString(currentLanguage === 'en' ? 'en-US' : 'tr-TR', { hour: '2-digit', minute: '2-digit' });
    content.appendChild(meta);

    wrapper.appendChild(content);
    chatMessages.appendChild(wrapper);
    updateSessionSummary(message);
    scrollToBottom();
}

function addUserMessage(text) {
    const wrapper = document.createElement('div');
    wrapper.className = 'message user animate-in';

    const content = document.createElement('div');
    const bubble = document.createElement('div');
    bubble.className = 'bubble';
    bubble.textContent = text;
    content.appendChild(bubble);
    wrapper.appendChild(content);
    chatMessages.appendChild(wrapper);
    scrollToBottom();
}

function addBotMessage(text, type) {
    addBotMessageObject({ text, messageType: type || 'text', isBot: true }, false);
}

function createTicketCard(ticket) {
    const card = document.createElement('div');
    card.className = 'ticket-card';
    const rows = [
        ['ID', ticket.id],
        [currentLanguage === 'en' ? 'Category' : 'Kategori', ticket.category],
        [currentLanguage === 'en' ? 'Priority' : 'Oncelik', ticket.severity],
        [currentLanguage === 'en' ? 'Status' : 'Durum', ticket.status]
    ];

    rows.forEach(([label, value]) => {
        const row = document.createElement('div');
        row.innerHTML = `<span>${escapeHtml(label)}</span><strong>${escapeHtml(value || '-')}</strong>`;
        card.appendChild(row);
    });
    return card;
}

function updateSessionSummary(message) {
    if (message.category) {
        sessionSummary.textContent = `${message.category} / ${message.messageType || 'message'}`;
    }
}

function applyStaticLabels() {
    const text = labels[currentLanguage];
    appTitle.textContent = text.title;
    chatTitle.textContent = text.title;
    statusText.textContent = text.status;
    userInput.placeholder = text.placeholder;
    inputHint.textContent = text.hint;
    sessionSummary.textContent = text.summary;
    document.documentElement.lang = currentLanguage;
    languageButtons.forEach((button) => button.classList.toggle('active', button.dataset.lang === currentLanguage));
}

function resetInputMode() {
    isInputMode = false;
    currentInputType = null;
    userInput.placeholder = labels[currentLanguage].placeholder;
}

function formatText(text) {
    let safe = escapeHtml(text);
    safe = safe.replace(/\*\*(.*?)\*\*/g, '<strong>$1</strong>');
    safe = safe.replace(/`([^`]+)`/g, '<code>$1</code>');
    safe = safe.replace(/\n/g, '<br>');
    return safe;
}

function escapeHtml(value) {
    return String(value)
        .replace(/&/g, '&amp;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;')
        .replace(/'/g, '&#039;');
}

function showTyping() {
    typingIndicator.hidden = false;
    scrollToBottom();
}

function hideTyping() {
    typingIndicator.hidden = true;
}

function scrollToBottom() {
    requestAnimationFrame(() => {
        chatMessages.scrollTop = chatMessages.scrollHeight;
    });
}

function delay(ms) {
    return new Promise((resolve) => setTimeout(resolve, ms));
}
