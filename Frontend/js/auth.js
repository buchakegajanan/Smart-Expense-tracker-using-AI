document.addEventListener('DOMContentLoaded', () => {
    const loginForm = document.getElementById('loginForm');
    const registerForm = document.getElementById('registerForm');
    const authTabs = document.querySelectorAll('.auth-tab');
    
    // Tab Switching Logic
    authTabs.forEach(tab => {
        tab.addEventListener('click', () => {
            authTabs.forEach(t => t.classList.remove('active'));
            tab.classList.add('active');
            
            if (tab.dataset.target === 'login') {
                loginForm.style.display = 'block';
                registerForm.style.display = 'none';
            } else {
                loginForm.style.display = 'none';
                registerForm.style.display = 'block';
            }
        });
    });

    // Handle Login
    if (loginForm) {
        loginForm.addEventListener('submit', async (e) => {
            e.preventDefault();
            const email = loginForm.querySelector('#loginEmail').value;
            const password = loginForm.querySelector('#loginPassword').value;

            try {
                const response = await api.post('/auth/login', { Email: email, Password: password });
                if (response && response.accessToken) {
                    localStorage.setItem('token', response.accessToken);
                    localStorage.setItem('user', JSON.stringify(response.user));
                    showToast('Welcome back!', 'success');
                    setTimeout(() => window.location.href = 'pages/dashboard.html', 1000);
                }
            } catch (error) {
                if (error.message.toLowerCase().includes('invalid')) {
                    showToast('Invalid credentials. If you are new, please Register first!', 'error');
                } else {
                    showToast(error.message, 'error');
                }
            }
        });
    }

    // Handle Register
    if (registerForm) {
        registerForm.addEventListener('submit', async (e) => {
            e.preventDefault();
            const fullName = registerForm.querySelector('#regName').value;
            const email = registerForm.querySelector('#regEmail').value;
            const password = registerForm.querySelector('#regPassword').value;

            try {
                const response = await api.post('/auth/register', { Name: fullName, Email: email, Password: password });
                showToast('Account created! Please login.', 'success');
                // Switch to login tab
                document.querySelector('[data-target="login"]').click();
            } catch (error) {
                showToast(error.message, 'error');
            }
        });
    }
});

function showToast(message, type = 'success') {
    const toast = document.createElement('div');
    toast.className = `notification-toast toast-${type} animate-fade`;
    toast.innerHTML = `
        <span class="toast-message">${message}</span>
    `;
    document.body.appendChild(toast);
    setTimeout(() => toast.remove(), 3000);
}
