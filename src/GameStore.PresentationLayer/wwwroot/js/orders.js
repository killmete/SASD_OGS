// Presentation Layer: Orders screen (E08): purchase history, newest first, including refunded items.

/** Orders screen: one block per order. */
Screens.orders = async function (root) {
  const orders = await Api.get("/api/customers/" + App.id + "/orders"); // E08
  const blocks = orders.map(order => {
    const rows = order.items.map(item => [
      item.title, Ui.money(item.unitPrice),
      item.refundedAt ? Ui.badge("Refunded " + Ui.date(item.refundedAt), "bad") : Ui.badge("Owned", "good")
    ]);
    return Ui.h("section", { class: "panel" },
      Ui.h("h3", {}, "Order #" + order.orderId + " - " + Ui.date(order.orderedAt)),
      Ui.table(["Game", "Price", "State"], rows),
      Ui.h("p", {}, "Total: " + Ui.money(order.totalAmount)));
  });
  Ui.show(root, Ui.h("h1", {}, "Orders"), orders.length ? blocks : Ui.h("p", { class: "muted" }, "No orders yet."));
};
