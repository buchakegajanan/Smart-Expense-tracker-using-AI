// Shared UI Utilities
document.addEventListener('DOMContentLoaded', () => {
    // Check Auth
    const token = localStorage.getItem('token');
    const isAuthPage = window.location.pathname.includes('index.html') || window.location.pathname === '/';
    
    if (!token && !isAuthPage) {
        window.location.href = '../index.html';
        return;
    }

    if (token && isAuthPage) {
        window.location.href = 'pages/dashboard.html';
        return;
    }

    // Initialize Sidebar Active State
    const currentPath = window.location.pathname;
    document.querySelectorAll('.nav-link').forEach(link => {
        if (currentPath.includes(link.getAttribute('href'))) {
            link.classList.add('active');
        }
    });

    // Theme Toggle Logic
    const themeBtn = document.getElementById('themeToggle');
    if (themeBtn) {
        const savedTheme = localStorage.getItem('theme');
        if (savedTheme === 'light') document.body.classList.add('light-mode');
        
        themeBtn.addEventListener('click', () => {
            document.body.classList.toggle('light-mode');
            localStorage.setItem('theme', document.body.classList.contains('light-mode') ? 'light' : 'dark');
        });
    }

    // Profile Init
    const userJson = localStorage.getItem('user');
    if (userJson) {
        const user = JSON.parse(userJson);
        const profileName = document.getElementById('userProfileName');
        if (profileName) profileName.textContent = user.name;
    }
});

// Global Notification Helper
function showNotification(message, type = 'success') {
    const toast = document.createElement('div');
    toast.className = `notification-toast toast-${type} animate-fade`;
    toast.innerHTML = `
        <span>${message}</span>
    `;
    document.body.appendChild(toast);
    setTimeout(() => {
        toast.style.opacity = '0';
        setTimeout(() => toast.remove(), 300);
    }, 3000);
}

function logout() {
    localStorage.removeItem('token');
    localStorage.removeItem('user');
    window.location.href = '../index.html';
}

window.showNotification = showNotification;
window.logout = logout;
