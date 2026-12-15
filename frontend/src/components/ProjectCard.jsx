import { Link } from "react-router";

// onEdit en onDelete worden alleen meegegeven als de gebruiker mag beheren.
export default function ProjectCard({ project, onEdit, onDelete, busy }) {
  return (
    <article className="kaart">
      <h3>{project.titel}</h3>
      <p>Categorie: {project.categorie}</p>
      <p>Datum: {project.datum.slice(0, 10)}</p>
      <Link to={`/projects/${project.id}`}>Bekijk project</Link>

      {onEdit && (
        <p>
          <button onClick={() => onEdit(project)} disabled={busy}>Wijzigen</button>
          <button onClick={() => onDelete(project)} disabled={busy}>Verwijderen</button>
        </p>
      )}
    </article>
  );
}
