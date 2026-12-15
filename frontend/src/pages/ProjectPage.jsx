import { useEffect, useState } from "react";
import { Link, useParams } from "react-router";
import { getProject } from "../api/projects.js";

export default function ProjectPage() {
  const { projectId } = useParams();
  const [project, setProject] = useState(null);
  const [status, setStatus] = useState("loading");

  useEffect(() => {
    // AbortController: opent de bezoeker snel een ander project,
    // dan wordt het oude verzoek afgebroken en overschrijft het niets.
    const c = new AbortController();

    async function load() {
      setStatus("loading");
      try {
        const data = await getProject(projectId, c.signal);
        if (c.signal.aborted) return;
        setProject(data);
        setStatus("success");
      } catch (err) {
        if (c.signal.aborted) return;
        setStatus(err.status === 404 ? "notfound" : "error");
      }
    }

    load();
    return () => c.abort();
  }, [projectId]);

  if (status === "loading") return <p role="status">Project laden…</p>;
  if (status === "error") return <p role="alert">Ophalen mislukt. Draait de API?</p>;
  if (status === "notfound")
    return (
      <p>
        Project niet gevonden. <Link to="/projects">Terug naar projecten</Link>
      </p>
    );

  return (
    <article>
      <h2>{project.titel}</h2>
      <p>Categorie: {project.categorie}</p>
      <p>Datum: {project.datum.slice(0, 10)}</p>
      <p>{project.beschrijving}</p>
      {project.gitHubUrl && <p><a href={project.gitHubUrl}>Bekijk op GitHub</a></p>}
      <Link to="/projects">Terug naar projecten</Link>
    </article>
  );
}
