let activeTripId = null;
let tripCategories = [];

document.addEventListener('DOMContentLoaded', async () => {
    await loadTrips();
    await loadTripCategories();

    document.getElementById('tripForm').addEventListener('submit', handleCreateTrip);
    document.getElementById('addMemberForm').addEventListener('submit', handleAddMember);
    document.getElementById('tripExpenseForm').addEventListener('submit', handleAddTripExpense);
});

// ── Load ──────────────────────────────────────────────────────────────────────
async function loadTrips() {
    try {
        const trips = await api.get('/trips');
        const list = document.getElementById('tripList');
        if (!trips || trips.length === 0) {
            list.innerHTML = '<div style="text-align:center; color:var(--text-muted-dark); padding:2rem;">No trips yet. Create one!</div>';
            return;
        }
        list.innerHTML = trips.map(t => `
            <div class="trip-card glass" onclick="viewTrip(${t.id})" data-id="${t.id}"
                style="cursor:pointer; padding:1rem; border-radius:12px; margin-bottom:0.75rem; border:1px solid transparent; transition:all 0.2s;">
                <div style="display:flex; justify-content:space-between; align-items:center;">
                    <strong>${t.name}</strong>
                    <span style="font-size:0.75rem; padding:0.2rem 0.6rem; border-radius:20px; background:rgba(99,102,241,0.15); color:var(--primary);">${t.status}</span>
                </div>
                <p style="font-size:0.8rem; color:var(--text-muted-dark); margin-top:0.25rem;">${t.destination || 'No destination'}</p>
                <div style="display:flex; justify-content:space-between; margin-top:0.75rem; font-size:0.85rem;">
                    <span>${t.memberCount} members</span>
                    <span style="color:var(--danger);">₹${(t.totalSpent || 0).toLocaleString()}</span>
                </div>
            </div>`).join('');
        lucide.createIcons();
    } catch (e) {
        showNotification('Failed to load trips', 'error');
    }
}

async function loadTripCategories() {
    try {
        tripCategories = await api.get('/categories');
        const sel = document.getElementById('tripExpCategory');
        if (sel) sel.innerHTML = tripCategories.map(c => `<option value="${c.id}">${c.name}</option>`).join('');
    } catch (e) {}
}

async function viewTrip(id) {
    activeTripId = id;

    // Highlight selected trip
    document.querySelectorAll('.trip-card').forEach(el => {
        el.style.borderColor = el.dataset.id == id ? 'var(--primary)' : 'transparent';
    });

    try {
        const details = await api.get(`/trips/${id}`);
        const { trip, members, expenses, settlements } = details;
        const currentUser = JSON.parse(localStorage.getItem('user') || '{}');

        document.getElementById('tripDetails').style.display = 'block';
        document.getElementById('activeTripName').textContent = trip.name;
        document.getElementById('activeTripDates').textContent =
            trip.startDate ? `${new Date(trip.startDate).toLocaleDateString()} – ${new Date(trip.endDate || trip.startDate).toLocaleDateString()}` : 'Dates not set';
        document.getElementById('tripTotalAmount').textContent = `₹${(trip.totalSpent || 0).toLocaleString()}`;

        const myMember = members.find(m => m.userId == currentUser.id);
        const myBalance = myMember ? myMember.balance : 0;
        document.getElementById('tripUserShare').textContent = `₹${Math.abs(myBalance || 0).toLocaleString()}`;

        renderMembers(members);
        renderSettlements(settlements);
        renderTripExpenses(expenses);
    } catch (e) {
        showNotification('Failed to load trip details', 'error');
    }
}

// ── Render ────────────────────────────────────────────────────────────────────
function renderMembers(members) {
    const container = document.getElementById('membersList');
    if (!container) return;
    container.innerHTML = members.map(m => `
        <div style="display:flex; align-items:center; justify-content:space-between; padding:0.75rem 0; border-bottom:1px solid var(--glass-border);">
            <div style="display:flex; align-items:center; gap:0.75rem;">
                <div style="width:36px; height:36px; background:var(--primary); border-radius:50%; display:flex; align-items:center; justify-content:center; font-weight:700; font-size:0.9rem;">
                    ${m.name[0].toUpperCase()}
                </div>
                <div>
                    <p style="font-weight:600;">${m.name}</p>
                    <p style="font-size:0.75rem; color:var(--text-muted-dark);">${m.role}</p>
                </div>
            </div>
            <div style="text-align:right;">
                <p style="font-size:0.85rem;">Paid: ₹${m.totalPaid.toLocaleString()}</p>
                <p style="font-size:0.8rem; color:${m.balance >= 0 ? 'var(--secondary)' : 'var(--danger)'};">
                    ${m.balance >= 0 ? '+' : ''}₹${m.balance.toLocaleString()}
                </p>
            </div>
        </div>`).join('');
}

function renderSettlements(settlements) {
    const list = document.getElementById('settlementList');
    if (!settlements || settlements.length === 0) {
        list.innerHTML = '<p style="color:var(--text-muted-dark); padding:1rem 0;">✅ All settled up!</p>';
        return;
    }
    list.innerHTML = settlements.map(s => `
        <div class="glass" style="padding:1rem; border-radius:12px; display:flex; align-items:center; justify-content:space-between; margin-bottom:0.5rem;">
            <div style="display:flex; align-items:center; gap:0.75rem;">
                <div style="width:32px; height:32px; background:var(--accent); border-radius:50%; display:flex; align-items:center; justify-content:center; font-weight:700;">
                    ${s.payerName[0]}
                </div>
                <span><strong>${s.payerName}</strong> owes <strong>${s.payeeName}</strong></span>
            </div>
            <div style="display:flex; align-items:center; gap:0.75rem;">
                <strong style="color:var(--danger);">₹${s.amount.toLocaleString()}</strong>
                ${s.status === 'pending' ? `<button class="btn glass" style="padding:0.25rem 0.75rem; font-size:0.75rem;" onclick="confirmSettlement(${s.id})">Settle</button>` : '<span style="color:var(--secondary); font-size:0.8rem;">✓ Settled</span>'}
            </div>
        </div>`).join('');
}

function renderTripExpenses(expenses) {
    const body = document.getElementById('tripExpensesBody');
    if (!expenses || expenses.length === 0) {
        body.innerHTML = '<tr><td colspan="3" style="text-align:center; color:var(--text-muted-dark); padding:2rem;">No expenses yet.</td></tr>';
        return;
    }
    body.innerHTML = expenses.map(e => `
        <tr>
            <td>
                <div style="display:flex; align-items:center; gap:0.5rem;">
                    <div style="width:24px; height:24px; background:var(--primary-glow); color:var(--primary); border-radius:50%; display:flex; align-items:center; justify-content:center; font-size:0.7rem; font-weight:700;">
                        ${(e.userName || 'U')[0].toUpperCase()}
                    </div>
                    <span>${e.userName || 'Unknown'}</span>
                </div>
            </td>
            <td>${e.title}</td>
            <td style="color:var(--danger); font-weight:600;">₹${e.amount.toLocaleString()}</td>
        </tr>`).join('');
}

// ── Trip Modal ────────────────────────────────────────────────────────────────
function openTripModal() {
    document.getElementById('tripModal').style.display = 'flex';
}
function closeTripModal() {
    document.getElementById('tripModal').style.display = 'none';
    document.getElementById('tripForm').reset();
}

async function handleCreateTrip(e) {
    e.preventDefault();
    const btn = e.target.querySelector('button[type="submit"]');
    btn.textContent = 'Creating...';
    btn.disabled = true;
    try {
        await api.post('/trips', {
            Name: document.getElementById('tripName').value,
            Destination: document.getElementById('tripDest').value,
            StartDate: document.getElementById('tripStart').value || null,
            EndDate: document.getElementById('tripEnd').value || null,
            TotalBudget: parseFloat(document.getElementById('tripBudget').value) || 0,
            Currency: 'INR'
        });
        closeTripModal();
        showNotification('Trip created!');
        await loadTrips();
    } catch (err) {
        showNotification(err.message || 'Failed to create trip', 'error');
    } finally {
        btn.textContent = 'Create Trip';
        btn.disabled = false;
    }
}

async function deleteActiveTrip() {
    if (!activeTripId) return;
    if (confirm('Are you sure you want to delete this trip? All expenses and settlements will be removed. This cannot be undone.')) {
        try {
            await api.delete(`/trips/${activeTripId}`);
            document.getElementById('tripDetails').style.display = 'none';
            activeTripId = null;
            showNotification('Trip deleted successfully!');
            await loadTrips();
        } catch (e) {
            showNotification('Failed to delete trip', 'error');
        }
    }
}

// ── Add Member Modal ──────────────────────────────────────────────────────────
function openAddMemberModal() {
    if (!activeTripId) return;
    document.getElementById('addMemberModal').style.display = 'flex';
}
function closeAddMemberModal() {
    document.getElementById('addMemberModal').style.display = 'none';
    document.getElementById('addMemberForm').reset();
}

async function handleAddMember(e) {
    e.preventDefault();
    const email = document.getElementById('memberEmail').value.trim();
    const btn = e.target.querySelector('button[type="submit"]');
    btn.textContent = 'Adding...';
    btn.disabled = true;
    try {
        await api.post(`/trips/${activeTripId}/members`, { Email: email });
        closeAddMemberModal();
        showNotification('Member added successfully!');
        await viewTrip(activeTripId);
    } catch (err) {
        showNotification(err.message || 'User not found or already in trip', 'error');
    } finally {
        btn.textContent = 'Add Member';
        btn.disabled = false;
    }
}

// ── Add Trip Expense Modal ────────────────────────────────────────────────────
function openTripExpenseModal() {
    if (!activeTripId) return;
    // Set today's date
    document.getElementById('tripExpDate').value = new Date().toISOString().split('T')[0];
    document.getElementById('tripExpenseModal').style.display = 'flex';
}
function closeTripExpenseModal() {
    document.getElementById('tripExpenseModal').style.display = 'none';
    document.getElementById('tripExpenseForm').reset();
}

async function handleAddTripExpense(e) {
    e.preventDefault();
    const btn = e.target.querySelector('button[type="submit"]');
    btn.textContent = 'Saving...';
    btn.disabled = true;
    try {
        const catValue = document.getElementById('tripExpCategory').value;
        const categoryId = catValue ? parseInt(catValue) : null;
        await api.post('/expenses', {
            Title: document.getElementById('tripExpTitle').value,
            Amount: parseFloat(document.getElementById('tripExpAmount').value) || 0,
            Currency: 'INR',
            ExpenseDate: document.getElementById('tripExpDate').value,
            CategoryId: categoryId,
            PaymentMethod: document.getElementById('tripExpMethod').value,
            TripId: activeTripId,
            IsRecurring: false,
            Description: '',
            ReceiptUrl: null,
            RecurringInterval: null
        });
        closeTripExpenseModal();
        showNotification('Expense added to trip!');
        await viewTrip(activeTripId);
    } catch (err) {
        showNotification(err.message || 'Failed to add expense', 'error');
    } finally {
        btn.textContent = 'Add Expense';
        btn.disabled = false;
    }
}

// ── Settle ────────────────────────────────────────────────────────────────────
async function confirmSettlement(settlementId) {
    try {
        await api.patch(`/trips/${activeTripId}/settle/${settlementId}`);
        showNotification('Settlement confirmed!');
        await viewTrip(activeTripId);
    } catch (e) {
        showNotification('Failed to confirm settlement', 'error');
    }
}
