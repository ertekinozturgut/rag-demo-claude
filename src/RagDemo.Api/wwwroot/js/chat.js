const ChatApp = (() => {
    const API_BASE = window.location.origin + '/api';
    let sessionId = null;
    let isStreaming = false;

    // DOM Elements
    const elements = {};

    function init() {
        elements.messages = document.getElementById('chatMessages');
        elements.input = document.getElementById('chatInput');
        elements.sendBtn = document.getElementById('sendBtn');
        elements.typingIndicator = document.getElementById('typingIndicator');
        elements.welcome = document.getElementById('welcomeMessage');
        elements.uploadPanel = document.getElementById('uploadPanel');
        elements.uploadZone = document.getElementById('uploadZone');
        elements.fileInput = document.getElementById('fileInput');
        elements.documentList = document.getElementById('documentList');

        // Event listeners
        elements.sendBtn.addEventListener('click', sendMessage);
        elements.input.addEventListener('keydown', handleKeyDown);
        elements.input.addEventListener('input', autoResize);

        elements.uploadZone.addEventListener('click', () => elements.fileInput.click());
        elements.uploadZone.addEventListener('dragover', (e) => {
            e.preventDefault();
            elements.uploadZone.style.borderColor = 'var(--primary)';
        });
        elements.uploadZone.addEventListener('dragleave', () => {
            elements.uploadZone.style.borderColor = 'var(--border)';
        });
        elements.uploadZone.addEventListener('drop', handleFileDrop);
        elements.fileInput.addEventListener('change', handleFileSelect);

        // Quick action buttons
        document.querySelectorAll('.quick-action-btn').forEach(btn => {
            btn.addEventListener('click', () => {
                elements.input.value = btn.textContent;
                sendMessage();
            });
        });

        createSession();
        loadDocuments();
    }

    async function createSession() {
        try {
            const res = await fetch(`${API_BASE}/chat/sessions`, { method: 'POST' });
            const session = await res.json();
            sessionId = session.id;
        } catch (err) {
            console.error('Oturum oluşturulamadı:', err);
            showError('Sunucuya bağlanılamadı. Lütfen sunucunun çalıştığından emin olun.');
        }
    }

    function handleKeyDown(e) {
        if (e.key === 'Enter' && !e.shiftKey) {
            e.preventDefault();
            sendMessage();
        }
    }

    function autoResize() {
        elements.input.style.height = 'auto';
        elements.input.style.height = Math.min(elements.input.scrollHeight, 120) + 'px';
    }

    async function sendMessage() {
        const message = elements.input.value.trim();
        if (!message || isStreaming || !sessionId) return;

        // Hide welcome
        if (elements.welcome) {
            elements.welcome.style.display = 'none';
        }

        // Add user message
        addMessage('user', message);
        elements.input.value = '';
        elements.input.style.height = 'auto';

        // Show typing
        isStreaming = true;
        elements.sendBtn.disabled = true;
        elements.typingIndicator.classList.add('active');
        scrollToBottom();

        try {
            const response = await fetch(
                `${API_BASE}/chat/sessions/${sessionId}/messages`,
                {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ message })
                }
            );

            if (!response.ok) {
                throw new Error(`HTTP ${response.status}`);
            }

            // Hide typing, show assistant message bubble
            elements.typingIndicator.classList.remove('active');

            const msgEl = addMessage('assistant', '');
            const contentEl = msgEl.querySelector('.message-content');
            let fullContent = '';
            let sources = [];

            const reader = response.body.getReader();
            const decoder = new TextDecoder();
            let buffer = '';

            while (true) {
                const { done, value } = await reader.read();
                if (done) break;

                buffer += decoder.decode(value, { stream: true });
                const lines = buffer.split('\n');
                buffer = lines.pop() || '';

                for (const line of lines) {
                    if (line.startsWith('event: sources')) continue;
                    if (line.startsWith('event: error')) continue;

                    if (line.startsWith('data: ')) {
                        const data = line.substring(6);
                        if (data === '[DONE]') continue;

                        try {
                            const parsed = JSON.parse(data);
                            if (parsed.content) {
                                fullContent += parsed.content;
                                contentEl.textContent = fullContent;
                                scrollToBottom();
                            }
                            if (parsed.sources) {
                                sources = parsed.sources;
                            }
                            if (parsed.error) {
                                showError(parsed.error);
                            }
                        } catch (e) {
                            // skip non-JSON lines
                        }
                    }
                }
            }

            // Add sources if any
            if (sources.length > 0) {
                const sourcesDiv = document.createElement('div');
                sourcesDiv.className = 'message-sources';
                sources.forEach(src => {
                    const tag = document.createElement('span');
                    tag.className = 'source-tag';
                    tag.innerHTML = `&#128196; ${escapeHtml(src)}`;
                    sourcesDiv.appendChild(tag);
                });
                contentEl.appendChild(sourcesDiv);
            }

        } catch (err) {
            elements.typingIndicator.classList.remove('active');
            console.error('Mesaj gönderme hatası:', err);
            addMessage('assistant', 'Bir hata oluştu. Lütfen tekrar deneyin.');
        } finally {
            isStreaming = false;
            elements.sendBtn.disabled = false;
            elements.input.focus();
        }
    }

    function addMessage(role, content) {
        const msgDiv = document.createElement('div');
        msgDiv.className = `message ${role}`;

        const avatar = document.createElement('div');
        avatar.className = 'message-avatar';
        avatar.innerHTML = role === 'user' ? '&#128100;' : '&#129302;';

        const contentDiv = document.createElement('div');
        contentDiv.className = 'message-content';
        contentDiv.textContent = content;

        msgDiv.appendChild(avatar);
        msgDiv.appendChild(contentDiv);
        elements.messages.appendChild(msgDiv);
        scrollToBottom();

        return msgDiv;
    }

    function scrollToBottom() {
        requestAnimationFrame(() => {
            elements.messages.scrollTop = elements.messages.scrollHeight;
        });
    }

    function showError(msg) {
        const errDiv = document.createElement('div');
        errDiv.className = 'message assistant';
        errDiv.innerHTML = `
            <div class="message-avatar">&#9888;&#65039;</div>
            <div class="message-content" style="background: #fef2f2; color: #991b1b;">
                ${escapeHtml(msg)}
            </div>
        `;
        elements.messages.appendChild(errDiv);
        scrollToBottom();
    }

    // ========== Document Upload ==========
    function toggleUploadPanel() {
        elements.uploadPanel.classList.toggle('active');
        if (elements.uploadPanel.classList.contains('active')) {
            loadDocuments();
        }
    }

    function handleFileDrop(e) {
        e.preventDefault();
        elements.uploadZone.style.borderColor = 'var(--border)';
        const files = e.dataTransfer.files;
        if (files.length > 0) uploadFile(files[0]);
    }

    function handleFileSelect(e) {
        const files = e.target.files;
        if (files.length > 0) uploadFile(files[0]);
        e.target.value = '';
    }

    async function uploadFile(file) {
        const formData = new FormData();
        formData.append('file', file);

        // Show processing
        const tempId = 'temp-' + Date.now();
        addDocumentToList({
            id: tempId,
            fileName: file.name,
            status: 'Processing',
            chunkCount: 0
        });

        try {
            const res = await fetch(`${API_BASE}/documents/upload`, {
                method: 'POST',
                body: formData
            });

            const doc = await res.json();

            if (!res.ok) {
                updateDocumentStatus(tempId, 'Failed');
                showError(doc.error || 'Dosya yüklenirken hata oluştu');
                return;
            }

            // Replace temp with actual
            removeDocumentFromList(tempId);
            addDocumentToList(doc);
        } catch (err) {
            updateDocumentStatus(tempId, 'Failed');
            console.error('Dosya yükleme hatası:', err);
            showError('Dosya yüklenirken bir hata oluştu');
        }
    }

    async function loadDocuments() {
        try {
            const res = await fetch(`${API_BASE}/documents`);
            const docs = await res.json();
            elements.documentList.innerHTML = '';
            docs.forEach(doc => addDocumentToList(doc));
        } catch (err) {
            console.error('Dokümanlar yüklenemedi:', err);
        }
    }

    function addDocumentToList(doc) {
        const item = document.createElement('div');
        item.className = 'document-item';
        item.id = `doc-${doc.id}`;

        const statusClass = doc.status.toLowerCase();
        const statusText = doc.status === 'Indexed'
            ? `${doc.chunkCount} chunk`
            : doc.status === 'Processing' ? 'İşleniyor...' : 'Hata';

        item.innerHTML = `
            <div class="document-item-info">
                <span>&#128196;</span>
                <span class="document-item-name" title="${escapeHtml(doc.fileName)}">${escapeHtml(doc.fileName)}</span>
            </div>
            <div style="display:flex;align-items:center;gap:6px;">
                <span class="document-item-status ${statusClass}">${statusText}</span>
                <button class="delete-doc-btn" onclick="ChatApp.deleteDocument('${doc.id}')" title="Sil">&#10005;</button>
            </div>
        `;

        elements.documentList.appendChild(item);
    }

    function updateDocumentStatus(docId, status) {
        const el = document.getElementById(`doc-${docId}`);
        if (el) {
            const statusEl = el.querySelector('.document-item-status');
            if (statusEl) {
                statusEl.className = `document-item-status ${status.toLowerCase()}`;
                statusEl.textContent = status === 'Failed' ? 'Hata' : status;
            }
        }
    }

    function removeDocumentFromList(docId) {
        const el = document.getElementById(`doc-${docId}`);
        if (el) el.remove();
    }

    async function deleteDocument(docId) {
        try {
            await fetch(`${API_BASE}/documents/${docId}`, { method: 'DELETE' });
            removeDocumentFromList(docId);
        } catch (err) {
            console.error('Doküman silinemedi:', err);
        }
    }

    async function newSession() {
        sessionId = null;
        elements.messages.innerHTML = '';
        if (elements.welcome) elements.welcome.style.display = 'block';
        await createSession();
    }

    function escapeHtml(text) {
        const div = document.createElement('div');
        div.textContent = text;
        return div.innerHTML;
    }

    // Public API
    return {
        init,
        toggleUploadPanel,
        deleteDocument,
        newSession
    };
})();

document.addEventListener('DOMContentLoaded', ChatApp.init);
