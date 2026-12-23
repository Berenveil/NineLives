import { $, api, showError } from './common.js';

// У магазина и оформления одна форма. После входа продолжаем с той же страницы.
document.body.insertAdjacentHTML('beforeend', `
<dialog id="login-dialog" class="panel" aria-labelledby="login-title">
    <button class="close" type="button" aria-label="Закрыть" data-close>×</button>
    <form id="auth">
        <div class="auth-heading">
            <h2 id="login-title">Личный кабинет</h2>
            <p id="login-hint" hidden></p>
        </div>
        <div class="tabs">
            <button type="button" aria-pressed="true" id="sign-in">Вход</button>
            <button type="button" aria-pressed="false" id="sign-up">Регистрация</button>
        </div>
        <label>Логин<input name="login" required minlength="3" maxlength="50" autocomplete="username" placeholder="Введите логин" autofocus></label>
        <label>Пароль<input type="password" name="password" required maxlength="128" autocomplete="current-password" placeholder="Введите пароль"></label>
        <label hidden id="repeat">Повторите пароль<input type="password" name="repeat" maxlength="128" autocomplete="new-password" placeholder="Ещё раз"></label>
        <p role="alert" class="error" hidden></p>
        <button type="submit" class="button">Войти</button>
    </form>
</dialog>`);

const dialog = $('#login-dialog');
const form = $('#auth');
const submit = $('#auth [type=submit]');
const errorBox = $('#auth .error');
const hint = $('#login-hint');
const fields = form.elements;
let signedInUser = null;

function authMode(register) {
    $('#sign-in').setAttribute('aria-pressed', !register);
    $('#sign-up').setAttribute('aria-pressed', register);
    $('#repeat').hidden = !register;
    fields.repeat.required = register;
    fields.repeat.disabled = !register;
    fields.password.minLength = register ? 8 : 1;
    fields.password.autocomplete = register ? 'new-password' : 'current-password';
    fields.password.placeholder = register ? 'Минимум 8 символов' : 'Введите пароль';
    errorBox.hidden = true;
    $('#login-title').textContent = register ? 'Создать аккаунт' : 'Личный кабинет';
    hint.textContent = register
        ? 'После регистрации вы вернётесь к оформлению заказа.'
        : 'Войдите или зарегистрируйтесь, чтобы оформить заказ.';
    submit.textContent = register ? 'Зарегистрироваться' : 'Войти';
}
$('#sign-in').onclick = () => authMode(false);
$('#sign-up').onclick = () => authMode(true);

export async function requireLogin(forOrder = false) {
    const user = await api('me');
    if (user.admin) {
        location.replace('/admin.html');
        return null;
    }
    if (user.login) return user;
    if (dialog.open) return null;

    authMode(false);
    hint.hidden = !forOrder;
    signedInUser = null;
    dialog.showModal();
    await new Promise(resolve => dialog.addEventListener('close', resolve, { once: true }));
    form.reset();
    return signedInUser;
}

form.onsubmit = async event => {
    event.preventDefault();
    if (submit.disabled) return;
    const data = { login: fields.login.value.trim(), password: fields.password.value };
    const register = !$('#repeat').hidden;
    errorBox.hidden = true;
    submit.disabled = true;
    try {
        if (register) {
            if (fields.repeat.value !== data.password) throw new Error('Пароли не совпадают.');
            await api('register', 'POST', data);
            authMode(false);
        }
        signedInUser = await api('login', 'POST', data);
        if (signedInUser.admin) location.replace('/admin.html');
        else dialog.close();
    } catch (error) {
        showError(error, errorBox);
    } finally { submit.disabled = false; }
};

// Крестик, Escape и клик по фону закрывают окно, не очищая корзину.
dialog.onclick = event => {
    if (event.target !== dialog) return;
    const box = dialog.getBoundingClientRect();
    if (event.clientX < box.left || event.clientX > box.right ||
        event.clientY < box.top || event.clientY > box.bottom) dialog.close();
};
window.addEventListener('hashchange', () => {
    if (dialog.open) dialog.close();
});

// На главной, в каталоге и корзине вход открывается поверх текущей страницы.
document.querySelectorAll('a[href="/#profile"]').forEach(link => {
    link.onclick = async event => {
        if (event.ctrlKey || event.metaKey || event.shiftKey) return;
        event.preventDefault();
        try {
            if (await requireLogin()) location.href = '/#profile';
        } catch (error) { showError(error); }
    };
});
