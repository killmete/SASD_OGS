/*
 * Design (Phase 2): GameStore C4 model (system context + container view).
 * Proposed by AI, approved by team 3 Dec 2026; changes need the team's OK through the lead.
 * Web UI container added for D23 (Presentation Layer = static web): Proposed by AI, approved by team 3 Dec 2026.
 * Paste into https://playground.structurizr.com/ to render.
 */
workspace "GameStore" "SASD 2026 Group 4 - Problem B: Online Game Store" {

    model {
        customer = person "Customer" "Browses, buys, plays (simulated) and refunds games; owns a Game List."
        seller = person "Seller" "Adds games, edits them, publishes or unlists them, and views sales."

        gameStore = softwareSystem "GameStore" "Online game store: catalogue, purchase, Game List, refunds, recommendations, seller tools." {
            webUi = container "Web UI (Presentation Layer)" "Screens for customers and sellers (store, cart, Game List, refunds, bank, interests, seller games and sales). Plain JavaScript runs in the browser and calls the REST API with fetch. A demo account picker chooses the customer or seller id (no login, D1)." "HTML + CSS + JavaScript, served as static files by ASP.NET Core on :5090" "Client"
            demoClient = container "Demo Client (.http / Scalar)" "Second demo client next to the Web UI: the .http file (Visual Studio / httpyac) and the Scalar UI served by the API in Development. Used for tests and for error cases the UI does not offer." ".http file / Scalar UI" "Client"
            api = container "REST API (Domain Layer)" "Controllers, services with the business rules (purchase, Game List, refund, search, seller) and DTOs. Allows the Web UI origin with CORS (Cors:AllowedOrigins)." "ASP.NET Core Web API, .NET 10, :5080"
            database = container "Database" "Stores customers, sellers, genres, games, orders, Game List, refund requests and the simulated bank tables." "PostgreSQL 18 (local install)" "Database"
        }

        bank = softwareSystem "Simulated Bank" "Simulates customer bank accounts: debit on purchase, credit on refund. In this phase it is IBankService code with its own tables (bank_accounts, bank_transactions) in the same database." "External"

        # People
        customer -> webUi "Uses"
        seller -> webUi "Uses"
        customer -> demoClient "Uses (demo and tests)"
        seller -> demoClient "Uses (demo and tests)"

        # Containers
        webUi -> api "Calls" "JSON/HTTP"
        demoClient -> api "Calls" "JSON/HTTP"
        api -> database "Reads from and writes to" "EF Core 10 + Npgsql"
        api -> bank "Debits and credits customer accounts" "IBankService (in-process)"
    }

    views {
        systemContext gameStore "SystemContext" "GameStore system context" {
            include *
            autoLayout lr
        }

        container gameStore "Containers" "GameStore container diagram" {
            include *
            autoLayout lr
        }

        styles {
            element "Person" {
                shape Person
                background #08427B
                color #FFFFFF
            }
            element "Software System" {
                background #1168BD
                color #FFFFFF
            }
            element "External" {
                background #999999
                color #FFFFFF
            }
            element "Container" {
                background #438DD5
                color #FFFFFF
            }
            element "Client" {
                shape WebBrowser
            }
            element "Database" {
                shape Cylinder
            }
        }
    }
}
