// Presentation Layer: Bank screen (E19 balance + last transactions, E20 deposit) for the simulated bank account.

/** Bank screen: balance, frozen flag, deposit form, last 10 transactions. */
Screens.bank = async function (root) {
  const customer = await Api.get("/api/customers/" + App.id); // E04: fresh customer, so the screen does not depend on the header
  const accountNo = customer.bankAccountNo;
  const path = "/api/bank/accounts/" + encodeURIComponent(accountNo);
  const account = await Api.get(path); // E19

  const amount = Ui.h("input", { type: "number", min: "0.01", step: "0.01", placeholder: "e.g. 1000", "aria-label": "Deposit amount" });

  /** Deposit: E20 (API rejects <= 0, > 1,000,000.00, more than 2 decimals, frozen accounts). */
  async function deposit() {
    await Api.post(path + ":deposit", { amount: Number(amount.value) });
    Ui.toast("Deposited " + amount.value + " THB.", "ok");
    await App.refreshCustomer();
    await Screens.bank(root);
  }

  const rows = account.recentTransactions.map(t => [
    Ui.date(t.createdAt), Ui.badge(t.type, t.type === "Credit" ? "good" : "bad"), Ui.money(t.amount), t.reference
  ]);
  root.replaceChildren(Ui.h("h1", {}, "Bank"),
    Ui.h("section", { class: "panel" },
      Ui.h("p", {}, "Account " + account.accountNo + " (" + account.ownerName + ")"),
      Ui.h("p", { class: "price" }, Ui.money(account.balance)),
      account.isFrozen ? Ui.badge("Frozen", "bad") : Ui.badge("Active", "good"),
      Ui.h("div", { class: "row spaced" }, Ui.field("Deposit (THB)", amount), Ui.button("Deposit", deposit, "btn primary"))),
    Ui.h("h2", {}, "Last transactions"),
    rows.length ? Ui.table(["When", "Type", "Amount", "Reference"], rows) : Ui.h("p", { class: "muted" }, "No transactions."));
};
