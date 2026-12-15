// Toont een lijst met woorden als kleine labels, bijvoorbeeld vaardigheden.
export default function TagLijst({ items }) {
  return (
    <ul className="tags">
      {items.map(item => (
        <li key={item}>{item}</li>
      ))}
    </ul>
  );
}
