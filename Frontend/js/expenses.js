let categories = [];

document.addEventListener('DOMContentLoaded', async () => {
    await loadCategories();
    await loadExpenses();

    // AI Categorization Logic
    const descInput = document.getElementById('expDesc');
    descInput.addEventListener('blur', async () => {
        const title = descInput.value;
        const amount = parseFloat(document.getElementById('expAmount').value) || 0;
        if (title.length > 3) {
            try {
                // Correctly use POST for categorization as per backend
                const suggestion = await api.post('/expenses/categorize', {
                    Title: title,
                    Description: '',
                    Amount: amount
                });
                
                if (suggestion && suggestion.category) {
                    const aiSpan = document.getElementById('aiSuggestion');
                    aiSpan.textContent = `AI Suggests: ${suggestion.category}`;
                    aiSpan.style.display = 'block';
                    aiSpan.onclick = () => {
                        document.getElementById('expCategory').value = suggestion.categoryId;
                        aiSpan.style.display = 'none';
                    };
                }
            } catch (e) {
                console.error('AI Suggestion error:', e);
            }
        }
    });

    // Handle Form Submit
    document.getElementById('expenseForm').addEventListener('submit', handleSaveExpense);
});

async function loadCategories() {
    try {
        categories = await api.get('/categories');
        const filterSelect = document.getElementById('categoryFilter');
        const modalSelect = document.getElementById('expCategory');
        
        const options = categories.map(c => `<option value="${c.id}">${c.name}</option>`).join('');
        filterSelect.innerHTML = '<option value="">All Categories</option>' + options;
        modalSelect.innerHTML = options;
    } catch (e) {
        showNotification('Failed to load categories', 'error');
    }
}

async function loadExpenses() {
    const categoryId = document.getElementById('categoryFilter').value;
    const month = document.getElementById('monthFilter').value;

    let url = `/expenses?Page=1&PageSize=50`;
    if (categoryId) url += `&CategoryId=${categoryId}`;
    
    if (month) {
        const [year, m] = month.split('-');
        url += `&From=${year}-${m}-01&To=${year}-${m}-31`;
    }

    try {
        const response = await api.get(url);
        const expenses = response.items || [];
        renderExpenses(expenses);
        
        // Update Quick Stats
        const totalAmount = expenses.reduce((sum, exp) => sum + exp.amount, 0);
        document.getElementById('totalCount').textContent = response.total || expenses.length;
        document.getElementById('dailyAvg').textContent = `Rs. ${Math.round(totalAmount / 30).toLocaleString()}`;
    } catch (e) {
        showNotification('Failed to load expenses', 'error');
    }
}

function renderExpenses(expenses) {
    const body = document.getElementById('expenseTableBody');
    if (!expenses || expenses.length === 0) {
        body.innerHTML = '<tr><td colspan="5" style="text-align:center;">No expenses found.</td></tr>';
        return;
    }
    body.innerHTML = expenses.map(exp => `
        <tr>
            <td>${new Date(exp.expenseDate).toLocaleDateString()}</td>
            <td>${exp.title}</td>
            <td><span class="category-badge" style="background: ${exp.category?.color}22; color: ${exp.category?.color}; border-color: ${exp.category?.color}44;">${exp.category?.name || 'Others'}</span></td>
            <td style="color: var(--danger); font-weight: 600;">
                Rs. ${Math.abs(exp.amount).toLocaleString()}
            </td>
            <td>
                <div style="display: flex; gap: 0.5rem;">
                    <button class="btn glass" style="padding: 0.25rem;" onclick="editExpense(${exp.id})"><i data-lucide="edit-2" style="width:14px;"></i></button>
                    <button class="btn glass" style="padding: 0.25rem; color: var(--danger);" onclick="deleteExpense(${exp.id})"><i data-lucide="trash-2" style="width:14px;"></i></button>
                </div>
            </td>
        </tr>
    `).join('');
    lucide.createIcons();
}

async function handleSaveExpense(e) {
    e.preventDefault();
    const id = document.getElementById('expenseId').value;
    const catValue = document.getElementById('expCategory').value;
    const data = {
        Title: document.getElementById('expDesc').value,
        Amount: parseFloat(document.getElementById('expAmount').value) || 0,
        CategoryId: catValue ? parseInt(catValue) : null,
        ExpenseDate: document.getElementById('expDate').value,
        PaymentMethod: document.getElementById('expMethod').value,
        Currency: 'INR',
        IsRecurring: false,
        Description: '',
        ReceiptUrl: null,
        RecurringInterval: null
    };

    try {
        if (id) {
            await api.put(`/expenses/${id}`, data);
            showNotification('Expense updated');
        } else {
            await api.post('/expenses', data);
            showNotification('Expense added');
        }
        closeModal();
        loadExpenses();
    } catch (error) {
        showNotification(error.message, 'error');
    }
}

async function editExpense(id) {
    try {
        const exp = await api.get(`/expenses/${id}`);
        document.getElementById('expenseId').value = exp.id;
        document.getElementById('expDesc').value = exp.title;
        document.getElementById('expAmount').value = exp.amount;
        document.getElementById('expCategory').value = exp.categoryId;
        document.getElementById('expDate').value = exp.expenseDate.split('T')[0];
        document.getElementById('expMethod').value = exp.paymentMethod;
        
        document.getElementById('modalTitle').textContent = 'Edit Expense';
        openModal();
    } catch (e) {
        showNotification('Failed to load expense details', 'error');
    }
}

async function deleteExpense(id) {
    if (confirm('Are you sure you want to delete this expense?')) {
        try {
            await api.delete(`/expenses/${id}`);
            showNotification('Expense deleted');
            loadExpenses();
        } catch (e) {
            showNotification('Failed to delete expense', 'error');
        }
    }
}

function openModal() {
    document.getElementById('expenseModal').style.display = 'flex';
}

function closeModal() {
    document.getElementById('expenseModal').style.display = 'none';
    document.getElementById('expenseForm').reset();
    document.getElementById('expenseId').value = '';
    document.getElementById('modalTitle').textContent = 'Add Expense';
}

function applyFilters() {
    loadExpenses();
}
