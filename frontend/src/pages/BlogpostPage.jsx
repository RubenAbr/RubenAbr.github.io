import { useEffect, useState } from "react";
import { Link, useParams } from "react-router";
import { getBlogpost } from "../api/blogposts.js";

export default function BlogpostPage() {
  const { blogpostId } = useParams();
  const [blogpost, setBlogpost] = useState(null);
  const [status, setStatus] = useState("loading");

  useEffect(() => {
    const c = new AbortController();

    async function load() {
      setStatus("loading");
      try {
        const data = await getBlogpost(blogpostId, c.signal);
        if (c.signal.aborted) return;
        setBlogpost(data);
        setStatus("success");
      } catch (err) {
        if (c.signal.aborted) return;
        setStatus(err.status === 404 ? "notfound" : "error");
      }
    }

    load();
    return () => c.abort();
  }, [blogpostId]);

  if (status === "loading") return <p role="status">Blogpost laden…</p>;
  if (status === "error") return <p role="alert">Ophalen mislukt. Draait de API?</p>;
  if (status === "notfound")
    return (
      <p>
        Blogpost niet gevonden. <Link to="/blogposts">Terug naar blog</Link>
      </p>
    );

  return (
    <article>
      <h2>{blogpost.titel}</h2>
      <p>Gepubliceerd: {blogpost.publicatiedatum.slice(0, 10)}</p>
      <p>{blogpost.inhoud}</p>
      <Link to="/blogposts">Terug naar blog</Link>
    </article>
  );
}
