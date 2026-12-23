import { requireLogin } from './auth.js';
import { $, api, safe, money, showError, readCart, saveCart, specs,
    stockText, setupFavorite, copyTemplate } from './common.js';

const form = $('#order');
const fields = form.elements;
const errorBox = $('#order .error');
const confirmButton = $('#confirm');
let games = [];
let cart = readCart();

function changeQuantity(id, quantity) {
    if (quantity === 0) delete cart[id];
    else cart[id] = quantity;
    saveCart(cart);
    render();
}

function showCart(items) {
    const list = $('#items');
    list.replaceChildren();
    for (const game of items) {
        const row = copyTemplate('#cart-row');
        const quantity = cart[game.id];
        row.querySelector('img').src = game.image;
        row.querySelector('b').textContent = game.title;
        row.querySelector('.inventory').textContent = stockText(game);
        row.querySelector('.specs').innerHTML = specs(game);
        row.querySelector('.unit').textContent = money(game.price);
        row.querySelector('.line-total').textContent = money(quantity * game.price);
        row.querySelector('.quantity span').textContent = quantity;

        const minus = row.querySelector('.quantity button:first-child');
        const plus = row.querySelector('.quantity button:last-child');
        minus.disabled = quantity === 1;
        plus.disabled = quantity >= Math.min(99, game.stock);
        minus.onclick = () => changeQuantity(game.id, quantity - 1);
        plus.onclick = () => changeQuantity(game.id, quantity + 1);
        row.querySelector('.controls button').onclick = () => changeQuantity(game.id, 0);
        setupFavorite(row.querySelector('.like'), game.id);
        list.append(row);
    }
}

function showOrderForm(items) {
    fields.game.replaceChildren();
    if (items.length > 1) {
        let count = 0;
        for (const game of items) count += cart[game.id];
        fields.game.add(new Option('Все товары из корзины (' + count + ' шт.)', 'all'));
    }
    for (const game of items) {
        let title = game.title;
        if (cart[game.id] > 1) title += ' × ' + cart[game.id];
        fields.game.add(new Option(title, game.id));
    }
    updateDates();
    checkDate();
}

function itemsInCart() {
    return games.filter(game => cart[game.id] > 0);
}

// В корзине считаем все игры. При оформлении можно выбрать одну.
function selectedGames() {
    const items = itemsInCart();
    if (form.hidden || fields.game.value === 'all') return items;
    return items.filter(game => game.id === Number(fields.game.value));
}

function updateTotals() {
    const items = selectedGames();
    const missing = items.find(game => cart[game.id] > game.stock);
    $('#shortage').hidden = !missing;
    if (missing) {
        $('#shortage').textContent = '«' + missing.title + '» — осталось ' + missing.stock + ' шт. Измените корзину.';
    }
    $('#go-to-order').hidden = !form.hidden || !!missing;
    confirmButton.disabled = !!missing;

    let total = 0;
    let count = 0;
    let lines = '';
    for (const game of items) {
        const quantity = cart[game.id];
        const cost = quantity * game.price;
        total += cost;
        count += quantity;
        lines += `<p><span>${safe(game.title)} × ${quantity}</span><b>${money(cost)}</b></p>`;
    }
    if (form.hidden) {
        lines = `<p>Товары <b>${count} шт.</b></p><p>Стоимость <b>${money(total)}</b></p>`;
    }
    $('#totals').innerHTML = lines + `<p class="total">Итого <b>${money(total)}</b></p>`;
}
fields.game.onchange = updateTotals;

function render() {
    const items = itemsInCart();
    const order = location.hash === '#order' && items.length > 0;
    $('.empty').hidden = items.length > 0;
    $('.checkout').hidden = items.length === 0;
    errorBox.hidden = true;
    $('#cart').hidden = order;
    form.hidden = !order;
    confirmButton.hidden = !order;
    $('#payment').hidden = !order;
    $('#pickup').hidden = order;
    $('h1').textContent = order ? 'Оформление заказа' : 'Корзина';
    document.title = $('h1').textContent + ' — Nine Lives';
    $('.back').href = order ? '/checkout.html' : '/#catalog';
    $('.back').textContent = order ? 'Корзина' : 'Продолжить покупки';

    if (order) showOrderForm(items);
    else showCart(items);
    updateTotals();
}

function moscowNow(days = 0) {
    return new Date(Date.now() + (3 + 24 * days) * 3600000).toISOString();
}
function updateDates() {
    fields.date.min = moscowNow().slice(0, 10);
    fields.date.max = moscowNow(30).slice(0, 10);
}
function checkDate() {
    const date = fields.date;
    const hint = $('#date-error');
    let message = '';
    if (date.validity.rangeUnderflow) message = 'Дата самовывоза уже прошла.';
    if (date.validity.rangeOverflow) message = 'Выберите дату в пределах ближайших 30 дней.';
    date.setCustomValidity(message);
    hint.textContent = message;
    hint.hidden = !message;
}
fields.date.oninput = checkDate;
fields.date.onfocus = () => { updateDates(); checkDate(); };

function validate(data) {
    const phone = data.phone.replace(/[\s()\-]/g, '');
    if (data.name.trim().length < 2) throw new Error('Введите имя от двух символов.');
    if (!/^(\+7|8)\d{10}$/.test(phone)) throw new Error('Введите телефон в формате +7 (900) 000-00-00.');
    if (!data.items.length) throw new Error('В корзине нет выбранных игр.');
    if (data.date > moscowNow(30).slice(0, 10)) throw new Error('Выберите дату в пределах ближайших 30 дней.');
    if (data.date + 'T' + data.time <= moscowNow()) throw new Error('Выберите будущую дату и время по Москве.');
    if (data.time < '10:00' || data.time >= '21:00') throw new Error('Выберите время работы магазина.');
}

function showSuccess(data, numbers) {
    for (const item of data.items) delete cart[item.serviceId];
    saveCart(cart);
    const label = numbers.length > 1 ? 'Номера заказов по играм ' : 'Заказ ';
    $('#numbers').textContent = label + numbers.map(id => '№ ' + id).join(', ');
    const date = data.date.split('-').reverse().join('.');
    $('#pickup-time').textContent = 'Самовывоз ' + date + ' в ' + data.time + ' по Москве. Оплата при получении.';
    $('#remaining').hidden = itemsInCart().length === 0;
    history.replaceState(null, '', '/checkout.html');
    form.reset();
    render();
    $('#success').showModal();
}

form.onsubmit = async event => {
    event.preventDefault();
    if (confirmButton.disabled) return;
    const data = Object.fromEntries(new FormData(form));
    delete data.game;
    data.items = selectedGames().map(game => ({ serviceId: game.id, quantity: cart[game.id] }));
    errorBox.hidden = true;
    confirmButton.disabled = true;
    try {
        validate(data);
        const result = await api('orders', 'POST', data);
        showSuccess(data, result.numbers);
    } catch (error) {
        // После повторного входа покупатель сам подтверждает заказ ещё раз.
        if (error.status === 401) {
            if (await checkLogin()) {
                errorBox.textContent = 'Вход выполнен. Проверьте данные и подтвердите заказ.';
                errorBox.hidden = false;
            }
            return;
        }
        showError(error, errorBox);
        errorBox.scrollIntoView({ block: 'center' });
        if (error.status === 409) {
            games = await api('games').catch(() => games);
            updateTotals();
        }
    } finally {
        confirmButton.disabled = !$('#shortage').hidden;
    }
};

async function checkLogin() {
    // Показываем оформление под окном входа, но блокируем поля до авторизации.
    const checkout = $('.checkout');
    checkout.inert = true;
    const user = await requireLogin(true).catch(showError);
    checkout.inert = false;
    if (location.hash !== '#order') return false;
    if (user?.login) return true;
    history.replaceState(null, '', '/checkout.html');
    render();
    window.scrollTo(0, 0);
    return false;
}

function openPage() {
    render();
    window.scrollTo(0, 0);
    if (!form.hidden) checkLogin();
}
window.onhashchange = openPage;
window.addEventListener('storage', event => {
    if (event.key !== 'nine-cart') return;
    cart = readCart();
    render();
});
api('games').then(data => { games = data; openPage(); }).catch(showError);
