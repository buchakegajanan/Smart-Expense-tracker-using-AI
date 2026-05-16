document.addEventListener('DOMContentLoaded', async () => {
    try {
        const stats = await api.get('/analytics/dashboard');
        if (stats) {
            updateStats(stats);
            renderSpendingChart(stats.dailyTrend);
            renderCategoryChart(stats.topCategories);
            renderRecentTransactions(stats.recentNotifications);
        }
    } catch (error) {
        console.error('Dashboard Error:', error);
        showNotification('Failed to load dashboard data', 'error');
    }
});

function updateStats(stats) {
    const user = JSON.parse(localStorage.getItem('user'));
    document.getElementById('welcomeText').textContent = `Welcome back, ${user?.name || 'User'}!`;
    
    document.getElementById('totalBalance').textContent = `Rs. ${stats.totalThisMonth.toLocaleString()}`;
    document.getElementById('monthlyIncome').textContent = `Rs. ${stats.monthlyBudget.toLocaleString()}`;
    document.getElementById('activeBudgets').textContent = stats.recentNotifications.filter(n => !n.isRead).length;

    // Budget Progress
    const budgetPct = stats.monthlyBudget > 0 ? Math.min((stats.totalThisMonth / stats.monthlyBudget) * 100, 100) : 0;
    document.getElementById('budgetProgressBar').style.width = `${budgetPct}%`;
    if (budgetPct > 90) document.getElementById('budgetProgressBar').style.background = 'var(--danger)';

    // Trend
    const trend = stats.totalLastMonth > 0 ? ((stats.totalThisMonth - stats.totalLastMonth) / stats.totalLastMonth * 100) : 0;
    const trendEl = document.getElementById('balanceTrend');
    if (trend > 0) {
        trendEl.className = 'stat-trend up';
        trendEl.style.color = 'var(--danger)';
        trendEl.innerHTML = `<i data-lucide="trending-up" style="width:14px;"></i> <span>${trend.toFixed(1)}% vs last month</span>`;
    } else {
        trendEl.className = 'stat-trend down';
        trendEl.style.color = 'var(--secondary)';
        trendEl.innerHTML = `<i data-lucide="trending-down" style="width:14px;"></i> <span>${Math.abs(trend).toFixed(1)}% vs last month</span>`;
    }
    lucide.createIcons();
}

function renderSpendingChart(trends) {
    if (!trends || trends.length === 0) return;
    const ctx = document.getElementById('spendingChart').getContext('2d');
    
    const gradient = ctx.createLinearGradient(0, 0, 0, 300);
    gradient.addColorStop(0, 'rgba(56, 189, 248, 0.2)');
    gradient.addColorStop(1, 'rgba(56, 189, 248, 0)');

    new Chart(ctx, {
        type: 'line',
        data: {
            labels: trends.map(t => t.date),
            datasets: [{
                label: 'Daily Spend',
                data: trends.map(t => t.amount),
                borderColor: '#38bdf8',
                borderWidth: 3,
                fill: true,
                backgroundColor: gradient,
                tension: 0.4,
                pointRadius: 0,
                pointHoverRadius: 6,
                pointBackgroundColor: '#38bdf8'
            }]
        },
        options: {
            responsive: true,
            maintainAspectRatio: false,
            plugins: { legend: { display: false } },
            scales: {
                x: { grid: { display: false }, ticks: { color: '#64748b', font: { size: 11 } } },
                y: { grid: { color: 'rgba(255,255,255,0.03)' }, ticks: { color: '#64748b', font: { size: 11 }, callback: v => 'Rs.' + v } }
            }
        }
    });
}

function renderCategoryChart(data) {
    if (!data || data.length === 0) return;
    const ctx = document.getElementById('categoryChart').getContext('2d');
    new Chart(ctx, {
        type: 'doughnut',
        data: {
            labels: data.map(c => c.category),
            datasets: [{
                data: data.map(c => c.amount),
                backgroundColor: data.map(c => c.color || '#38bdf8'),
                borderWidth: 0,
                hoverOffset: 15
            }]
        },
        options: {
            cutout: '80%',
            maintainAspectRatio: false,
            plugins: { legend: { display: false } }
        }
    });

    // Custom Legend
    const legend = document.getElementById('categoryLegend');
    legend.innerHTML = data.map(c => `
        <div style="display: flex; justify-content: space-between; align-items: center; font-size: 0.875rem;">
            <div style="display: flex; align-items: center; gap: 0.75rem;">
                <div style="width: 8px; height: 8px; border-radius: 50%; background: ${c.color || '#38bdf8'}"></div>
                <span style="color: var(--text-muted);">${c.category}</span>
            </div>
            <span style="font-weight: 700;">${c.percent}%</span>
        </div>
    `).join('');
}

async function renderRecentTransactions(notifications) {
    const container = document.getElementById('recentTransactions');
    if (!notifications || notifications.length === 0) {
        container.innerHTML = '<div style="text-align:center; padding: 2rem; color: var(--text-muted);">No recent activity</div>';
        return;
    }

    container.innerHTML = notifications.map(n => `
        <div class="glass animate-fade" style="padding: 1rem; border-radius: 12px; display: flex; align-items: center; justify-content: space-between; margin-bottom: 0.75rem;">
            <div style="display: flex; align-items: center; gap: 1rem;">
                <div style="width: 40px; height: 40px; border-radius: 10px; background: rgba(255,255,255,0.03); display: flex; align-items: center; justify-content: center;">
                    <i data-lucide="${n.type === 'budget_alert' ? 'alert-triangle' : 'bell'}" style="width: 18px; color: ${n.type === 'budget_alert' ? 'var(--danger)' : 'var(--primary)'}"></i>
                </div>
                <div>
                    <h4 style="font-size: 0.95rem; font-weight: 600;">${n.title}</h4>
                    <p style="font-size: 0.8rem; color: var(--text-muted);">${n.message}</p>
                </div>
            </div>
            <span style="font-size: 0.75rem; color: var(--text-muted); font-weight: 500;">${new Date(n.createdAt).toLocaleDateString()}</span>
        </div>
    `).join('');
    lucide.createIcons();
}
