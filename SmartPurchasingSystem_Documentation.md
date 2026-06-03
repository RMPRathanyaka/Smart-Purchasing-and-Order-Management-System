# Smart Purchasing & Order Management System
## Comprehensive Technical Documentation & Presentation Guide

---

## 1. Executive Summary & Project Overview

The **Smart Purchasing and Order Management System** is an enterprise-grade desktop application built on **WPF (.NET 10)** and backed by a **MySQL relational database**. It is designed to streamline retail purchasing, order tracking, product management, and customer feedback loops into a single cohesive interface.

The application implements a role-based access system tailored for two primary stakeholder groups:
1. **Administrators (Purchasing Managers / Retail Ops):** Empowered to manage the product catalog (inventory, pricing, details) and orchestrate order fulfillment (processing, shipping, completing, or cancelling orders).
2. **Customers (Buyers / End-users):** Enabled to browse the product catalog with live stock indicators, read/write product reviews, manage an interactive shopping cart, execute orders, and track order histories.

### 🌟 Business Value Proposition
* **Stock Security:** Mitigates the risk of selling out-of-stock items through atomic quantity checks before order placement.
* **Operational Visibility:** Provides real-time order lifecycle tracking (Pending $\rightarrow$ Shipped $\rightarrow$ Completed $\rightarrow$ Cancelled).
* **Reputation Loops:** Integrates a robust feedback rating system allowing customers to evaluate items, fostering purchase confidence.
* **Low Configuration Overhead:** Automatically initializes, structures, and seeds database systems on start, reducing operational deployment times to zero.

---

## 2. Technical Architecture & Design Patterns

The project follows a modular, decoupled architecture inspired by the **MVVM (Model-View-ViewModel)** design pattern. It enforces clean separation of concerns among the UI presentation layer, the business logic/service layer, and the data access/database layer.

```mermaid
graph TD
    subgraph View Layer (XAML / WPF)
        Login[LoginWindow]
        Register[RegisterWindow]
        Main[MainWindow]
        Shop[ShopView UserControl]
        Cart[CartView UserControl]
        MyOrders[MyOrdersView UserControl]
        AdminProducts[AdminProductsView UserControl]
        AdminOrders[AdminOrdersView UserControl]
    end

    subgraph Service Layer (C# Logic & State)
        AuthService[AuthService]
        SessionManager[SessionManager]
        ProductService[ProductService]
        CartManager[CartManager]
        OrderService[OrderService]
        ReviewService[ReviewService]
    end

    subgraph Database Layer (MySQL & Data Access)
        DatabaseHelper[DatabaseHelper]
        MySQLConnector[MySqlConnector Driver]
        MySQLDB[(MySQL Database: smart_purchasing)]
    end

    %% Interactions
    Login --> AuthService
    Register --> AuthService
    AuthService --> SessionManager
    Main --> SessionManager
    Shop --> ProductService
    Cart --> CartManager
    Cart --> OrderService
    MyOrders --> OrderService
    MyOrders --> ReviewService
    AdminProducts --> ProductService
    AdminOrders --> OrderService

    %% Service to DB
    AuthService --> DatabaseHelper
    ProductService --> DatabaseHelper
    OrderService --> DatabaseHelper
    ReviewService --> DatabaseHelper
    DatabaseHelper --> MySQLConnector
    MySQLConnector --> MySQLDB
```

### Key Architectural Patterns Implemented
1. **Service Layer Pattern:** Business logic is encapsulated in stateless service classes (`ProductService`, `OrderService`, `AuthService`), keeping UI code-behind files clean and focused solely on UI events and transitions.
2. **Singleton Session Management:** The [SessionManager](file:///C:/Users/User/Desktop/Smart%20Purchasing%20and%20Order%20Management%20System/Smart%20Purchasing%20and%20Order%20Management%20System/Services/SessionManager.cs) maintains the state of the currently logged-in user in memory across different views, acting as a global thread-safe state container.
3. **In-Memory Cart State:** The [CartManager](file:///C:/Users/User/Desktop/Smart%20Purchasing%20and%20Order%20Management%20System/Smart%20Purchasing%20and%20Order%20Management%20System/Services/CartManager.cs) manages individual user shopping cart sessions locally before compiling them into formal transactional database records.
4. **Resilient Self-Healing Database Initialization:** On application startup, the system tests database connectivity and dynamically constructs the schema, tables, and constraints if they do not exist. It also seeds default administrator profiles and catalog inventory dynamically.

---

## 3. Database Schema Design

The application utilizes five strongly coupled tables inside MySQL. Relational constraints (foreign keys) are strictly enforced with appropriate cascading behavior to maintain referential integrity.

```mermaid
erDiagram
    users {
        int id PK
        string username UNIQUE
        string password_hash
        string role
        string email
        string phone
        string address
        timestamp created_at
    }
    products {
        int id PK
        string name
        decimal price
        int quantity
        text description
        timestamp created_at
    }
    orders {
        int id PK
        int user_id FK
        decimal total_amount
        string status
        timestamp created_at
    }
    order_items {
        int id PK
        int order_id FK
        int product_id FK
        int quantity
        decimal price
    }
    reviews {
        int id PK
        int user_id FK
        int product_id FK
        int rating
        text comment
        timestamp created_at
    }
    users ||--o{ orders : "places"
    users ||--o{ reviews : "writes"
    products ||--o{ order_items : "contained in"
    orders ||--|{ order_items : "consists of"
    products ||--o{ reviews : "receives"
```

### Table Dictionary

#### 1. `users` Table
Stores account credentials, contact information, and role classification.
* `id` (INT, Primary Key, Auto Increment)
* `username` (VARCHAR(50), Unique, Not Null)
* `password_hash` (VARCHAR(255), Not Null) — Encrypted using `BCrypt`.
* `role` (VARCHAR(20), Not Null, Default: `'Customer'`) — Defines privileges (`'Admin'` or `'Customer'`).
* `email` (VARCHAR(100), Null)
* `phone` (VARCHAR(20), Null)
* `address` (TEXT, Null)
* `created_at` (TIMESTAMP, Default: Current Timestamp)

#### 2. `products` Table
Maintains catalog inventory and details.
* `id` (INT, Primary Key, Auto Increment)
* `name` (VARCHAR(100), Not Null)
* `price` (DECIMAL(10,2), Not Null)
* `quantity` (INT, Not Null, Default: `0`) — Live stock level.
* `description` (TEXT, Null)
* `created_at` (TIMESTAMP, Default: Current Timestamp)

#### 3. `orders` Table
Top-level transaction details for placed purchases.
* `id` (INT, Primary Key, Auto Increment)
* `user_id` (INT, Foreign Key referencing `users(id)`, On Delete Cascade)
* `total_amount` (DECIMAL(10,2), Not Null)
* `status` (VARCHAR(20), Not Null, Default: `'Pending'`) — Enums: `'Pending'`, `'Shipped'`, `'Completed'`, `'Cancelled'`.
* `created_at` (TIMESTAMP, Default: Current Timestamp)

#### 4. `order_items` Table
Line-item breakdown of individual order compositions.
* `id` (INT, Primary Key, Auto Increment)
* `order_id` (INT, Foreign Key referencing `orders(id)`, On Delete Cascade)
* `product_id` (INT, Foreign Key referencing `products(id)`, On Delete Restrict)
* `quantity` (INT, Not Null)
* `price` (DECIMAL(10,2), Not Null) — Captures unit price *at the moment of transaction* to insulate history against future price changes.

#### 5. `reviews` Table
Customer feedback and rating allocations.
* `id` (INT, Primary Key, Auto Increment)
* `user_id` (INT, Foreign Key referencing `users(id)`, On Delete Cascade)
* `product_id` (INT, Foreign Key referencing `products(id)`, On Delete Cascade)
* `rating` (INT, Not Null) — Constrained between 1 and 5.
* `comment` (TEXT, Null)
* `created_at` (TIMESTAMP, Default: Current Timestamp)

---

## 4. Codebase Deep Dive

### 4.1 Initialization & Database Engine
When the application starts, it triggers [App.xaml.cs](file:///C:/Users/User/Desktop/Smart%20Purchasing%20and%20Order%20Management%20System/Smart%20Purchasing%20and%20Order%20Management%20System/App.xaml.cs).

```csharp
protected override void OnStartup(StartupEventArgs e)
{
    base.OnStartup(e);

    // 1. Initialize the MySQL Database & Tables
    DatabaseHelper.InitializeDatabase();

    // 2. Open Login Window
    var loginWindow = new LoginWindow();
    loginWindow.Show();
}
```

The database connection is managed by [DatabaseHelper.cs](file:///C:/Users/User/Desktop/Smart%20Purchasing%20and%20Order%20Management%20System/Smart%20Purchasing%20and%20Order%20Management%20System/Database/DatabaseHelper.cs). It uses `MySqlConnectionStringBuilder` and attempts to load details from `config.json`. If missing, it writes a default configuration file and establishes a database connection.

```csharp
public static void InitializeDatabase()
{
    // 1. Create database if it doesn't exist
    using (var conn = GetConnection(false))
    {
        conn.Open();
        using (var cmd = new MySqlCommand($"CREATE DATABASE IF NOT EXISTS `{Config.DatabaseName}` ...", conn))
        {
            cmd.ExecuteNonQuery();
        }
    }
    // 2. Create tables (users, products, orders, order_items, reviews)
    // 3. Seed administrator (username: 'admin', password: 'admin123' hashed using BCrypt)
    // 4. Seed sample items (Wireless Mouse, Mechanical Keyboard, etc.)
}
```

### 4.2 Security & Authentication Service
Password security is strictly managed using **BCrypt.Net-Next**. In [AuthService.cs](file:///C:/Users/User/Desktop/Smart%20Purchasing%20and%20Order%20Management%20System/Smart%20Purchasing%20and%20Order%20Management%20System/Services/AuthService.cs), passwords are never stored in plain text.

* **Registration:**
  ```csharp
  string hashedPassword = BCrypt.Net.BCrypt.HashPassword(password);
  // Insert username and hashedPassword into database
  ```
* **Authentication:**
  ```csharp
  // Retrieve hashedPassword from database where username matches
  bool isValid = BCrypt.Net.BCrypt.Verify(password, hashedPasswordFromDb);
  ```

---

## 5. UI Features & User Journeys

The interface is customized depending on the role assigned to the logged-in user.

### 👤 Customer Experience
1. **Interactive Storefront (`ShopView`):** Displays available inventory. Customers can search items, view average ratings, check stock thresholds, and add items directly to their cart.
2. **Shopping Cart (`CartView`):** Shows cart item quantities, calculates unit and total prices dynamically, and allows item removal. On Checkout, it decrements product inventory atomically in the database to prevent over-purchasing.
3. **Orders Tracker (`MyOrdersView`):** Displays comprehensive purchase history. It lists individual order numbers, payment summaries, statuses, and provides a direct interface to write reviews and rate purchased products (1–5 stars).

### 🔑 Administrator Experience
1. **Inventory Management (`AdminProductsView`):** Enables administrators to add, edit, or delete items from the product database. Admins can update name, price, stock quantity, and description with immediate reflecting changes.
2. **Fulfillment Center (`AdminOrdersView`):** Provides a visual panel containing every order placed across the system. Administrators can sort orders and transition their state:
   * **Ship Order:** Flags items as Shipped, representing fulfillment hand-off.
   * **Complete Order:** Settles the invoice.
   * **Cancel Order:** Cancels the order and automatically **reverts/restores stock levels** of products back to the inventory database!

---

## 6. Project Presentation Strategy & Slides Outline

Use this outline as a slide-by-slide structure for your presentation.

### Slide 1: Title Slide
* **Title:** Smart Purchasing & Order Management System
* **Subtitle:** An Enterprise-Grade WPF & MySQL Purchasing Solution
* **Presenter Name:** [Your Name / Group Members]
* **Focus:** Visual preview of the app logo and technology tags (.NET 10, WPF, MySQL, BCrypt).

### Slide 2: The Core Problem & Solution
* **Problem:** Purchasing platforms struggle with local state handling, transaction concurrency (selling items out-of-stock), and configuration overhead.
* **Our Solution:** A high-performance WPF application featuring:
  * Atomic stock level verification before checkout.
  * Automatic rollback of stock upon order cancellations.
  * Dynamic, self-healing database initialization.

### Slide 3: Technical Architecture
* **Diagram:** MVVM Pattern (Refer to the flowchart in Section 2).
* **Highlights:**
  * **View (WPF / XAML):** Clean, custom styling with zero inline business logic.
  * **Services (C#):** Fully decoupled database query engines.
  * **Database (MySQL):** Strongly typed relational database with constraint cascades.

### Slide 4: Database Schema Design
* **Diagram:** Entity-Relationship (ER) Diagram (Refer to the ER schema in Section 3).
* **Key Details:**
  * Explain the cascading rules: deleting a user deletes their orders, but deleting an order does not delete the product catalog item (restricting deletions).
  * Unit prices are snapshotted in `order_items` at checkout to insulate accounts against price shifts.

### Slide 5: Security & Cryptography
* **Topic:** Protecting User Information.
* **Detail:**
  * Uses **BCrypt.Net-Next** (adaptive blowfish hashing).
  * Explains how salting and hashing prevent rainbow-table compromises.
  * Role-based privileges are strictly enforced in logic and database fields.

### Slide 6: Administrator Control Panel (Live Demo Highlight)
* **Features:**
  * **Catalog Control:** Add, edit, or remove products instantly.
  * **Fulfillment Pipeline:** Process, ship, or cancel orders.
  * **Inventory Integrity:** Shows how cancelling an order automatically returns the products to stock levels.

### Slide 7: Customer Experience Hub (Live Demo Highlight)
* **Features:**
  * **Dynamic Catalog:** Live searches, stock indicators, and average ratings.
  * **Checkout Cart:** Session-based cart calculations with atomic database validation.
  * **Feedback Loop:** Interactive rating (1-5 stars) and commenting system.

### Slide 8: Future Enhancements & Scalability
* **Roadmap:**
  * Transition from direct MySQL connections to a secure Web API layer (e.g., ASP.NET Core Web API).
  * Integrate an AI-driven purchasing predictor to warn managers when stock levels drop below dynamic safety thresholds.
  * Support multiple branch locations and inventory warehouses.

---

## 7. Interactive Live Demonstration Script

Follow this script to run a flawless live presentation.

### Part 1: Initial Launch & Database Setup
1. **Action:** Launch the MySQL server dashboard (e.g., XAMPP) showing that **no database named `smart_purchasing` exists yet**.
2. **Action:** Run the WPF application (`dotnet run` or from Visual Studio).
3. **Explain:** *"Notice that the application immediately started. The system tested our database server, found that the database was missing, automatically generated the database, set up five relational tables, and seeded our inventory catalog. Let's verify that in our database manager."*
4. **Action:** Refresh your MySQL manager to show the generated `smart_purchasing` database containing seed data.

### Part 2: Administrator Inventory Control
1. **Action:** Log in with the pre-seeded admin credentials:
   * **Username:** `admin`
   * **Password:** `admin123`
2. **Action:** Go to the **Products Tab**, click **Add Product**, and insert a new item (e.g., `4K UltraHD Web Camera`, Price: `99.99`, Stock: `5`).
3. **Explain:** *"As an administrator, I can instantly manage inventory. I just added a 4K Web Camera with 5 items in stock. Let's see if our customers can immediately buy this."*
4. **Action:** Log out of the admin panel.

### Part 3: Customer Purchase & Review Loop
1. **Action:** Click **Register** on the login screen. Register a new user (e.g., `alice`, password: `password123`, Email/Phone/Address).
2. **Action:** Log in as `alice`.
3. **Action:** Search for `Camera` in the shop. Locate the newly added Web Camera (note that the stock reads "5 available" and rating is empty).
4. **Action:** Add `2` cameras to the cart. Go to the **Cart Tab** and click **Place Order**.
5. **Action:** Navigate back to the **Shop Tab** and observe that the camera stock has dropped to "3 available".
6. **Action:** Go to **My Orders**, expand the order, and see that it is currently **Pending**.

### Part 4: Admin Fulfillment & Cancellation Stock Reversion
1. **Action:** Log out as `alice`, and log back in as `admin`.
2. **Action:** Go to the **Orders Tab** in the administrator dashboard. Find Alice's order.
3. **Action:** Click **Cancel Order**.
4. **Explain:** *"Imagine Alice requested a cancellation, or was flagged for billing issues. I will cancel this order. Watch what happens to the stock levels."*
5. **Action:** Switch to the **Products Tab** and search for the web camera.
6. **Show:** Point out that the stock of the web camera has **reverted back to 5**!
7. **Explain:** *"The system automatically ran an inventory rollback transaction to ensure cancelled orders return their reserved products back to the catalog, maintaining accurate stock tracking."*

---

## 8. Summary of Technical Successes
* **Highly Responsive UI:** WPF styling handles window drag moves, fluid tab transitions, and responsive data grids.
* **Resilient Data Access:** Uses parameterized queries to fully insulate the system from SQL Injection vectors.
* **Adaptive Encryption:** Secure password validation ensures the database contains zero plain-text passwords.
* **Transactional Integrity:** Handles inventories atomically during cart purchases and admin cancellations.
