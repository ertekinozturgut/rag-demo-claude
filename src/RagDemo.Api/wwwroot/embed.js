/**
 * RAG Chatbot Embed Script
 *
 * Kullanim:
 * <script src="http://localhost:5000/embed.js" data-server="http://localhost:5000"></script>
 *
 * Opsiyonel parametreler:
 * data-position="bottom-right"  (bottom-right | bottom-left)
 * data-width="400"
 * data-height="600"
 * data-button-color="#4f46e5"
 */
(function () {
    const script = document.currentScript;
    const serverUrl = script.getAttribute('data-server') || window.location.origin;
    const position = script.getAttribute('data-position') || 'bottom-right';
    const width = parseInt(script.getAttribute('data-width') || '400', 10);
    const height = parseInt(script.getAttribute('data-height') || '600', 10);
    const buttonColor = script.getAttribute('data-button-color') || '#4f46e5';

    const posStyle = position === 'bottom-left'
        ? 'left: 20px;'
        : 'right: 20px;';

    // Chat bubble button
    const btn = document.createElement('div');
    btn.id = 'rag-chat-bubble';
    btn.innerHTML = '&#128172;';
    btn.style.cssText = `
        position: fixed;
        bottom: 20px;
        ${posStyle}
        width: 56px;
        height: 56px;
        background: ${buttonColor};
        color: white;
        border-radius: 50%;
        display: flex;
        align-items: center;
        justify-content: center;
        font-size: 28px;
        cursor: pointer;
        box-shadow: 0 4px 12px rgba(0,0,0,0.15);
        z-index: 99999;
        transition: transform 0.2s;
        user-select: none;
    `;
    btn.addEventListener('mouseenter', () => btn.style.transform = 'scale(1.1)');
    btn.addEventListener('mouseleave', () => btn.style.transform = 'scale(1)');

    // Chat iframe container
    const container = document.createElement('div');
    container.id = 'rag-chat-container';
    container.style.cssText = `
        position: fixed;
        bottom: 88px;
        ${posStyle}
        width: ${width}px;
        height: ${height}px;
        max-width: calc(100vw - 40px);
        max-height: calc(100vh - 108px);
        border-radius: 12px;
        overflow: hidden;
        box-shadow: 0 10px 25px rgba(0,0,0,0.15);
        z-index: 99998;
        display: none;
        transition: opacity 0.2s, transform 0.2s;
        opacity: 0;
        transform: translateY(10px);
    `;

    const iframe = document.createElement('iframe');
    iframe.src = serverUrl + '/chat.html';
    iframe.style.cssText = 'width: 100%; height: 100%; border: none;';
    iframe.setAttribute('allow', 'clipboard-write');
    container.appendChild(iframe);

    document.body.appendChild(container);
    document.body.appendChild(btn);

    let isOpen = false;

    btn.addEventListener('click', () => {
        isOpen = !isOpen;
        if (isOpen) {
            container.style.display = 'block';
            requestAnimationFrame(() => {
                container.style.opacity = '1';
                container.style.transform = 'translateY(0)';
            });
            btn.innerHTML = '&#10005;';
        } else {
            container.style.opacity = '0';
            container.style.transform = 'translateY(10px)';
            setTimeout(() => container.style.display = 'none', 200);
            btn.innerHTML = '&#128172;';
        }
    });
})();
