// Presentation Layer: small DOM helpers shared by all screens. Text is always inserted with textContent (never innerHTML), so it cannot inject HTML.
const Ui = {
  /** Creates an element: h("div", {class: "x", onclick: fn}, "text", childElement). Strings become text nodes. */
  h(tag, attrs, ...children) {
    const element = document.createElement(tag);
    for (const key in (attrs || {})) {
      const value = attrs[key];
      if (value === null || value === undefined || value === false) continue;
      if (key.startsWith("on")) element.addEventListener(key.slice(2), value);
      else if (key === "value" || key === "checked" || key === "disabled") element[key] = value;
      else element.setAttribute(key, value);
    }
    for (const child of children.flat()) {
      if (child === null || child === undefined || child === false) continue;
      element.append(child instanceof Node ? child : document.createTextNode(String(child)));
    }
    return element;
  },

  /** Replaces a container's content. Unlike replaceChildren, it flattens arrays, skips null and turns strings into text. */
  show(root, ...children) {
    root.replaceChildren(...children.flat().filter(c => c !== null && c !== undefined && c !== false)
      .map(c => c instanceof Node ? c : document.createTextNode(String(c))));
  },

  /** CSS class for a game status badge. */
  statusClass(status) {
    if (status === "OnSale") return "good";
    if (status === "Unlisted") return "bad";
    return "";
  },

  /** Formats a number as Thai baht, e.g. 1,234.00 THB. */
  money(amount) {
    return Number(amount).toLocaleString("en-US", { minimumFractionDigits: 2, maximumFractionDigits: 2 }) + " THB";
  },

  /** Formats an ISO date-time for display in the browser's local time. */
  date(iso) {
    return iso ? new Date(iso).toLocaleString() : "-";
  },

  /** Shows a message in the corner. kind is "error" or "ok". Errors stay longer. */
  toast(message, kind) {
    const close = Ui.h("button", { class: "toast-close", "aria-label": "Close", onclick: () => box.remove() }, "x");
    const box = Ui.h("div", { class: "toast " + (kind || "ok") }, Ui.h("span", {}, message), close);
    document.getElementById("toasts").append(box);
    setTimeout(() => box.remove(), kind === "error" ? 9000 : 4000);
  },

  /** Shows an Error (with HTTP status if known) as a toast. */
  showError(error) {
    const prefix = error.status ? "Error " + error.status + ": " : "Error: ";
    Ui.toast(prefix + error.message, "error");
  },

  /** Replaces the content of a container with a loading message. */
  loading(root) {
    root.replaceChildren(Ui.h("p", { class: "loading" }, "Loading..."));
  },

  /** Shows an error box inside a container (when a whole screen failed to load) and also a toast. */
  failScreen(root, error) {
    root.replaceChildren(Ui.h("div", { class: "error-box" }, error.message), Ui.h("p", { class: "muted" }, "Try again by reloading this page."));
    Ui.showError(error);
  },

  /** Wraps a click handler: disables the button while it runs and shows API errors as toasts. */
  action(button, work) {
    return async () => {
      button.disabled = true;
      try { await work(); } catch (error) { Ui.showError(error); }
      button.disabled = false;
    };
  },

  /** Builds a button whose click runs async work with error handling. */
  button(label, work, cssClass) {
    const button = Ui.h("button", { class: cssClass || "btn" }, label);
    button.addEventListener("click", Ui.action(button, work));
    return button;
  },

  /** A status badge such as OnSale / Draft / Approved. */
  badge(text, cssClass) {
    return Ui.h("span", { class: "badge " + (cssClass || "") }, text);
  },

  /** Generated placeholder cover: a gradient whose colour comes from the title, plus initials. No artwork. */
  cover(title) {
    let hash = 0;
    for (const letter of title) hash = (hash * 31 + letter.charCodeAt(0)) % 360;
    const words = title.split(/\s+/).filter(Boolean);
    const initials = (words[0] ? words[0][0] : "?") + (words[1] ? words[1][0] : "");
    const box = Ui.h("div", { class: "cover" }, initials.toUpperCase());
    box.style.background = "linear-gradient(135deg, hsl(" + hash + ",60%,38%), hsl(" + ((hash + 60) % 360) + ",65%,22%))";
    return box;
  },

  /** A game card for GameSummaryDto (id, title, price, genres, sellerName). extra = optional buttons. */
  gameCard(game, extra) {
    const link = Ui.h("a", { href: "#/game/" + game.id, class: "card-link" }, Ui.cover(game.title), Ui.h("h3", {}, game.title));
    const genres = Ui.h("div", { class: "tags" }, game.genres.map(name => Ui.h("span", { class: "tag" }, name)));
    return Ui.h("article", { class: "card" }, link, genres,
      Ui.h("p", { class: "muted" }, "by " + game.sellerName),
      Ui.h("div", { class: "card-foot" }, Ui.h("strong", {}, Ui.money(game.price)), extra || null));
  },

  /** A table from column titles and rows (each row = array of cells: strings or elements). */
  table(headings, rows) {
    const head = Ui.h("tr", {}, headings.map(text => Ui.h("th", {}, text)));
    const body = rows.map(cells => Ui.h("tr", {}, cells.map(cell => Ui.h("td", {}, cell))));
    return Ui.h("div", { class: "table-wrap" }, Ui.h("table", {}, Ui.h("thead", {}, head), Ui.h("tbody", {}, body)));
  },

  /** A labelled form field wrapper. */
  field(label, input) {
    if (!input.id) input.id = "f-" + label.toLowerCase().replace(/[^a-z0-9]+/g, "-"); // label for/id link
    return Ui.h("div", { class: "field" }, Ui.h("label", { for: input.id }, label), input);
  }
};
