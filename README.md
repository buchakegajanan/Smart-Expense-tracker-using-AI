# Smart Expense Tracker using AI

A premium financial management application with AI-powered expense categorization, trip settlement logic, and advanced analytics.

## Tech Stack
- **Backend**: .NET 8 Web API, EF Core, MySQL.
- **Frontend**: HTML5, CSS3 (Vanilla), JavaScript (Vanilla), Chart.js.
- **Database**: MySQL (via XAMPP/WAMP).
- **AI**: Gemini/OpenAI integration for categorization (Simulated/API).

## Setup Instructions

### 1. Database Setup
1. Start **XAMPP** and ensure **MySQL** is running.
2. Open **phpMyAdmin** (`http://localhost/phpmyadmin`).
3. Create a new database named `smart_expense_tracker`.
4. (Optional) The API will automatically run migrations and create tables on startup.

### 2. Backend Setup
1. Navigate to the `Backend/ExpenseTrackerAPI` folder.
2. Ensure you have the .NET 8 SDK installed.
3. Run the following command to start the server:
   ```bash
   dotnet run
   ```
   The API will be available at `http://localhost:5000`.

### 3. Frontend Setup
1. Open the `Frontend` folder.
2. Use a live server (like VS Code Live Server extension) to serve the `index.html`.
3. Default URL: `http://localhost:5500`.

## Features
- **AI Categorization**: Automatically categorizes expenses based on description.
- **Trip Sharing**: Manage group expenses and see "Who owes Who" with settlement logic.
- **Budgets**: Set and track monthly budgets.
- **Analytics**: Deep dive into spending habits with beautiful charts.
- **Export**: Generate PDF and Excel reports of your finances.
