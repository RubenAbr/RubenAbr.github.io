import { useState } from "react";
import { Link } from "react-router";
import { register } from "../api/auth.js";

export default function RegisterPage() {
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");
  const [busy, setBusy] = useState(false);

  async function submit(e) {
    e.preventDefault();
    setBusy(true); setError(""); setMessage("");
    try {
      await register({ email, password });
      setMessage("Account aangemaakt met de rol Gast. Je kunt nu inloggen.");
      setPassword("");
    } catch (err) {
      setError(
        err.status === 400
          ? "Registreren mislukt. Is het e-mailadres al in gebruik, of voldoet het wachtwoord niet aan de regels?"
          : err.message
      );
    } finally {
      setBusy(false);
    }
  }

  return (
    <form className="form-midden" onSubmit={submit}>
      <h2>Registreren</h2>

      <label htmlFor="email">E-mail</label>
      <input id="email" type="email" required value={email} onChange={e => setEmail(e.target.value)} />

      <label htmlFor="password">Wachtwoord</label>
      <input id="password" type="password" required value={password} onChange={e => setPassword(e.target.value)} />
      <small>Minimaal 8 tekens, met een hoofdletter, kleine letter, cijfer en speciaal teken.</small>

      {error && <p role="alert" className="fout">{error}</p>}
      {message && (
        <p role="status" className="melding">
          {message} <Link to="/login">Naar inloggen</Link>
        </p>
      )}

      <button type="submit" disabled={busy}>Registreren</button>
    </form>
  );
}
