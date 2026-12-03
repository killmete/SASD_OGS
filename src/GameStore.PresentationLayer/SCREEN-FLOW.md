# Screen flow: GameStore Presentation Layer

Single page, hash routing (`#/store`, ...). No login (D1): the header "Demo account" picker switches customer / seller.
Every button calls only the REST API (`http://localhost:5080`). Endpoint IDs (E01-E20) are from `docs/design/rest-api.md`.

```mermaid
flowchart TD
    Pick["Header: Demo account picker<br/>(customer 1-3 / seller 1-2)"]
    Pick -->|"customer: load E04, balance E19"| Store
    Pick -->|seller| SG

    subgraph Customer
        Store["Store #/store<br/>search + genre + price + page"]
        Detail["Game detail #/game/id"]
        Cart["Cart #/cart"]
        Lib["My Game List #/library"]
        Orders["Orders #/orders"]
        Refunds["Refunds #/refunds"]
        Bank["Bank #/bank"]
        Rec["For you #/interests"]

        Store -->|"page load: E01 genres"| Store
        Store -->|"Search / Next / Previous: E02"| Store
        Store -->|click card| Detail
        Detail -->|"page load: E03 + E09 (owned badge)"| Detail
        Detail -->|"Buy now: E07 (one game)"| Lib
        Detail -->|Add to cart| Cart
        Cart -->|"Buy all: E07 (many games)"| Lib
        Lib -->|"page load: E09"| Lib
        Lib -->|"Play +minutes: E10"| Lib
        Lib -->|"confirm dialog, then Refund + reason: E11"| Refunds
        Orders -->|"page load: E08"| Orders
        Refunds -->|"page load: E12"| Refunds
        Bank -->|"page load: E19"| Bank
        Bank -->|"Deposit: E20"| Bank
        Rec -->|"page load: E04, E01, E06"| Rec
        Rec -->|"Save interests: E05"| Rec
        Rec -->|"Buy: E07"| Lib
    end

    subgraph Seller
        SG["My games #/seller-games"]
        Form["Add / Edit game #/seller-form"]
        Sales["Sales #/seller-sales"]

        SG -->|"page load: E13"| SG
        SG -->|"Publish: E16"| SG
        SG -->|"Unlist: E17"| SG
        SG -->|"Add game / Edit"| Form
        Form -->|"page load: E01 (+ E13 when editing)"| Form
        Form -->|"Save new: E14"| SG
        Form -->|"Save changes: E15"| SG
        Sales -->|"page load: E18"| Sales
    end

    Err["Any API error (400/404/409/422):<br/>toast with status + ProblemDetails detail"]
    Store -.-> Err
    Lib -.-> Err
    Cart -.-> Err
    Form -.-> Err
```

## Screens and endpoints

| Screen | Route | Endpoints |
|---|---|---|
| Header | all | E04 (customer, bank account no), E19 (balance chip) |
| Store | `#/store` | E01, E02 |
| Game detail | `#/game/{id}` | E03, E09 (owned badge), E07 (Buy now) |
| Cart | `#/cart` | E07 (cart is kept in the browser's localStorage) |
| My Game List | `#/library` | E09, E08 (price for confirm), E10 (Play), E11 (Refund) |
| Orders | `#/orders` | E08 |
| Refunds | `#/refunds` | E12 |
| Bank | `#/bank` | E19, E20 |
| For you | `#/interests` | E04, E01, E05, E06, E07 |
| My games | `#/seller-games` | E13, E16, E17 |
| Add / Edit game | `#/seller-form[/id]` | E01, E14, E15 (E13 to load the game being edited) |
| Sales | `#/seller-sales` | E18 |

## How to run
1. API: `dotnet run --project src/GameStore.DomainLayer` (port 5080; CORS allows `http://localhost:5090`).
2. UI: `dotnet run --project src/GameStore.PresentationLayer`, then open `http://localhost:5090`.
