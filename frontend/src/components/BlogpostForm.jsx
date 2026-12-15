import { useState } from "react";

export default function BlogpostForm({ blogpost, onSave, onCancel, busy }) {
  const [titel, setTitel] = useState(blogpost?.titel ?? "");
  const [inhoud, setInhoud] = useState(blogpost?.inhoud ?? "");
  const [publicatiedatum, setPublicatiedatum] = useState(blogpost?.publicatiedatum?.slice(0, 10) ?? "");
  const [error, setError] = useState("");

  async function submit(e) {
    e.preventDefault();

    if (titel.trim().length < 2) return setError("Titel moet minimaal 2 tekens hebben.");
    if (inhoud.trim() === "") return setError("Inhoud is verplicht.");
    if (publicatiedatum === "") return setError("Kies een publicatiedatum.");

    setError("");
    await onSave({ titel: titel.trim(), inhoud, publicatiedatum });
  }

  return (
    <form onSubmit={submit}>
      <h3>{blogpost ? "Blogpost wijzigen" : "Nieuwe blogpost"}</h3>

      <label htmlFor="titel">Titel</label>
      <input id="titel" value={titel} onChange={e => setTitel(e.target.value)} />

      <label htmlFor="inhoud">Inhoud</label>
      <textarea id="inhoud" rows="6" value={inhoud} onChange={e => setInhoud(e.target.value)} />

      <label htmlFor="publicatiedatum">Publicatiedatum</label>
      <input
        id="publicatiedatum"
        type="date"
        value={publicatiedatum}
        onChange={e => setPublicatiedatum(e.target.value)}
      />

      {error && <p role="alert" className="fout">{error}</p>}

      <div>
        <button type="submit" disabled={busy}>Opslaan</button>
        <button type="button" onClick={onCancel}>Annuleren</button>
      </div>
    </form>
  );
}
