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

  const request = {
    ...rest,
    credentials: "include", // stuurt de sessiecookie mee
    headers: body !== undefined ? { "Content-Type": "application/json" } : {},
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
