// Presentation Layer: Refunds screen (E12): every refund request, approved and rejected.

/** Refunds screen: a table of refund requests, newest first. */
Screens.refunds = async function (root) {
  const requests = await Api.get("/api/customers/" + App.id + "/refund-requests"); // E12
  const rows = requests.map(r => [
    r.title, Ui.date(r.requestedAt), r.playtimeMinutes + " min",
    Ui.badge(r.status, r.status === "Approved" ? "good" : "bad"), r.decisionNote || "-", r.reason || "-"
  ]);
  root.replaceChildren(Ui.h("h1", {}, "Refunds"),
    requests.length ? Ui.table(["Game", "Requested", "Played", "Status", "Decision", "Your reason"], rows)
                    : Ui.h("p", { class: "muted" }, "No refund requests yet."));
};
