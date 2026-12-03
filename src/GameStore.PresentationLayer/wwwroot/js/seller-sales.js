// Presentation Layer: Seller Sales screen (E18): units sold, refunded and revenue per game.

/** Sales screen: a table with a totals line. */
Screens.sellerSales = async function (root) {
  const sales = await Api.get("/api/sellers/" + App.id + "/sales"); // E18
  let revenue = 0;
  const rows = sales.map(s => {
    revenue += s.revenue;
    return [s.title, Ui.badge(s.status, Ui.statusClass(s.status)), s.unitsSold, s.unitsRefunded, Ui.money(s.revenue)];
  });
  root.replaceChildren(Ui.h("h1", {}, "Sales"),
    sales.length ? Ui.table(["Game", "Status", "Units sold", "Units refunded", "Revenue"], rows) : Ui.h("p", { class: "muted" }, "No games yet."),
    Ui.h("p", { class: "price" }, "Total revenue: " + Ui.money(revenue)));
};
