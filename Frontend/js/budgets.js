document.addEventListener('DOMContentLoaded', async () => {
    await loadBudgets();
});

async function loadBudgets() {
    try {
        const budgets = await api.get('/budgets');
        const grid = document.getElementById('budgetGrid');
        
        if (budgets.length === 0) {
            grid.innerHTML = '<div class="card glass" style="grid-column: 1/-1; text-align: center; padding: 3rem;">No budgets set yet. Start by creating one for a category!</div>';
            return;
        }
        allBudgets = budgets; // save for editing
        grid.innerHTML = budgets.map(b => {
            const percent = parseFloat(b.usagePercent) || 0;
            const safePercent = Math.min(percent, 100);
            const color = percent > 90 ? 'var(--danger)' : (percent > 70 ? 'var(--accent)' : 'var(--secondary)');
            
            return `
                <div class="card glass animate-fade">
                    <div style="display: flex; justify-content: space-between; align-items: flex-start;">
                        <div>
                            <h3>${b.categoryName || 'General'}</h3>
                            <p style="font-size: 0.875rem; color: var(--text-muted-dark);">Monthly Budget</p>
                        </div>
                        <div class="glass" style="padding: 0.5rem; border-radius: 8px;"><i data-lucide="target" style="color: ${color}"></i></div>
                    </div>
                    
                    <div style="margin-top: 1.5rem;">
                        <div style="display: flex; justify-content: space-between; font-size: 0.875rem; margin-bottom: 0.5rem;">
                            <span>Spent: ₹${b.spent.toLocaleString()}</span>
                            <span>Limit: ₹${b.amount.toLocaleString()}</span>
                        </div>
                        <div class="progress-bar-bg">
                            <div class="progress-bar-fill" style="width: ${safePercent}%; background: ${color}"></div>
                        </div>
                        <p style="text-align: right; font-size: 0.75rem; color: var(--text-muted-dark);">
                            ${percent.toFixed(1)}% consumed
                        </p>
                    </div>

                    <div style="display: flex; gap: 0.5rem; margin-top: 1.5rem;">
                        <button class="btn glass" style="flex: 1; font-size: 0.875rem;" onclick="editBudget(${b.id})">Edit</button>
                        <button class="btn glass" style="flex: 1; font-size: 0.875rem; color: var(--danger);" onclick="deleteBudget(${b.id})">Delete</button>
                    </div>
                </div>
            `;
        }).join('');
        lucide.createIcons();
    } catch (e) {
        showNotification('Failed to load budgets', 'error');
    }
}
function openBudgetModal() {
    editingBudgetId = null;
    document.getElementById('budgetForm').reset();
    document.getElementById('budgetModal').style.display = 'flex';
    loadModalCategories();
}

function closeBudgetModal() {
    document.getElementById('budgetModal').style.display = 'none';
    editingBudgetId = null;
}

async function loadModalCategories() {
    try {
        const cats = await api.get('/categories');
        const select = document.getElementById('budgetCats');
        select.innerHTML = '<option value="">All Categories</option>' + 
            cats.map(c => `<option value="${c.id}">${c.name}</option>`).join('');
    } catch (e) {}
}

let editingBudgetId = null;
let allBudgets = []; // store budgets for editing

document.getElementById('budgetForm').addEventListener('submit', async (e) => {
    e.preventDefault();
    const data = {
        Amount: parseFloat(document.getElementById('budgetAmount').value) || 0,
        CategoryId: document.getElementById('budgetCats').value ? parseInt(document.getElementById('budgetCats').value) : null,
        Period: 'monthly',
        StartDate: new Date().toISOString().split('T')[0],
        EndDate: null,
        AlertThreshold: parseFloat(document.getElementById('budgetAlert').value) || 80
    };

    try {
        if (editingBudgetId) {
            await api.put(`/budgets/${editingBudgetId}`, data);
            showNotification('Budget updated');
        } else {
            await api.post('/budgets', data);
            showNotification('Budget created');
        }
        closeBudgetModal();
        loadBudgets();
    } catch (e) {
        showNotification('Failed to save budget', 'error');
    }
});

function editBudget(id) {
    const budget = allBudgets.find(b => b.id === id);
    if (!budget) return;
    
    editingBudgetId = id;
    document.getElementById('budgetAmount').value = budget.amount;
    document.getElementById('budgetAlert').value = budget.alertThreshold;
    
    // open modal and set category after load
    document.getElementById('budgetModal').style.display = 'flex';
    loadModalCategories().then(() => {
        document.getElementById('budgetCats').value = budget.categoryId || '';
    });
}

async function deleteBudget(id) {
    if (confirm('Delete this budget?')) {
        try {
            await api.delete(`/budgets/${id}`);
            loadBudgets();
        } catch (e) {}
    }
}
