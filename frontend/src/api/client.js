// Eén plek voor fetch. Alle andere api-bestanden gebruiken apiRequest.

const statusTeksten = {
  400: "De invoer is niet geldig.",
  401: "Niet ingelogd. Log eerst in om dit te doen.",
  403: "Onvoldoende rechten. Alleen een Editor of Admin mag dit.",
  404: "Niet gevonden."
};

export class ApiError extends Error {
  constructor(status, message) {
    super(message);
    this.status = status;
  }
}

export async function apiRequest(path, options = {}) {
  const { body, ...rest } = options;

  const headers = body !== undefined ? { "Content-Type": "application/json" } : {};
  const method = (rest.method ?? "GET").toUpperCase();

  // Schrijfacties (POST, PUT, DELETE) sturen een CSRF-token mee in de header.
  if (!["GET", "HEAD", "OPTIONS"].includes(method)) {
    const csrf = await fetch("/api/security/csrf", {
      credentials: "include", cache: "no-store", signal: rest.signal
    });
    if (!csrf.ok) throw new ApiError(csrf.status, "Beveiligingstoken ophalen is mislukt.");
    headers["X-CSRF-TOKEN"] = (await csrf.json()).token;
  }

  const request = {
    ...rest,
    credentials: "include", // stuurt de sessiecookie mee
    headers,
    body: body !== undefined ? JSON.stringify(body) : undefined
  };

  const result = await fetch(`/api${path}`, request);

  if (!result.ok) {
    const tekst = statusTeksten[result.status] ?? `Er ging iets mis (status ${result.status}).`;
    throw new ApiError(result.status, tekst);
  }

  // 201 zonder inhoud of 204: niets om te lezen.
  const inhoud = await result.text();
  return inhoud ? JSON.parse(inhoud) : null;
}
