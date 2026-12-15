import { NavLink } from "react-router";
import { useAuth } from "../auth/AuthContext.jsx";

export default function Header() {
  const { user, logout } = useAuth();

  return (
    <header>
      <div className="merk">
        <h1>Ruben Abrahamse</h1>
        <span>Portfolio · Software Engineering</span>
      </div>
      <nav>
        <NavLink to="/projects">Projecten</NavLink>
        <NavLink to="/blogposts">Blog</NavLink>
        <NavLink to="/whoami">Over Mij</NavLink>
        {user ? (
          <span className="gebruiker">
            {user.email} ({user.roles.join(", ")}){" - "}
            <button onClick={logout}>Uitloggen</button>
          </span>
        ) : (
          <span className="gebruiker">
            <NavLink to="/login">Inloggen</NavLink> · <NavLink to="/register">Registreren</NavLink>
          </span>
        )}
      </nav>
    </header>
  );
}
