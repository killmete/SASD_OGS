// Presentation Layer: app state (which demo account is active), header, navigation and hash routing.
const App = {
  role: localStorage.getItem("gs.role") || "customer", // "customer" or "seller"
  id: Number(localStorage.getItem("gs.id")) || 1,       // customer id or seller id
  customer: null,                                       // CustomerDto (E04) of the active customer; has bankAccountNo

  /** The nav links for the current role: [hash, label]. */
  navLinks() {
    if (App.role === "seller") {
      return [["#/seller-games", "My games"], ["#/seller-form", "Add game"], ["#/seller-sales", "Sales"]];
    }
    return [["#/store", "Store"], ["#/cart", "Cart (" + Cart.items().length + ")"], ["#/library", "My Game List"],
            ["#/orders", "Orders"], ["#/refunds", "Refunds"], ["#/bank", "Bank"], ["#/interests", "For you"]];
  },

  /** Redraws the nav bar, highlighting the current screen. */
  drawNav() {
    const current = location.hash.split("/").slice(0, 2).join("/");
    const links = App.navLinks().map(link => Ui.h("a", { href: link[0], class: current === link[0] ? "active" : "" }, link[1]));
    document.getElementById("nav").replaceChildren(...links);
  },

  /** Fills the account dropdown for the current role. */
  drawAccountPicker() {
    const list = App.role === "seller" ? Config.sellers : Config.customers;
    const select = document.getElementById("accountSelect");
    select.replaceChildren(...list.map(a => Ui.h("option", { value: a.id }, a.name)));
    select.value = String(App.id);
    document.getElementById("roleSelect").value = App.role;
  },

  /** Loads the active customer (E04) and shows the bank balance (E19) in the header. */
  async refreshCustomer() {
    const chip = document.getElementById("balance");
    if (App.role !== "customer") { App.customer = null; chip.textContent = ""; return; }
    try {
      App.customer = await Api.get("/api/customers/" + App.id);
      const account = await Api.get("/api/bank/accounts/" + encodeURIComponent(App.customer.bankAccountNo));
      chip.textContent = "Balance " + Ui.money(account.balance) + (account.isFrozen ? " (frozen)" : "");
    } catch (error) {
      chip.textContent = "";
      Ui.showError(error);
    }
  },

  /** Saves the chosen account, then reloads header data and the current screen. */
  async switchAccount(role, id) {
    App.role = role;
    App.id = id;
    localStorage.setItem("gs.role", role);
    localStorage.setItem("gs.id", String(id));
    App.drawAccountPicker();
    await App.refreshCustomer();
    const home = role === "seller" ? "#/seller-games" : "#/store";
    if (location.hash === home) route(); else location.hash = home;
  }
};

const Routes = {
  customer: { store: Screens.store, game: Screens.game, cart: Screens.cart, library: Screens.library, orders: Screens.orders,
              refunds: Screens.refunds, bank: Screens.bank, interests: Screens.interests },
  seller: { "seller-games": Screens.sellerGames, "seller-form": Screens.sellerForm, "seller-sales": Screens.sellerSales }
};

/** Draws the screen named by the URL hash (#/name/argument). Unknown or wrong-role routes go to the role's home. */
async function route() {
  const parts = location.hash.replace(/^#\//, "").split("/");
  const screen = Routes[App.role][parts[0]];
  if (!screen) {
    location.hash = App.role === "seller" ? "#/seller-games" : "#/store";
    return;
  }
  App.drawNav();
  const view = document.getElementById("view");
  Ui.loading(view);
  try {
    await screen(view, parts[1]);
  } catch (error) {
    Ui.failScreen(view, error);
  }
}

/** Starts the app: wire the header controls, load the active customer, draw the first screen. */
async function start() {
  document.getElementById("roleSelect").addEventListener("change", event => App.switchAccount(event.target.value, 1));
  document.getElementById("accountSelect").addEventListener("change", event => App.switchAccount(App.role, Number(event.target.value)));
  window.addEventListener("hashchange", route);
  App.drawAccountPicker();
  await App.refreshCustomer();
  route();
}

start();
