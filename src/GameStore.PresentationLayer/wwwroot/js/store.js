// Presentation Layer: Store screen. Search + genre + price filters + paging (E01 genres, E02 search).
// store.js must load first among the screen files (see index.html): it creates the Screens object the others add to.
const Screens = {};

Screens.storeFilters = { search: "", genreId: "", minPrice: "", maxPrice: "", page: 1 }; // remembered while you browse

/** Store screen: filter form on top, game cards below. */
Screens.store = async function (root) {
  const genres = await Api.get("/api/genres"); // E01
  const filters = Screens.storeFilters;
  const results = Ui.h("div", {});

  const search = Ui.h("input", { type: "search", placeholder: "Search title...", "aria-label": "Search title", value: filters.search });
  const genre = Ui.h("select", { "aria-label": "Genre" }, Ui.h("option", { value: "" }, "All genres"),
    genres.map(g => Ui.h("option", { value: g.id }, g.name)));
  genre.value = String(filters.genreId);
  const min = Ui.h("input", { type: "number", min: "0", step: "0.01", placeholder: "Min price", "aria-label": "Minimum price", value: filters.minPrice });
  const max = Ui.h("input", { type: "number", min: "0", step: "0.01", placeholder: "Max price", "aria-label": "Maximum price", value: filters.maxPrice });

  /** Reads the form into the remembered filters and loads the first page. */
  function applyFilters(event) {
    event.preventDefault();
    Object.assign(filters, { search: search.value, genreId: genre.value, minPrice: min.value, maxPrice: max.value, page: 1 });
    loadResults();
  }

  /** Calls E02 with the current filters and draws cards plus the paging buttons. */
  async function loadResults() {
    Ui.loading(results);
    try {
      const url = "/api/games" + Api.query(filters);
      const games = await Api.get(url); // E02
      const grid = Ui.h("div", { class: "grid" }, games.map(g => Ui.gameCard(g)));
      const empty = games.length === 0 ? Ui.h("p", { class: "muted" }, "No games found.") : null;
      const prev = Ui.button("Previous", async () => { filters.page--; await loadResults(); });
      const next = Ui.button("Next", async () => { filters.page++; await loadResults(); });
      prev.disabled = filters.page <= 1;
      next.disabled = games.length < Config.pageSize;
      Ui.show(results, empty, grid, Ui.h("div", { class: "pager" }, prev, "Page " + filters.page, next));
    } catch (error) {
      // e.g. 400 "minPrice must not be greater than maxPrice": show it and keep the form usable
      results.replaceChildren(Ui.h("div", { class: "error-box" }, error.message));
      Ui.showError(error);
    }
  }

  const form = Ui.h("form", { class: "filters", onsubmit: applyFilters }, search, genre, min, max, Ui.h("button", { class: "btn primary" }, "Search"));
  root.replaceChildren(Ui.h("h1", {}, "Store"), form, results);
  await loadResults();
};
