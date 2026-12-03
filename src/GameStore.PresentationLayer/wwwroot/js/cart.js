// Presentation Layer: Cart screen. The cart lives in localStorage (per customer); checkout is one order (E07).
const Cart = {
  /** localStorage key for the active customer's cart. */
  key() { return "gs.cart." + App.id; },

  /** The games in the cart: [{id, title, price}]. */
  items() {
    return App.role === "customer" ? JSON.parse(localStorage.getItem(Cart.key()) || "[]") : [];
  },

  /** Saves the cart array. */
  save(items) { localStorage.setItem(Cart.key(), JSON.stringify(items)); },

  /** Adds a game once (ignores duplicates, because E07 rejects duplicate ids). */
  add(game) {
    const items = Cart.items();
    if (!items.some(i => i.id === game.id)) items.push({ id: game.id, title: game.title, price: game.price });
    Cart.save(items);
  },

  /** Removes a game by id. */
  remove(id) { Cart.save(Cart.items().filter(i => i.id !== id)); }
};

/** Cart screen: list, total, and Buy all. */
Screens.cart = async function (root) {
  const items = Cart.items();
  const receipt = Ui.h("div", {});
  if (items.length === 0) {
    root.replaceChildren(Ui.h("h1", {}, "Cart"), Ui.h("p", { class: "muted" }, "Your cart is empty."), receipt);
    return;
  }
  let total = 0;
  const rows = items.map(item => {
    total += item.price;
    const remove = Ui.button("Remove", async () => { Cart.remove(item.id); App.drawNav(); await Screens.cart(root); }, "btn small");
    return [Ui.h("a", { href: "#/game/" + item.id }, item.title), Ui.money(item.price), remove];
  });

  /** Sends the whole cart as one order (E07); on success clears the cart and shows the order. */
  async function checkout() {
    const order = await Api.post("/api/customers/" + App.id + "/orders", { gameIds: items.map(i => i.id) });
    Cart.save([]);
    App.drawNav();
    await App.refreshCustomer();
    const lines = order.items.map(i => Ui.h("li", {}, i.title + " - " + Ui.money(i.unitPrice)));
    root.replaceChildren(Ui.h("h1", {}, "Cart"), Ui.h("div", { class: "ok-box" },
      Ui.h("strong", {}, "Order #" + order.orderId + " placed"), Ui.h("ul", {}, lines),
      Ui.h("p", {}, "Total " + Ui.money(order.totalAmount) + ". Balance after: " + Ui.money(order.balanceAfter)),
      Ui.h("a", { href: "#/library" }, "Go to My Game List")));
  }

  root.replaceChildren(Ui.h("h1", {}, "Cart"), Ui.table(["Game", "Price", ""], rows),
    Ui.h("p", { class: "price" }, "Total: " + Ui.money(total)), Ui.button("Buy all", checkout, "btn primary"), receipt);
};
