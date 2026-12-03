// Presentation Layer: Interests and Recommendations screen (E04 current interests, E01 genres, E05 save, E06 recommendations).

/** "For you" screen: genre checkboxes on top, recommended games below. */
Screens.interests = async function (root) {
  const customer = await Api.get("/api/customers/" + App.id); // E04
  const genres = await Api.get("/api/genres");                // E01
  const recommended = Ui.h("div", {});

  const boxes = genres.map(g => {
    const box = Ui.h("input", { type: "checkbox", value: g.id, "aria-label": g.name, checked: customer.interestGenreIds.includes(g.id) });
    return Ui.h("label", { class: "check" }, box, g.name);
  });

  /** Saves the ticked genres as the full interest list (E05), then refreshes recommendations. */
  async function save() {
    const ids = boxes.map(label => label.firstChild).filter(box => box.checked).map(box => Number(box.value));
    await Api.put("/api/customers/" + App.id + "/interests", { genreIds: ids });
    Ui.toast("Interests saved.", "ok");
    await loadRecommended();
  }

  /** Loads recommended games (E06, max 10) with a Buy button on each. */
  async function loadRecommended() {
    Ui.loading(recommended);
    try {
      const games = await Api.get("/api/customers/" + App.id + "/recommended-games"); // E06
      const cards = games.map(game => {
        const buy = Ui.button("Buy", async () => {
          const order = await Api.post("/api/customers/" + App.id + "/orders", { gameIds: [game.id] }); // E07
          Ui.toast("Bought " + game.title + ". Balance: " + Ui.money(order.balanceAfter), "ok");
          await App.refreshCustomer();
          await loadRecommended();
        }, "btn small primary");
        return Ui.gameCard(game, buy);
      });
      recommended.replaceChildren(games.length ? Ui.h("div", { class: "grid" }, cards)
        : Ui.h("p", { class: "muted" }, "No recommendations. Pick some genres, or you already own everything matching."));
    } catch (error) {
      recommended.replaceChildren(Ui.h("div", { class: "error-box" }, error.message));
      Ui.showError(error);
    }
  }

  root.replaceChildren(Ui.h("h1", {}, "Interests and recommendations"),
    Ui.h("section", { class: "panel" }, Ui.h("div", { class: "checks" }, boxes), Ui.button("Save interests", save, "btn primary")),
    Ui.h("h2", {}, "Recommended for " + customer.displayName), recommended);
  await loadRecommended();
};
