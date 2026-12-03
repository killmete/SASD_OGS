// Presentation Layer: settings. The API has no "list customers/sellers" endpoint (D1: no login), so the demo accounts are written here (they match SeedData.cs).
const Config = {
  apiBase: "http://localhost:5080",
  pageSize: 20, // E02 returns 20 games per page
  customers: [
    { id: 1, name: "Somchai (20,000 THB)" },
    { id: 2, name: "Malee (low balance)" },
    { id: 3, name: "Preecha (frozen account)" }
  ],
  sellers: [
    { id: 1, name: "Moonlit Pixel Studio" },
    { id: 2, name: "Copper Kettle Games" }
  ]
};
