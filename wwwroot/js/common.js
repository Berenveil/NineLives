// Общие функции трёх страниц
export const $ = selector => document.querySelector(selector);
export const money = value => value.toLocaleString('ru-RU') + ' ₽';
export const safe = value => String(value ?? '').replaceAll('&', '&amp;')
    .replaceAll('<', '&lt;').replaceAll('>', '&gt;').replaceAll('"', '&quot;').replaceAll("'", '&#39;');

export async function api(url, method = 'GET', data) {
    const response = await fetch('/api/' + url, {
        method,
        headers: { 'Content-Type': 'application/json', 'X-Nine-Lives': '1' },
        body: JSON.stringify(data)
    });
    const result = await response.json().catch(() => null);
    if (response.ok && (url === 'login' || url === 'logout')) {
        localStorage.setItem('nine-session-changed', Date.now().toString());
    }
    if (url.startsWith('admin/') && (response.status === 401 || response.status === 403))
        location.replace('/#profile');
    if (!response.ok) {
        if (response.status === 429) throw new Error('Слишком много попыток. Подождите минуту.');
        const error = new Error(result?.error || 'Не удалось выполнить запрос. Обновите страницу и повторите попытку.');
        error.status = response.status;
        throw error;
    }
    return result;
}

export function showError(error, box = $('#notice')) {
    box.textContent = error.message || 'Ошибка соединения. Повторите попытку.';
    box.hidden = false;
}

// Копируем готовую разметку из <template> на странице.
export function copyTemplate(selector) {
    return $(selector).content.firstElementChild.cloneNode(true);
}

const icon = {
    search: '<circle cx="10.5" cy="10.5" r="7.5"/><path d="m16 16 6 6"/>',
    user: '<circle cx="12" cy="12" r="10.5"/><circle cx="12" cy="9" r="3.3"/><path d="M5.5 20a6.65 5.7 0 0 1 13 0"/>',
    cart: '<path d="M4 9h16l-2 12H6zM7 6l4-5m6 5-4-5"/><rect x="1.5" y="6" width="21" height="3" rx="1.5"/><path d="M10 13v4m4-4v4"/>',
    heart: '<path d="M12 21 3.7 12.6C-2 6.7 6-1.6 12 5.2c6-6.8 14 1.5 8.3 7.4Z"/>'
};
export function svg(name) {
    return `<svg aria-hidden="true" viewBox="0 0 24 24" fill="none" stroke="currentColor"
        stroke-linecap="round" stroke-linejoin="round" stroke-width="1.4">${icon[name]}</svg>`;
}

// Шапка и подвал одинаковы на главной странице и в корзине.
if ($('#shop-header')) {
    const logo = '<a class="brand" href="/" aria-label="Nine Lives, главная"><img src="/images/logo.png" alt="Nine Lives"></a>';
    $('#shop-header').innerHTML = `<nav class="wrap top">
    ${logo}
    <form action="/#catalog" class="search" role="search">
        <input aria-label="Поиск по сайту" type="search" name="q" placeholder="Поиск по сайту" autocomplete="off">
        <button aria-label="Найти">${svg('search')}</button>
    </form>
    <a class="button stars catalog-link" href="/#catalog">Каталог</a>
    <a class="tool" aria-label="Профиль" title="Профиль" href="/#profile">${svg('user')}</a>
    <a class="tool" aria-label="Корзина" title="Корзина" href="/checkout.html">${svg('cart')}<span id="badge" hidden></span></a>
</nav>`;

    $('footer').innerHTML = `<div class="wrap">
    <div class="bottom">
        <div>${logo}Магазин настольных игр</div>
        <section><h2>Магазин</h2><a href="/">Главная</a><a href="/#catalog">Все игры</a></section>
        <section><h2>Покупателям</h2><a href="/checkout.html">Корзина</a><a href="/checkout.html#order">Оформление заказа</a></section>
        <nav><a href="/#catalog">Каталог</a><a href="/checkout.html">Корзина</a><a href="/#profile">Заказы</a></nav>
        <section><h2>Контакты</h2><a href="mailto:hello@ninelives.example">hello@ninelives.example</a>Ежедневно с 10:00 до 21:00</section>
    </div>
    <div class="copyright">© 2026 Nine Lives</div>
</div>`;
}

// В браузере сохраняем только номера игр и количество. Цены загружаются с сервера.
export function readCart() {
    return JSON.parse(localStorage.getItem('nine-cart') || '{}');
}
export function saveCart(cart) {
    localStorage.setItem('nine-cart', JSON.stringify(cart));
    updateBadge();
}
function updateBadge() {
    const badge = $('#badge');
    if (!badge) return;
    let count = 0;
    for (const quantity of Object.values(readCart())) count += quantity;
    badge.hidden = count === 0;
    badge.textContent = count;
}

function favorites() {
    return JSON.parse(localStorage.getItem('nine-favorites') || '[]');
}

export function setupFavorite(button, id) {
    button.innerHTML = svg('heart');
    button.setAttribute('aria-pressed', favorites().includes(id));
    button.onclick = () => {
        let ids = favorites();
        if (ids.includes(id)) ids = ids.filter(item => item !== id);
        else ids.push(id);
        localStorage.setItem('nine-favorites', JSON.stringify(ids));
        button.setAttribute('aria-pressed', ids.includes(id));
    };
}

export function availability(stock) {
    if (stock === 0) return 'Нет в наличии';
    if (stock === 1) return 'Последний товар';
    if (stock < 4) return 'Товаров мало';
    return 'В наличии';
}

export function stockText(game) {
    return availability(game.stock) + ' · ' + game.stock + ' шт.';
}

export function specs(game) {
    let minutes = game.minMinutes;
    if (!game.maxMinutes) minutes = 'от ' + game.minMinutes;
    else if (game.maxMinutes !== game.minMinutes) minutes += '–' + game.maxMinutes;

    const players = game.maxPlayers >= 2 && game.maxPlayers <= 4 ? 'игрока' : 'игроков';
    return `<span>${game.minPlayers}–${game.maxPlayers} ${players}</span>
        <span class="minutes">${minutes} мин</span>
        <span>${game.minAge}+</span>`;
}

async function logout() {
    try {
        await api('logout', 'POST');
        location.replace('/');
    } catch (error) { showError(error); }
}

if ($('#logout')) $('#logout').onclick = logout;
document.addEventListener('click', event => {
    const close = event.target.closest('[data-close]');
    if (close) close.closest('dialog').close();
});

updateBadge();
window.addEventListener('storage', event => {
    if (event.key === 'nine-cart') updateBadge();
    if (event.key === 'nine-session-changed') location.reload();
});
window.addEventListener('pageshow', event => {
    if (event.persisted) location.reload();
});
