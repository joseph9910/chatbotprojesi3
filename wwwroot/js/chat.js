// ===== BT Destek Chatbot - Frontend Logic =====
// 10+ Yıl Deneyimli BT Destek Uzmanı Davranışı

const chatMessages = document.getElementById('chatMessages');
const typingIndicator = document.getElementById('typingIndicator');
const chatInputArea = document.getElementById('chatInputArea');
const userInput = document.getElementById('userInput');
const btnSend = document.getElementById('btnSend');
const btnReset = document.getElementById('btnReset');

let currentInputType = null;
let isProcessing = false;
let isInputMode = false; // Track if we're in a specific input mode

// ===== INIT =====
document.addEventListener('DOMContentLoaded', () => {
    loadWelcome();
    btnSend.addEventListener('click', sendMessage);
    userInput.addEventListener('keypress', (e) => {
        if (e.key === 'Enter' && !e.shiftKey) {
            e.preventDefault();
            sendMessage();
        }
    });
    btnReset.addEventListener('click', resetChat);

    // Input area is always visible
    showInput('Sorununuzu buraya yazabilirsiniz...');
});

// ===== API CALLS =====
async function loadWelcome() {
    showTyping();
    try {
        const res = await fetch('/api/chat/welcome');
        const messages = await res.json();
        hideTyping();
        await displayMessages(messages, true);
    } catch (err) {
        hideTyping();
        addBotMessage('Bağlantı hatası oluştu. Lütfen sayfayı yenileyin.');
    }
}

async function selectOption(value) {
    if (isProcessing) return;
    isProcessing = true;

    // Disable all option buttons
    document.querySelectorAll('.option-btn:not(.disabled)').forEach(btn => {
        btn.classList.add('disabled');
    });

    // Show user's selection as a message
    const clickedBtn = event?.target?.closest('.option-btn');
    if (clickedBtn) {
        addUserMessage(clickedBtn.textContent.trim());
    }

    showTyping();
    isInputMode = false;
    currentInputType = null;
    resetInputPlaceholder();

    try {
        const res = await fetch('/api/chat/select', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ optionValue: value })
        });
        const messages = await res.json();
        hideTyping();
        await displayMessages(messages);
    } catch (err) {
        hideTyping();
        addBotMessage('Bir hata oluştu. Lütfen tekrar deneyin.');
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
        const endpoint = isInputMode ? '/api/chat/message' : '/api/chat/message';
        const payload = isInputMode
            ? { message: text, optionValue: currentInputType }
            : { message: text, optionValue: 'free_text' };

        const res = await fetch(endpoint, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(payload)
        });
        const messages = await res.json();
        hideTyping();
        await displayMessages(messages);

        // Reset input mode after processing
        if (isInputMode) {
            isInputMode = false;
            currentInputType = null;
            resetInputPlaceholder();
        }
    } catch (err) {
        hideTyping();
        addBotMessage('Bir hata oluştu. Lütfen tekrar deneyin.');
    }
    isProcessing = false;
}

async function resetChat() {
    chatMessages.innerHTML = '';
    currentInputType = null;
    isProcessing = false;
    isInputMode = false;
    resetInputPlaceholder();
    await loadWelcome();
}

// ===== MESSAGE DISPLAY =====
async function displayMessages(messages, isCategory = false) {
    for (let i = 0; i < messages.length; i++) {
        const msg = messages[i];
        if (i > 0) await delay(600);

        const wrapper = document.createElement('div');
        wrapper.className = 'message bot';

        const avatar = document.createElement('div');
        avatar.className = 'bot-avatar-small';
        avatar.textContent = '🤖';
        wrapper.appendChild(avatar);

        const content = document.createElement('div');

        // Bubble with formatted text
        const bubble = document.createElement('div');
        bubble.className = 'bubble';
        bubble.innerHTML = formatText(msg.text);
        content.appendChild(bubble);

        // Add timestamp
        const time = document.createElement('div');
        time.className = 'msg-time';
        time.textContent = getTimeString();
        content.appendChild(time);

        // Options buttons
        if (msg.options && msg.options.length > 0) {
            const optContainer = document.createElement('div');
            optContainer.className = 'options-container';

            msg.options.forEach(opt => {
                const btn = document.createElement('button');
                btn.className = 'option-btn' + (isCategory ? ' category-btn' : '');
                btn.textContent = opt.text;
                btn.onclick = (e) => selectOption(opt.value);
                optContainer.appendChild(btn);
            });

            content.appendChild(optContainer);
        }

        // Input request - switch to input mode
        if (msg.isInput) {
            isInputMode = true;
            currentInputType = msg.inputType;
            userInput.placeholder = msg.inputPlaceholder || 'Cevabınızı buraya yazın...';
            userInput.focus();

            // Add a visual hint
            chatInputArea.classList.add('input-active');
        }

        wrapper.appendChild(content);
        chatMessages.appendChild(wrapper);
        scrollToBottom();
    }
}

function addUserMessage(text) {
    const wrapper = document.createElement('div');
    wrapper.className = 'message user';

    const content = document.createElement('div');
    const bubble = document.createElement('div');
    bubble.className = 'bubble';
    bubble.textContent = text;
    content.appendChild(bubble);

    const time = document.createElement('div');
    time.className = 'msg-time';
    time.textContent = getTimeString();
    content.appendChild(time);

    wrapper.appendChild(content);
    chatMessages.appendChild(wrapper);
    scrollToBottom();
}

function addBotMessage(text) {
    const wrapper = document.createElement('div');
    wrapper.className = 'message bot';

    const avatar = document.createElement('div');
    avatar.className = 'bot-avatar-small';
    avatar.textContent = '🤖';
    wrapper.appendChild(avatar);

    const content = document.createElement('div');
    const bubble = document.createElement('div');
    bubble.className = 'bubble';
    bubble.innerHTML = formatText(text);
    content.appendChild(bubble);

    wrapper.appendChild(content);
    chatMessages.appendChild(wrapper);
    scrollToBottom();
}

// ===== HELPERS =====
function formatText(text) {
    if (!text) return '';
    // Bold: **text**
    text = text.replace(/\*\*(.*?)\*\*/g, '<strong>$1</strong>');
    // Links: [text](url)
    text = text.replace(/\[(.*?)\]\((.*?)\)/g, '<a href="$2" target="_blank" rel="noopener">$1</a>');
    // Inline code: `text`
    text = text.replace(/`([^`]+)`/g, '<code>$1</code>');
    // Code blocks: ```text```
    text = text.replace(/```([\s\S]*?)```/g, '<code>$1</code>');
    // Line breaks
    text = text.replace(/\n/g, '<br>');
    return text;
}

function showTyping() {
    typingIndicator.style.display = 'flex';
    scrollToBottom();
}

function hideTyping() {
    typingIndicator.style.display = 'none';
}

function showInput(placeholder) {
    chatInputArea.style.display = 'block';
    userInput.placeholder = placeholder || 'Sorununuzu buraya yazabilirsiniz...';
}

function resetInputPlaceholder() {
    userInput.placeholder = 'Sorununuzu buraya yazabilirsiniz...';
    chatInputArea.classList.remove('input-active');
}

function scrollToBottom() {
    setTimeout(() => {
        chatMessages.scrollTop = chatMessages.scrollHeight;
    }, 50);
}

function getTimeString() {
    const now = new Date();
    return now.toLocaleTimeString('tr-TR', { hour: '2-digit', minute: '2-digit' });
}

function delay(ms) {
    return new Promise(resolve => setTimeout(resolve, ms));
}
