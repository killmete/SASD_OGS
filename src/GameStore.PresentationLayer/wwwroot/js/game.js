// Presentation Layer: Game detail screen (E03) with Buy (E07) and Add to cart.

/** Game detail screen. gameId comes from the URL (#/game/5). */
Screens.game = async function (root, gameId) {
  const game = await Api.get("/api/games/" + encodeURIComponent(gameId)); // E03 (404 if not on sale)
  const message = Ui.h("div", {});

  /** Buys just this game with one order (E07) and shows the receipt. */
  async function buyNow() {
    const order = await Api.post("/api/customers/" + App.id + "/orders", { gameIds: [game.id] });
    message.replaceChildren(Ui.h("div", { class: "ok-box" },
      "Purchased for " + Ui.money(order.totalAmount) + ". Balance after: " + Ui.money(order.balanceAfter) + ". ",
      Ui.h("a", { href: "#/library" }, "Go to My Game List")));
    await App.refreshCustomer();
  }

  /** Adds the game to the cart (kept in the browser). */
  function addToCart() {
    Cart.add(game);
    App.drawNav();
    Ui.toast(game.title + " added to cart.", "ok");
  }

  // Already owned? (E09) Then show a badge instead of the buy buttons.
  const owned = App.role === "customer" && (await Api.get("/api/customers/" + App.id + "/game-list")).some(e => e.gameId === game.id);
  const buyButtons = owned
    ? Ui.h("a", { href: "#/library" }, Ui.badge("In your Game List", "good"))
    : Ui.h("div", { class: "row" }, Ui.button("Buy now", buyNow, "btn primary"), Ui.button("Add to cart", async () => addToCart()));
  const genres = Ui.h("div", { class: "tags" }, game.genres.map(g => Ui.h("span", { class: "tag" }, g.name)));
  root.replaceChildren(
    Ui.h("a", { href: "#/store" }, "< Back to store"),
    Ui.h("div", { class: "detail" },
      Ui.cover(game.title),
      Ui.h("div", {},
        Ui.h("h1", {}, game.title), genres,
        Ui.h("p", {}, game.description || "No description."),
        Ui.h("p", { class: "muted" }, "By " + game.sellerName + " | Release: " + (game.releaseDate || "not announced")),
        Ui.h("p", { class: "price" }, Ui.money(game.price)),
        buyButtons,
        message)));
};
