// Presentation Layer: Seller Add/Edit game form (E14 add, E15 edit; E01 genres, E13 to load the game being edited).

/** Add/Edit form. gameId is empty for a new game (#/seller-form) or set for editing (#/seller-form/5). */
Screens.sellerForm = async function (root, gameId) {
  const genres = await Api.get("/api/genres"); // E01
  let game = { title: "", description: "", price: "", releaseDate: "", genreIds: [], status: "Draft" };
  if (gameId) {
    // There is no "get one game" endpoint for sellers, so take the game from the seller's list (E13).
    const mine = await Api.get("/api/sellers/" + App.id + "/games");
    game = mine.find(g => g.id === Number(gameId));
    if (!game) throw new Error("Game " + gameId + " not found for seller " + App.id);
  }

  const title = Ui.h("input", { type: "text", maxlength: "150", value: game.title });
  const description = Ui.h("textarea", { rows: "4" }, game.description || "");
  const price = Ui.h("input", { type: "number", min: "0.01", step: "0.01", value: game.price });
  const release = Ui.h("input", { type: "date", value: game.releaseDate || "" });
  const boxes = genres.map(g => Ui.h("label", { class: "check" },
    Ui.h("input", { type: "checkbox", value: g.id, "aria-label": g.name, checked: game.genreIds.includes(g.id) }), g.name));

  /** Sends the form: POST (E14) for a new game, PUT (E15) for an existing one. The API validates everything. */
  async function save() {
    const body = {
      title: title.value,
      description: description.value.trim() || null,
      price: Number(price.value),
      releaseDate: release.value || null,
      genreIds: boxes.map(label => label.firstChild).filter(box => box.checked).map(box => Number(box.value))
    };
    const base = "/api/sellers/" + App.id + "/games";
    const saved = gameId ? await Api.put(base + "/" + gameId, body) : await Api.post(base, body);
    Ui.toast("Saved " + saved.title + " (" + saved.status + ").", "ok");
    location.hash = "#/seller-games";
  }

  const note = gameId ? "Status stays " + game.status + ". Use the My games screen to publish or unlist."
                      : "A new game starts as Draft. An on-sale game needs at least one genre.";
  root.replaceChildren(Ui.h("h1", {}, gameId ? "Edit game" : "Add game"), Ui.h("p", { class: "muted" }, note),
    Ui.h("div", { class: "form" },
      Ui.field("Title", title), Ui.field("Description", description), Ui.field("Price (THB)", price),
      Ui.field("Release date", release),
      Ui.h("fieldset", {}, Ui.h("legend", {}, "Genres"), Ui.h("div", { class: "checks" }, boxes)),
      Ui.h("div", { class: "row" }, Ui.button("Save", save, "btn primary"), Ui.h("a", { class: "btn", href: "#/seller-games" }, "Cancel"))));
};
