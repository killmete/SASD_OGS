// Presentation Layer: My Game List screen (E09) with Play (E10) and Refund (E11).

/** My Game List screen: one row per owned game. */
Screens.library = async function (root) {
  const entries = await Api.get("/api/customers/" + App.id + "/game-list"); // E09
  const orders = await Api.get("/api/customers/" + App.id + "/orders"); // E08: the game list has no price, orders do
  const paid = {}; // gameId -> price paid (the non-refunded order item; at most one per game exists)
  for (const order of orders) for (const item of order.items) if (!item.refundedAt) paid[item.gameId] = item.unitPrice;
  const base = "/api/customers/" + App.id + "/game-list/";
  if (entries.length === 0) {
    root.replaceChildren(Ui.h("h1", {}, "My Game List"), Ui.h("p", { class: "muted" }, "You own no games yet. Visit the store."));
    return;
  }

  /** Builds one table row: info cells plus the Play and Refund controls. */
  function buildRow(entry) {
    const minutes = Ui.h("input", { type: "number", min: "1", max: "1440", value: "30", class: "short", "aria-label": "Minutes to play" });
    const reason = Ui.h("input", { type: "text", maxlength: "500", placeholder: "Reason (optional)", "aria-label": "Refund reason" });

    /** Play: adds minutes (E10), then redraws the list. */
    async function play() {
      await Api.post(base + entry.gameId + ":play", { minutes: Number(minutes.value) });
      Ui.toast("Played " + entry.title + " for " + minutes.value + " minutes.", "ok");
      await Screens.library(root);
    }

    /** Refund: asks the API (E11); the API decides by the 14 days / 120 minutes rule and the answer is shown either way. */
    async function refund() {
      if (!window.confirm("Refund " + entry.title + " for " + (paid[entry.gameId] !== undefined ? Ui.money(paid[entry.gameId]) : "the price paid") + "?")) return;
      const text = reason.value.trim();
      const result = await Api.post(base + entry.gameId + ":refund", text ? { reason: text } : {});
      Ui.toast("Refunded " + Ui.money(result.amount) + ". " + result.decisionNote + ". Balance: " + Ui.money(result.balanceAfter), "ok");
      await App.refreshCustomer();
      await Screens.library(root);
    }

    const badge = entry.isRefundable ? Ui.badge("Refundable", "good") : Ui.badge("Not refundable", "bad");
    return [
      Ui.h("strong", {}, entry.title),
      Ui.date(entry.addedAt),
      entry.playtimeMinutes + " min",
      Ui.h("div", {}, Ui.date(entry.refundDeadline), Ui.h("br", {}), badge),
      Ui.h("div", { class: "row" }, minutes, Ui.button("Play", play, "btn small")),
      Ui.h("div", { class: "row" }, reason, Ui.button("Refund", refund, "btn small danger"))
    ];
  }

  root.replaceChildren(Ui.h("h1", {}, "My Game List"),
    Ui.h("p", { class: "muted" }, "Refund rule: within 14 days of purchase and under 120 minutes played."),
    Ui.table(["Game", "Added", "Played", "Refund deadline", "Play (+minutes)", "Refund"], entries.map(buildRow)));
};
