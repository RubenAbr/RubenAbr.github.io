import { useEffect, useState } from "react";
import ProjectCard from "../components/ProjectCard.jsx";
import ProjectForm from "../components/ProjectForm.jsx";
import { useAuth } from "../auth/AuthContext.jsx";
import { getProjects, createProject, updateProject, deleteProject } from "../api/projects.js";

export default function ProjectsPage() {
  const { canEdit } = useAuth();
  const [projects, setProjects] = useState([]);
  const [status, setStatus] = useState("loading");
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");
  const [editing, setEditing] = useState(undefined); // null = nieuw, object = wijzigen, undefined = dicht
  const [busy, setBusy] = useState(false);

  async function loadProjects(signal) {
    const data = await getProjects(signal);
    if (signal?.aborted) return;
    setProjects(data);
    setStatus(data.length ? "success" : "empty");
  }

  useEffect(() => {
    const controller = new AbortController();
    loadProjects(controller.signal).catch(err => {
      if (err.name !== "AbortError") {
        setError(err.message);
        setStatus("error");
      }
    });
    return () => controller.abort();
  }, []);

  async function saveProject(project) {
    setBusy(true); setError(""); setMessage("");
    try {
      if (editing) await updateProject(editing.id, project);
      else await createProject(project);
      setEditing(undefined);
      await loadProjects();
      setMessage("Project opgeslagen.");
    } catch (err) {
      setError(err.message);
    } finally {
      setBusy(false);
    }
  }

  async function removeProject(project) {
    if (!window.confirm(`Project '${project.titel}' verwijderen?`)) return;
    setBusy(true); setError(""); setMessage("");
    try {
      await deleteProject(project.id);
      await loadProjects();
      setMessage("Project verwijderd.");
    } catch (err) {
      setError(err.message);
    } finally {
      setBusy(false);
    }
  }

  if (status === "loading") return <p role="status">Projecten laden…</p>;

  return (
    <section aria-label="Projecten">
      <p className="label">01 · Werk</p>
      <h2>Projecten</h2>

      {message && <p role="status" className="melding">{message}</p>}
      {error && <p role="alert" className="fout">{error}</p>}

      {canEdit && editing === undefined && (
        <button className="knop-hoofd" onClick={() => setEditing(null)}>Nieuw project</button>
      )}

      {canEdit && editing !== undefined && (
        <ProjectForm
          key={editing?.id ?? "nieuw"}
          project={editing}
          onSave={saveProject}
          onCancel={() => setEditing(undefined)}
          busy={busy}
        />
      )}

      {status === "empty" && <p>Er zijn nog geen projecten.</p>}

      <div className="kaarten">
        {projects.map(project => (
          <ProjectCard
            key={project.id}
            project={project}
            onEdit={canEdit ? setEditing : undefined}
            onDelete={removeProject}
            busy={busy}
          />
        ))}
      </div>
    </section>
  );
}
