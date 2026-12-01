# FinancialTracking — Project Context

A personal finance tracking tool. This file holds the project requirements and constraints; read it before starting work.

## Components

- **API**: backend service that owns all data and business logic.
- **Front-end site**: web UI that talks to the API.
- **Android app** (optional / possible later): would also talk to the same API.

## Hard constraints

- **Local-only deployment.** The tool runs only on the user's local machine or network.
- **Self-contained data.** The app uses only its own database(s). **No third-party financial integrations** (e.g. bank APIs or Plaid) to pull balances or transactions. Securing those connections would cost far more effort than manual entry saves. All data is entered manually, through receipt OCR, or by subscription auto-apply.

## Authentication

Keep auth simple but present:
- A single local user, authenticated with a password or PIN.
- Long-lived session tokens, so the user doesn't log in constantly.
- If the Android app reaches the API over the LAN, protect that traffic with HTTPS (a self-signed certificate is fine), or use a private overlay network such as Tailscale, rather than plain HTTP.

## Core features

### Categorization
- **Categories** are a small fixed set. The expenditure categories are *Subscription*, *Bill* and *Emergency* (`BudgetCategory` in the API). *Resources* are tracked separately, and *Income* exists only as a projection (see below); neither is ever used as an expenditure's category.
- **Subcategories** are user-defined, finer-grained labels within a category, e.g. *Groceries*, *Cleaning*, *Pets*.
- Every expenditure has both a category and a subcategory.

### Resources are point-in-time snapshots
- Items in the *Resources* category (bank balances, cash on hand, etc.) are stored as **balance snapshots**: a value as of a date. They are **not** transactions.
- The current value of a resource is its **latest snapshot**. Snapshots are never added into spending totals.
- Spending categories (Subscriptions, Bills, etc.) are stored as **transactions**.

### Periodic resource check-ins
- Resource items must be **updated periodically** through manual entry of a new snapshot (a "check-in"). Each resource has its own check-in interval in days.
- A check-in records the balance **as of the moment it is entered**. Backdated check-ins are not supported.
- If too much time has passed since an item's last snapshot, **prompt the user** to enter a new one.

### Setup: expected monthly costs
- During setup, the user enters an **expected monthly cost** for **every expenditure category and subcategory**, meaning every category except *Resources*. That covers variable spending like Groceries as well as fixed subscriptions and bills.
- *Resources* do **not** get an expected monthly cost.
- These user-entered values are the **"expected"** values used in the graphs. They are not derived from history or averages.

### Income
- Income is tracked **only as a projected number**: the user enters an expected monthly income during setup.
- **Actual income is never entered as transactions.** It shows up implicitly in the new resource snapshots the user enters.

### Subscription auto-apply
- Each subscription has an **"auto-apply"** option.
- When it is on, the app automatically records the subscription's charge **once a month on a set day of the month**, at its expected amount, with **no data entry** from the user.
- When it is off, the user enters the actual charge manually.

### Expected vs. actual graph
There are two kinds of graph, and they work differently.

**Expenditures:**
- Compares the **expected monthly cost** of every expenditure category and subcategory (from setup) with the **actual** amounts recorded, broken down by category and subcategory.
- Projections extend forward from a **movable point in time** that the user chooses, not only from "today".

**Resources (projected balance):**
- Projects the **expected balance** of resources forward over time.
- The projection starts from a **movable starting point**: the resource balance as of that date, taken from the snapshots.
- From there, the expected balance changes each month by **projected income minus expected expenditures**.
- Actual snapshots recorded after the starting point can be shown against the projection.

### Receipt OCR
- Upload or capture a receipt image and run OCR on it.
- Assign the **whole receipt** to one category/subcategory, **or** assign **individual line items** to different categories.
- The receipt image is used **only for OCR parsing**. Once the reviewed items are saved to the database, the image is **discarded**. Receipt images are not stored and cannot be downloaded later.

### Receipt review screen
- After OCR, show a review screen before anything is saved. On it the user can correct OCR results (item text, amounts).
- The screen **suggests a category/subcategory** for each line item, based on how matching items and merchants were categorized before.
- It has an **"Apply category/subcategory to all unassigned items"** button that assigns the chosen category/subcategory to every line item that doesn't have one yet.
- **Unassigned items are a front-end concern only.** The front end must resolve every item to a category and subcategory before saving; the API only ever receives fully categorized expenditures.

### Manual entry
- A manual entry option for any transaction or resource snapshot.
