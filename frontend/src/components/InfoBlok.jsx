// Een blok met een klein label, een kop en vrije inhoud (children).
export default function InfoBlok({ label, titel, children }) {
  return (
    <section className="info-blok">
      <p className="label">{label}</p>
      <h3>{titel}</h3>
      {children}
    </section>
  );
}
