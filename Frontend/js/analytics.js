let charts = {};

document.addEventListener('DOMContentLoaded', async () => {
    await loadAnalytics();
    document.getElementById('timeRange').addEventListener('change', loadAnalytics);
});

async function loadAnalytics() {
    const months = document.getElementById('timeRange').value;
    try {
        const [dashboard, breakdown, prediction] = await Promise.allSettled([
            api.get('/analytics/dashboard'),
            api.get(`/analytics/category-breakdown?months=${months}`),
            api.get('/analytics/predict')
        ]);

        if (dashboard.status === 'fulfilled' && dashboard.value) {
            renderMonthlyChart(dashboard.value.monthlyTrend || []);
        } else {
            console.error('Dashboard error:', dashboard.reason);
        }

        if (breakdown.status === 'fulfilled' && breakdown.value) {
            renderCategoryChart(breakdown.value || []);
        }

        if (prediction.status === 'fulfilled' && prediction.value) {
            renderPredictions(prediction.value, (dashboard.value?.totalThisMonth || 0));
        }

        if (dashboard.status === 'rejected' && breakdown.status === 'rejected') {
            showNotification('Failed to load analytics data', 'error');
        }
    } catch (e) {
        console.error('Analytics error:', e);
        showNotification('An unexpected error occurred', 'error');
    }
}

function renderMonthlyChart(trends) {
    const ctx = document.getElementById('incomeExpenseChart').getContext('2d');
    if (charts.monthly) charts.monthly.destroy();

    charts.monthly = new Chart(ctx, {
        type: 'bar',
        data: {
            labels: trends.map(t => t.month),
            datasets: [{
                label: 'Expenses',
                data: trends.map(t => t.amount),
                backgroundColor: 'rgba(99,102,241,0.7)',
                borderRadius: 8,
                borderSkipped: false
            }]
        },
        options: {
            responsive: true,
            plugins: { legend: { display: false } },
            scales: {
                y: {
                    beginAtZero: true,
                    grid: { color: 'rgba(255,255,255,0.05)' },
                    ticks: { color: '#94a3b8', callback: v => '₹' + v.toLocaleString() }
                },
                x: { grid: { display: false }, ticks: { color: '#94a3b8' } }
            }
        }
    });
}

function renderCategoryChart(data) {
    const ctx = document.getElementById('categoryChart').getContext('2d');
    if (charts.category) charts.category.destroy();

    if (!data.length) return;

    charts.category = new Chart(ctx, {
        type: 'doughnut',
        data: {
            labels: data.map(c => c.category),
            datasets: [{
                data: data.map(c => c.amount),
                backgroundColor: data.map(c => c.color || '#6366f1'),
                borderWidth: 0,
                hoverOffset: 20
            }]
        },
        options: {
            cutout: '70%',
            maintainAspectRatio: false,
            plugins: {
                legend: {
                    position: 'bottom',
                    labels: { color: '#94a3b8', font: { size: 12 }, padding: 16, boxWidth: 12 }
                }
            }
        }
    });
}

function renderPredictions(prediction, currentMonthTotal) {
    const container = document.getElementById('predictionList');
    const textEl = document.getElementById('aiPredictionText');

    if (!prediction || !prediction.predictedAmount) {
        textEl.textContent = 'Add more expenses to unlock AI predictions.';
        container.innerHTML = '';
        return;
    }

    const predicted = prediction.predictedAmount;
    const diff = predicted - currentMonthTotal;
    const diffPct = currentMonthTotal > 0 ? Math.abs((diff / currentMonthTotal) * 100).toFixed(1) : 0;
    const isUp = diff > 0;

    textEl.textContent = `Based on your last 3 months, here's what we predict for ${prediction.month}:`;

    // Top summary card
    const summaryCard = `
        <div class="glass" style="padding:1.5rem; border-radius:16px; border:1px solid rgba(99,102,241,0.3); grid-column: 1 / -1;">
            <div style="display:flex; justify-content:space-between; align-items:center; flex-wrap:wrap; gap:1rem;">
                <div>
                    <p style="font-size:0.8rem; color:var(--text-muted-dark); text-transform:uppercase; letter-spacing:0.05em;">Predicted Total Spend</p>
                    <h2 style="font-size:2rem; margin:0.25rem 0;">₹${predicted.toLocaleString()}</h2>
                    <p style="font-size:0.875rem; color:${isUp ? 'var(--danger)' : 'var(--secondary)'};">
                        <i data-lucide="trending-${isUp ? 'up' : 'down'}" style="width:14px; display:inline;"></i>
                        ${diffPct}% ${isUp ? 'more' : 'less'} than this month
                    </p>
                </div>
                <div style="text-align:right;">
                    <p style="font-size:0.8rem; color:var(--text-muted-dark);">Confidence</p>
                    <h3 style="color:var(--primary);">${prediction.confidence}%</h3>
                </div>
            </div>
        </div>`;

    // Category breakdown cards
    const categoryCards = (prediction.byCategory || []).slice(0, 6).map(c => `
        <div class="glass" style="padding:1rem; border-radius:12px;">
            <p style="font-size:0.75rem; color:var(--text-muted-dark); text-transform:uppercase;">${c.category}</p>
            <h3 style="margin:0.25rem 0; font-size:1.1rem;">₹${c.amount.toLocaleString()}</h3>
            <div style="height:4px; background:rgba(255,255,255,0.1); border-radius:2px; margin-top:0.5rem;">
                <div style="height:100%; width:${c.percent}%; background:var(--primary); border-radius:2px;"></div>
            </div>
            <p style="font-size:0.75rem; color:var(--text-muted-dark); margin-top:0.25rem;">${c.percent}% of total</p>
        </div>`).join('');

    container.innerHTML = summaryCard + categoryCards;
    lucide.createIcons();
}
