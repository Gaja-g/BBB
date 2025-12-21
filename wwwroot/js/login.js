document.querySelector('form').addEventListener('submit', async (e) => {
    e.preventDefault();
    check();
});

function check() {
    const form = document.querySelector('form');
    const formData = new FormData(form);

    fetch('/Account/Login', {
        method: 'POST',
        body: formData
    })
    .then(response => {
        if (response.status === 418) {
            alert("Invalid username or password");
            if (form.querySelector('.forgot-link') == null) {
                const a = document.createElement('a');
                a.className = 'register-link forgot-link';
                a.href = '/Account/ForgotPassword';
                a.innerHTML = `Forgot your password?`;
                form.appendChild(a);
            }
        }
        else {
            window.location.href = "/Home/Index";
        }
    })
}