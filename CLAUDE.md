# FinancialTracking — Project Context

A personal finance tracking tool. This file holds the project requirements and constraints; read it before starting work.

## Components

- **API**: backend service that owns all data and business logic.
- **Front-end site**: web UI that talks to the API.
- **Android app** (optional / possible later): would also talk to the same API.

## Hard constraints

- **Local-only deployment.** The tool runs only on the user's local machine or network.
- **Self-contained data.** The app uses only its own database(s). **No third-party financial integrations** (e.g. bank APIs or Plaid) to pull balances or transactions. Securing those connections would cost far more effort than manual entry saves. All data is entered manually or by subscription auto-apply (receipt OCR is planned for a later version).

## Authentication

Keep auth simple but present:
- A single local user, authenticated with a password or PIN.
- Short sessions: the user logs in every browser session, and a login expires after 2 hours without use (sliding). The site never calls `Auth/Refresh`; the endpoint stays in the API.
- If the Android app reaches the API over the LAN, protect that traffic with HTTPS (a self-signed certificate is fine), or use a private overlay network such as Tailscale, rather than plain HTTP.

## Core features

### Categorization
- **Categories** are a small fixed set. The expense categories are *Subscription*, *Bill* and *Emergency* (`BudgetCategory` in the API). `BudgetCategory.Resource` exists only to label resources in the graph; it is never an expense's category. Income is not a category (see below).
- Within a category, each expense has a **name**: a user-defined, finer-grained label, e.g. *Groceries*, *Cleaning*, *Pets*, *Netflix*. (There are no separate "subcategories"; the name fills that role.)
- Every expense has both a category and a name.

### Resources are point-in-time snapshots
- Items in the *Resources* category (bank balances, cash on hand, etc.) are stored as **balance snapshots**: a value as of a date. They are **not** transactions.
- The current value of a resource is its **latest snapshot**. Snapshots are never added into spending totals.
- Spending categories (Subscriptions, Bills, etc.) are stored as **transactions**.

### Periodic resource check-ins
- Resource items must be **updated periodically** through manual entry of a new snapshot (a "check-in"). Each resource has its own check-in interval in days.
- A check-in records the balance **as of the moment it is entered**. Backdated check-ins are not supported.
- If too much time has passed since an item's last snapshot, **prompt the user** to enter a new one.

### Setup: expected monthly costs
- During setup, the user enters an **expected monthly cost** for **every expense category and name**, meaning every category except *Resources*. That covers variable spending like Groceries as well as fixed subscriptions and bills.
- *Resources* do **not** get an expected monthly cost.
- These user-entered values are the **"expected"** values used in the graphs. They are not derived from history or averages.

### Income
- Income is tracked **only as a projected number**, stored as an **expected monthly income property on each resource** (the account the income goes into). A resource with no income, such as cash on hand, has an income of 0.
- **Actual income is never entered as transactions.** It shows up implicitly in the new resource snapshots the user enters.

### Subscription auto-apply
- Each subscription has an **"auto-apply"** option.
- When it is on, the app automatically records the subscription's charge **once a month on a set day of the month**, at its expected amount, with **no data entry** from the user.
- When it is off, the user enters the actual charge manually.
- The next charge is worked out from the **most recent charge linked to the subscription**. This is intended behavior, with these consequences:
  - Turning auto-apply back on after it was off catches up: a charge is recorded for every month missed since the last linked charge.
  - Turning auto-apply on for an existing subscription that has no start date can record one past-dated charge.
  - Deleting the latest auto-applied charge does not skip that month: the next time auto-apply runs it records the charge again.

### Expected vs. actual graph
There are two kinds of graph, and they work differently.

**Expenses:**
- Compares the **expected monthly cost** of every expense category and name (from setup) with the **actual** amounts recorded, broken down by category and name.
- Projections extend forward from a **movable point in time** that the user chooses, not only from "today".
- The API returns the projection **per category** and the actual amounts **per category and per name**. That is enough to compare actual against projected; the API does not need to return a projection for each name.

**Resources (projected balance):**
- Projects the **expected balance** of resources forward over time.
- The projection starts from a **movable starting point**: the resource balance as of that date, taken from the snapshots.
- From there, the expected balance changes each month by **the resources' projected income minus expected expenses**.
- Actual snapshots recorded after the starting point can be shown against the projection.

**Intended behavior of both graphs** (as implemented in `HistoryHandler`; not bugs):
- The graphs work in **whole months**. The starting point is rounded to its month, and the starting balance is the latest snapshot in that month, not the balance as of the exact day chosen.
- For the starting month and every month before it, the projected value **equals the actual value**. The projection differs from actual only after the starting point.
- A resource's actual value in each month is its latest snapshot up to the end of that month. It carries forward unchanged up to the current month.
- There are no actual values in future months: every actual (expense or resource, per name and per category) after the current month is `null`, even if an expense is dated in that month. Up to the current month, a month with no spending is `0`. Projected values are never `null`, since the projection month can't be in the future.
- Resources with no snapshots yet are left out of the resource graph, and their income is not counted in the projection.

### Manual entry
- A manual entry option for any transaction or resource snapshot.

## Front-end site (`FinancialTrackingSite`)

A single-page app: **Vue 3 + Vite**, plain JavaScript, Chart.js (via `vue-chartjs`) for graphs. Polish is not a goal; working and error-free is. It is an `.esproj` in the solution (`FinancialTrackingSite/FinancialTrackingSite.esproj`).

### Layout (always visible)
- **Title ribbon** across the top.
- **Check-in ribbon**: lists resources due a check-in (`GET api/Resources/Checkin`). Loaded **once, right after login**. It is not refreshed after a check-in; log in again for that. Clicking it opens Manage Resources.
- **Error ribbon**: shows every API error (including 400 validation messages) and an "API offline" message. Each message is **dismissable**; identical messages are merged into one. While the API is offline the site polls `GET api/Utilities/CheckApiOnline` and clears the offline message itself when the API answers.
- **Navigation panel** on the left: Dashboard, Manage Resources, Manage Budgets, Manage Expenses, Logout.

### Views
One `state.view` value picks the view, no router. The views sit in a `<KeepAlive>`, so their inputs survive switching views (they reload data in `onActivated`); logging out resets them. The Dashboard's range inputs and line options are also saved in `localStorage`, so they survive logout and browser restarts; each has its own reset button.
- **Login**: shown instead of the layout's views whenever the user isn't logged in. The site **forces a login on every page load** and calls **no endpoints until login succeeds** (no startup auth or online check), even if a valid auth cookie exists. Any 401 from the API switches to it with a "session expired" note. There is no separate "unauthorized" view.
- **Dashboard**: one expected vs. actual chart from `GET api/History`, with a movable projection month (marked by a vertical line). Below it, checkboxes per category (Show, which draws its actual and expected lines in the same colour; Right axis) and, expandable, per name or resource (Show, Right axis). The tooltip lists a category's actual value, or its expected value in months with no actual. Defaults: every category, no names; Resources on the right axis. An axis is hidden when nothing is on it, and its title lists the categories on it.
- **Manage Resources**: CRUD for resources plus inline check-ins. Resources that are due a check-in are highlighted with CSS (same rule as the API: never checked in, or last check-in + interval days ≤ today).
- **Manage Budgets**: CRUD for expected monthly costs, including subscription auto-apply day and start date. It also loads `GET api/Budgets/Suggested` (default window) and shows each budget's suggested amount inline, with suggested totals; suggestions with no budget of the same category and name are listed in a separate "Suggested, not yet budgeted" table. "Use suggested" / "Add as budget" only fill the form; nothing is saved until the user submits it.
- **Manage Expenses**: search, add, edit and delete expenses. The name field autocompletes from `GET api/Utilities/ExpectedNames`.
- No first-run setup wizard: with empty data the user just goes to Manage Resources / Manage Budgets.

### Auth and hosting
- The API uses an **HttpOnly, `SameSite=Strict` cookie** (a browser-session cookie; the login inside it expires after 2 hours, sliding). The site sends no token; it calls relative `/api/...` URLs so it is always same-origin with the API.
- **Dev**: `npm run dev` serves on `https://localhost:5173` using the ASP.NET dev certificate and proxies `/api` to the API (`https://localhost:7279` by default; override with `API_URL`). Run the API with its `https` profile.
- **Deploy**: `npm run build` writes the site into `FinancialTrackingAPI/wwwroot` (git-ignored), and the API serves it as static files. A Release build of the solution runs that build script.

## Later versions

Not in scope for the first version. Don't build these yet, but keep the design from ruling them out.

### Receipt OCR
- Upload or capture a receipt image and run OCR on it.
- Assign the **whole receipt** to one category/name, **or** assign **individual line items** to different categories and names.
- The receipt image is used **only for OCR parsing**. Once the reviewed items are saved to the database, the image is **discarded**. Receipt images are not stored and cannot be downloaded later.

### Receipt review screen
- After OCR, show a review screen before anything is saved. On it the user can correct OCR results (item text, amounts).
- The screen **suggests a category/name** for each line item, based on how matching items and merchants were categorized before.
- It has an **"Apply category/name to all unassigned items"** button that assigns the chosen category/name to every line item that doesn't have one yet.
- **Unassigned items are a front-end concern only.** The front end must resolve every item to a category and name before saving; the API only ever receives fully categorized expenses.

## Naming conventions (API)

- Use **"expense"**, never "expenditure", in code, routes and docs.
- **Database entities** (`Models/Database`) use plain nouns: `Expense`, `Resource`, `User`.
- **API models** (`Models/DTOs`) always end in **`Dto`**: `ExpenseEntryDto`, `ResourceDto`, `LoginRequestDto`. An entity and its DTO never share a class name.
- Use **"name"**, not "subcategory", for the label within a category.
