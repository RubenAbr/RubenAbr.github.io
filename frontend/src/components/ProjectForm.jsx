import { useState } from "react";

// project is null bij een nieuw project, of een bestaand project bij wijzigen.
export default function ProjectForm({ project, onSave, onCancel, busy }) {
  const [titel, setTitel] = useState(project?.titel ?? "");
  const [beschrijving, setBeschrijving] = useState(project?.beschrijving ?? "");
  const [categorie, setCategorie] = useState(project?.categorie ?? "");
  const [gitHubUrl, setGitHubUrl] = useState(project?.gitHubUrl ?? "");
  const [datum, setDatum] = useState(project?.datum?.slice(0, 10) ?? "");
  const [error, setError] = useState("");

  async function submit(e) {
    e.preventDefault();

    if (titel.trim().length < 2) return setError("Titel moet minimaal 2 tekens hebben.");
    if (beschrijving.trim() === "") return setError("Beschrijving is verplicht.");
    if (categorie.trim() === "") return setError("Categorie is verplicht.");
    if (datum === "" ) return setError("Kies een datum.");

    setError("");
    await onSave({ titel: titel.trim(), beschrijving, categorie, gitHubUrl, datum });
  }

  return (
    <form onSubmit={submit}>
      <h3>{project ? "Project wijzigen" : "Nieuw project"}</h3>

      <label htmlFor="titel">Titel</label>
      <input id="titel" value={titel} onChange={e => setTitel(e.target.value)} />

      <label htmlFor="beschrijving">Beschrijving</label>
      <textarea id="beschrijving" value={beschrijving} onChange={e => setBeschrijving(e.target.value)} />

      <label htmlFor="categorie">Categorie</label>
      <input id="categorie" value={categorie} onChange={e => setCategorie(e.target.value)} />

      <label htmlFor="gitHubUrl">GitHub-link (optioneel)</label>
      <input id="gitHubUrl" value={gitHubUrl} onChange={e => setGitHubUrl(e.target.value)} />

      <label htmlFor="datum">Datum</label>
      <input id="datum" type="date" value={datum} onChange={e => setDatum(e.target.value)} />

      {error && <p role="alert" className="fout">{error}</p>}

      <div>
        <button type="submit" disabled={busy}>Opslaan</button>
        <button type="button" onClick={onCancel}>Annuleren</button>
      </div>
    </form>
  );
}
