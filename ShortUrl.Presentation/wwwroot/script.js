/* ============================================================
   ★ НАСТРОЙКИ ПОД СВОЙ БЭКЕНД
   ============================================================ */
const API_URL = '/shorten';
const REQUEST_FIELD = 'LongUrl';
const RESPONSE_FIELD = 'shortUrl';
const CREATE_USER_URL = '/s/create';
const LOGOUT_URL = '/logout';

/* ============================================================
   ★ ЕДИНЫЙ ПРОМИС ИНИЦИАЛИЗАЦИИ СЕССИИ (/s/create)
   ============================================================ */
let initSessionPromise = null;

function ensureSession() {
    if (!initSessionPromise) {
        initSessionPromise = fetch(CREATE_USER_URL, {
            method: 'POST',
            credentials: 'include'
        }).then(res => {
            if (!res.ok) throw new Error(`Ошибка инициализации сессии: ${res.status}`);
        }).catch(err => {
            initSessionPromise = null;
            throw err;
        });
    }
    return initSessionPromise;
}

/* ============================================================ */

const inputWrap  = document.getElementById('inputWrap');
const input      = document.getElementById('urlInput');
const shortenBtn = document.getElementById('shortenBtn');
const toggle     = document.getElementById('toggleLinks');
const panel      = document.getElementById('linksPanel');
const list       = document.getElementById('linksList');
const emptyState = document.getElementById('emptyState');
const errorMsg   = document.getElementById('errorMsg');

const links = [];
let isBusy = false;

/* --- Раскрытие / скрытие панели --- */
toggle.addEventListener('change', () => {
    panel.classList.toggle('open', toggle.checked);
});

/* --- Нормализация и проверка ссылки --- */
function normalizeUrl(value) {
    let raw = value.trim();
    if (!raw) return null;
    if (!/^https?:\/\//i.test(raw)) raw = 'https://' + raw;
    try {
        const url = new URL(raw);
        if (!url.hostname.includes('.')) return null;
        return url.href;
    } catch (e) {
        return null;
    }
}

/* ============================================================
   ★ ФУНКЦИЯ СОКРАЩЕНИЯ ССЫЛКИ
   ============================================================ */
async function shortenUrl(longUrl) {
    await ensureSession();

    const response = await fetch(API_URL, {
        method: 'POST',
        credentials: 'include',
        headers: {
            'Content-Type': 'application/json',
        },
        body: JSON.stringify({ [REQUEST_FIELD]: longUrl }),
    });

    if (!response.ok) {
        let details = '';
        try {
            const errBody = await response.json();
            details = errBody.error || errBody.message || '';
        } catch (_) {}
        throw new Error(
            `Сервер вернул ${response.status}${details ? ': ' + details : ''}`
        );
    }

    const data = await response.json();
    const shortUrl = data[RESPONSE_FIELD];

    if (typeof shortUrl !== 'string' || !shortUrl) {
        throw new Error(
            `В ответе нет поля "${RESPONSE_FIELD}". Ответ сервера: ` +
            JSON.stringify(data)
        );
    }

    return shortUrl;
}

/* --- Индикация загрузки --- */
function setBusy(busy) {
    isBusy = busy;
    shortenBtn.disabled = busy;
    shortenBtn.textContent = busy ? 'Сокращаем…' : 'Сократить';
}

/* --- Сообщение об ошибке --- */
function showError(message) {
    errorMsg.textContent = message;
    errorMsg.classList.add('visible');
}
function clearError() {
    errorMsg.textContent = '';
    errorMsg.classList.remove('visible');
}

/* --- Отрисовка одной ссылки --- */
function renderLink(item) {
    const li = document.createElement('li');
    li.className = 'link-item';

    const original = document.createElement('div');
    original.className = 'link-original';
    original.textContent = item.original;
    original.title = item.original;

    const row = document.createElement('div');
    row.className = 'link-row';

    const short = document.createElement('a');
    short.className = 'link-short';
    short.href = item.short;
    short.target = '_blank';
    short.rel = 'noopener';
    short.textContent = item.short;

    const btnContainer = document.createElement('div');
    btnContainer.style.display = 'flex';
    btnContainer.style.gap = '5px';

    const copyBtn = document.createElement('button');
    copyBtn.className = 'btn-copy';
    copyBtn.type = 'button';
    copyBtn.textContent = 'Копировать';
    copyBtn.addEventListener('click', () => {
        copyToClipboard(item.short);
        copyBtn.textContent = 'Скопировано';
        copyBtn.classList.add('copied');
        setTimeout(() => {
            copyBtn.textContent = 'Копировать';
            copyBtn.classList.remove('copied');
        }, 1400);
    });

    const statsBtn = document.createElement('button');
    statsBtn.className = 'btn-copy';
    statsBtn.type = 'button';
    statsBtn.textContent = 'Статистика';

    const analyticsPanel = document.createElement('div');
    analyticsPanel.className = 'analytics-panel';

    statsBtn.addEventListener('click', async () => {
        if (analyticsPanel.classList.contains('open')) {
            analyticsPanel.classList.remove('open');
            return;
        }

        statsBtn.textContent = 'Загрузка...';
        analyticsPanel.classList.add('open');
        analyticsPanel.innerHTML = '<div class="analytics-item">Загрузка данных...</div>';

        const shortCode = item.short.split('/').pop();

        try {
            await ensureSession();

            const response = await fetch(`/shortcode/analytics?shortcode=${shortCode}`, {
                credentials: 'include'
            });
            if (!response.ok) throw new Error('Ошибка при получении данных');

            const data = await response.json();

            let html = `
            <div class="analytics-title">Аналитика: ${shortCode}</div>
            <div class="analytics-item">
                Всего кликов: <b>${data.totalClicks}</b>
            </div>
            <div class="analytics-item">
                Уникальных IP: <b>${data.uniqueIps}</b>
            </div>
            `;

            if (data.lastClicks && data.lastClicks.length > 0) {
                html += `<div class="analytics-item" style="margin-top: 5px;">
                    <b>Последние переходы:</b>
                </div>`;
                data.lastClicks.forEach(click => {
                    const date = new Date(click.createdAt).toLocaleString('ru-RU');
                    html += `<div class="analytics-item" style="font-size: 11px; color: #8a8fa3;">${date} | IP: ${click.ipAddress || 'Неизвестен'}</div>`;
                });
            }

            analyticsPanel.innerHTML = html;
        } catch (error) {
            analyticsPanel.innerHTML = `<div class="analytics-item" style="color: red;">Не удалось загрузить статистику</div>`;
        } finally {
            statsBtn.textContent = 'Статистика';
        }
    });

    btnContainer.append(short, copyBtn, statsBtn);
    row.append(btnContainer);
    li.append(original, row, analyticsPanel);
    return li;
}

/* --- Копирование в буфер --- */
function copyToClipboard(text) {
    if (navigator.clipboard && window.isSecureContext) {
        navigator.clipboard.writeText(text).catch(() => fallbackCopy(text));
    } else {
        fallbackCopy(text);
    }
}

function fallbackCopy(text) {
    const ta = document.createElement('textarea');
    ta.value = text;
    ta.style.position = 'fixed';
    ta.style.opacity = '0';
    document.body.appendChild(ta);
    ta.select();
    try { document.execCommand('copy'); } catch (e) {}
    document.body.removeChild(ta);
}

/* --- Обработка кнопки «Сократить» --- */
async function handleShorten() {
    if (isBusy) return;
    clearError();

    const normalized = normalizeUrl(input.value);

    if (!normalized) {
        inputWrap.classList.remove('error');
        void inputWrap.offsetWidth;
        inputWrap.classList.add('error');
        input.focus();
        return;
    }

    inputWrap.classList.remove('error');
    setBusy(true);

    try {
        const shortUrl = await shortenUrl(normalized);

        const item = { original: normalized, short: shortUrl };
        links.unshift(item);

        if (links.length === 1) {
            emptyState.style.display = 'none';
        }

        list.prepend(renderLink(item));

        if (!toggle.checked) {
            toggle.checked = true;
            panel.classList.add('open');
        }

        input.value = '';
    } catch (err) {
        console.error('Shorten error:', err);

        if (err instanceof TypeError) {
            showError('Не удалось связаться с сервером. Проверьте, что бэкенд запущен и CORS настроен.');
        } else {
            showError(err.message || 'Неизвестная ошибка.');
        }
    } finally {
        setBusy(false);
        input.focus();
    }
}

shortenBtn.addEventListener('click', handleShorten);

input.addEventListener('keydown', (e) => {
    if (e.key === 'Enter') handleShorten();
});

input.addEventListener('input', () => {
    inputWrap.classList.remove('error');
    clearError();
});

/* ============================================================
   ★ ОТПРАВКА РАЗРЕШЕНИЯ ЭКРАНА НА БЭКЕНД
   ============================================================ */
const USER_UPDATE_URL  = '/api/user/update';
const RESOLUTION_FIELD = 'Resolution';

function getScreenResolution() {
    const w = (window.screen && (screen.width  || screen.availWidth))  || window.innerWidth;
    const h = (window.screen && (screen.height || screen.availHeight)) || window.innerHeight;
    return w + 'x' + h;
}

async function sendUserResolution() {
    const resolution = getScreenResolution();
    try {
        const response = await fetch(USER_UPDATE_URL, {
            method: 'POST',
            credentials: 'include',
            headers: {
                'Content-Type': 'application/json',
            },
            body: JSON.stringify({ [RESOLUTION_FIELD]: resolution }),
        });

        if (response.status === 404) {
            console.warn('User not found for current DeviceId — resolution not saved.');
            return;
        }

        if (!response.ok) {
            let details = '';
            try {
                const errBody = await response.json();
                details = errBody.error || errBody.message || errBody.title || '';
            } catch (_) {}
            console.warn(
                `User update failed: ${response.status}${details ? ': ' + details : ''}`
            );
            return;
        }

        console.log('Resolution sent:', resolution);
    } catch (err) {
        console.warn('User update error:', err);
    }
}

/* ============================================================
   ★ ЗАГРУЗКА БУФЕРА ССЫЛОК ПРИ СТАРТЕ
   ============================================================ */
async function loadUserBuffer() {
    try {
        const response = await fetch('/b/buffer', {
            method: 'GET',
            credentials: 'include'
        });

        if (!response.ok) throw new Error('Ошибка загрузки буфера');

        const linksFromDb = await response.json();

        if (linksFromDb && linksFromDb.length > 0) {
            emptyState.style.display = 'none';

            linksFromDb.reverse().forEach(dbLink => {
                const item = {
                    original: dbLink.longUrl,
                    short: `${window.location.origin}/s/${dbLink.shortCode}`
                };

                links.unshift(item);
                list.prepend(renderLink(item));
            });

            toggle.checked = true;
            panel.classList.add('open');
        }
    } catch (err) {
        console.error('Ошибка при загрузке буфера:', err);
    }
}

/* ============================================================
   ★ СТАРТ ПРИЛОЖЕНИЯ
   ============================================================ */
async function initApp() {
    try {
        await ensureSession();
        await Promise.all([
            sendUserResolution(),
            loadUserBuffer()
        ]);
    } catch (err) {
        console.error('Ошибка старта приложения:', err);
    }
}

initApp();

/* ============================================================
   ★ ОБРАБОТКА UTM-МЕТОК
   ============================================================ */
const shortenUtmBtn = document.getElementById('shortenUtmBtn');

if (shortenUtmBtn) {
    shortenUtmBtn.addEventListener('click', async () => {
        if (isBusy) return;
        clearError();

        const baseUrl = normalizeUrl(input.value);

        if (!baseUrl) {
            inputWrap.classList.remove('error');
            void inputWrap.offsetWidth;
            inputWrap.classList.add('error');
            input.focus();
            return;
        }

        const urlObj = new URL(baseUrl);
        const source = document.getElementById('utmSource').value.trim();
        const medium = document.getElementById('utmMedium').value.trim();
        const campaign = document.getElementById('utmCampaign').value.trim();

        if (source) urlObj.searchParams.set('utm_source', source);
        if (medium) urlObj.searchParams.set('utm_medium', medium);
        if (campaign) urlObj.searchParams.set('utm_campaign', campaign);

        const finalUrl = urlObj.toString();

        inputWrap.classList.remove('error');
        setBusy(true);

        shortenUtmBtn.disabled = true;
        const originalBtnText = shortenUtmBtn.textContent;
        shortenUtmBtn.textContent = 'Сокращаем...';

        try {
            const shortUrl = await shortenUrl(finalUrl);

            const item = { original: finalUrl, short: shortUrl };
            links.unshift(item);

            if (links.length === 1) {
                emptyState.style.display = 'none';
            }

            list.prepend(renderLink(item));

            if (!toggle.checked) {
                toggle.checked = true;
                panel.classList.add('open');
            }
        } catch (err) {
            console.error('Shorten UTM error:', err);
            if (err instanceof TypeError) {
                showError('Не удалось связаться с сервером. Проверьте, что бэкенд запущен и CORS настроен.');
            } else {
                showError(err.message || 'Неизвестная ошибка.');
            }
        } finally {
            setBusy(false);
            shortenUtmBtn.disabled = false;
            shortenUtmBtn.textContent = originalBtnText;
            input.focus();
        }
    });
}

/* ============================================================
   ★ АВТОРИЗАЦИЯ (логин / регистрация)
   ============================================================ */

const authTrigger    = document.getElementById('authTrigger');
const authModal      = document.getElementById('authModal');
const authTabs       = document.querySelectorAll('.auth-tab');
const loginForm      = document.getElementById('loginForm');
const registerForm   = document.getElementById('registerForm');
const loginMessage   = document.getElementById('loginMessage');
const registerMessage = document.getElementById('registerMessage');

const AUTH_USERNAME_KEY = 'authUsername';

/* --- Показать сообщение в форме --- */
function showAuthMessage(el, text, type = 'error') {
    el.textContent = text || '';
    el.classList.remove('error', 'success');
    if (text) el.classList.add(type);
}

/* --- Обновить кнопку-триггер --- */
function updateAuthTrigger() {
    const username = localStorage.getItem(AUTH_USERNAME_KEY);
    if (username) {
        authTrigger.textContent = 'Выйти (' + username + ')';
        authTrigger.classList.add('logged-in');
    } else {
        authTrigger.textContent = 'Войти';
        authTrigger.classList.remove('logged-in');
    }
}

/* --- Открыть / закрыть окно --- */
function openAuthModal(tab = 'login') {
    switchAuthTab(tab);
    authModal.classList.add('open');
    document.body.style.overflow = 'hidden';

    const activeForm = tab === 'login' ? loginForm : registerForm;
    const firstInput = activeForm.querySelector('input');
    if (firstInput) setTimeout(() => firstInput.focus(), 50);
}

function closeAuthModal() {
    authModal.classList.remove('open');
    document.body.style.overflow = '';
    showAuthMessage(loginMessage, '');
    showAuthMessage(registerMessage, '');
}

/* --- Переключение вкладок --- */
function switchAuthTab(tab) {
    authTabs.forEach(t => t.classList.toggle('active', t.dataset.tab === tab));
    loginForm.style.display    = tab === 'login'    ? '' : 'none';
    registerForm.style.display = tab === 'register' ? '' : 'none';
}

authTabs.forEach(tab => {
    tab.addEventListener('click', () => switchAuthTab(tab.dataset.tab));
});

/* --- Чтение ошибки из ответа сервера --- */
async function readAuthError(response) {
    try {
        const body = await response.json();
        return body.error || body.message || body.title || `Ошибка ${response.status}`;
    } catch {
        return `Ошибка ${response.status}`;
    }
}

/* --- Перезагрузка буфера после смены пользователя --- */
async function reloadUserBuffer() {
    links.length = 0;
    list.innerHTML = '';
    emptyState.style.display = '';
    toggle.checked = false;
    panel.classList.remove('open');

    // После логаута initSessionPromise сброшен — ensureSession создаст
    // новую анонимную сессию. После логина промис закэширован — повторно
    // /s/create не вызывается (чтобы не перезаписать авторизованную сессию).
    try {
        await ensureSession();
    } catch (e) {
        console.warn('ensureSession after auth change failed:', e);
    }

    await loadUserBuffer();
}

/* ============================================================
   ★ ЛОГАУТ  (POST /logout)
   ============================================================ */
async function logout() {
    if (authTrigger.disabled) return;

    const prevText = authTrigger.textContent;
    authTrigger.disabled = true;
    authTrigger.textContent = 'Выходим...';

    try {
        const response = await fetch(LOGOUT_URL, {
            method: 'GET',
            credentials: 'include',
            headers: { 'Accept': 'application/json' }
        });

        if (response.status === 404 || response.status === 405) {
            console.warn(`Logout endpoint ${LOGOUT_URL} не найден (${response.status}). Сессия на сервере могла остаться.`);
        } else if (!response.ok) {
            console.warn(`Logout failed: ${response.status}`);
        }
    } catch (err) {
        console.warn('Logout request error:', err);
    } finally {
        // Сбрасываем кэш сессии, чтобы следующая анонимная сессия создалась заново
        initSessionPromise = null;

        localStorage.removeItem(AUTH_USERNAME_KEY);
        authTrigger.disabled = false;
        updateAuthTrigger();

        await reloadUserBuffer();
        input.focus();
    }
}

/* --- Клик по триггеру --- */
authTrigger.addEventListener('click', async () => {
    const username = localStorage.getItem(AUTH_USERNAME_KEY);

    if (username) {
        if (!confirm(`Выйти из аккаунта «${username}»?`)) return;
        await logout();
    } else {
        openAuthModal();
    }
});

/* --- Закрытие по клику на backdrop / крестик --- */
authModal.addEventListener('click', (e) => {
    if (e.target.closest('[data-close-auth]')) {
        closeAuthModal();
    }
});

/* --- Закрытие по Escape --- */
document.addEventListener('keydown', (e) => {
    if (e.key === 'Escape' && authModal.classList.contains('open')) {
        closeAuthModal();
    }
});

/* ============================================================
   ★ ВХОД  (POST /login, UserLoginDTO)
   ============================================================ */
loginForm.addEventListener('submit', async (e) => {
    e.preventDefault();

    const userId   = document.getElementById('loginUserId').value.trim();
    const password = document.getElementById('loginPassword').value;

    if (!userId || !password) {
        showAuthMessage(loginMessage, 'Заполните все поля');
        return;
    }

    const btn = loginForm.querySelector('button[type="submit"]');
    btn.disabled = true;
    btn.textContent = 'Входим...';
    showAuthMessage(loginMessage, '');

    try {
        const response = await fetch('/login', {
            method: 'POST',
            credentials: 'include',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({
                UserId: userId,
                Password: password
            })
        });

        if (!response.ok) {
            throw new Error(await readAuthError(response));
        }

        const data = await response.json().catch(() => ({}));
        const displayName = data.username || data.Username || userId;

        localStorage.setItem(AUTH_USERNAME_KEY, displayName);
        updateAuthTrigger();
        closeAuthModal();
        await reloadUserBuffer();

    } catch (err) {
        showAuthMessage(loginMessage, err.message || 'Ошибка входа');
    } finally {
        btn.disabled = false;
        btn.textContent = 'Войти';
    }
});

/* ============================================================
   ★ РЕГИСТРАЦИЯ  (POST /register, UserRegisterDTO)
   ============================================================ */
registerForm.addEventListener('submit', async (e) => {
    e.preventDefault();

    const username = document.getElementById('registerUsername').value.trim();
    const userId   = document.getElementById('registerUserId').value.trim();
    const password = document.getElementById('registerPassword').value;

    if (!username || !userId || !password) {
        showAuthMessage(registerMessage, 'Заполните все поля');
        return;
    }

    const btn = registerForm.querySelector('button[type="submit"]');
    btn.disabled = true;
    btn.textContent = 'Регистрируем...';
    showAuthMessage(registerMessage, '');

    try {
        const response = await fetch('/register', {
            method: 'POST',
            credentials: 'include',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({
                Username: username,
                UserId: userId,
                Password: password
            })
        });

        if (!response.ok) {
            throw new Error(await readAuthError(response));
        }

        localStorage.setItem(AUTH_USERNAME_KEY, username);
        updateAuthTrigger();
        closeAuthModal();
        await reloadUserBuffer();

    } catch (err) {
        showAuthMessage(registerMessage, err.message || 'Ошибка регистрации');
    } finally {
        btn.disabled = false;
        btn.textContent = 'Зарегистрироваться';
    }
});

/* --- Начальное состояние кнопки --- */
updateAuthTrigger();