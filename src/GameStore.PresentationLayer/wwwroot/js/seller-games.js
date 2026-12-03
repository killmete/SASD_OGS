// Presentation Layer: Seller "My games" screen (E13 list, E16 publish, E17 unlist).

/** My games screen: all games of the active seller with status and actions. */
Screens.sellerGames = async function (root) {
  const games = await Api.get("/api/sellers/" + App.id + "/games"); // E13
  const base = "/api/sellers/" + App.id + "/games/";

  /** Builds one row; shows Publish for Draft/Unlisted and Unlist for OnSale. */
  function buildRow(game) {
    const change = (verb, text) => Ui.button(text, async () => {
      await Api.post(base + game.id + ":" + verb); // E16 publish / E17 unlist
      Ui.toast(game.title + ": " + text + " done.", "ok");
      await Screens.sellerGames(root);
    }, "btn small");
    const toggle = game.status === "OnSale" ? change("unlist", "Unlist") : change("publish", "Publish");
    return [
      Ui.h("strong", {}, game.title), Ui.badge(game.status, Ui.statusClass(game.status)), Ui.money(game.price),
      game.releaseDate || "-", game.genreIds.length + " genre(s)",
      Ui.h("div", { class: "row" }, Ui.h("a", { class: "btn small", href: "#/seller-form/" + game.id }, "Edit"), toggle)
    ];
  }

  root.replaceChildren(Ui.h("h1", {}, "My games"),
    Ui.h("a", { class: "btn primary", href: "#/seller-form" }, "Add game"),
    games.length ? Ui.table(["Title", "Status", "Price", "Release", "Genres", "Actions"], games.map(buildRow))
                 : Ui.h("p", { class: "muted" }, "No games yet."));
};
