import { $, api, safe, money, showError, svg, stockText } from './common.js';

const search = $('.search input');
$('.search').insertAdjacentHTML('beforeend', svg('search'));
const dialog = $('#change-status');
const deleteDialog = $('#delete-order');
const form = $('#restock');
const fields = form.elements;
let orders = [];
let games = [];
let filter = 0;
let orderId;
let statusId;

function row(order) {
    return `<tr data-id="${order.id}">
        <td class="number">№ ${order.id}</td>
        <td class="customer">${safe(order.name)}<a href="tel:${safe(order.phone)}">${safe(order.phone)}</a></td>
        <td class="composition">${safe(order.title)} × ${order.quantity}</td>
        <td class="pickup">${order.pickup}</td>
        <td class="cost">${money(order.total)}</td>
        <td class="status"><button class="button dark" title="Изменить статус">${safe(order.status)}</button></td>
        <td class="action"><button class="delete" aria-label="Удалить заказ № ${order.id}">Удалить</button></td>
    </tr>`;
}

function showFilters() {
    const labels = ['Все', 'Новые', 'В работе', 'Выполнены'];
    $('#filter-status').innerHTML = labels.map((label, index) => {
        const count = orders.filter(order => !index || order.statusId === index).length;
        return `<button data-index="${index}" aria-pressed="${filter === index}">${label} ${count}</button>`;
    }).join('');
}

function showOrders(query) {
    const rows = orders.filter(order => {
        const text = [order.id, order.name, order.title, order.phone, order.status].join(' ');
        return (!filter || filter === order.statusId) && text.toLowerCase().includes(query);
    });
    $('tbody').innerHTML = rows.map(row).join('');
    $('#shown').textContent = rows.length ? 'Показано ' + rows.length + ' из ' + orders.length : 'Заказы не найдены';
}

function showGames(query) {
    const matches = games.filter(game => query && (game.title + ' ' + game.category).toLowerCase().includes(query));
    $('#stock-results').hidden = !matches.length;
    $('#matches').innerHTML = matches.map(game => `<article class="result">
        <img src="${safe(game.image)}" alt="">
        <div><b>${safe(game.title)}</b><p>${stockText(game)}</p></div>
        <button class="button" data-game="${game.id}">Пополнить</button>
    </article>`).join('');
}

function render() {
    const query = search.value.toLowerCase().replace('№', '').trim();
    showFilters();
    showOrders(query);
    showGames(query);
}

async function loadData() {
    [orders, games] = await Promise.all([api('admin/orders'), api('admin/games')]);
    render();
}

function selectStatus(id) {
    statusId = id;
    for (const button of $('#statuses').children) {
        button.setAttribute('aria-pressed', Number(button.dataset.status) === id);
    }
}

function changeOrder(order) {
    orderId = order.id;
    $('#modal-title').textContent = 'Статус заказа № ' + order.id;
    $('#info').textContent = order.name + ' · ' + order.title + ' × ' + order.quantity;
    $('#comment').textContent = order.comment;
    $('#change-status .error').hidden = true;
    selectStatus(order.statusId);
    dialog.showModal();
}

for (const button of $('#statuses').children) {
    button.onclick = () => selectStatus(Number(button.dataset.status));
}

$('#submit').onclick = async () => {
    const save = $('#submit');
    save.disabled = true;
    try {
        await api('admin/orders/' + orderId, 'PUT', { statusId });
        dialog.close();
        await loadData().catch(showError);
    } catch (error) {
        showError(error, $('#change-status .error'));
    } finally { save.disabled = false; }
};

function askDelete(order) {
    orderId = order.id;
    $('#delete-title').textContent = 'Удалить заказ № ' + order.id + '?';
    $('#delete-info').textContent = order.name + ' · ' + order.title + ' × ' + order.quantity;
    $('#delete-order .error').hidden = true;
    deleteDialog.showModal();
}

$('#confirm-delete').onclick = async () => {
    const button = $('#confirm-delete');
    button.disabled = true;
    try {
        await api('admin/orders/' + orderId, 'DELETE');
        deleteDialog.close();
        await loadData().catch(showError);
    } catch (error) {
        showError(error, $('#delete-order .error'));
    } finally { button.disabled = false; }
};

function showBalance() {
    const game = games.find(game => game.id === Number(fields.game.value));
    $('#balance').hidden = !game;
    if (!game) return;
    const quantity = fields.quantity.valueAsNumber;
    $('#balance img').src = game.image;
    $('#balance b').textContent = stockText(game);
    $('#balance p').textContent = quantity > 0 && fields.quantity.validity.valid
        ? 'Станет ' + (game.stock + quantity) + ' шт.' : game.title;
}

async function openDelivery(id) {
    games = await api('admin/games');
    form.reset();
    fields.game.replaceChildren(new Option('Выберите игру', ''));
    for (const game of games) fields.game.add(new Option(game.title, game.id));
    if (id) fields.game.value = id;
    $('#restock .error').hidden = true;
    $('#received').hidden = true;
    showBalance();
    $('#delivery').showModal();
}
form.oninput = showBalance;
form.onsubmit = async event => {
    event.preventDefault();
    const item = { serviceId: Number(fields.game.value), quantity: fields.quantity.valueAsNumber };
    const game = games.find(game => game.id === item.serviceId);
    const button = event.submitter;
    button.disabled = true;
    try {
        await api('admin/stock', 'POST', item);
        $('#delivery').close();
        $('#received').textContent = '«' + game.title + '» — добавлено ' + item.quantity + ' шт.';
        $('#received').hidden = false;
        await loadData().catch(showError);
    } catch (error) {
        showError(error, $('#restock .error'));
    } finally { button.disabled = false; }
};

$('#new-stock').onclick = () => openDelivery().catch(showError);
$('#matches').onclick = event => {
    const button = event.target.closest('button');
    if (button) openDelivery(button.dataset.game).catch(showError);
};
search.oninput = render;
$('#filter-status').onclick = event => {
    if (!event.target.matches('button')) return;
    filter = Number(event.target.dataset.index);
    render();
};
$('tbody').onclick = event => {
    const button = event.target.closest('button');
    if (!button) return;
    const id = Number(button.closest('tr').dataset.id);
    const order = orders.find(item => item.id === id);
    if (button.classList.contains('delete')) askDelete(order);
    else changeOrder(order);
};

$('#today').textContent = new Date().toLocaleDateString('ru-RU', {
    day: 'numeric', month: 'long', year: 'numeric', timeZone: 'Europe/Moscow'
});
loadData().catch(showError);
