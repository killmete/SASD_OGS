// Presentation Layer: the one fetch helper. Every screen calls the REST API only through Api.get/post/put.
const Api = {
  /** Sends one request; returns parsed JSON (or null if empty). Throws Error with the ProblemDetails detail on failure. */
  async request(method, path, body) {
    const options = { method: method, headers: {} };
    if (body !== undefined) {
      options.headers["Content-Type"] = "application/json";
      options.body = JSON.stringify(body);
    }
    let response;
    try {
      response = await fetch(Config.apiBase + path, options);
    } catch (networkError) {
      // fetch only rejects when the server cannot be reached (API down, or CORS blocked).
      throw new Error("Cannot reach the API at " + Config.apiBase + ". Is it running?");
    }
    const text = await response.text();
    let data = null;
    try {
      data = text ? JSON.parse(text) : null;
    } catch (parseError) {
      data = null; // body was not JSON (for example an HTML error page); the status code still decides success
    }
    if (!response.ok) {
      const detail = data && (data.detail || data.title) ? (data.detail || data.title) : "Request failed";
      const error = new Error(detail);
      error.status = response.status;
      throw error;
    }
    return data;
  },

  /** GET a path such as "/api/genres". */
  get(path) { return Api.request("GET", path); },

  /** POST a JSON body (or no body) to a path. */
  post(path, body) { return Api.request("POST", path, body); },

  /** PUT a JSON body to a path. */
  put(path, body) { return Api.request("PUT", path, body); },

  /** Builds a query string from an object, skipping empty values. */
  query(params) {
    const parts = [];
    for (const key in params) {
      const value = params[key];
      if (value !== "" && value !== null && value !== undefined) {
        parts.push(encodeURIComponent(key) + "=" + encodeURIComponent(value));
      }
    }
    return parts.length ? "?" + parts.join("&") : "";
  }
};
