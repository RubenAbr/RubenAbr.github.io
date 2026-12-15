import { useEffect, useState } from "react";
import BlogpostCard from "../components/BlogpostCard.jsx";
import BlogpostForm from "../components/BlogpostForm.jsx";
import { useAuth } from "../auth/AuthContext.jsx";
import { getBlogposts, createBlogpost, updateBlogpost, deleteBlogpost } from "../api/blogposts.js";

export default function BlogpostsPage() {
  const { canEdit } = useAuth();
  const [blogposts, setBlogposts] = useState([]);
  const [status, setStatus] = useState("loading");
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");
  const [editing, setEditing] = useState(undefined);
  const [busy, setBusy] = useState(false);

  async function loadBlogposts(signal) {
    const data = await getBlogposts(signal);
    if (signal?.aborted) return;
    setBlogposts(data);
    setStatus(data.length ? "success" : "empty");
  }

  useEffect(() => {
    const controller = new AbortController();
    loadBlogposts(controller.signal).catch(err => {
      if (err.name !== "AbortError") {
        setError(err.message);
        setStatus("error");
      }
    });
    return () => controller.abort();
  }, []);

  async function saveBlogpost(blogpost) {
    setBusy(true); setError(""); setMessage("");
    try {
      if (editing) await updateBlogpost(editing.id, blogpost);
      else await createBlogpost(blogpost);
      setEditing(undefined);
      await loadBlogposts();
      setMessage("Blogpost opgeslagen.");
    } catch (err) {
      setError(err.message);
    } finally {
      setBusy(false);
    }
  }

  async function removeBlogpost(blogpost) {
    if (!window.confirm(`Blogpost '${blogpost.titel}' verwijderen?`)) return;
    setBusy(true); setError(""); setMessage("");
    try {
      await deleteBlogpost(blogpost.id);
      await loadBlogposts();
      setMessage("Blogpost verwijderd.");
    } catch (err) {
      setError(err.message);
    } finally {
      setBusy(false);
    }
  }

  if (status === "loading") return <p role="status">Blogposts laden…</p>;

  return (
    <section aria-label="Blogposts">
      <p className="label">02 · Gedachten</p>
      <h2>Blog</h2>

      {message && <p role="status" className="melding">{message}</p>}
      {error && <p role="alert" className="fout">{error}</p>}

      {canEdit && editing === undefined && (
        <button className="knop-hoofd" onClick={() => setEditing(null)}>Nieuwe blogpost</button>
      )}

      {canEdit && editing !== undefined && (
        <BlogpostForm
          key={editing?.id ?? "nieuw"}
          blogpost={editing}
          onSave={saveBlogpost}
          onCancel={() => setEditing(undefined)}
          busy={busy}
        />
      )}

      {status === "empty" && <p>Er zijn nog geen blogposts.</p>}

      <div className="kaarten">
        {blogposts.map(blogpost => (
          <BlogpostCard
            key={blogpost.id}
            blogpost={blogpost}
            onEdit={canEdit ? setEditing : undefined}
            onDelete={removeBlogpost}
            busy={busy}
          />
        ))}
      </div>
    </section>
  );
}
