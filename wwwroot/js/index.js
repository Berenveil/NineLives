import { requireLogin } from './auth.js';
import { $, api, safe, money, showError, readCart, saveCart, specs,
    availability, stockText, setupFavorite, copyTemplate } from './common.js';

let games = [];
const search = $('.search input');
const filters = $('#filters');
const details = $('#details');

// На карточке и в окне описания показываем одни и те же данные.
function fillGame(box, game) {
    box.querySelector('img').src = game.image;
    box.querySelector('.specs').innerHTML = specs(game);
    box.querySelector('b').textContent = money(game.price);

    const button = box.querySelector('.button');
    button.disabled = game.stock === 0;
    button.className = button.disabled ? 'button sold-out' : 'button add stars';
    button.dataset.id = game.id;
    button.onclick = () => addToCart(game.id);
}

function showCards(container, list) {
    container.replaceChildren();
    for (const game of list) {
        const card = copyTemplate('#game-card');
        fillGame(card, game);
        card.querySelector('strong').textContent = game.title;
        card.querySelector('.view-game').onclick = () => showGame(game);
        const stock = card.querySelector('.stock');
        stock.textContent = availability(game.stock);
        stock.dataset.low = game.stock < 4;
        container.append(card);
    }
    updateCartButtons();
}

function showGame(game) {
    fillGame(details, game);
    setupFavorite($('#details .like'), game.id);
    $('#category').textContent = game.category;
    $('#detail-title').textContent = game.title;
    $('#description').textContent = game.description;
    $('#details .stock').textContent = stockText(game);
    updateCartButtons();
    details.showModal();
}

function addToCart(id) {
    const cart = readCart();
    if (cart[id]) {
        location.href = '/checkout.html';
        return;
    }
    cart[id] = 1;
    saveCart(cart);
    updateCartButtons();
}

function updateCartButtons() {
    const cart = readCart();
    for (const button of document.querySelectorAll('.button[data-id]')) {
        const added = !button.disabled && !!cart[button.dataset.id];
        button.classList.toggle('added', added);
        button.textContent = added ? 'В корзине' : 'В корзину';
    }
}

// Поиск и подбор игр без перезагрузки страницы
function filterGames() {
    const values = Object.fromEntries(new FormData(filters));
    const query = search.value.toLowerCase().trim();
    const players = Number(values.players);
    const results = games.filter(game => {
        const name = game.title + ' ' + game.category;
        if (!name.toLowerCase().includes(query)) return false;
        if (values.category && game.categoryId !== Number(values.category)) return false;
        if (game.price < Number(values.min)) return false;
        if (values.max && game.price > Number(values.max)) return false;
        if (players && (players < game.minPlayers || players > game.maxPlayers)) return false;
        if (values.age && game.minAge > Number(values.age)) return false;

        const duration = game.maxMinutes || game.minMinutes;
        if (values.duration === 'long') return duration > 120;
        return !values.duration || duration <= Number(values.duration);
    });
    const one = players === 1;
    $('#all').setAttribute('aria-pressed', !one);
    $('#one').setAttribute('aria-pressed', one);
    const n = results.length;
    const endings = { one: 'игра', few: 'игры', many: 'игр' };
    const ending = endings[new Intl.PluralRules('ru').select(n)];
    $('#count').textContent = n + ' ' + ending;
    $('#no-results').hidden = n > 0;
    showCards($('#games'), results);
}
function openFilters(open) {
    filters.classList.toggle('open', open);
    $('#open-filters').setAttribute('aria-expanded', open);
}
$('#open-filters').onclick = () => openFilters(!filters.classList.contains('open'));
$('#all').onclick = () => filters.reset();
$('#one').onclick = () => {
    filters.elements.players.value = '1';
    filterGames();
};
filters.oninput = filterGames;
filters.onsubmit = event => {
    event.preventDefault();
    openFilters(false);
    filterGames();
};
filters.onreset = () => {
    search.value = '';
    openFilters(false);
    setTimeout(filterGames, 0);
};
function runSearch() {
    if (location.hash !== '#catalog') {
        history.pushState(null, '', '/#catalog');
        showPage();
    } else filterGames();
}
search.oninput = runSearch;
$('.search').onsubmit = event => {
    event.preventDefault();
    runSearch();
};

async function profile(user) {
    $('#client').textContent = 'Логин · ' + user.login;
    const orders = await api('my-orders');
    $('#history').innerHTML = orders.map(order => `<article class="history-item">
        <img src="${safe(order.image)}" alt=""><div><b>№ ${order.id} · ${safe(order.title)} × ${order.quantity}</b>
        <p>Самовывоз ${order.pickup}</p></div><b>${money(order.total)}</b><span>${safe(order.status)}</span>
        </article>`).join('') || '<p>У вас пока нет заказов.</p>';
}

async function showPage() {
    const catalog = location.hash === '#catalog';
    const account = location.hash === '#profile';
    let user;
    if (account) {
        user = await requireLogin().catch(showError);
        if (location.hash !== '#profile') return;
        if (!user) {
            history.replaceState(null, '', '/');
            return showPage();
        }
    }
    $('#home').hidden = catalog || account;
    $('#catalog').hidden = !catalog;
    if (catalog) $('.catalog-link').setAttribute('aria-current', 'page');
    else $('.catalog-link').removeAttribute('aria-current');
    $('#profile').hidden = !account;
    const titles = { '#catalog': 'Каталог', '#profile': 'Личный кабинет' };
    document.title = (titles[location.hash] || 'Магазин настольных игр') + ' — Nine Lives';
    if (catalog) filterGames();
    if (account) await profile(user).catch(showError);
    window.scrollTo(0, 0);
}
async function start() {
    search.value = new URLSearchParams(location.search).get('q') || '';
    window.onhashchange = showPage;
    showPage();
    games = await api('games');
    const categories = new Set();
    let maxPlayers = 0;
    for (const game of games) {
        maxPlayers = Math.max(maxPlayers, game.maxPlayers);
        if (categories.has(game.categoryId)) continue;
        categories.add(game.categoryId);
        filters.elements.category.add(new Option(game.category, game.categoryId));
    }
    for (let n = 1; n <= maxPlayers; n++) {
        filters.elements.players.add(new Option(n, n));
    }
    showCards($('#new-games'), games.slice(0, 8));
    filterGames();
}
window.addEventListener('storage', event => {
    if (event.key === 'nine-cart') updateCartButtons();
});
start().catch(showError);
