import InfoBlok from "../components/InfoBlok.jsx";
import TagLijst from "../components/TagLijst.jsx";

// Pas hier je eigen gegevens aan. De pagina hieronder toont ze automatisch.
const vaardigheden = ["Java", "HTML", "CSS", "JavaScript", "React", "C#", "ASP.NET Core", "SQL Server"];

const opleiding = [
  { periode: "2024-nu", naam: "HBO-ICT", school: "De Haagse Hogeschool" }
];


export default function WhoAmIPage() {
  return (
    <section aria-label="Over mij">
      <p className="label">03 · Over mij</p>
      <h2>Wie ben ik?</h2>

      <div className="info-raster">
        <InfoBlok label="Introductie" titel="Hallo, ik ben Ruben">
          <p>
            Ik ben Ruben Abrahamse, student HBO-ICT aan de Haagse Hogeschool. Op het moment ben ik bezig met het leren van programmeren en het ontwikkelen van webapplicaties. Mijn interesses liggen vooral bij front-end development, maar ik ben ook nieuwsgierig naar back-end technologieën.
          </p>
          <p></p>
        </InfoBlok>

        <InfoBlok label="Vaardigheden" titel="Waar ik mee werk">
          <TagLijst items={vaardigheden} />
        </InfoBlok>

        <InfoBlok label="Opleiding" titel="Waar ik leer">
          {opleiding.map(item => (
            <p key={item.naam}>
              <strong>{item.naam}</strong>
              <br />
              {item.school} · {item.periode}
            </p>
          ))}
        </InfoBlok>

        <InfoBlok label="Contact" titel="Neem contact op">
          <p>ruben.abrahamse05@gmail.com</p>
          <p>
            <a href="https://github.com/RubenAbr">GitHub</a>
          </p>
        </InfoBlok>
      </div>
    </section>
  );
}
