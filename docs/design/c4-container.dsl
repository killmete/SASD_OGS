/*
 * Design (Phase 2): GameStore C4 model (system context + container view).
 * Proposed by AI, approved by team 3 Dec 2026; changes need the team's OK through the lead.
 * Paste into https://playground.structurizr.com/ to render.
 */
workspace "GameStore" "SASD 2026 Group 4 - Problem B: Online Game Store" {

    model {
        customer = person "Customer" "Browses, buys, plays (simulated) and refunds games; owns a Game List."
        seller = person "Seller" "Adds games, edits them, publishes or unlists them, and views sales."

        gameStore = softwareSystem "GameStore" "Online game store: catalogue, purchase, Game List, refunds, recommendations, seller tools." {
            demoClient = container "Demo Client" "No UI in this phase. People call the API with the .http file (Visual Studio) or the Scalar UI served by the API in Development." ".http file / Scalar UI" "Client"
            api = container "REST API (Domain Layer)" "Controllers, services with the business rules (purchase, Game List, refund, search, seller) and DTOs." "ASP.NET Core Web API, .NET 10"
            database = container "Database" "Stores customers, sellers, genres, games, orders, Game List, refund requests and the simulated bank tables." "PostgreSQL 18 (local install)" "Database"
        }

        bank = softwareSystem "Simulated Bank" "Simulates customer bank accounts: debit on purchase, credit on refund. In this phase it is IBankService code with its own tables (bank_accounts, bank_transactions) in the same database." "External"

        # People
        customer -> demoClient "Uses"
        seller -> demoClient "Uses"

        # Containers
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
