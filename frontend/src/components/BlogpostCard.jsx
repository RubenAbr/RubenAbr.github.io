import { Link } from "react-router";

export default function BlogpostCard({ blogpost, onEdit, onDelete, busy }) {
  return (
    <article className="kaart">
      <h3>{blogpost.titel}</h3>
      <p>Gepubliceerd: {blogpost.publicatiedatum.slice(0, 10)}</p>
      <Link to={`/blogposts/${blogpost.id}`}>Lees blogpost</Link>

      {onEdit && (
        <p>
          <button onClick={() => onEdit(blogpost)} disabled={busy}>Wijzigen</button>
          <button onClick={() => onDelete(blogpost)} disabled={busy}>Verwijderen</button>
        </p>
      )}
    </article>
  );
}
