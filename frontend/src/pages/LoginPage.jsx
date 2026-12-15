import { useState } from "react";
import { useNavigate } from "react-router";
import { useAuth } from "../auth/AuthContext.jsx";

export default function LoginPage() {
  const { login } = useAuth();
  const navigate = useNavigate();
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  async function submit(e) {
    e.preventDefault();
    setBusy(true); setError("");
    try {
      await login({ email, password });
      navigate("/projects");
    } catch (err) {
      setError(err.status === 401 ? "E-mail of wachtwoord is onjuist." : err.message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <form className="form-midden" onSubmit={submit}>
      <h2>Inloggen</h2>

      <label htmlFor="email">E-mail</label>
      <input id="email" type="email" required value={email} onChange={e => setEmail(e.target.value)} />

      <label htmlFor="password">Wachtwoord</label>
      <input id="password" type="password" required value={password} onChange={e => setPassword(e.target.value)} />

      {error && <p role="alert" className="fout">{error}</p>}

      <button type="submit" disabled={busy}>Inloggen</button>
    </form>
  );
}
